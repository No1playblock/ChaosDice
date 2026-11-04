using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChaosDice
{
    /// <summary>Animates button art while the Button's raycast rectangle stays fixed.</summary>
    [DisallowMultipleComponent]
    public sealed class ButtonDepthFeedback : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private RectTransform visual;
        [SerializeField] private Image body;
        [SerializeField] private Shadow shadow;

        private Button button;
        private Vector3 restScale;
        private Vector2 restPosition;
        private Color restColor;
        private Vector2 restShadow;
        private bool armed;
        private bool releasedInside;
        private float elapsed;
        private float duration;
        private Vector3 fromScale;
        private Vector3 toScale;
        private Vector2 fromPosition;
        private Vector2 toPosition;
        private Color fromColor;
        private Color toColor;
        private Vector2 fromShadow;
        private Vector2 toShadow;
        private bool returningFromClick;

        private void Awake()
        {
            button = GetComponent<Button>();
            CaptureRest();
        }

        private void OnEnable()
        {
            button = GetComponent<Button>();
            CaptureRest();
            armed = false;
            releasedInside = false;
        }

        private void CaptureRest()
        {
            if (visual == null || body == null || shadow == null) return;
            restScale = visual.localScale;
            restPosition = visual.anchoredPosition;
            restColor = body.color;
            restShadow = shadow.effectDistance;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || button == null || !button.IsInteractable()) return;
            armed = true;
            releasedInside = false;
            StartMotion(restScale * 0.96f, restPosition + Vector2.down * 2f,
                new Color(restColor.r * 0.94f, restColor.g * 0.94f, restColor.b * 0.94f, restColor.a),
                new Vector2(restShadow.x, -1f), 0.08f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            releasedInside = armed && eventData.button == PointerEventData.InputButton.Left
                && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform,
                    eventData.position, eventData.pressEventCamera);
            armed = false;
            StartRest(0.08f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            armed = false;
            releasedInside = false;
            StartRest(0.08f);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!releasedInside || button == null || !button.IsInteractable()) return;
            releasedInside = false;
            returningFromClick = true;
            StartMotion(restScale * 1.02f, restPosition, restColor, restShadow, 0.05f);
        }

        private void Update()
        {
            if (visual == null || body == null || shadow == null) return;
            if (button != null && !button.IsInteractable())
            {
                if (armed || releasedInside || returningFromClick || duration > 0f) ResetVisual();
                return;
            }
            if (duration <= 0f) return;

            if (SaveManager.LoadReducedMotion())
            {
                Apply(toScale, toPosition, toColor, toShadow);
                duration = 0f;
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            var t = Mathf.Clamp01(elapsed / duration);
            var eased = 1f - (1f - t) * (1f - t);
            Apply(Vector3.LerpUnclamped(fromScale, toScale, eased),
                Vector2.LerpUnclamped(fromPosition, toPosition, eased),
                Color.LerpUnclamped(fromColor, toColor, eased),
                Vector2.LerpUnclamped(fromShadow, toShadow, eased));
            if (t < 1f) return;
            duration = 0f;
            if (!returningFromClick) return;
            returningFromClick = false;
            StartRest(0.07f);
        }

        private void StartRest(float seconds)
        {
            returningFromClick = false;
            StartMotion(restScale, restPosition, restColor, restShadow, seconds);
        }

        private void StartMotion(Vector3 scale, Vector2 position, Color color, Vector2 shadowDistance, float seconds)
        {
            if (visual == null || body == null || shadow == null) return;
            fromScale = visual.localScale;
            fromPosition = visual.anchoredPosition;
            fromColor = body.color;
            fromShadow = shadow.effectDistance;
            toScale = scale;
            toPosition = position;
            toColor = color;
            toShadow = shadowDistance;
            elapsed = 0f;
            duration = Mathf.Max(0.001f, seconds);
        }

        private void Apply(Vector3 scale, Vector2 position, Color color, Vector2 shadowDistance)
        {
            visual.localScale = scale;
            visual.anchoredPosition = position;
            body.color = color;
            shadow.effectDistance = shadowDistance;
        }

        private void ResetVisual()
        {
            armed = false;
            releasedInside = false;
            returningFromClick = false;
            duration = 0f;
            if (visual != null && body != null && shadow != null)
                Apply(restScale, restPosition, restColor, restShadow);
        }

        private void OnDisable() => ResetVisual();
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ResetVisual();
        }
    }
}
