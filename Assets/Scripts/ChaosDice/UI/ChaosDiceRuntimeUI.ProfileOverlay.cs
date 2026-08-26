using System.Globalization;
using ChaosDice.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private static string ProfileDisplayName()
        {
            var cached = SaveManager.LoadNicknameCache();
            return string.IsNullOrWhiteSpace(cached) ? "\uAC8C\uC2A4\uD2B8" : cached;
        }

        private static string FormatProfileNumber(int value)
        {
            return Mathf.Max(0, value).ToString("N0", CultureInfo.InvariantCulture);
        }

        private void RefreshProfileOverlay()
        {
            if (profileOverlayPanel == null)
            {
                return;
            }

            var root = profileOverlayPanel.transform;
            var recordSystem = FindFirstObjectByType<PlayRecordSystem>();
            var record = recordSystem != null ? recordSystem.GetPlayRecord() : SaveManager.LoadPlayRecord();

            SetProfileText(root, "Name", ProfileDisplayName(), ChaosDiceUiPalette.TextBody);
            SetProfileStatValue(root, "BestWaveRow", FormatProfileNumber(SaveManager.LoadHighScore()));
            SetProfileStatValue(root, "TotalPlayRow", FormatProfileNumber(record.TotalRuns) + "\uD310");
            SetProfileStatValue(root, "CumulativeKillsRow", FormatProfileNumber(record.TotalKills));
            SetProfileStatValue(root, "YachuCountRow", FormatProfileNumber(record.YachtCount) + "\uD68C");

            var commandBindingsChanged = false;
            DisableProfileAction(FindChild(root, "EDIT NAME"), false, ref commandBindingsChanged);

            var friendCodeSection = FindChild(root, "FriendCodeSection");
            DisableProfileAction(FindChild(friendCodeSection != null ? friendCodeSection.transform : null, "COPY"), true, ref commandBindingsChanged);
            DisableProfileAction(FindChild(friendCodeSection != null ? friendCodeSection.transform : null, "SHARE"), true, ref commandBindingsChanged);
            SetProfileText(friendCodeSection != null ? friendCodeSection.transform : null, "FriendCode", "\uC900\uBE44 \uC911", ChaosDiceUiPalette.TextDisabled);
            SetProfileText(friendCodeSection != null ? friendCodeSection.transform : null, "FriendCodeLabel", "\uCE5C\uAD6C \uCF54\uB4DC \u00B7 \uB2E4\uC74C \uC5C5\uB370\uC774\uD2B8\uC5D0 \uC5F4\uB824\uC694", ChaosDiceUiPalette.TextSecondary);

            var menuSection = FindChild(root, "MenuSection");
            var mailbox = FindChild(menuSection != null ? menuSection.transform : null, "MAILBOX");
            DisableProfileAction(mailbox, true, ref commandBindingsChanged);
            SetProfileActive(mailbox, "NotificationBadge", false);
            SetProfileActive(mailbox, "NotificationCount", false);

            var rootImage = profileOverlayPanel.GetComponent<Image>();
            if (rootImage != null)
            {
                rootImage.raycastTarget = true;
            }

            var card = FindChild(root, "ProfileCard");
            var cardImage = card != null ? card.GetComponent<Image>() : null;
            if (cardImage != null)
            {
                cardImage.raycastTarget = true;
            }

            var rootButton = profileOverlayPanel.GetComponent<Button>();
            if (rootButton == null)
            {
                rootButton = profileOverlayPanel.AddComponent<Button>();
                rootButton.targetGraphic = rootImage;
                commandBindingsChanged = true;
            }

            var rootTag = profileOverlayPanel.GetComponent<UiCommandTag>();
            if (rootTag == null)
            {
                rootTag = profileOverlayPanel.AddComponent<UiCommandTag>();
                commandBindingsChanged = true;
            }

            if (rootTag.Command != UiCommand.CloseOverlay)
            {
                rootTag.Command = UiCommand.CloseOverlay;
                commandBindingsChanged = true;
            }

            RefreshAvatarSurfaces();

            if (commandBindingsChanged)
            {
                BindButtonActions();
            }
        }

        private static void SetProfileStatValue(Transform root, string rowName, string value)
        {
            var row = FindChild(root, rowName);
            var valueText = FindFirstLabel(FindChild(row != null ? row.transform : null, "Value"));
            if (valueText != null)
            {
                valueText.text = value;
                valueText.color = ChaosDiceUiPalette.TextBody;
            }
        }

        private static void SetProfileText(Transform root, string objectName, string value, Color color)
        {
            var label = FindFirstLabel(FindChild(root, objectName));
            if (label != null)
            {
                label.text = value;
                label.color = color;
            }
        }

        private void DisableProfileAction(GameObject target, bool clearExistingCommand, ref bool commandBindingsChanged)
        {
            if (target == null)
            {
                return;
            }

            ConfigureDisabledSocialEntry(target);
            var button = target.GetComponent<Button>();
            if (button != null)
            {
                button.interactable = false;
            }

            if (!clearExistingCommand)
            {
                return;
            }

            var tag = target.GetComponent<UiCommandTag>();
            if (tag != null && tag.Command != UiCommand.None)
            {
                tag.Command = UiCommand.None;
                commandBindingsChanged = true;
            }
        }

        private static void SetProfileActive(GameObject parent, string childName, bool active)
        {
            var child = FindChild(parent != null ? parent.transform : null, childName);
            if (child != null)
            {
                child.SetActive(active);
            }
        }

        private void UpdateProfileOverlayInput()
        {
            if (profileOverlayPanel != null && profileOverlayPanel.activeInHierarchy
                && (settingsOverlayPanel == null || !settingsOverlayPanel.activeInHierarchy)
                && (avatarPickerPanel == null || !avatarPickerPanel.activeInHierarchy)
                && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HideMockupOverlays();
            }
        }
    }
}
