using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    /// <summary>Highlights only the skill row whose purchase actually succeeded.</summary>
    [DisallowMultipleComponent]
    public sealed class BranchUpgradeResultFeedback : MonoBehaviour
    {
        [SerializeField] private Outline outline;
        private Color restColor;
        private float elapsed = -1f;

        private void Awake()
        {
            if (outline != null) restColor = outline.effectColor;
        }

        public void Play()
        {
            if (outline == null) return;
            elapsed = 0f;
            outline.effectColor = new Color(1f, 0.72f, 0.18f, 0.75f);
        }

        private void Update()
        {
            if (elapsed < 0f || outline == null) return;
            elapsed += Time.unscaledDeltaTime;
            var duration = SaveManager.LoadReducedMotion() ? 0.12f : 0.30f;
            var t = Mathf.Clamp01(elapsed / duration);
            var color = outline.effectColor;
            color.a = 0.75f * (1f - t);
            outline.effectColor = color;
            if (t >= 1f) ResetVisual();
        }

        private void OnDisable() => ResetVisual();

        private void ResetVisual()
        {
            elapsed = -1f;
            if (outline != null) outline.effectColor = restColor;
        }
    }
}
