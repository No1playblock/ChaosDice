using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    // Owns only this Image's runtime sprite while a loop is bound. Layout stays scene-owned.
    [DisallowMultipleComponent, RequireComponent(typeof(Image))]
    public sealed class CommanderLobbyIdlePlayer : MonoBehaviour
    {
        private Image image;
        private SpriteLoopData loop;
        private float elapsed;
        private int displayed = -1;

        public bool Bind(SpriteLoopData value)
        {
            if (value != null && !value.IsValid)
            {
                Debug.LogError("Lobby idle loop requires sprites with positive frame durations.", this);
                loop = null;
                elapsed = 0f;
                displayed = -1;
                return false;
            }
            if (loop == value) return value != null;
            loop = value;
            elapsed = 0f;
            displayed = -1;
            if (loop != null) Show(0);
            return loop != null;
        }

        private void OnEnable()
        {
            image = GetComponent<Image>();
            elapsed = 0f;
            displayed = -1;
            if (loop != null) Show(0);
        }

        private void OnDisable()
        {
            elapsed = 0f;
            displayed = -1;
            if (loop != null) Show(0);
        }

        private void Update() => Advance(Time.unscaledDeltaTime, SaveManager.LoadReducedMotion());

        internal void Advance(float deltaTime, bool reduced)
        {
            if (loop == null) return;
            elapsed = reduced ? 0f : Mathf.Repeat(elapsed + Mathf.Max(0f, deltaTime), loop.Duration);
            Show(reduced ? 0 : loop.FrameAt(elapsed));
        }

        private void Show(int index)
        {
            if (image == null) image = GetComponent<Image>();
            if (displayed == index) return;
            image.sprite = loop.Frame(index);
            displayed = index;
        }
    }
}
