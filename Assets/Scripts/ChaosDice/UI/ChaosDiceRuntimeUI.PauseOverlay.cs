using ChaosDice.UI;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private GameObject pauseOverlayPanel;


        private void OpenPauseOverlay()
        {
            if (manager != null)
            {
                GameLoopRequestBus.RequestPause();
            }

            SetVisible(pauseOverlayPanel, true);
        }

        private void ResumeFromPauseOverlay()
        {
            if (manager != null)
            {
                GameLoopRequestBus.RequestResume();
            }

            SetVisible(pauseOverlayPanel, false);
        }

        private GameObject CreatePauseOverlayMockup(Transform parent)
        {
            var overlay = CreateDimOverlay("PauseOverlay", parent);
            var pauseCard = AddPixelPanel(overlay.transform, "PauseCard", 0, 45, 780, 822, new Color(1f, 0.94f, 0.80f, 0.98f), skin != null ? skin.PausePanel : null);
            var titleGroup = AddPixelPanel(pauseCard.transform, "PauseTitle", 0, 310, 560, 112, new Color(0f, 0f, 0f, 0f), null);
            AddPixelImage(titleGroup.transform, "PauseIcon", skin != null ? skin.PauseIcon : null, -120, 0, 64, 86, InkText(), true);
            AddPixelText(titleGroup.transform, "TitleText", "\uC77C\uC2DC\uC815\uC9C0", 50, 0, 300, 100, 54, InkText(), TextAlignmentOptions.Center);
            AddPixelImage(titleGroup.transform, "PawLeft", skin != null ? skin.PausePawIcon : null, -220, -2, 48, 42, new Color(0.79f, 0.63f, 0.40f, 0.86f), true);
            AddPixelImage(titleGroup.transform, "PawRight", skin != null ? skin.PausePawIcon : null, 220, -2, 48, 42, new Color(0.79f, 0.63f, 0.40f, 0.86f), true);
            AddPauseButton(pauseCard.transform, "RESUME", "\uC7AC\uAC1C", skin != null ? skin.PauseResumeButton : null, skin != null ? skin.PauseResumeIcon : null, 0, 170, 660, 145, 48, Color.white, -112, 0, UiCommand.Resume);
            AddPauseButton(pauseCard.transform, "RETRY", "\uC7AC\uC2DC\uC791", skin != null ? skin.PauseRestartButton : null, skin != null ? skin.PauseRestartIcon : null, 0, 0, 660, 116, 38, InkText(), -100, 0, UiCommand.Retry);
            AddPauseButton(pauseCard.transform, "MAIN", "\uBA54\uC778\uC73C\uB85C \uB3CC\uC544\uAC00\uAE30", skin != null ? skin.PauseRestartButton : null, skin != null ? skin.PauseMainHomeIcon : null, 0, -150, 660, 116, 35, InkText(), -160, 18, UiCommand.ReturnToLobby);
            AddPauseButton(pauseCard.transform, "SETTINGS", "\uC124\uC815", skin != null ? skin.PauseRestartButton : null, skin != null ? skin.PauseOptionsIcon : null, 0, -300, 660, 116, 38, InkText(), -88, 0, UiCommand.SettingsOpen);
            return overlay;
        }

        private Button AddPauseButton(Transform parent, string commandName, string display, Sprite buttonSprite, Sprite iconSprite, float x, float y, float width, float height, float fontSize, Color textColor, float iconX, float labelX, UiCommand command)
        {
            var buttonObject = AddPixelPanel(parent, commandName, x, y, width, height, Color.white, buttonSprite);
            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            SetUiCommand(buttonObject, command);
            var iconSize = commandName == "RESUME" ? 88f : 66f;
            AddPixelImage(buttonObject.transform, "Icon", iconSprite, iconX, 0, iconSize, iconSize, textColor, true);
            var textWidth = commandName == "MAIN" ? 420f : 250f;
            var label = AddPixelText(buttonObject.transform, "Text", display, labelX, 0, textWidth, height - 22, fontSize, textColor, TextAlignmentOptions.Center);
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Max(20f, fontSize * 0.65f);
            label.fontSizeMax = fontSize;
            return button;
        }
    }
}
