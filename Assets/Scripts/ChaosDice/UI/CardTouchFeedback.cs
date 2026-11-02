using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChaosDice
{
    [DisallowMultipleComponent]
    internal sealed class CardTouchFeedback : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private RectTransform illustration;
        [SerializeField, Range(0.85f, 1f)] private float pressedScale = 0.94f;
        [SerializeField, Min(1f)] private float responseSpeed = 18f;

        private Button button;
        private ChoiceArtRevealFeedback reveal;
        private Vector3 restScale;
        private bool restReady;
        private bool pressed;

        private void Awake()
        {
            button = GetComponent<Button>();
            reveal = GetComponentInParent<ChoiceArtRevealFeedback>();
        }

        private void OnEnable()
        {
            pressed = false;
            restReady = false;
        }

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
        {
            pressed = restReady && button != null && button.IsInteractable();
        }

        void IPointerUpHandler.OnPointerUp(PointerEventData eventData)
        {
            pressed = false;
        }

        void IPointerExitHandler.OnPointerExit(PointerEventData eventData)
        {
            pressed = false;
        }

        private void Update()
        {
            if (illustration == null)
            {
                return;
            }

            if (reveal != null && reveal.IsRevealingFor(transform))
            {
                pressed = false;
                return;
            }

            if (!restReady)
            {
                restScale = illustration.localScale;
                restReady = true;
            }

            if (!pressed && illustration.localScale == restScale)
            {
                return;
            }

            if (SaveManager.LoadReducedMotion())
            {
                illustration.localScale = restScale;
                return;
            }

            var target = pressed ? restScale * pressedScale : restScale;
            illustration.localScale = Vector3.Lerp(
                illustration.localScale, target, Mathf.Clamp01(responseSpeed * Time.unscaledDeltaTime));
            if ((illustration.localScale - target).sqrMagnitude < 0.0001f)
            {
                illustration.localScale = target;
            }
        }

        private void OnDisable()
        {
            pressed = false;
            if (illustration != null && restReady)
            {
                illustration.localScale = restScale;
            }
        }
    }
}
