using UnityEngine;
using UnityEngine.UI;
namespace ChaosDice
{
    public sealed partial class ObjectPoolManager
    {
        private void CreateWallForegroundIfMissing()
        {
            if (activeUiRoot == null) return;
            var background = activeUiRoot.Find("GameplayBackground");
            if (background == null || background.Find("WallForeground") != null) return;
            var image = background.GetComponent<Image>();
            // This crop belongs only to this background; never place it over another authored image.
            if (image == null || image.sprite == null || !image.sprite.name.StartsWith("ingame-BackGround_v6", System.StringComparison.Ordinal)) return;
            var prefab = Resources.Load<GameObject>("Combat/WallForeground");
            if (prefab == null) { Debug.LogError("Missing Combat/WallForeground prefab."); return; }
            var view = Instantiate(prefab, background, false);
            view.name = "WallForeground";
            // A root prefab Canvas becomes nested only after instantiation.
            var canvas = view.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 22;
        }
    }
}
