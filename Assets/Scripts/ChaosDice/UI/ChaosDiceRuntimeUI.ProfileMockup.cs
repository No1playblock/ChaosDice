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

        private string GetCommanderPassiveTitle(CommanderProfile commander)
        {
            return commander != null && !string.IsNullOrEmpty(commander.GamblingStyleLabel) ? commander.GamblingStyleLabel + " \uAC15\uD654" : "\uBCA0\uD305\uBE44\uC728 \uAC15\uD654";
        }

        private string GetCommanderAbilityTitle(CommanderProfile commander)
        {
            if (commander == null || string.IsNullOrEmpty(commander.UltimateSummary))
            {
                return "\uC0AC\uC778 \uBCF4\uB108\uC2A4";
            }

            return "\uC0AC\uC778 \uBCF4\uB108\uC2A4";
        }

        private int GetCommanderBranchRank(CommanderProfile commander, string branchId)
        {
            if (commander == null || manager == null)
            {
                return 0;
            }

            var meta = manager.GetComponent<MetaProgressionManager>();
            return meta != null ? meta.GetCommanderBranchRank(commander.Id, branchId) : 0;
        }

        private GameObject CreateProfileOverlayMockup(Transform parent)
        {
            var overlay = CreateDimOverlay("ProfileOverlay", parent);
            var overlayButton = overlay.AddComponent<Button>();
            overlayButton.targetGraphic = overlay.GetComponent<Image>();
            SetUiCommand(overlay, UiCommand.CloseOverlay);
            BuildProfileOverlayMockupContents(overlay.transform);
            return overlay;
        }

        private void BuildProfileOverlayMockupContents(Transform overlay)
        {
            var profileCard = AddPixelPanel(overlay, "ProfileCard", 0f, 0f, 751f, 1392f, Color.white, skin != null ? skin.ProfileBasePanel : null);
            var headerSection = AddProfileSection(profileCard.transform, "HeaderSection");
            var identitySection = AddProfileSection(profileCard.transform, "IdentitySection");
            var friendCodeSection = AddProfileSection(profileCard.transform, "FriendCodeSection");
            var statsSection = AddProfileSection(profileCard.transform, "StatsSection");
            var menuSection = AddProfileSection(profileCard.transform, "MenuSection");

            var title = AddPixelText(headerSection, "Title", "\uB0B4 \uD504\uB85C\uD544", 0f, 628f, 420f, 82f, 54f, InkText(), TextAlignmentOptions.Center);
            ConfigureProfileText(title, 54f);

            var profileClose = AddPixelPanel(headerSection, "CLOSE", 314f, 626f, 58f, 58f, Color.white, skin != null ? skin.ProfileCloseButton : null);
            var profileCloseButton = profileClose.AddComponent<Button>();
            profileCloseButton.targetGraphic = profileClose.GetComponent<Image>();
            SetUiCommand(profileClose, UiCommand.CloseOverlay);

            AddPixelImage(identitySection, "AvatarBackplate", skin != null ? skin.ProfileImageCirclePanel : null, 0f, 406f, 342f, 352f, Color.white, true);
            AddPixelImage(identitySection, "AvatarCatCaptain", skin != null ? skin.ProfileAvatarCaptain : null, 0f, 406f, 267f, 352f, Color.white, true);

            var record = SaveManager.LoadPlayRecord();
            var profileName = AddPixelText(identitySection, "Name", ProfileDisplayName(), -42f, 190f, 390f, 84f, 58f, InkText(), TextAlignmentOptions.Center);
            ConfigureProfileText(profileName, 58f);

            var profileEdit = AddPixelPanel(identitySection, "EDIT NAME", 204f, 190f, 74f, 74f, Color.white, skin != null ? skin.ProfileEditPencilButton : null);
            var profileEditButton = profileEdit.AddComponent<Button>();
            profileEditButton.targetGraphic = profileEdit.GetComponent<Image>();
            SetUiCommand(profileEdit, UiCommand.None);
            profileEditButton.interactable = false;
            AddPixelImage(profileEdit.transform, "Icon", skin != null ? skin.ProfileEditIcon : null, 0f, 0f, 43f, 43f, Color.white, true);
            AddProfileDivider(identitySection, "NameFriendCodeDivider", skin != null ? skin.ProfileNameFriendCodeDivider : null, 128f, 668f, 6f);

            var friendCodeLabel = AddPixelText(friendCodeSection, "FriendCodeLabel", "\uCE5C\uAD6C \uCF54\uB4DC \u00B7 \uB2E4\uC74C \uC5C5\uB370\uC774\uD2B8\uC5D0 \uC5F4\uB824\uC694", -246f, 82f, 540f, 54f, 34f, InkText(), TextAlignmentOptions.Left);
            ConfigureProfileText(friendCodeLabel, 34f);

            var friendCode = AddPixelText(friendCodeSection, "FriendCode", "\uC900\uBE44 \uC911", -125f, 18f, 430f, 78f, 52f, ChaosDiceUiPalette.TextDisabled, TextAlignmentOptions.Left);
            ConfigureProfileText(friendCode, 52f);
            friendCode.characterSpacing = 2f;

            var copyButton = AddProfileIconButton(friendCodeSection, "COPY", "\uBCF5\uC0AC", skin != null ? skin.ProfileCopyButton : null, 158f, 18f, 112f, 78f, 33f, new Color(1f, 0.96f, 0.86f, 1f));
            copyButton.interactable = false;
            var shareButton = AddProfileIconButton(friendCodeSection, "SHARE", "\uACF5\uC720", skin != null ? skin.ProfileShareButton : null, 286f, 18f, 112f, 78f, 33f, new Color(1f, 0.96f, 0.86f, 1f));
            var shareColors = shareButton.colors;
            shareColors.disabledColor = Color.white;
            shareButton.colors = shareColors;
            shareButton.interactable = false;
            AddProfileDivider(friendCodeSection, "FriendCodeStatsDivider", skin != null ? skin.ProfileNameFriendCodeDivider : null, -64f, 668f, 6f);

            var statsTitle = AddPixelText(statsSection, "StatsTitle", "\uD1B5\uC0B0 \uAE30\uB85D", 0f, -114f, 300f, 62f, 41f, InkText(), TextAlignmentOptions.Center);
            ConfigureProfileText(statsTitle, 41f);

            AddProfileStatRow(statsSection, "BestWaveRow", skin != null ? skin.ProfileHighestWaveIcon : null, "\uCD5C\uACE0 \uC6E8\uC774\uBE0C", FormatProfileNumber(SaveManager.LoadHighScore()), -181f);
            AddProfileDivider(statsSection, "BestWaveDivider", skin != null ? skin.ProfileStatDivider : null, -222f, 650f, 4f);
            AddProfileStatRow(statsSection, "TotalPlayRow", skin != null ? skin.ProfileTotalPlayIcon : null, "\uCD1D \uD50C\uB808\uC774", FormatProfileNumber(record.TotalRuns) + "\uD310", -263f);
            AddProfileDivider(statsSection, "TotalPlayDivider", skin != null ? skin.ProfileStatDivider : null, -304f, 650f, 4f);
            AddProfileStatRow(statsSection, "CumulativeKillsRow", skin != null ? skin.ProfileCumulativeKillsIcon : null, "\uB204\uC801 \uCC98\uCE58", FormatProfileNumber(record.TotalKills), -345f);
            AddProfileDivider(statsSection, "CumulativeKillsDivider", skin != null ? skin.ProfileStatDivider : null, -386f, 650f, 4f);
            AddProfileStatRow(statsSection, "YachuCountRow", skin != null ? skin.ProfileYachuCountIcon : null, "\uC57C\uCD94 \uD1B5\uC0B0", FormatProfileNumber(record.YachtCount) + "\uD68C", -427f);
            AddProfileDivider(statsSection, "StatsMenuDivider", skin != null ? skin.ProfileNameFriendCodeDivider : null, -470f, 668f, 6f);

            AddProfileMenuRow(menuSection, "MAILBOX", "\uC6B0\uD3B8\uD568", skin != null ? skin.ProfileMailboxIcon : null, -526f, UiCommand.None, false);
            AddProfileDivider(menuSection, "MailboxSettingsDivider", skin != null ? skin.ProfileStatDivider : null, -575f, 650f, 4f);
            AddProfileMenuRow(menuSection, "SETTINGS", "\uC124\uC815", skin != null ? skin.ProfileSettingsIcon : null, -625f, UiCommand.SettingsOpen, false);
        }

        private static Transform AddProfileSection(Transform parent, string name)
        {
            var sectionObject = new GameObject(name, typeof(RectTransform));
            sectionObject.layer = parent.gameObject.layer;

            var sectionRect = sectionObject.GetComponent<RectTransform>();
            sectionRect.SetParent(parent, false);
            sectionRect.anchorMin = Vector2.zero;
            sectionRect.anchorMax = Vector2.one;
            sectionRect.offsetMin = Vector2.zero;
            sectionRect.offsetMax = Vector2.zero;
            sectionRect.localScale = Vector3.one;
            return sectionRect;
        }

        private void AddProfileStatRow(Transform parent, string name, Sprite icon, string label, string value, float y)
        {
            var row = AddPixelPanel(parent, name, 0f, y, 668f, 76f, new Color(0f, 0f, 0f, 0f), null);
            AddPixelImage(row.transform, "Icon", icon, -284f, 0f, 72f, 64f, Color.white, true);
            var labelText = AddPixelText(row.transform, "Label", label, -22f, 0f, 350f, 64f, 35f, InkText(), TextAlignmentOptions.Left);
            ConfigureProfileText(labelText, 35f);
            var valueText = AddPixelText(row.transform, "Value", value, 260f, 0f, 150f, 64f, 40f, InkText(), TextAlignmentOptions.Right);
            ConfigureProfileText(valueText, 40f);
        }

        private Button AddProfileIconButton(Transform parent, string commandName, string display, Sprite buttonSprite, float x, float y, float width, float height, float fontSize, Color textColor, UiCommand command = UiCommand.None, int param = 0)
        {
            var buttonObject = AddPixelPanel(parent, commandName, x, y, width, height, Color.white, buttonSprite);
            var buttonImage = buttonObject.GetComponent<Image>();
            if (buttonImage != null && buttonImage.sprite != null && buttonImage.sprite.border.sqrMagnitude > 0f)
            {
                buttonImage.type = Image.Type.Sliced;
            }

            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            SetUiCommand(buttonObject, command, param);
            var label = AddPixelText(buttonObject.transform, "Text", display, 0f, 0f, width - 12f, height - 8f, fontSize, textColor, TextAlignmentOptions.Center);
            ConfigureProfileText(label, fontSize);
            return button;
        }

        private void AddProfileMenuRow(Transform parent, string name, string label, Sprite icon, float y, UiCommand command, bool showNotification)
        {
            var row = AddPixelPanel(parent, name, 0f, y, 668f, 92f, new Color(0f, 0f, 0f, 0f), null);
            var button = row.AddComponent<Button>();
            button.targetGraphic = row.GetComponent<Image>();
            SetUiCommand(row, command);
            AddPixelImage(row.transform, "Icon", icon, -285f, 0f, 76f, 70f, Color.white, true);
            var labelText = AddPixelText(row.transform, "Label", label, -52f, 0f, 360f, 72f, 42f, InkText(), TextAlignmentOptions.Left);
            ConfigureProfileText(labelText, 42f);

            if (showNotification)
            {
                AddPixelImage(row.transform, "NotificationBadge", skin != null ? skin.ProfileNotificationBadge : null, 235f, 0f, 60f, 60f, Color.white, true);
                var badgeText = AddPixelText(row.transform, "NotificationCount", "3", 235f, 0f, 48f, 54f, 34f, Color.white, TextAlignmentOptions.Center);
                ConfigureProfileText(badgeText, 34f);
            }

            AddPixelImage(row.transform, "Chevron", skin != null ? skin.ProfileChevronRight : null, 306f, 0f, 30f, 54f, Color.white, true);
        }

        private void AddProfileDivider(Transform parent, string name, Sprite sprite, float y, float width, float height)
        {
            AddPixelImage(parent, name, sprite, 0f, y, width, height, Color.white, false);
        }

        private static void ConfigureProfileText(TextMeshProUGUI text, float size)
        {
            if (text == null)
            {
                return;
            }

            text.enableAutoSizing = false;
            text.fontSize = size;
            text.fontSizeMin = size;
            text.fontSizeMax = size;
            text.fontStyle = FontStyles.Bold;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
        }
    }
}
