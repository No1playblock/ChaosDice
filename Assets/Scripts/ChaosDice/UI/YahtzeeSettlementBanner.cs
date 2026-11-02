using BigInteger = System.Numerics.BigInteger;
using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    // A runtime-only settlement subtree. Authored sibling labels are never restyled.
    internal sealed class YahtzeeSettlementBanner : MonoBehaviour
    {
        private CanvasGroup group;
        private TextMeshProUGUI title;
        private TextMeshProUGUI amount;
        private TextMeshProUGUI detail;
        private Vector3 titleRestScale;

        internal static bool ShouldCelebrate(YahtzeeRank rank, BigInteger stake, BigInteger payout)
            => rank == YahtzeeRank.Yahtzee && payout > stake;

        internal static float PopScale(float elapsed, bool reducedMotion)
        {
            if (reducedMotion || elapsed >= 0.2f) return 1f;
            return 1f + 0.12f * Mathf.Sin(Mathf.Clamp01(elapsed / 0.2f) * Mathf.PI);
        }

        internal static YahtzeeSettlementBanner CreateIfMissing(Transform parent, TMP_FontAsset font)
        {
            var existing = parent.Find("YahtzeeSettlementBanner");
            if (existing != null) return existing.GetComponent<YahtzeeSettlementBanner>();
            var go = new GameObject("YahtzeeSettlementBanner", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.08f, 0.5f);
            rect.anchorMax = new Vector2(0.92f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(0f, 510f);
            var aspect = go.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            aspect.aspectRatio = 1672f / 941f;
            var banner = go.AddComponent<YahtzeeSettlementBanner>();
            banner.group = go.GetComponent<CanvasGroup>();
            banner.group.blocksRaycasts = false;
            banner.group.interactable = false;
            CreatePlate("Artwork", go.transform, Color.white, 0f);
            banner.title = CreateText("Title", go.transform, font, 56f, 110f, 76f, ChaosDiceUiPalette.MedalGold);
            banner.amount = CreateText("NetProfit", go.transform, font, 96f, 0f, 120f, ChaosDiceUiPalette.CreamLight);
            banner.detail = CreateText("Detail", go.transform, font, 30f, -108f, 52f, ChaosDiceUiPalette.CreamLight);
            CombatScreenVfx.ApplyBaseBoundaryLabelOutline(go);
            banner.titleRestScale = banner.title.rectTransform.localScale;
            banner.Hide();
            return banner;
        }

        private static void CreatePlate(string name, Transform parent, Color color, float inset)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.sprite = Resources.Load<Sprite>("UI/YahtzeeWinBanner");
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = color;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = -Vector2.one * inset;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, TMP_FontAsset font,
            float size, float y, float height, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = size * 0.55f;
            text.fontSizeMax = size;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = false;
            text.raycastTarget = false;
            text.color = color;
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0.22f, 0.5f);
            rect.anchorMax = new Vector2(0.78f, 0.5f);
            rect.sizeDelta = new Vector2(-36f, height);
            rect.anchoredPosition = new Vector2(0f, y);
            return text;
        }

        internal void Show(BigInteger stake, BigInteger payout)
        {
            if (payout <= stake) { Hide(); return; }
            gameObject.SetActive(true);
            group.alpha = 1f;
            title.rectTransform.localScale = titleRestScale;
            title.text = "야추!";
            detail.text = $"정산 {payout:N0}";
            amount.text = ChaosDiceUGUIHelpers.FormatSigned(payout - stake);
        }

        internal void Present(BigInteger displayedNet, float elapsed, float fade, bool reducedMotion)
        {
            amount.text = ChaosDiceUGUIHelpers.FormatSigned(displayedNet);
            title.rectTransform.localScale = titleRestScale * PopScale(elapsed, reducedMotion);
            group.alpha = Mathf.Clamp01(fade);
        }

        internal void Hide()
        {
            if (title != null) title.rectTransform.localScale = titleRestScale;
            if (group != null) group.alpha = 0f;
            gameObject.SetActive(false);
        }
    }
}
