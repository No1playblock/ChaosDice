using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    /// <summary>One-shot, simultaneous choice reveal with transient card motion.</summary>
    [DisallowMultipleComponent]
    public sealed class ChoiceArtRevealFeedback : MonoBehaviour, ICanvasRaycastFilter
    {
        [SerializeField] private RectTransform[] art = new RectTransform[0];
        [SerializeField] private CanvasGroup[] fades = new CanvasGroup[0];
        [SerializeField] private bool maskedReveal;
        [SerializeField] private bool paidTowerDraftOnly;
        [SerializeField] private Outline arrivalOutline;

        private Vector3[] restScale;
        private RectTransform[] cards;
        private Vector3[] cardRestScale;
        private Vector2[] cardRestPosition;
        private Vector2[] restSize;
        private Vector2[] restSizeDelta;
        private float[] restAlpha;
        private float elapsed;
        private float duration;
        private bool revealing;
        private bool initialReveal;
        private bool[] slotRevealing;
        private float[] slotElapsed;
        private Color restOutlineColor;

        internal bool IsRevealing => revealing;

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            CaptureRest();
            if (arrivalOutline != null) restOutlineColor = arrivalOutline.effectColor;
            if (art == null || art.Length == 0 || !ShouldReveal()) return;
            if (arrivalOutline != null)
            {
                arrivalOutline.effectColor = new Color(1f, 0.78f, 0.16f, 0.45f);
            }
            duration = SaveManager.LoadReducedMotion() ? 0.10f : maskedReveal ? 0.16f : 0.38f;
            elapsed = 0f;
            revealing = true;
            initialReveal = true;
            for (var i = 0; i < art.Length; i++)
            {
                slotRevealing[i] = art[i] != null;
                slotElapsed[i] = 0f;
                Apply(i, 0f);
            }
        }

        private bool ShouldReveal()
        {
            if (!paidTowerDraftOnly) return true;
            var manager = FindFirstObjectByType<GameLoopManager>();
            return manager != null && manager.Upgrades != null && manager.Upgrades.IsDraft;
        }

        private void CaptureRest()
        {
            var count = art != null ? art.Length : 0;
            slotRevealing = new bool[count];
            slotElapsed = new float[count];
            restScale = new Vector3[count];
            cards = new RectTransform[count];
            cardRestScale = new Vector3[count];
            cardRestPosition = new Vector2[count];
            restSize = new Vector2[count];
            restSizeDelta = new Vector2[count];
            restAlpha = new float[count];
            for (var i = 0; i < count; i++)
            {
                if (art[i] == null) continue;
                restScale[i] = art[i].localScale;
                if (!maskedReveal)
                {
                    cards[i] = art[i].parent as RectTransform;
                    if (cards[i] != null)
                    {
                        cardRestScale[i] = cards[i].localScale;
                        cardRestPosition[i] = cards[i].anchoredPosition;
                    }
                }
                restSize[i] = art[i].rect.size;
                restSizeDelta[i] = art[i].sizeDelta;
                restAlpha[i] = fades != null && i < fades.Length && fades[i] != null ? fades[i].alpha : 1f;
            }
        }

        /// <summary>Replays the existing reveal for one replaced card, without reopening the panel.</summary>
        public void ReplayCard(Transform card)
        {
            if (card == null || !isActiveAndEnabled || !ShouldReveal()) return;
            if (restScale == null) CaptureRest();
            for (var i = 0; i < art.Length; i++)
            {
                if (!BelongsToCard(i, card)) continue;
                RestoreSlot(i);
                // Capture the current authored rest values only after restoring any previous reveal.
                restScale[i] = art[i].localScale;
                restSize[i] = art[i].rect.size;
                restSizeDelta[i] = art[i].sizeDelta;
                if (cards[i] != null)
                {
                    cardRestScale[i] = cards[i].localScale;
                    cardRestPosition[i] = cards[i].anchoredPosition;
                }
                restAlpha[i] = fades != null && i < fades.Length && fades[i] != null ? fades[i].alpha : 1f;
                duration = SaveManager.LoadReducedMotion() ? 0.10f : maskedReveal ? 0.16f : 0.38f;
                slotElapsed[i] = 0f;
                slotRevealing[i] = true;
                revealing = true;
                Apply(i, 0f);
            }
        }

        internal bool IsRevealingFor(Transform card)
        {
            if (!revealing || card == null || slotRevealing == null) return false;
            for (var i = 0; i < slotRevealing.Length; i++)
                if (slotRevealing[i] && BelongsToCard(i, card)) return true;
            return false;
        }

        private bool BelongsToCard(int index, Transform card) =>
            art[index] != null && (art[index] == card || art[index].IsChildOf(card));

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (!revealing) return true;
            if (initialReveal) return false;
            for (var i = 0; i < slotRevealing.Length; i++)
            {
                if (!slotRevealing[i]) continue;
                var rect = cards[i] != null ? cards[i] : art[i];
                if (rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, eventCamera))
                    return false;
            }
            return true;
        }

        private void Update() => Advance(Time.unscaledDeltaTime);

        private void Advance(float deltaTime)
        {
            if (!revealing) return;
            elapsed += deltaTime;
            var t = Mathf.Clamp01(elapsed / duration);
            revealing = false;
            for (var i = 0; i < slotRevealing.Length; i++)
            {
                if (!slotRevealing[i]) continue;
                slotElapsed[i] += deltaTime;
                var progress = Mathf.Clamp01(slotElapsed[i] / duration);
                Apply(i, progress);
                if (progress >= 1f)
                {
                    slotRevealing[i] = false;
                    RestoreSlot(i);
                }
                else revealing = true;
            }
            if (initialReveal && arrivalOutline != null)
            {
                var color = arrivalOutline.effectColor;
                color.a = 0.45f * (1f - t);
                arrivalOutline.effectColor = color;
            }
            if (initialReveal && t >= 1f)
            {
                initialReveal = false;
                if (arrivalOutline != null) arrivalOutline.effectColor = restOutlineColor;
            }
        }

        private void Apply(int i, float t)
        {
            var reduced = SaveManager.LoadReducedMotion();
            var eased = 1f - Mathf.Pow(1f - t, 3f);
            {
                var target = art[i];
                if (target == null) return;
                if (fades != null && i < fades.Length && fades[i] != null)
                    fades[i].alpha = Mathf.Lerp(0f, restAlpha[i], t);
                if (reduced) return;
                if (maskedReveal)
                {
                    target.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                        Mathf.Max(0.01f, restSize[i].y * eased));
                }
                else
                {
                    var scale = t < 0.7f
                        ? Mathf.Lerp(0.96f, 1.02f, t / 0.7f)
                        : Mathf.Lerp(1.02f, 1f, (t - 0.7f) / 0.3f);
                    target.localScale = restScale[i] * scale;
                    if (cards[i] != null)
                    {
                        var cardScale = t < 0.72f
                            ? Mathf.Lerp(0.82f, 1.035f, t / 0.72f)
                            : Mathf.Lerp(1.035f, 1f, (t - 0.72f) / 0.28f);
                        cards[i].localScale = cardRestScale[i] * cardScale;
                        cards[i].anchoredPosition = cardRestPosition[i] + Vector2.down * (96f * (1f - eased));
                    }
                }
            }
        }

        private void OnDisable()
        {
            revealing = false;
            initialReveal = false;
            if (slotRevealing != null) System.Array.Clear(slotRevealing, 0, slotRevealing.Length);
            if (arrivalOutline != null) arrivalOutline.effectColor = restOutlineColor;
            if (art == null || restScale == null) return;
            for (var i = 0; i < art.Length; i++)
            {
                RestoreSlot(i);
            }
        }

        private void RestoreSlot(int i)
        {
                if (art[i] == null) return;
                art[i].localScale = restScale[i];
                if (cards != null && cards[i] != null)
                {
                    cards[i].localScale = cardRestScale[i];
                    cards[i].anchoredPosition = cardRestPosition[i];
                }
                if (maskedReveal)
                    art[i].sizeDelta = restSizeDelta[i];
                if (fades != null && i < fades.Length && fades[i] != null)
                    fades[i].alpha = restAlpha[i];
        }
    }
}
