using System.Linq;
using ChaosDice.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ChaosDice.EditorTools
{
    // Explicit, Undoable authoring only. Never called by a runtime lifecycle or lookup.
    internal static class ChaosDiceDiceOverlayReadability
    {
        [MenuItem("Tools/ChaosDice/Apply DiceOverlay Readable Columns")]
        internal static void Apply()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("Edit Mode에서 실행하세요."); return; }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var overlay = Resources.FindObjectsOfTypeAll<RectTransform>().Single(t => t.gameObject.scene == scene && t.name == "DiceOverlay");
            var section = Find(overlay, "MultiplierSection");
            var settlement = Find(overlay, "ExpectedPayoutSection");
            Undo.RegisterFullObjectHierarchyUndo(section.gameObject, "Dice payout columns");
            Undo.RegisterFullObjectHierarchyUndo(settlement.gameObject, "Dice settlement typography");
            foreach (var name in new[] { "DicePayoutHeader", "CurrentHandTitle", "MultiplierGuideLabel", "DiceRankMedal" })
            {
                var target = Find(section, name);
                if (target != null) target.gameObject.SetActive(false);
            }
            var rank = Find(section, "DiceRankLabel");
            SetRect(rank, 0, 0, 310, 178);
            Style(rank.GetComponentInChildren<TMP_Text>(true), 56, TextAlignmentOptions.Center, false);
            for (var i = 0; i < 8; i++)
            {
                var row = Find(section, "DICE_PAYOUT_ROW_" + i);
                var name = Find(row, "Name");
                var formula = Find(row, "Value");
                var equals = EnsureCopy(row, formula, "Equals");
                var amount = EnsureCopy(row, formula, "Amount");
                SetRect(name, -130, 0, 120, 38);
                SetRect(formula, 2, 0, 136, 38);
                SetRect(equals, 83, 0, 20, 38);
                SetRect(amount, 143, 0, 86, 38);
                Style(name.GetComponentInChildren<TMP_Text>(true), 22, TextAlignmentOptions.Left, true);
                Style(formula.GetComponentInChildren<TMP_Text>(true), 22, TextAlignmentOptions.Right, true);
                Style(equals.GetComponentInChildren<TMP_Text>(true), 22, TextAlignmentOptions.Center, false);
                Style(amount.GetComponentInChildren<TMP_Text>(true), 22, TextAlignmentOptions.Right, true);
                equals.GetComponentInChildren<TMP_Text>(true).text = "=";
                amount.GetComponentInChildren<TMP_Text>(true).text = string.Empty;
            }
            var payoutFormula = Find(settlement, "DicePayoutFormula");
            var payoutEquals = EnsureCopy(settlement, payoutFormula, "DicePayoutEquals");
            SetRect(payoutFormula, -5, 35, 380, 54);
            SetRect(payoutEquals, 200, 35, 24, 54);
            SetRect(Find(settlement, "DicePayoutResult"), 312.5f, 35, 185, 54);
            SetRect(Find(settlement, "DiceNetResult"), 105, -38, 600, 54);
            payoutEquals.GetComponentInChildren<TMP_Text>(true).text = "=";
            foreach (var name in new[] { "DicePayoutLabel", "NetLabel", "DicePayoutFormula", "DicePayoutEquals", "DicePayoutResult", "DiceNetResult" })
            {
                var label = Find(settlement, name).GetComponentInChildren<TMP_Text>(true);
                Style(label, 34, name.EndsWith("Label") ? TextAlignmentOptions.Left
                    : name == "DicePayoutEquals" ? TextAlignmentOptions.Center : TextAlignmentOptions.Right, false);
                if (name != "DiceNetResult") label.color = ChaosDiceUiPalette.TextBody;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("DiceOverlay: columns/typography authored. Review and save the scene explicitly.");
        }

        private static RectTransform Find(Transform root, string name) => root.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(t => t.name == name);
        private static RectTransform EnsureCopy(Transform parent, RectTransform source, string name)
        {
            var found = parent.Find(name) as RectTransform;
            if (found != null) return found;
            var copy = Object.Instantiate(source.gameObject, parent, false);
            copy.name = name;
            Undo.RegisterCreatedObjectUndo(copy, "Add payout text column");
            return copy.GetComponent<RectTransform>();
        }
        private static void SetRect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height);
        }
        private static void Style(TMP_Text text, float size, TextAlignmentOptions alignment, bool auto)
        {
            text.fontSize = size; text.fontSizeMax = size; text.fontSizeMin = 14;
            text.enableAutoSizing = auto; text.fontStyle = FontStyles.Normal;
            text.alignment = alignment; text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
        }
    }
}
