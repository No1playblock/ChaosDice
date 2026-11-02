using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ObjectPoolManager
    {
        private const int ImpactUiFrameCapacity = 16;
        private readonly RawImage[] impactUiFrames = new RawImage[ImpactUiFrameCapacity];
        private readonly RawImage[] impactUiGlows = new RawImage[ImpactUiFrameCapacity];
        private readonly float[] impactUiElapsed = new float[ImpactUiFrameCapacity];
        private readonly float[] impactUiLifetime = new float[ImpactUiFrameCapacity];
        private RectTransform impactUiFrameRoot;
        private Texture2D impactUiFrameSheet;
        private Texture2D impactUiGlowTexture;
        private int nextImpactUiFrame;

        private void ShowImpactUiFrame(Vector2 position, float size, float lifetime)
        {
            if (!EnsureImpactUiFrames()) return;
            var index = nextImpactUiFrame;
            nextImpactUiFrame = (index + 1) % ImpactUiFrameCapacity;
            var image = impactUiFrames[index];
            var rect = image.rectTransform;
            rect.anchoredPosition = WorldToUiPosition(position);
            rect.sizeDelta = Vector2.one * (Mathf.Max(0.01f, size) * PixelsPerWorldUnit);
            image.uvRect = ImpactFrameUv(0);
            impactUiElapsed[index] = 0f;
            impactUiLifetime[index] = Mathf.Max(0.01f, lifetime);
            image.gameObject.SetActive(true);
            var glow = impactUiGlows[index];
            glow.rectTransform.anchoredPosition = rect.anchoredPosition;
            glow.rectTransform.sizeDelta = Vector2.one * PixelsPerWorldUnit;
            glow.gameObject.SetActive(true);
        }

        private bool EnsureImpactUiFrames()
        {
            if (impactUiFrameRoot != null) return true;
            if (activeUiRoot == null) return false;
            impactUiFrameSheet = Resources.Load<Texture2D>("VFX/Tower/vfx_impact_animated_4x2");
            if (impactUiFrameSheet == null)
            {
                Debug.LogError("[ObjectPoolManager] Missing animated impact sheet in Resources/VFX/Tower.", this);
                return false;
            }

            var rootObject = new GameObject("OrdinaryImpactFrames", typeof(RectTransform), typeof(Canvas));
            impactUiFrameRoot = rootObject.GetComponent<RectTransform>();
            impactUiFrameRoot.SetParent(activeUiRoot, false);
            // Set parenting first: Unity resets nested Canvas sorting when its parent changes.
            // Entity=20, towers=23, markers=30, HUD=40. Keep hits in front of bodies.
            var hitCanvas = rootObject.GetComponent<Canvas>();
            hitCanvas.overrideSorting = true;
            hitCanvas.sortingOrder = 26;
            impactUiFrameRoot.anchorMin = Vector2.zero;
            impactUiFrameRoot.anchorMax = Vector2.one;
            impactUiFrameRoot.offsetMin = Vector2.zero;
            impactUiFrameRoot.offsetMax = Vector2.zero;
            var background = activeUiRoot.Find("GameplayBackground");
            impactUiFrameRoot.SetSiblingIndex(background != null ? background.GetSiblingIndex() + 1 : 0);
            impactUiGlowTexture = CreateImpactUiGlowTexture();

            for (var i = 0; i < ImpactUiFrameCapacity; i++)
            {
                var glowObject = new GameObject("OrdinaryImpactGlow" + i,
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
                var glow = glowObject.GetComponent<RawImage>();
                glow.rectTransform.SetParent(impactUiFrameRoot, false);
                glow.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                glow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                glow.texture = impactUiGlowTexture;
                glow.color = new Color(1f, 0.74f, 0.38f, 0.24f);
                glow.raycastTarget = false;
                glow.gameObject.SetActive(false);
                impactUiGlows[i] = glow;

                var frameObject = new GameObject("OrdinaryImpactFrame" + i,
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
                var image = frameObject.GetComponent<RawImage>();
                image.rectTransform.SetParent(impactUiFrameRoot, false);
                image.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                image.texture = impactUiFrameSheet;
                image.color = Color.white;
                image.raycastTarget = false;
                image.gameObject.SetActive(false);
                impactUiFrames[i] = image;
            }
            return true;
        }

        private void UpdateImpactUiFrames(float deltaTime)
        {
            for (var i = 0; i < ImpactUiFrameCapacity; i++)
            {
                var image = impactUiFrames[i];
                if (image == null || !image.gameObject.activeSelf) continue;
                impactUiElapsed[i] += Mathf.Max(0f, deltaTime);
                var glowImage = impactUiGlows[i];
                if (glowImage != null && impactUiElapsed[i] >= 0.14f)
                    glowImage.gameObject.SetActive(false);
                if (impactUiElapsed[i] >= impactUiLifetime[i])
                {
                    image.gameObject.SetActive(false);
                    if (glowImage != null) glowImage.gameObject.SetActive(false);
                    continue;
                }
                var frame = Mathf.Min(7, Mathf.FloorToInt(impactUiElapsed[i] / impactUiLifetime[i] * 8f));
                image.uvRect = ImpactFrameUv(frame);
            }
        }

        private void ClearImpactUiFrames()
        {
            for (var i = 0; i < ImpactUiFrameCapacity; i++)
            {
                if (impactUiFrames[i] != null) impactUiFrames[i].gameObject.SetActive(false);
                if (impactUiGlows[i] != null) impactUiGlows[i].gameObject.SetActive(false);
            }
        }

        private static Texture2D CreateImpactUiGlowTexture()
        {
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false)
            {
                name = "ImpactContactGlowGradient",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[64 * 64];
            for (var y = 0; y < 64; y++)
            for (var x = 0; x < 64; x++)
            {
                var distance = new Vector2((x + 0.5f) / 32f - 1f, (y + 0.5f) / 32f - 1f).magnitude;
                pixels[y * 64 + x] = new Color(1f, 1f, 1f,
                    Mathf.Pow(Mathf.Clamp01(1f - distance), 2f));
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void DisposeImpactUiFrames()
        {
            if (impactUiGlowTexture != null) Destroy(impactUiGlowTexture);
        }

        private static Rect ImpactFrameUv(int index)
        {
            return new Rect((index % 4) * 0.25f, 0.5f - (index / 4) * 0.5f, 0.25f, 0.5f);
        }
    }
}
