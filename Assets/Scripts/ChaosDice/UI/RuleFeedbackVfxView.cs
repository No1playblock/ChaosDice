using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public enum RuleFeedbackVfxFamily
    {
        DraftSilver,
        DraftGold,
        DraftPlatinum,
        TelStrike,
        TelBurst,
        TelStatus,
        TelChain,
        TelGold,
        TelPayout,
        TelSpawn,
        TelEmpower,
        TelGuard,
        ActivationToast
    }

    [DisallowMultipleComponent]
    public sealed class RuleFeedbackVfxView : MonoBehaviour
    {
        [SerializeField] private RuleFeedbackVfxFamily family;

        private RectTransform cachedRect;
        private CanvasGroup cachedCanvasGroup;
        private Image[] images;
        private float[] authoredAlphas;
        private TextMeshProUGUI iconLabel;
        private TextMeshProUGUI messageLabel;
        private int particleCount;
        private bool cached;

        public RuleFeedbackVfxFamily Family => family;
        public RectTransform Rect
        {
            get
            {
                EnsureCached();
                return cachedRect;
            }
        }

        public CanvasGroup CanvasGroup
        {
            get
            {
                EnsureCached();
                return cachedCanvasGroup;
            }
        }

        public int ParticleCount
        {
            get
            {
                EnsureCached();
                return particleCount;
            }
        }

        public void SetFamilyForEditor(RuleFeedbackVfxFamily value)
        {
            family = value;
        }

        public void Configure(Color tint, Sprite augmentIcon = null, string message = null)
        {
            EnsureCached();
            cachedCanvasGroup.alpha = 1f;
            cachedRect.localScale = Vector3.one;
            cachedRect.localRotation = Quaternion.identity;

            for (var i = 0; i < images.Length; i++)
            {
                var image = images[i];
                if (image == null)
                {
                    continue;
                }

                var name = image.gameObject.name;
                var isAugmentIcon = augmentIcon != null
                    && name.Equals("IconCoreCircle", StringComparison.Ordinal);
                image.sprite = isAugmentIcon
                    ? augmentIcon
                    : UsesCircleSprite(name) ? ChaosVisuals.CircleSprite : ChaosVisuals.SquareSprite;
                image.raycastTarget = false;
                image.preserveAspect = isAugmentIcon;

                var brightness = name.IndexOf("Core", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Accent", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Icon", StringComparison.OrdinalIgnoreCase) >= 0
                    ? 0.34f
                    : 0f;
                var color = isAugmentIcon ? Color.white : Color.Lerp(tint, Color.white, brightness);
                color.a = authoredAlphas[i];
                image.color = color;
            }

            if (iconLabel != null)
            {
                iconLabel.text = string.Empty;
                iconLabel.color = Color.Lerp(tint, Color.white, 0.58f);
            }

            if (messageLabel != null)
            {
                messageLabel.text = message ?? string.Empty;
                messageLabel.color = Color.Lerp(tint, Color.white, 0.72f);
            }
        }

        public void ResetForPool()
        {
            EnsureCached();
            cachedCanvasGroup.alpha = 1f;
            cachedRect.localScale = Vector3.one;
            cachedRect.localRotation = Quaternion.identity;
        }

        private void EnsureCached()
        {
            if (cached)
            {
                return;
            }

            cached = true;
            cachedRect = GetComponent<RectTransform>();
            cachedCanvasGroup = GetComponent<CanvasGroup>();
            if (cachedCanvasGroup == null)
            {
                cachedCanvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            images = GetComponentsInChildren<Image>(true);
            authoredAlphas = new float[images.Length];
            particleCount = 0;
            for (var i = 0; i < images.Length; i++)
            {
                var image = images[i];
                authoredAlphas[i] = image != null ? image.color.a : 1f;
                if (image != null && image.gameObject.name.StartsWith("Particle_", StringComparison.Ordinal))
                {
                    particleCount++;
                }
            }

            var labels = GetComponentsInChildren<TextMeshProUGUI>(true);
            for (var i = 0; i < labels.Length; i++)
            {
                var label = labels[i];
                label.raycastTarget = false;
                if (label.gameObject.name == "IconLabel")
                {
                    iconLabel = label;
                }
                else if (label.gameObject.name == "MessageLabel")
                {
                    messageLabel = label;
                }
            }
        }

        private static bool UsesCircleSprite(string objectName)
        {
            return objectName.IndexOf("Circle", StringComparison.OrdinalIgnoreCase) >= 0
                || objectName.IndexOf("Glow", StringComparison.OrdinalIgnoreCase) >= 0
                || objectName.IndexOf("Ring", StringComparison.OrdinalIgnoreCase) >= 0
                || objectName.IndexOf("Coin", StringComparison.OrdinalIgnoreCase) >= 0
                || objectName.IndexOf("Orb", StringComparison.OrdinalIgnoreCase) >= 0
                || objectName.IndexOf("Particle", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
