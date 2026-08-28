using ChaosDice.UI;
using System.Collections.Generic;
using UnityEngine;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private const string LobbyScreenMain = "Lobby";
        private const string LobbyScreenCommanderUpgrade = "CommanderUpgrade";
        private const string LobbyScreenLeaderboard = "Leaderboard";
        private const float LeaderboardRankRowGap = 8f;
        
        private const string LeaderboardRankRowPrefabResourcePath = "UI/Rows/LeaderboardRankRow";
        private const string FriendRequestRowPrefabResourcePath = "UI/Rows/FriendRequestRow";
        private const float LeaderboardRankRowStep = 180f + LeaderboardRankRowGap;
        private GameObject commanderUpgradePanel;
        private GameObject commanderDetailUpgradeOverlayPanel;
        private GameObject leaderboardPanel;
        private GameObject profileOverlayPanel;
        private GameObject friendAddPanel;
        private GameObject friendRequestPanel;
        private GameObject pauseOverlayPanel;
        private GameObject settingsOverlayPanel;
        private GameObject mockupDiceOverlayPanel;
        private string activeLobbyScreen = LobbyScreenMain;
        private int commanderDetailUpgradeIndex;
        private int selectedDiceStake = 320;
        private int socialRequestCount = 3;
        private bool incomingFriendRequestsInitialized;
        private bool leaderboardShowingFriends;
        private readonly List<FriendRequestEntry> incomingFriendRequests = new List<FriendRequestEntry>();

        private struct FriendRequestEntry
        {
            public readonly string Nickname;
            public readonly string Code;
            public readonly int PortraitIndex;

            public FriendRequestEntry(string nickname, string code, int portraitIndex)
            {
                Nickname = nickname;
                Code = code;
                PortraitIndex = portraitIndex;
            }
        }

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

        private void HideMockupOverlays()
        {
            if (pauseOverlayPanel != null && pauseOverlayPanel.activeSelf && manager != null)
            {
                GameLoopRequestBus.RequestResume();
            }

            SetVisible(profileOverlayPanel, false);
            SetVisible(friendAddPanel, false);
            SetVisible(friendRequestPanel, false);
            SetVisible(pauseOverlayPanel, false);
            SetVisible(settingsOverlayPanel, false);
            SetVisible(avatarPickerPanel, false);
            SetVisible(mockupDiceOverlayPanel, false);
            SetVisible(commanderDetailUpgradeOverlayPanel, false);
        }

        private void SetInfoPillLabel(Transform modal, string pillName, string value)
        {
            var pill = FindChild(modal, pillName);
            if (pill != null)
            {
                SetChildLabelText(pill.transform, "Label", value);
            }
        }

        private void SetInfoPillIcon(Transform modal, string pillName, Sprite sprite)
        {
            var pill = FindChild(modal, pillName);
            if (pill != null)
            {
                SetChildImageSprite(pill.transform, "Icon", sprite);
            }
        }

        private static Color OnDarkText()
        {
            return new Color(0.988f, 0.941f, 0.894f);
        }

        private static Color DisabledText()
        {
            return new Color(0.557f, 0.522f, 0.475f);
        }

    }
}
