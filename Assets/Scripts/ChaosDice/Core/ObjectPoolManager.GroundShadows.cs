using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ObjectPoolManager
    {
        internal const bool SHADOW_ENABLED = true;
        internal const float SHADOW_ALPHA = 0.22f;
        internal const float SHADOW_DIAMETER_RATIO = 0.55f;
        internal const float SHADOW_Y_OFFSET = 0f;

        private sealed class GroundShadow
        {
            public float FootInset;
            public PooledView Owner;
            public RectTransform OwnerRect;
            public RectTransform Rect;
        }

        private RectTransform shadowRoot;
        private Transform shadowBackground;
        private readonly Dictionary<GameObject, GroundShadow> groundShadows = new Dictionary<GameObject, GroundShadow>();
        private readonly Queue<GroundShadow> groundShadowPool = new Queue<GroundShadow>();
        private readonly List<GameObject> expiredGroundShadows = new List<GameObject>();

        internal void ApplyGroundShadow(PooledView owner, RectTransform ownerRect, float pixelHeight, bool enabled, float footInset = 0f)
        {
            if (!enabled)
            {
                ClearGroundShadows();
                return;
            }
            if (activeUiRoot == null || owner == null || ownerRect == null || !owner.UsesUi)
                return;

            if (shadowRoot == null)
            {
                shadowRoot = new GameObject("ShadowRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                shadowRoot.SetParent(activeUiRoot, false);
                shadowRoot.anchorMin = Vector2.zero;
                shadowRoot.anchorMax = Vector2.one;
                shadowRoot.sizeDelta = Vector2.zero;
                shadowBackground = activeUiRoot.Find("GameplayBackground");
                PlaceGroundShadowsBelowEntities();
            }

            if (!groundShadows.TryGetValue(owner.gameObject, out var shadow))
            {
                if (groundShadowPool.Count > 0)
                    shadow = groundShadowPool.Dequeue();
                else
                {
                    var image = new GameObject("Shadow_" + shadowRoot.childCount, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    image.rectTransform.SetParent(shadowRoot, false);
                    image.sprite = ChaosVisuals.CircleSprite;
                    image.color = new Color(24f / 255f, 24f / 255f, 24f / 255f, SHADOW_ALPHA);
                    image.raycastTarget = false;
                    shadow = new GroundShadow { Rect = image.rectTransform };
                }
                shadow.Owner = owner;
                shadow.OwnerRect = ownerRect;
                groundShadows.Add(owner.gameObject, shadow);
            }

            shadow.FootInset = footInset;
            shadow.Rect.sizeDelta = Vector2.one * (pixelHeight * SHADOW_DIAMETER_RATIO);
            UpdateGroundShadow(shadow);
        }

        private void LateUpdate()
        {
            if (shadowRoot == null) return;
            // Other runtime overlays may insert siblings during Update.
            PlaceGroundShadowsBelowEntities();
            expiredGroundShadows.Clear();
            foreach (var pair in groundShadows)
            {
                if (pair.Value.Owner == null || !pair.Value.Owner.gameObject.activeInHierarchy)
                    expiredGroundShadows.Add(pair.Key);
                else
                    UpdateGroundShadow(pair.Value);
            }
            foreach (var owner in expiredGroundShadows) ReleaseGroundShadow(owner);
        }

        private void PlaceGroundShadowsBelowEntities()
        {
            if (shadowBackground == null || shadowBackground.parent != shadowRoot.parent)
            {
                shadowRoot.SetAsFirstSibling();
                return;
            }
            var backgroundIndex = shadowBackground.GetSiblingIndex();
            var targetIndex = backgroundIndex + (shadowRoot.GetSiblingIndex() > backgroundIndex ? 1 : 0);
            if (shadowRoot.GetSiblingIndex() != targetIndex) shadowRoot.SetSiblingIndex(targetIndex);
        }

        private void UpdateGroundShadow(GroundShadow shadow)
        {
            shadow.Rect.gameObject.SetActive(!shadow.Owner.IsPickedUp);
            var rect = shadow.OwnerRect.rect;
            var foot = shadow.OwnerRect.TransformPoint(new Vector3(rect.center.x, rect.yMin + rect.height * shadow.FootInset, 0f));
            shadow.Rect.localPosition = shadowRoot.InverseTransformPoint(foot) + Vector3.up * SHADOW_Y_OFFSET;
        }

        private void ReleaseGroundShadow(GameObject owner)
        {
            if (ReferenceEquals(owner, null) || !groundShadows.TryGetValue(owner, out var shadow)) return;
            groundShadows.Remove(owner);
            shadow.Rect.gameObject.SetActive(false);
            shadow.Owner = null;
            shadow.OwnerRect = null;
            groundShadowPool.Enqueue(shadow);
        }

        private void ClearGroundShadows()
        {
            groundShadows.Clear();
            groundShadowPool.Clear();
            expiredGroundShadows.Clear();
            if (shadowRoot != null) ChaosVisuals.DestroyView(shadowRoot.gameObject);
            shadowRoot = null;
            shadowBackground = null;
        }
    }
}