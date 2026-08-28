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
        private const string CommanderUpgradeBranchId = "passive";
        private const string CommanderUpgradeAbilityBranchId = "ultimate";
        // #19 v6 (2026-07-23): 값은 MetaConstants가 단일 소유한다 — 여기서 재정의하지 말 것.
        // ⚠️ 이 구 목업 화면들은 랭크별 비용 곡선을 모르고 정액 1종만 쓴다.
        //    실제 강화 경로는 OverlayV2(MetaConstants.RankCost(n) 사용)이며, 여기 값은
        //    목업 표시용 근사치다. RankCost(1)을 대표값으로 쓴다.
        private static readonly int CommanderUpgradeSilverBellCost = MetaConstants.RankCost(1);          // 100
        private static readonly int CommanderUpgradeAbilitySilverBellCost = MetaConstants.RankCost(1);   // 100
        private static readonly int CommanderUpgradeResetSilverBellCost = MetaConstants.SHARD_RESET_COST; // 500
        private const int CommanderUpgradeMaxRank = MetaConstants.MAX_RANK;                              // 5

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

        private int GetAvailableGold()
        {
            return manager != null && manager.Economy != null ? Mathf.Max(0, manager.Economy.Gold) : 100;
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

        private int GetMetaSilverBellCount()
        {
            if (manager == null)
            {
                return 2341;
            }

            var meta = manager.GetComponent<MetaProgressionManager>();
            return meta != null ? meta.SilverBell : 2341;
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
