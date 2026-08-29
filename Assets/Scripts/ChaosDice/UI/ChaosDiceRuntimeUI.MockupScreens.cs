using ChaosDice.UI;
using UnityEngine;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private GameObject settingsOverlayPanel;

        private void BuildMockupScreens(Transform root)
        {
            commanderUpgradePanel = CreateCommanderUpgradeMockup(root);
            commanderDetailUpgradeOverlayPanel = CreateCommanderDetailUpgradeOverlay(commanderUpgradePanel.transform);
            SetVisible(commanderDetailUpgradeOverlayPanel, false);
            leaderboardPanel = CreateLeaderboardMockup(root);
            profileOverlayPanel = CreateProfileOverlayMockup(root);
            friendAddPanel = CreateFriendAddMockup(root);
            friendRequestPanel = CreateFriendRequestInboxPanel(root);
            pauseOverlayPanel = CreatePauseOverlayMockup(root);
            settingsOverlayPanel = AddPixelPanel(root, "SettingsOverlay", 0, 0, 1080, 1920, ChaosDiceUiPalette.BgYard, skin != null ? skin.SettingsBodyPanel : null);
            settingsScreen = new SettingsScreen(skin, manager, settingsOverlayPanel, UpdateHudSpeedLabel);
            settingsOverlayPanel = settingsScreen.CreateSettingsOverlay(root);
            mockupDiceOverlayPanel = CreateDiceOverlayMockup(root);
            ApplyMockupScreenEditPreview();
        }

        private void CacheMockupScreens()
        {
            commanderUpgradePanel = FindChild(canvas.transform, "CommanderUpgrade");
            commanderDetailUpgradeOverlayPanel = FindChild(commanderUpgradePanel != null ? commanderUpgradePanel.transform : null, "CommanderDetailUpgradeOverlay");
            leaderboardPanel = FindChild(canvas.transform, "Leaderboard");
            profileOverlayPanel = FindChild(canvas.transform, "ProfileOverlay");
            friendAddPanel = FindChild(canvas.transform, "FriendAddSheet");
            friendRequestPanel = FindChild(canvas.transform, "FriendRequestInbox");
            pauseOverlayPanel = FindChild(canvas.transform, "PauseOverlay");
            settingsOverlayPanel = FindChild(canvas.transform, "SettingsOverlay");
            avatarPickerPanel = FindChild(canvas.transform, "AvatarPickerOverlay");
            settingsScreen = new SettingsScreen(skin, manager, settingsOverlayPanel, UpdateHudSpeedLabel);
            settingsScreen.CacheSettingsOverlayReferences();
            mockupDiceOverlayPanel = FindChild(canvas.transform, "MockupDiceOverlay");
        }


    }
}
