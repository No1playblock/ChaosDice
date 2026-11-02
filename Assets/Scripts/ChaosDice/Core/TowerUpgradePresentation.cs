using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    /// <summary>Per binding upgrade presentation; no combat or economic state is written here.</summary>
    [DisallowMultipleComponent]
    public sealed class TowerUpgradePresentation : MonoBehaviour
    {
        private readonly List<int> branches = new List<int>(UpgradeTuning.BranchCount);
        private readonly Image[] icons = new Image[2];
        private readonly int[] iconIds = { -1, -1 };
        private readonly Vector3[] iconScales = new Vector3[2];
        private readonly bool[] entering = new bool[2];
        private TowerInstance tower;
        private ObjectPoolManager pool;
        private TowerUpgradePictureEffect picture;
        private Transform badge;
        private Vector3 badgeScale;
        private TextMeshProUGUI overflow;
        private GameObject successHighlight;
        private GameObject branchRoot;
        private int presentedTier = -1;
        private int pendingTier = -1;
        private float elapsed;
        private bool running;
        private bool reduced;
        private int knownBranchBits;
        private int newBranchBits;
        private uint particleSeed;
        private bool hasRange;
        private float rangeBaseY, rangeBefore, rangeAfter, rangeHalfWidth, rangeLaneLength;
        internal bool LogicalSelected { get; set; }
        internal bool IsHighlighting => running && elapsed < 0.4f;
        internal int StartCount { get; private set; }
        internal bool IsCurrent(TowerInstance value) => ReferenceEquals(tower, value) && value.View == gameObject;

        internal void Bind(TowerInstance value, ObjectPoolManager owner, PooledView view)
        {
            if (!IsCurrent(value))
            {
                Cancel();
                LogicalSelected = false;
                tower = value;
                presentedTier = value.Tier;
                knownBranchBits = newBranchBits = 0;
                iconIds[0] = iconIds[1] = -1;
            }
            pool = owner;
            if (picture == null && view.UiVisualImage != null)
                picture = view.UiVisualImage.GetComponent<TowerUpgradePictureEffect>()
                    ?? view.UiVisualImage.gameObject.AddComponent<TowerUpgradePictureEffect>();
            if (badge == null && view.UiLabel != null)
                badge = view.UiLabel.transform.parent != transform ? view.UiLabel.transform.parent : view.UiLabel.transform;
            CreateSuccessHighlight(view);
            CreateBranchDisplay(view);
            RefreshBranches(false);
        }

        private void CreateSuccessHighlight(PooledView view)
        {
            if (successHighlight != null || view.UiBaseImage == null) return;
            var existing = transform.Find("UpgradeSuccessHighlight");
            if (existing != null) { successHighlight = existing.gameObject; return; }
            var image = new GameObject("UpgradeSuccessHighlight", typeof(RectTransform), typeof(Image), typeof(Outline)).GetComponent<Image>();
            successHighlight = image.gameObject;
            var rect = image.rectTransform;
            var source = view.UiBaseImage.rectTransform;
            rect.SetParent(source.parent, false);
            rect.SetSiblingIndex(source.GetSiblingIndex());
            rect.anchorMin = source.anchorMin; rect.anchorMax = source.anchorMax; rect.pivot = source.pivot;
            rect.sizeDelta = source.sizeDelta; rect.anchoredPosition3D = source.anchoredPosition3D;
            rect.localScale = source.localScale; rect.localRotation = source.localRotation;
            image.sprite = view.UiBaseImage.sprite;
            image.preserveAspect = view.UiBaseImage.preserveAspect;
            image.color = Color.clear;
            image.raycastTarget = false;
            var outline = image.GetComponent<Outline>();
            outline.effectColor = new Color(1f, 0.78f, 0.18f, 0.95f);
            outline.effectDistance = new Vector2(5f, -5f);
            outline.useGraphicAlpha = false;
            successHighlight.SetActive(false);
        }

        private void CreateBranchDisplay(PooledView view)
        {
            if (overflow != null || view.UiLabel == null) return;
            var root = transform.Find("OwnedBranches") as RectTransform;
            if (root == null)
            {
                root = new GameObject("OwnedBranches", typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(transform, false);
                root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
                // Small permanent icons were unreadable and touched the HP border in portrait QA.
                // Existing selection/success shows larger icons beside the authored badge instead.
                var labelRect = badge as RectTransform;
                var center = labelRect != null ? transform.InverseTransformPoint(labelRect.TransformPoint(labelRect.rect.center)) : Vector3.zero;
                root.anchoredPosition = center;
                root.sizeDelta = new Vector2(240f, 64f);
            }
            branchRoot = root.gameObject;
            for (var i = 0; i < icons.Length; i++)
            {
                var child = root.Find("Branch_" + i);
                if (child == null)
                {
                    child = new GameObject("Branch_" + i, typeof(RectTransform), typeof(Image)).transform;
                    child.SetParent(root, false);
                    var rect = (RectTransform)child;
                    rect.sizeDelta = new Vector2(64f, 64f);
                    var halfBadge = badge is RectTransform badgeRect ? badgeRect.rect.width * 0.5f : 52f;
                    rect.anchoredPosition = new Vector2((i == 0 ? -1f : 1f) * (halfBadge + 36f), 0f);
                    var image = child.GetComponent<Image>();
                    image.raycastTarget = false;
                    image.preserveAspect = true;
                }
                icons[i] = child.GetComponent<Image>();
                iconScales[i] = child.localScale;
            }
            var count = root.Find("Overflow");
            if (count == null)
            {
                count = new GameObject("Overflow", typeof(RectTransform), typeof(TextMeshProUGUI)).transform;
                count.SetParent(root, false);
                var rect = (RectTransform)count;
                rect.sizeDelta = new Vector2(40f, 28f);
                rect.anchoredPosition = new Vector2(88f, 43f);
                var text = count.GetComponent<TextMeshProUGUI>();
                text.font = view.UiLabel.font;
                text.fontSize = 26f;
                text.color = new Color32(0x18, 0x18, 0x18, 0xff);
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;
            }
            overflow = count.GetComponent<TextMeshProUGUI>();
            UpdateBranchVisibility();
        }

        internal void RefreshBranches(bool animate)
        {
            if (!animate)
                for (var i = 0; i < icons.Length; i++)
                    if (icons[i] != null && entering[i]) icons[i].transform.localScale = iconScales[i];
            TowerBranchPresentation.Fill(tower, branches);
            var bits = 0;
            for (var i = 0; i < branches.Count; i++) bits |= 1 << branches[i];
            if (!animate)
            {
                if (tower != null && tower.Tier > presentedTier) newBranchBits |= bits & ~knownBranchBits;
                else newBranchBits = 0;
                knownBranchBits = bits;
            }
            for (var i = 0; i < icons.Length; i++)
            {
                if (icons[i] == null) continue;
                var id = i < branches.Count ? branches[i] : -1;
                entering[i] = animate && id >= 0 && (newBranchBits & (1 << id)) != 0;
                if (id != iconIds[i]) icons[i].sprite = id >= 0 ? pool.ResolveBranchIcon(id) : null;
                iconIds[i] = id;
                icons[i].gameObject.SetActive(id >= 0 && icons[i].sprite != null);
            }
            if (overflow == null) return;
            var missing = 0;
            for (var i = 0; i < Mathf.Min(2, branches.Count); i++)
                if (icons[i] != null && icons[i].sprite == null) missing++;
            var extra = Mathf.Max(0, branches.Count - 2) + missing;
            overflow.text = extra > 0 ? "+" + extra : string.Empty;
            overflow.gameObject.SetActive(extra > 0);
            UpdateBranchVisibility();
        }

        internal void UpdateBranchVisibility()
        {
            if (branchRoot != null) branchRoot.SetActive(LogicalSelected || IsHighlighting);
        }

        internal void Request(TowerInstance value)
        {
            if (!IsCurrent(value) || value.Tier <= presentedTier || value.Tier == pendingTier) return;
            Cancel();
            presentedTier = value.Tier;
            pendingTier = value.Tier;
        }

        internal void QueueRange(float baseY, float before, float after, float halfWidth, float laneLength)
        {
            hasRange = !Mathf.Approximately(before, after);
            rangeBaseY = baseY; rangeBefore = before; rangeAfter = after;
            rangeHalfWidth = halfWidth; rangeLaneLength = laneLength;
        }

        private void LateUpdate()
        {
            Tick(Time.unscaledDeltaTime);
        }

        internal void Tick(float delta)
        {
            if (tower == null || tower.View != gameObject) { Cancel(); return; }
            if (pendingTier >= 0)
            {
                if (pool.UpgradePresentationOccluded) return;
                pendingTier = -1;
                reduced = SaveManager.LoadReducedMotion();
                badgeScale = badge != null ? badge.localScale : Vector3.one;
                running = true;
                elapsed = 0f;
                StartCount++;
                RefreshBranches(!reduced);
                newBranchBits = 0;
                // The legacy body-covering burst is retired; badge, picture, branches and pedestal own success feedback.
                if (hasRange) pool.BeginTowerUpgradeRange(this, rangeBaseY, rangeBefore, rangeAfter, rangeHalfWidth, rangeLaneLength);
                hasRange = false;
                if (successHighlight != null) successHighlight.SetActive(true);
                UpdateBranchVisibility();
                // A slow card-close frame must not consume the entire newly started response.
                Advance(0f);
                return;
            }
            if (running) Advance(delta);
        }

        internal void Advance(float delta)
        {
            if (!running) return;
            elapsed += Mathf.Max(0f, delta);
            pool.UpdateTowerUpgradeBurst(particleSeed, tower, false);
            if (SaveManager.LoadReducedMotion()) reduced = true;
            var amount = reduced ? 0f : elapsed < 0.06f ? elapsed / 0.06f
                : 1f - Mathf.Clamp01((elapsed - 0.06f) / 0.14f);
            picture?.SetFactor(new Vector2(1f + 0.03f * amount, 1f - 0.03f * amount));
            if (badge != null) badge.localScale = badgeScale * (1f + 0.18f * amount);
            for (var i = 0; i < icons.Length; i++)
                if (icons[i] != null && entering[i]) icons[i].transform.localScale = iconScales[i]
                    * (reduced ? 1f : Mathf.Lerp(0.94f, 1f, elapsed / 0.16f));
            if (elapsed >= 0.4f) Cancel();
        }

        internal void Cancel()
        {
            pendingTier = -1;
            hasRange = false;
            if (pool != null) pool.UpdateTowerUpgradeBurst(particleSeed, tower, true);
            if (pool != null) pool.CancelTowerUpgradeRange(this);
            particleSeed = 0;
            picture?.SetFactor(Vector2.one);
            if (running && badge != null) badge.localScale = badgeScale;
            for (var i = 0; i < icons.Length; i++)
                if (icons[i] != null && entering[i]) icons[i].transform.localScale = iconScales[i];
            running = false;
            entering[0] = entering[1] = false;
            if (successHighlight != null) successHighlight.SetActive(false);
            UpdateBranchVisibility();
        }

        private void OnDisable() => Cancel();
        private void OnApplicationPause(bool paused) { if (paused) Cancel(); }
        private void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
    }
}
