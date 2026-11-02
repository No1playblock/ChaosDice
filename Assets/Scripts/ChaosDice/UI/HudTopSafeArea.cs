using UnityEngine;

namespace ChaosDice.UI
{
    // Only the bar's Y offset is device-data-owned. Height and all child geometry are scene-owned.
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class HudTopSafeArea : MonoBehaviour
    {
        private RectTransform bar;
        private Rect lastSafe;
        private Vector2Int lastScreen;
        private void OnEnable() { bar = GetComponent<RectTransform>(); Apply(); }
        private void LateUpdate()
        {
            if (lastSafe != Screen.safeArea || lastScreen.x != Screen.width || lastScreen.y != Screen.height) Apply();
        }
        private void Apply()
        {
            ApplyInset(Screen.safeArea, Screen.width, Screen.height);
        }
        private void ApplyInset(Rect safeArea, int width, int height)
        {
            if (height <= 0 || !(bar.parent is RectTransform parent)) return;
            lastSafe = safeArea;
            lastScreen = new Vector2Int(width, height);
            var position = bar.anchoredPosition;
            position.y = -(height - lastSafe.yMax) * parent.rect.height / height;
            bar.anchoredPosition = position;
        }
    }
}
