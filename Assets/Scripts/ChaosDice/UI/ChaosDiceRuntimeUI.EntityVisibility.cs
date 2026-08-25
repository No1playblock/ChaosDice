using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUiKit;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private const string GameplayBackgroundName = "GameplayBackground";

        private GameObject gameplayBackgroundPanel;

        /// <summary>
        /// Keeps the opaque battlefield art below pooled enemy/tower views while
        /// leaving the interactive HUD above the entity layer.
        /// </summary>
        private void EnsureGameplayEntityVisibilityLayer()
        {
            if (entityLayerPanel == null || runPanel == null)
            {
                return;
            }

            gameplayBackgroundPanel = FindChild(entityLayerPanel.transform, GameplayBackgroundName);
            if (gameplayBackgroundPanel == null)
            {
                gameplayBackgroundPanel = new GameObject(
                    GameplayBackgroundName,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                gameplayBackgroundPanel.transform.SetParent(entityLayerPanel.transform, false);
            }

            var backgroundRect = gameplayBackgroundPanel.GetComponent<RectTransform>();
            Stretch(backgroundRect);
            gameplayBackgroundPanel.transform.SetAsFirstSibling();

            var backgroundImage = gameplayBackgroundPanel.GetComponent<Image>();
            ApplySprite(
                backgroundImage,
                skin != null ? skin.InGameHudBackground : null,
                Color.clear);
            backgroundImage.raycastTarget = false;

            var hudRootImage = runPanel.GetComponent<Image>();
            if (hudRootImage != null)
            {
                hudRootImage.sprite = null;
                hudRootImage.color = Color.clear;
                hudRootImage.raycastTarget = false;
            }
        }
    }
}
