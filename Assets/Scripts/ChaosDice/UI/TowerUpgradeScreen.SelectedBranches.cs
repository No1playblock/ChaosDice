using BigInteger = System.Numerics.BigInteger;
using TMPro;
using UnityEngine;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    internal sealed partial class TowerUpgradeScreen
    {
        internal static string FormatSellQuote(BigInteger refund) => $"\uD310\uB9E4 {refund:N0}";
        internal static string FormatIndependentStats(TowerStatFeedback feedback, TowerUniqueAxis uniqueAxis)
        {
            var critDamage = "\uCE58\uBA85 \uD53C\uD574 " + feedback.CritMultiplier.Format("x");
            return uniqueAxis == TowerUniqueAxis.Crit ? critDamage :
                "\uCE58\uBA85\uD0C0 " + feedback.CritChance.Format("%") + " / " + critDamage;
        }

        private readonly GameObject[] selectedBranchRows = new GameObject[2];
        private readonly TextMeshProUGUI[] selectedBranchLabels = new TextMeshProUGUI[2];
        private readonly UnityEngine.UI.Image[] selectedBranchIcons = new UnityEngine.UI.Image[2];
        private GameObject selectedBranchEmpty;
        private TextMeshProUGUI selectedBranchEmptyLabel;
        private GameObject selectedBranchRoot;
        private readonly System.Collections.Generic.List<GameObject> extraBranchRows = new System.Collections.Generic.List<GameObject>(2);

        // The caller resolves the selected slot to its TowerInstance. No faction lookup/cache.
        internal static int[] SelectedBranchIds(TowerInstance tower)
        {
            var ids = new System.Collections.Generic.List<int>(UpgradeTuning.BranchCount);
            TowerBranchPresentation.Fill(tower, ids);
            return ids.ToArray();
        }

        private void CacheSelectedBranches(Transform quote)
        {
            var root = FindChild(quote, "PriceBox");
            if (root == null) root = FindChild(quote, "SelectedBranches");
            if (root == null) return;
            selectedBranchRoot = root;
            selectedBranchEmpty = FindChild(root.transform, "Empty");
            selectedBranchEmptyLabel = selectedBranchEmpty != null
                ? FindFirstLabel(selectedBranchEmpty)
                : null;
            for (var i = 0; i < 2; i++)
            {
                selectedBranchRows[i] = FindChild(root.transform, "Branch_" + i);
                if (selectedBranchRows[i] == null) continue;
                selectedBranchLabels[i] = FindFirstLabel(FindChild(selectedBranchRows[i].transform, "Name"));
                selectedBranchIcons[i] = FindChild(selectedBranchRows[i].transform, "Icon")?.GetComponent<UnityEngine.UI.Image>();
            }
        }

        private void RefreshSelectedBranches(TowerInstance tower)
        {
            var ids = SelectedBranchIds(tower);
            var validCount = 0;
            for (var i = 0; i < ids.Length; i++)
            {
                if (ids[i] >= 0 && ids[i] < BranchNames.Length) validCount++;
            }

            // PriceBox remains present in the quote panel before any branch is chosen.
            if (selectedBranchRoot != null) selectedBranchRoot.SetActive(true);
            var hasEmptyRow = selectedBranchEmpty != null;
            if (hasEmptyRow)
            {
                selectedBranchEmpty.SetActive(validCount == 0);
                if (selectedBranchEmptyLabel != null && validCount == 0)
                    selectedBranchEmptyLabel.text = "\uC120\uD0DD \uAC08\uB798 \uC5C6\uC74C";
            }

            var branchIndex = 0;
            for (var i = 0; i < 2; i++)
            {
                var branchId = -1;
                var visible = false;
                while (branchIndex < ids.Length)
                {
                    var candidate = ids[branchIndex++];
                    if (candidate < 0 || candidate >= BranchNames.Length) continue;
                    branchId = candidate;
                    visible = true;
                    break;
                }

                // Older scene layouts have no dedicated Empty child, so reuse row zero.
                var emptyFallback = validCount == 0 && !hasEmptyRow && i == 0;
                var showRow = visible || emptyFallback;
                if (selectedBranchRows[i] != null) selectedBranchRows[i].SetActive(showRow);

                if (emptyFallback)
                {
                    if (selectedBranchLabels[i] != null)
                        selectedBranchLabels[i].text = "\uC120\uD0DD \uAC08\uB798 \uC5C6\uC74C";
                    if (selectedBranchIcons[i] != null)
                        selectedBranchIcons[i].gameObject.SetActive(false);
                    continue;
                }

                if (!visible) continue;
                if (selectedBranchLabels[i] != null)
                {
                    selectedBranchLabels[i].text = BranchNames[branchId];
                }
                if (selectedBranchIcons[i] != null)
                {
                    selectedBranchIcons[i].sprite = AbilityIconSprite(TowerBranchIconKey(branchId));
                    selectedBranchIcons[i].gameObject.SetActive(selectedBranchIcons[i].sprite != null);
                }
            }
            RefreshExtraSelectedBranches(ids);
        }

        private void RefreshExtraSelectedBranches(int[] ids)
        {
            if (selectedBranchRoot == null || selectedBranchRows[1] == null) return;
            var needed = Mathf.Max(0, ids.Length - 2);
            // TwinBranch can legally yield four branches. The two existing rows stay authored.
            // Only new rows receive layout values, and they are reused on later selections.
            while (extraBranchRows.Count < needed)
            {
                var index = extraBranchRows.Count;
                var row = Object.Instantiate(selectedBranchRows[1], selectedBranchRoot.transform);
                row.name = "ExtraBranch_" + index;
                var rect = row.GetComponent<RectTransform>();
                var source = selectedBranchRows[1].GetComponent<RectTransform>();
                if (rect != null && source != null)
                    rect.anchoredPosition = source.anchoredPosition - Vector2.up * (source.rect.height + 20f) * (index + 1);
                foreach (var graphic in row.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) graphic.raycastTarget = false;
                extraBranchRows.Add(row);
            }
            for (var i = 0; i < extraBranchRows.Count; i++)
            {
                var row = extraBranchRows[i];
                var show = i < needed;
                row.SetActive(show);
                if (!show) continue;
                var id = ids[i + 2];
                var label = FindFirstLabel(FindChild(row.transform, "Name"));
                if (label != null) label.text = BranchNames[id];
                var icon = FindChild(row.transform, "Icon")?.GetComponent<UnityEngine.UI.Image>();
                if (icon == null) continue;
                icon.sprite = AbilityIconSprite(TowerBranchIconKey(id));
                icon.gameObject.SetActive(icon.sprite != null);
            }
        }
    }
}
