using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ChaosDice
{
    public sealed class ChaosDiceUiSkin : MonoBehaviour
    {
        public Sprite MainBackground;
        public Sprite TopResourceBar;
        public Sprite PersonalityBadge;
        public Sprite ButtonGameStart;
        public Sprite ButtonArrowLeft;
        public Sprite ButtonArrowRight;
        public Sprite ButtonPlus;
        public Sprite BottomNavBar;
        public Sprite BottomNavSelectedPanel;
        public Sprite IconMainLobby;
        public Sprite IconDiceStart;
        public Sprite IconCommanderUpgrade;
        public Sprite IconRanking;
        public Sprite IconCurrencyChip;
        public Sprite MainLobbyV4StyleBadge;
        public Sprite MainLobbyV4PreviousButton;
        public Sprite MainLobbyV4NextButton;
        public Sprite MainLobbyV4GameStartButton;
        public Sprite MainLobbyV4NavBackground;
        public Sprite MainLobbyV4NavInactiveTab;
        public Sprite MainLobbyV4NavSelectedTab;
        public Sprite MainLobbyV4CommanderIcon;
        public Sprite MainLobbyV4LobbyIcon;
        public Sprite MainLobbyV4LeaderboardIcon;
        public Sprite MainLobbyV4PortraitBorder;
        public Sprite IconPermanentBell;
        public Sprite[] CommanderFullBodies = new Sprite[6];
        public Sprite[] CommanderPortraits = new Sprite[6];
        public Sprite CommanderUpgradeCardPanel;
        public Sprite CommanderUpgradeFeatureTagPanel;
        public Sprite CommanderUpgradeTitle;
        public Sprite CommanderUpgradeArrowBadge;
        public Sprite[] CommanderUpgradeFullBodies = new Sprite[6];
        public Sprite CommanderOverlayMainPanel;
        public Sprite CommanderOverlayMasteryBar;
        public Sprite CommanderOverlayPassiveSection;
        public Sprite CommanderOverlayPassiveOption;
        public Sprite CommanderOverlayOptionCheckedBorder;
        public Sprite CommanderOverlayRankLetterBadge;
        public Sprite CommanderOverlayRankUpButton;
        public Sprite CommanderOverlayResetButton;
        public Sprite CommanderOverlayCloseButton;
        public Sprite CommanderOverlayPawDividerLeft;
        public Sprite CommanderOverlayPawDividerRight;
        public Sprite CommanderOverlayV2PassiveActiveTabs;
        public Sprite CommanderOverlayV2UltimateActiveTabs;
        public Sprite CommanderOverlayV2PassiveTrackPanel;
        public Sprite CommanderOverlayV2UltimateTrackPanel;
        public Sprite CommanderOverlayV2BranchPanel;
        public Sprite CommanderOverlayV2NextValuePanel;
        public Sprite CommanderOverlayV2BranchLetterBadge;
        public Sprite CommanderOverlayV2BranchPipOff;
        public Sprite CommanderOverlayV2BranchPipOn;
        public Sprite CommanderOverlayV2BranchNextValuePanel;
        public Sprite CommanderOverlayV2UpgradeButton;
        public Sprite CommanderOverlayV2ResetButton;
        public Material CommanderOverlayV2ButtonFontMaterial;
        public Sprite InGameHudBackground;
        public Sprite InGameHudTopStatusPanel;
        public Sprite InGameHudScorePanel;
        public Sprite InGameHudGoldIcon;
        public Sprite InGameHudSilverBellIcon;
        public Sprite InGameHudPauseButton;
        public Sprite InGameHudPortraitPanel;
        public Sprite InGameHudCommanderPortraitRing;
        public Sprite InGameHudPortraitUltimateBackPanel;
        public Sprite InGameHudUltimatePanel;
        public Sprite InGameHudUltimateIcon;
        public Sprite InGameHudUltimateProgressEmpty;
        public Sprite InGameHudUltimateProgressFull;
        public Sprite InGameHudDrawButton;
        public Sprite InGameHudDrawCostPanel;
        public Sprite InGameHudDrawIcon;
        public Sprite InGameHudStepperButtonMinus;
        public Sprite InGameHudStepperButtonPlus;
        public Sprite InGameHudStepperPanelArrowDown;
        public Sprite InGameHudStepperPanelArrowUp;
        public Sprite InGameHudGambleButton;
        public Sprite InGameHudGambleIcon;
        public Sprite InGameHudBattleStartButton;
        public Sprite InGameHudBattleStartIcon;
        public Sprite ButtonRoll;
        public Sprite ButtonConfirm;
        public Sprite ButtonAllIn;
        public Sprite ButtonMin;
        public Sprite ButtonMinusBlank;
        public Sprite ButtonStakeMinus;
        public Sprite ButtonStakePlus;
        public Sprite ButtonClose;
        public Sprite DiceBettingTitlePanel;
        public Sprite DiceRollIcon;
        public Sprite DiceConfirmIcon;
        public Sprite DiceHeldCheckIcon;
        public Sprite DiceBorder;
        public Sprite DiceSliderEmpty;
        public Sprite DiceSliderFull;
        public Sprite ProgressEmpty;
        public Sprite ProgressFull;
        public Sprite DiceOverlayBase;
        public Sprite DiceBettingPanel;
        public Sprite DiceExpectedPayoutPanel;
        public Sprite DiceMultiplierTableOuter;
        public Sprite DiceMultiplierTableRow;
        public Sprite DiceMultiplierTableRowGreen;
        public Sprite GameOverBackground;
        public Sprite GameOverMainButton;
        public Sprite GameOverSecondaryButton;
        public Sprite GameOverRestartButton;
        public Sprite GameOverWavePanel;
        public Sprite GameOverNewRecordRibbon;
        public Sprite GameOverBestWavePanel;
        public Sprite GameOverSummaryPanel;
        public Sprite GameOverCrownIcon;
        public Sprite GameOverDiceIcon;
        public Sprite GameOverHomeIcon;
        public Sprite GameOverLeaderboardIcon;
        public Sprite GameOverDefeatIcon;
        public Sprite GameOverRestartIcon;
        public Sprite GameOverShareIcon;
        public Sprite GameOverStopwatchIcon;
        public Sprite GameOverSurvivedFlourishLeft;
        public Sprite GameOverSurvivedFlourishRight;
        public Sprite GameOverTitlePawIcon;
        public Sprite LeaderboardBottomNavBackPanel;
        public Sprite LeaderboardBottomTabActive;
        public Sprite LeaderboardBottomTabCommanderInactive;
        public Sprite LeaderboardBottomTabInactive;
        public Sprite LeaderboardBottomTabMainLobbyInactive;
        public Sprite LeaderboardBottomTabRankingActive;
        public Sprite LeaderboardFriendAddButton;
        public Sprite LeaderboardFriendRequestButton;
        public Sprite LeaderboardFriendStatusButton;
        public Sprite LeaderboardRequestedButton;
        public Sprite LeaderboardPawTitleIcon;
        public Sprite LeaderboardMessageEnvelope;
        public Sprite LeaderboardRequestBadgeRed;
        public Sprite LeaderboardRank1Icon;
        public Sprite LeaderboardRank2Icon;
        public Sprite LeaderboardRank3Icon;
        public Sprite LeaderboardPanelBackground;
        public Sprite LeaderboardMyRankPanel;
        public Sprite LeaderboardPortraitCircle;
        public Sprite LeaderboardRankRowPanel;
        public Sprite LeaderboardRequestInboxPanel;
        public Sprite LeaderboardTabAllActive;
        public Sprite LeaderboardTabFriendActive;
        public Sprite RequestInboxAcceptButton;
        public Sprite RequestInboxCloseButton;
        public Sprite RequestInboxCodeKeyIcon;
        public Sprite RequestInboxPanel;
        public Sprite RequestInboxMessageEnvelope;
        public Sprite RequestInboxProfilePanel;
        public Sprite RequestInboxRejectButton;
        public Sprite RequestInboxRowPanel;
        public Sprite RuleTitleAugmentSelect;
        public Sprite RuleCardGold;
        public Sprite RuleCardSilver;
        public Sprite RuleCardPlatinum;
        public Sprite RuleRefreshGold;
        public Sprite RuleRefreshSilver;
        public Sprite RuleRefreshPlatinum;
        public Sprite RuleBadgeGold;
        public Sprite RuleBadgeSilver;
        public Sprite RuleBadgePlatinum;
        public Sprite RuleTierIconGold;
        public Sprite RuleTierIconSilver;
        public Sprite RuleTierIconPlatinum;
        public Sprite PausePanel;
        public Sprite PauseResumeButton;
        public Sprite PauseRestartButton;
        public Sprite PauseIcon;
        public Sprite PausePawIcon;
        public Sprite PauseResumeIcon;
        public Sprite PauseRestartIcon;
        public Sprite PauseMainHomeIcon;
        public Sprite PauseOptionsIcon;
        public Sprite ProfileBasePanel;
        public Sprite ProfileImageCirclePanel;
        public Sprite ProfilePawIcon;
        public Sprite ProfileCloseButton;
        public Sprite ProfileEditPencilButton;
        public Sprite ProfileIdIcon;
        public Sprite ProfileFriendCodePanel;
        public Sprite ProfileCopyButton;
        public Sprite ProfileShareButton;
        public Sprite ProfileHighestWaveIcon;
        public Sprite ProfileHighestWavePanel;
        public Sprite ProfileTotalPlayIcon;
        public Sprite ProfileCumulativeKillsIcon;
        public Sprite ProfileSettingsButton;
        public Sprite ProfileSettingsIcon;
        public Sprite SettingsBodyPanel;
        public Sprite SettingsHeaderPanel;
        public Sprite SettingsBackButton;
        public Sprite SettingsCategoryOrnamentLeft;
        public Sprite SettingsCategoryOrnamentRight;
        public Sprite SettingsBgmNormal;
        public Sprite SettingsBgmMuted;
        public Sprite SettingsSfxTwoWaves;
        public Sprite SettingsSfxOneWave;
        public Sprite SettingsSfxMuted;
        public Sprite SettingsVolumeProgressEmpty;
        public Sprite SettingsVolumeProgressFull;
        public Sprite SettingsBattleSpeedIcon;
        public Sprite SettingsMotionReductionIcon;
        public Sprite SettingsTabSelected;
        public Sprite SettingsTabUnselectedDouble;
        public Sprite SettingsToggleTrackOff;
        public Sprite SettingsToggleTrackOn;
        public Sprite SettingsToggleKnob;
        public Sprite SettingsLogoutButton;
        public Sprite SettingsTermsIcon;
        public Sprite SettingsPrivacyIcon;
        public Sprite SettingsLegalRowPanel;
        public Sprite SettingsDataResetIcon;
        public Sprite SettingsDataResetPanel;
        public Sprite SettingsDeleteAllButton;
        public Sprite SettingsRoundIconPanel;
        public Sprite InGameProfileCloseButton;
        public Sprite InGameProfilePassivePanel;
        public Sprite InGameProfileReadyButton;
        public Sprite InGameProfileReadyInactiveButton;
        public Sprite InGameProfileRunPanel;
        public Sprite InGameProfileSelectedTabCheck;
        public Sprite InGameProfileTabInactive;
        public Sprite InGameProfileTabSelected;
        public Sprite InGameProfileUltimateIconBorder;
        public Sprite InGameProfileUltimateProgressEmpty;
        public Sprite InGameProfileUltimateProgressFull;
        public Sprite InGameProfileHandRecordBarFill;
        public Material InGameProfileFontMaterial;
        public Sprite FriendAddBasePanel;
        public Sprite FriendAddCloseButton;
        public Sprite FriendAddCopyButton;
        public Sprite FriendAddShareButton;
        public Sprite FriendAddRequestSendButton;
        public Sprite FriendAddRequestEnvelope;
        public Sprite FriendAddRequestEnvelopeSmall;
        public Sprite FriendAddCodeDisplayPanel;
        public Sprite FriendAddCodeInputPanel;
        public Sprite FriendAddCodeInputOuterPanel;
        public Sprite FriendAddMyCodeOuterPanel;
        public Sprite[] DiceWhite = new Sprite[6];
        public Sprite[] DiceYellow = new Sprite[6];
        public Sprite[] DiceBlue = new Sprite[6];
        public Sprite[] DiceSpinFrames = new Sprite[12];
        public RuntimeAnimatorController DiceSpinController;

        public Sprite GetDiceSprite(int face, bool useBluePalette = false)
        {
            var index = Mathf.Clamp(face - 1, 0, 5);
            var source = useBluePalette ? DiceBlue : DiceYellow;
            if (source != null && source.Length > index && source[index] != null)
            {
                return source[index];
            }

            return DiceWhite != null && DiceWhite.Length > index ? DiceWhite[index] : null;
        }

        public Sprite GetCommanderFullBodySprite(int index)
        {
            if (CommanderFullBodies == null || index < 0 || index >= CommanderFullBodies.Length)
            {
                return null;
            }

            return CommanderFullBodies[index];
        }

        public Sprite GetCommanderFullBodySprite(CommanderProfile commander)
        {
            if (commander == null)
            {
                return null;
            }

#if UNITY_EDITOR
            var sprite = LoadCommanderSprite(commander.FullBodySpritePath);
            if (sprite != null)
            {
                return sprite;
            }
#endif

            return GetCommanderFullBodySprite(commander.CommanderId);
        }

        public Sprite GetCommanderPortraitSprite(int index)
        {
            if (CommanderPortraits == null || index < 0 || index >= CommanderPortraits.Length)
            {
                return null;
            }

            return CommanderPortraits[index];
        }

        public Sprite GetCommanderPortraitSprite(CommanderProfile commander)
        {
            if (commander == null)
            {
                return null;
            }

#if UNITY_EDITOR
            var sprite = LoadCommanderSprite(commander.PortraitSpritePath);
            if (sprite != null)
            {
                return sprite;
            }
#endif

            return GetCommanderPortraitSprite(commander.CommanderId);
        }

#if UNITY_EDITOR
        private void Reset()
        {
            AutoAssign();
        }

        private void OnValidate()
        {
            AutoAssign();
        }

        private void AutoAssign()
        {
            MainBackground = Load("Assets/Art/UIAssets/Main/Final/background_main_lobby.png", MainBackground);
            TopResourceBar = Load("Assets/Art/UIAssets/Main/Final/panel_top_resource_bar.png", TopResourceBar);
            PersonalityBadge = Load("Assets/Art/UIAssets/Main/Final/panel_personality_badge.png", PersonalityBadge);
            ButtonGameStart = Load("Assets/Art/UIAssets/Main/Final/button_game_start.png", ButtonGameStart);
            ButtonArrowLeft = Load("Assets/Art/UIAssets/Main/Final/button_arrow_left.png", ButtonArrowLeft);
            ButtonArrowRight = Load("Assets/Art/UIAssets/Main/Final/button_arrow_right.png", ButtonArrowRight);
            ButtonPlus = Load("Assets/Art/UIAssets/Main/Final/button_plus.png", ButtonPlus);
            BottomNavBar = Load("Assets/Art/UIAssets/Main/Final/bottom_nav_bar.png", BottomNavBar);
            BottomNavSelectedPanel = Load("Assets/Art/UIAssets/Main/Final/bottom_nav_selected_panel.png", BottomNavSelectedPanel);
            IconMainLobby = Load("Assets/Art/UIAssets/Main/Final/icon_main_lobby.png", IconMainLobby);
            IconDiceStart = Load("Assets/Art/UIAssets/Main/Final/icon_dice_start.png", IconDiceStart);
            IconCommanderUpgrade = Load("Assets/Art/UIAssets/Main/Final/icon_commander_upgrade.png", IconCommanderUpgrade);
            IconRanking = Load("Assets/Art/UIAssets/Main/Final/icon_ranking.png", IconRanking);
            IconCurrencyChip = Load("Assets/Art/UIAssets/Main/Final/icon_currency_chip.png", IconCurrencyChip);
            MainLobbyV4StyleBadge = Load("Assets/Art/UIAssets/Main/new/commander_style_badge_blank.png", MainLobbyV4StyleBadge);
            MainLobbyV4PreviousButton = Load("Assets/Art/UIAssets/Main/new/button_commander_previous.png", MainLobbyV4PreviousButton);
            MainLobbyV4NextButton = Load("Assets/Art/UIAssets/Main/new/button_commander_next.png", MainLobbyV4NextButton);
            MainLobbyV4GameStartButton = Load("Assets/Art/UIAssets/Main/new/button_game_start_blank.png", MainLobbyV4GameStartButton);
            MainLobbyV4NavBackground = Load("Assets/Art/UIAssets/Main/new/bottom_nav_background_panel.png", MainLobbyV4NavBackground);
            MainLobbyV4NavInactiveTab = Load("Assets/Art/UIAssets/Main/new/bottom_nav_background_panel_350x230_Final.png", MainLobbyV4NavInactiveTab);
            MainLobbyV4NavSelectedTab = Load("Assets/Art/UIAssets/Main/new/bottom_nav_tab_selected_blank_redrawn_350x230.png", MainLobbyV4NavSelectedTab);
            MainLobbyV4CommanderIcon = Load("Assets/Art/UIAssets/Main/new/icon_commander_upgrade.png", MainLobbyV4CommanderIcon);
            MainLobbyV4LobbyIcon = Load("Assets/Art/UIAssets/Main/new/icon_main_lobby.png", MainLobbyV4LobbyIcon);
            MainLobbyV4LeaderboardIcon = Load("Assets/Art/UIAssets/Main/new/icon_leaderboard.png", MainLobbyV4LeaderboardIcon);
            MainLobbyV4PortraitBorder = Load("Assets/Art/UIAssets/Main/new/portrait_border.png", MainLobbyV4PortraitBorder);
            IconPermanentBell = Load("Assets/Art/UIAssets/Main/Final/SilverBell.png", IconPermanentBell);
            var commanders = ChaosDiceDefaults.CreateCommanders();
            EnsureSpriteArray(ref CommanderFullBodies, commanders.Length);
            EnsureSpriteArray(ref CommanderPortraits, commanders.Length);
            for (var i = 0; i < commanders.Length; i++)
            {
                var commander = commanders[i];
                CommanderFullBodies[i] = LoadCommanderSprite(commander.FullBodySpritePath) ?? CommanderFullBodies[i];
                CommanderPortraits[i] = LoadCommanderSprite(commander.PortraitSpritePath) ?? CommanderPortraits[i];
            }

            CommanderUpgradeCardPanel = Load("Assets/Art/UIAssets/CommanderUpgrade/commander_card_panel_blank.png", CommanderUpgradeCardPanel);
            CommanderUpgradeFeatureTagPanel = Load("Assets/Art/UIAssets/CommanderUpgrade/commander_feature_tag_panel_blank.png", CommanderUpgradeFeatureTagPanel);
            CommanderUpgradeTitle = Load("Assets/Art/UIAssets/CommanderUpgrade/commander_upgrade_title.png", CommanderUpgradeTitle);
            CommanderUpgradeArrowBadge = Load("Assets/Art/UIAssets/CommanderUpgrade/upgrade_arrow_badge.png", CommanderUpgradeArrowBadge);
            EnsureSpriteArray(ref CommanderUpgradeFullBodies, commanders.Length);
            for (var i = 0; i < commanders.Length; i++)
            {
                CommanderUpgradeFullBodies[i] = LoadCommanderSprite(commanders[i].FullBodySpritePath) ?? CommanderUpgradeFullBodies[i];
            }

            CommanderOverlayMainPanel = Load("Assets/Art/UIAssets/CommanderOverlay/panel_main_modal_blank.png", CommanderOverlayMainPanel);
            CommanderOverlayMasteryBar = Load("Assets/Art/UIAssets/CommanderOverlay/panel_mastery_bar_blank.png", CommanderOverlayMasteryBar);
            CommanderOverlayPassiveSection = Load("Assets/Art/UIAssets/CommanderOverlay/panel_passive_section_blank.png", CommanderOverlayPassiveSection);
            CommanderOverlayPassiveOption = Load("Assets/Art/UIAssets/CommanderOverlay/panel_passive_option_blank.png", CommanderOverlayPassiveOption);
            CommanderOverlayOptionCheckedBorder = Load("Assets/Art/UIAssets/CommanderOverlay/border_option_checked.png", CommanderOverlayOptionCheckedBorder);
            CommanderOverlayRankLetterBadge = Load("Assets/Art/UIAssets/CommanderOverlay/badge_rank_letter_blank.png", CommanderOverlayRankLetterBadge);
            CommanderOverlayRankUpButton = Load("Assets/Art/UIAssets/CommanderOverlay/button_rankup_blank.png", CommanderOverlayRankUpButton);
            CommanderOverlayResetButton = Load("Assets/Art/UIAssets/CommanderOverlay/button_reset_blank.png", CommanderOverlayResetButton);
            CommanderOverlayCloseButton = Load("Assets/Art/UIAssets/CommanderOverlay/button_close_x.png", CommanderOverlayCloseButton);
            CommanderOverlayPawDividerLeft = Load("Assets/Art/UIAssets/CommanderOverlay/ornament_paw_divider_left.png", CommanderOverlayPawDividerLeft);
            CommanderOverlayPawDividerRight = Load("Assets/Art/UIAssets/CommanderOverlay/ornament_paw_divider_right.png", CommanderOverlayPawDividerRight);
            CommanderOverlayV2PassiveActiveTabs = Load("Assets/Art/UIAssets/CommanderOverlayV2/01_tabs_passive_active_panel.png", CommanderOverlayV2PassiveActiveTabs);
            CommanderOverlayV2UltimateActiveTabs = Load("Assets/Art/UIAssets/CommanderOverlayV2/02_tabs_ultimate_active_panel.png", CommanderOverlayV2UltimateActiveTabs);
            CommanderOverlayV2PassiveTrackPanel = Load("Assets/Art/UIAssets/CommanderOverlay/01_tabs_passive_active_panel_900x1200.png", CommanderOverlayV2PassiveTrackPanel);
            CommanderOverlayV2UltimateTrackPanel = Load("Assets/Art/UIAssets/CommanderOverlay/02_tabs_ultimate_active_panel_900x1200.png", CommanderOverlayV2UltimateTrackPanel);
            CommanderOverlayV2BranchPanel = Load("Assets/Art/UIAssets/CommanderOverlayV2/03_branch_upgrade_panel.png", CommanderOverlayV2BranchPanel);
            CommanderOverlayV2NextValuePanel = Load("Assets/Art/UIAssets/CommanderOverlayV2/04_next_value_panel.png", CommanderOverlayV2NextValuePanel);
            CommanderOverlayV2BranchLetterBadge = Load("Assets/Art/UIAssets/CommanderOverlay/ultimate_icon_border.png", CommanderOverlayV2BranchLetterBadge);
            CommanderOverlayV2BranchPipOff = CommanderOverlayV2BranchPipOff != null
                ? CommanderOverlayV2BranchPipOff
                : LoadCommanderSprite("Assets/Art/UIAssets/CommanderOverlay/new/icon_mastery_diamond_off.png");
            CommanderOverlayV2BranchPipOn = CommanderOverlayV2BranchPipOn != null
                ? CommanderOverlayV2BranchPipOn
                : LoadCommanderSprite("Assets/Art/UIAssets/CommanderOverlay/new/icon_mastery_diamond_on.png");
            CommanderOverlayV2BranchNextValuePanel = Load("Assets/Art/UIAssets/CommanderOverlay/07_next_value_panel_reference_270x56.png", CommanderOverlayV2BranchNextValuePanel);
            CommanderOverlayV2UpgradeButton = Load("Assets/Art/UIAssets/CommanderOverlayV2/05_upgrade_button.png", CommanderOverlayV2UpgradeButton);
            CommanderOverlayV2ResetButton = Load("Assets/Art/UIAssets/CommanderOverlayV2/06_reset_button.png", CommanderOverlayV2ResetButton);
            CommanderOverlayV2ButtonFontMaterial = CommanderOverlayV2ButtonFontMaterial != null
                ? CommanderOverlayV2ButtonFontMaterial
                : AssetDatabase.LoadAssetAtPath<Material>("Assets/Fonts/ONE Mobile Title Atlas Material_Outline.mat");

            InGameHudBackground = Load("Assets/Art/UIAssets/InGameHUD/battlefield_background_open_plain_low_rampart_v2_topdown_grass_1080x1920.png", InGameHudBackground);
            InGameHudTopStatusPanel = Load("Assets/Art/UIAssets/InGameHUD/top_status_panel_blank.png", InGameHudTopStatusPanel);
            InGameHudScorePanel = Load("Assets/Art/UIAssets/InGameHUD/score_panel_blank.png", InGameHudScorePanel);
            InGameHudGoldIcon = Load("Assets/Art/UIAssets/InGameHUD/gold_icon.png", InGameHudGoldIcon);
            InGameHudSilverBellIcon = Load("Assets/Art/UIAssets/InGameHUD/silver_bell_icon.png", InGameHudSilverBellIcon);
            InGameHudPauseButton = Load("Assets/Art/UIAssets/InGameHUD/pause_button.png", InGameHudPauseButton);
            InGameHudPortraitPanel = Load("Assets/Art/UIAssets/InGameHUD/portrait_panel_blank.png", InGameHudPortraitPanel);
            InGameHudCommanderPortraitRing = InGameHudCommanderPortraitRing != null
                ? InGameHudCommanderPortraitRing
                : LoadCommanderSprite("Assets/Art/UIAssets/InGameHUD/commander-portrait-border-gold-kakao-doodle.png");
            InGameHudPortraitUltimateBackPanel = Load("Assets/Art/UIAssets/InGameHUD/portrait_ultimate_back_panel_blank.png", InGameHudPortraitUltimateBackPanel);
            InGameHudUltimatePanel = Load("Assets/Art/UIAssets/InGameHUD/ultimate_panel_blank.png", InGameHudUltimatePanel);
            InGameHudUltimateIcon = Load("Assets/Art/UIAssets/GameOveroverlay/title_paw_icon.png", InGameHudUltimateIcon);
            InGameHudUltimateProgressEmpty = Load("Assets/Art/UIAssets/InGameHUD/ultimate_progress_empty.png", InGameHudUltimateProgressEmpty);
            InGameHudUltimateProgressFull = Load("Assets/Art/UIAssets/InGameHUD/ultimate_progress_full.png", InGameHudUltimateProgressFull);
            InGameHudDrawButton = Load("Assets/Art/UIAssets/InGameHUD/draw_button_blank.png", InGameHudDrawButton);
            InGameHudDrawCostPanel = Load("Assets/Art/UIAssets/InGameHUD/draw_cost_panel_blank.png", InGameHudDrawCostPanel);
            InGameHudDrawIcon = Load("Assets/Art/UIAssets/InGameHUD/draw_icon.png", InGameHudDrawIcon);
            InGameHudStepperButtonMinus = Load("Assets/Art/UIAssets/InGameHUD/stapper/stepper_button_minus.png", InGameHudStepperButtonMinus);
            InGameHudStepperButtonPlus = Load("Assets/Art/UIAssets/InGameHUD/stapper/stepper_button_plus.png", InGameHudStepperButtonPlus);
            InGameHudStepperPanelArrowDown = Load("Assets/Art/UIAssets/InGameHUD/stapper/stepper_panel_arrow_down.png", InGameHudStepperPanelArrowDown);
            InGameHudStepperPanelArrowUp = Load("Assets/Art/UIAssets/InGameHUD/stapper/stepper_panel_arrow_up.png", InGameHudStepperPanelArrowUp);
            InGameHudGambleButton = Load("Assets/Art/UIAssets/InGameHUD/gamble_button_blank.png", InGameHudGambleButton);
            InGameHudGambleIcon = Load("Assets/Art/UIAssets/InGameHUD/gamble_icon.png", InGameHudGambleIcon);
            InGameHudBattleStartButton = Load("Assets/Art/UIAssets/InGameHUD/battle_start_button_blank.png", InGameHudBattleStartButton);
            InGameHudBattleStartIcon = Load("Assets/Art/UIAssets/InGameHUD/battle_start_swords_icon.png", InGameHudBattleStartIcon);

            ButtonRoll = Load("Assets/Art/UIAssets/diceOverlay/button_roll_blank.png", ButtonRoll);
            ButtonConfirm = Load("Assets/Art/UIAssets/diceOverlay/button_confirm_blank.png", ButtonConfirm);
            ButtonAllIn = Load("Assets/Art/UIAssets/diceOverlay/button_all_in_blank.png", ButtonAllIn);
            ButtonMin = Load("Assets/Art/UIAssets/diceOverlay/button_min_blank.png", ButtonMin);
            ButtonMinusBlank = Load("Assets/Art/UIAssets/diceOverlay/button_minus_blank.png", ButtonMinusBlank);
            ButtonStakeMinus = Load("Assets/Art/UIAssets/diceOverlay/button_minus.png", ButtonStakeMinus);
            ButtonStakePlus = Load("Assets/Art/UIAssets/diceOverlay/button_plus.png", ButtonStakePlus);
            ButtonClose = Load("Assets/Art/UIAssets/diceOverlay/button_close_x.png", ButtonClose);
            DiceBettingTitlePanel = Load("Assets/Art/UIAssets/diceOverlay/panel_title_betting_select.png", DiceBettingTitlePanel);
            DiceRollIcon = Load("Assets/Art/UIAssets/diceOverlay/icon_roll_dice.png", DiceRollIcon);
            DiceConfirmIcon = Load("Assets/Art/UIAssets/diceOverlay/icon_confirm_check.png", DiceConfirmIcon);
            DiceHeldCheckIcon = Load("Assets/Art/UIAssets/diceOverlay/ReferenceCheckIcon.png", DiceHeldCheckIcon);
            DiceBorder = Load("Assets/Art/UIAssets/diceOverlay/dice_border.png", DiceBorder);
            DiceSliderEmpty = Load("Assets/Art/UIAssets/diceOverlay/slider_empty.png", DiceSliderEmpty);
            DiceSliderFull = Load("Assets/Art/UIAssets/diceOverlay/slider_full.png", DiceSliderFull);
            ProgressEmpty = Load("Assets/Art/UIAssets/diceOverlay/progress_empty.png", ProgressEmpty);
            ProgressFull = Load("Assets/Art/UIAssets/diceOverlay/progress_full.png", ProgressFull);
            DiceOverlayBase = Load("Assets/Art/UIAssets/diceOverlay/panel_base_yacht_time.png", DiceOverlayBase);
            DiceBettingPanel = Load("Assets/Art/UIAssets/diceOverlay/panel_betting_amount.png", DiceBettingPanel);
            DiceExpectedPayoutPanel = Load("Assets/Art/UIAssets/diceOverlay/panel_expected_payout_blank.png", DiceExpectedPayoutPanel);
            DiceMultiplierTableOuter = Load("Assets/Art/UIAssets/diceOverlay/panel_multiplier_table_outer.png", DiceMultiplierTableOuter);
            DiceMultiplierTableRow = Load("Assets/Art/UIAssets/diceOverlay/panel_multiplier_table_row.png", DiceMultiplierTableRow);
            DiceMultiplierTableRowGreen = Load("Assets/Art/UIAssets/diceOverlay/panel_multiplier_table_row_green.png", DiceMultiplierTableRowGreen);
            GameOverBackground = Load("Assets/Art/UIAssets/GameOveroverlay/background.png", GameOverBackground);
            GameOverMainButton = Load("Assets/Art/UIAssets/GameOveroverlay/main_button_blank.png", GameOverMainButton);
            GameOverSecondaryButton = Load("Assets/Art/UIAssets/GameOveroverlay/secondary_button_blank.png", GameOverSecondaryButton);
            GameOverRestartButton = Load("Assets/Art/UIAssets/GameOveroverlay/restart_button_blank.png", GameOverRestartButton);
            GameOverWavePanel = Load("Assets/Art/UIAssets/GameOveroverlay/wave_panel_blank.png", GameOverWavePanel);
            GameOverNewRecordRibbon = Load("Assets/Art/UIAssets/GameOveroverlay/new_record_ribbon_blank.png", GameOverNewRecordRibbon);
            GameOverBestWavePanel = Load("Assets/Art/UIAssets/GameOveroverlay/best_wave_panel_blank.png", GameOverBestWavePanel);
            GameOverSummaryPanel = Load("Assets/Art/UIAssets/GameOveroverlay/run_summary_stats_panel_blank.png", GameOverSummaryPanel);
            GameOverCrownIcon = Load("Assets/Art/UIAssets/GameOveroverlay/crown_icon.png", GameOverCrownIcon);
            GameOverDiceIcon = Load("Assets/Art/UIAssets/GameOveroverlay/dice_icon.png", GameOverDiceIcon);
            GameOverHomeIcon = Load("Assets/Art/UIAssets/GameOveroverlay/home_icon.png", GameOverHomeIcon);
            GameOverLeaderboardIcon = Load("Assets/Art/UIAssets/GameOveroverlay/leaderboard_trophy_icon.png", GameOverLeaderboardIcon);
            GameOverDefeatIcon = Load("Assets/Art/UIAssets/GameOveroverlay/raccoon_defeat_icon.png", GameOverDefeatIcon);
            GameOverRestartIcon = Load("Assets/Art/UIAssets/GameOveroverlay/restart_icon.png", GameOverRestartIcon);
            GameOverShareIcon = Load("Assets/Art/UIAssets/GameOveroverlay/share_icon.png", GameOverShareIcon);
            GameOverStopwatchIcon = Load("Assets/Art/UIAssets/GameOveroverlay/stopwatch_icon.png", GameOverStopwatchIcon);
            GameOverSurvivedFlourishLeft = Load("Assets/Art/UIAssets/GameOveroverlay/survived_wave_flourish_left.png", GameOverSurvivedFlourishLeft);
            GameOverSurvivedFlourishRight = Load("Assets/Art/UIAssets/GameOveroverlay/survived_wave_flourish_right.png", GameOverSurvivedFlourishRight);
            GameOverTitlePawIcon = Load("Assets/Art/UIAssets/GameOveroverlay/title_paw_icon.png", GameOverTitlePawIcon);
            LeaderboardBottomNavBackPanel = Load("Assets/Art/UIAssets/LeaderBoards/Final/bottom_nav_back_panel.png", LeaderboardBottomNavBackPanel);
            LeaderboardBottomTabActive = Load("Assets/Art/UIAssets/LeaderBoards/Final/bottom_tab_active.png", LeaderboardBottomTabActive);
            LeaderboardBottomTabCommanderInactive = Load("Assets/Art/UIAssets/LeaderBoards/Final/bottom_tab_commander_inactive.png", LeaderboardBottomTabCommanderInactive);
            LeaderboardBottomTabInactive = Load("Assets/Art/UIAssets/LeaderBoards/Final/bottom_tab_inactive.png", LeaderboardBottomTabInactive);
            LeaderboardBottomTabMainLobbyInactive = Load("Assets/Art/UIAssets/LeaderBoards/Final/bottom_tab_main_lobby_inactive.png", LeaderboardBottomTabMainLobbyInactive);
            LeaderboardBottomTabRankingActive = Load("Assets/Art/UIAssets/LeaderBoards/Final/bottom_tab_ranking_active.png", LeaderboardBottomTabRankingActive);
            LeaderboardFriendAddButton = Load("Assets/Art/UIAssets/LeaderBoards/Final/button_friend_add.png", LeaderboardFriendAddButton);
            LeaderboardFriendRequestButton = Load("Assets/Art/UIAssets/LeaderBoards/Final/button_friend_request.png", LeaderboardFriendRequestButton);
            LeaderboardFriendStatusButton = Load("Assets/Art/UIAssets/LeaderBoards/Final/button_friend_status.png", LeaderboardFriendStatusButton);
            LeaderboardRequestedButton = Load("Assets/Art/UIAssets/LeaderBoards/Final/button_requested.png", LeaderboardRequestedButton);
            LeaderboardPawTitleIcon = Load("Assets/Art/UIAssets/LeaderBoards/Final/icon_cat_paw_title.png", LeaderboardPawTitleIcon);
            LeaderboardMessageEnvelope = Load("Assets/Art/UIAssets/LeaderBoards/Final/icon_message_envelope.png", LeaderboardMessageEnvelope);
            LeaderboardRequestBadgeRed = Load("Assets/Art/UIAssets/LeaderBoards/Final/icon_request_badge_red.png", LeaderboardRequestBadgeRed);
            LeaderboardRank1Icon = Load("Assets/Art/UIAssets/LeaderBoards/Final/icon_rank_1.png", LeaderboardRank1Icon);
            LeaderboardRank2Icon = Load("Assets/Art/UIAssets/LeaderBoards/Final/icon_rank_2.png", LeaderboardRank2Icon);
            LeaderboardRank3Icon = Load("Assets/Art/UIAssets/LeaderBoards/Final/icon_rank_3.png", LeaderboardRank3Icon);
            LeaderboardPanelBackground = Load("Assets/Art/UIAssets/LeaderBoards/Final/panel_leaderboard_bg.png", LeaderboardPanelBackground);
            LeaderboardMyRankPanel = Load("Assets/Art/UIAssets/LeaderBoards/Final/panel_my_rank.png", LeaderboardMyRankPanel);
            LeaderboardPortraitCircle = Load("Assets/Art/UIAssets/LeaderBoards/Final/panel_portrait_circle.png", LeaderboardPortraitCircle);
            LeaderboardRankRowPanel = Load("Assets/Art/UIAssets/LeaderBoards/Final/panel_rank_row.png", LeaderboardRankRowPanel);
            LeaderboardRequestInboxPanel = Load("Assets/Art/UIAssets/LeaderBoards/Final/panel_request_inbox.png", LeaderboardRequestInboxPanel);
            LeaderboardTabAllActive = Load("Assets/Art/UIAssets/LeaderBoards/Final/tab_selector_all_active.png", LeaderboardTabAllActive);
            LeaderboardTabFriendActive = Load("Assets/Art/UIAssets/LeaderBoards/Final/tab_selector_friend_active.png", LeaderboardTabFriendActive);
            RequestInboxAcceptButton = Load("Assets/Art/UIAssets/FriendRequestInbox/AcceptButton_NoText.png", RequestInboxAcceptButton);
            RequestInboxCloseButton = Load("Assets/Art/UIAssets/FriendRequestInbox/CloseXButton.png", RequestInboxCloseButton);
            RequestInboxCodeKeyIcon = Load("Assets/Art/UIAssets/FriendRequestInbox/FriendCodeKeyIcon.png", RequestInboxCodeKeyIcon);
            RequestInboxPanel = Load("Assets/Art/UIAssets/FriendRequestInbox/FriendRequestPanel.png", RequestInboxPanel);
            RequestInboxMessageEnvelope = Load("Assets/Art/UIAssets/FriendRequestInbox/MessageEnvelopeIcon.png", RequestInboxMessageEnvelope);
            RequestInboxProfilePanel = Load("Assets/Art/UIAssets/FriendRequestInbox/ProfileImagePanel.png", RequestInboxProfilePanel);
            RequestInboxRejectButton = Load("Assets/Art/UIAssets/FriendRequestInbox/RejectButton_NoText.png", RequestInboxRejectButton);
            RequestInboxRowPanel = Load("Assets/Art/UIAssets/FriendRequestInbox/RequestTabPanel.png", RequestInboxRowPanel);
            RuleTitleAugmentSelect = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/title_augment_select.png", RuleTitleAugmentSelect);
            RuleCardGold = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/panel_card_gold.png", RuleCardGold);
            RuleCardSilver = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/panel_card_silver.png", RuleCardSilver);
            RuleCardPlatinum = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/panel_card_platinum.png", RuleCardPlatinum);
            RuleRefreshGold = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/button_refresh_gold.png", RuleRefreshGold);
            RuleRefreshSilver = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/button_refresh_silver.png", RuleRefreshSilver);
            RuleRefreshPlatinum = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/button_refresh_platinum.png", RuleRefreshPlatinum);
            RuleBadgeGold = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/badge_gold.png", RuleBadgeGold);
            RuleBadgeSilver = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/badge_silver.png", RuleBadgeSilver);
            RuleBadgePlatinum = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/badge_platinum.png", RuleBadgePlatinum);
            RuleTierIconGold = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/icon_tier_gold.png", RuleTierIconGold);
            RuleTierIconSilver = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/icon_tier_silver.png", RuleTierIconSilver);
            RuleTierIconPlatinum = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/icon_tier_platinum.png", RuleTierIconPlatinum);
            PausePanel = Load("Assets/Art/UIAssets/PauseOverlay/PausePanel.png", PausePanel);
            PauseResumeButton = Load("Assets/Art/UIAssets/PauseOverlay/ResumeButton.png", PauseResumeButton);
            PauseRestartButton = Load("Assets/Art/UIAssets/PauseOverlay/RestartButton.png", PauseRestartButton);
            PauseIcon = Load("Assets/Art/UIAssets/PauseOverlay/PauseIcon_Simple.png", PauseIcon);
            PausePawIcon = Load("Assets/Art/UIAssets/PauseOverlay/PawIcon.png", PausePawIcon);
            PauseResumeIcon = Load("Assets/Art/UIAssets/PauseOverlay/ResumeIcon_Simple.png", PauseResumeIcon);
            PauseRestartIcon = Load("Assets/Art/UIAssets/PauseOverlay/RestartIcon_Simple.png", PauseRestartIcon);
            PauseMainHomeIcon = Load("Assets/Art/UIAssets/PauseOverlay/MainHomeIcon_Simple.png", PauseMainHomeIcon);
            PauseOptionsIcon = Load("Assets/Art/UIAssets/PauseOverlay/OptionsIcon.png", PauseOptionsIcon);
            ProfileBasePanel = Load("Assets/Art/UIAssets/ProfileOverlay/ProfileBasePanel.png", ProfileBasePanel);
            ProfileImageCirclePanel = Load("Assets/Art/UIAssets/ProfileOverlay/ProfileImageCirclePanel.png", ProfileImageCirclePanel);
            ProfilePawIcon = Load("Assets/Art/UIAssets/ProfileOverlay/ProfilePawIcon.png", ProfilePawIcon);
            ProfileCloseButton = Load("Assets/Art/UIAssets/ProfileOverlay/CloseXButton.png", ProfileCloseButton);
            ProfileEditPencilButton = Load("Assets/Art/UIAssets/ProfileOverlay/EditPencilButton.png", ProfileEditPencilButton);
            ProfileIdIcon = Load("Assets/Art/UIAssets/ProfileOverlay/IDIcon.png", ProfileIdIcon);
            ProfileFriendCodePanel = Load("Assets/Art/UIAssets/ProfileOverlay/FriendCodePanel.png", ProfileFriendCodePanel);
            ProfileCopyButton = Load("Assets/Art/UIAssets/ProfileOverlay/CopyButton_NoText.png", ProfileCopyButton);
            ProfileShareButton = Load("Assets/Art/UIAssets/ProfileOverlay/ShareButton_NoText.png", ProfileShareButton);
            ProfileHighestWaveIcon = Load("Assets/Art/UIAssets/ProfileOverlay/HighestWaveIcon.png", ProfileHighestWaveIcon);
            ProfileHighestWavePanel = Load("Assets/Art/UIAssets/ProfileOverlay/HighestWavePanel.png", ProfileHighestWavePanel);
            ProfileTotalPlayIcon = Load("Assets/Art/UIAssets/ProfileOverlay/SettingsIcon.png", ProfileTotalPlayIcon);
            ProfileCumulativeKillsIcon = Load("Assets/Art/UIAssets/ProfileOverlay/CumulativeKillsIcon.png", ProfileCumulativeKillsIcon);
            ProfileSettingsButton = Load("Assets/Art/UIAssets/ProfileOverlay/SettingsButton.png", ProfileSettingsButton);
            ProfileSettingsIcon = Load("Assets/Art/UIAssets/ProfileOverlay/SettingsIcon.png", ProfileSettingsIcon);
            SettingsBodyPanel = Load("Assets/Art/UIAssets/SettingsOverlay/01_body_panel.png", SettingsBodyPanel);
            SettingsHeaderPanel = Load("Assets/Art/UIAssets/SettingsOverlay/02_header_panel.png", SettingsHeaderPanel);
            SettingsBackButton = Load("Assets/Art/UIAssets/SettingsOverlay/03_back_button.png", SettingsBackButton);
            SettingsCategoryOrnamentLeft = Load("Assets/Art/UIAssets/SettingsOverlay/04_category_ornament_left.png", SettingsCategoryOrnamentLeft);
            SettingsCategoryOrnamentRight = Load("Assets/Art/UIAssets/SettingsOverlay/05_category_ornament_right.png", SettingsCategoryOrnamentRight);
            SettingsBgmNormal = Load("Assets/Art/UIAssets/SettingsOverlay/06_bgm_normal.png", SettingsBgmNormal);
            SettingsBgmMuted = Load("Assets/Art/UIAssets/SettingsOverlay/07_bgm_muted.png", SettingsBgmMuted);
            SettingsSfxTwoWaves = Load("Assets/Art/UIAssets/SettingsOverlay/08_sfx_two_waves.png", SettingsSfxTwoWaves);
            SettingsSfxOneWave = Load("Assets/Art/UIAssets/SettingsOverlay/09_sfx_one_wave.png", SettingsSfxOneWave);
            SettingsSfxMuted = Load("Assets/Art/UIAssets/SettingsOverlay/10_sfx_muted.png", SettingsSfxMuted);
            SettingsVolumeProgressEmpty = Load("Assets/Art/UIAssets/SettingsOverlay/11_volume_progress_empty.png", SettingsVolumeProgressEmpty);
            SettingsVolumeProgressFull = Load("Assets/Art/UIAssets/SettingsOverlay/12_volume_progress_full.png", SettingsVolumeProgressFull);
            SettingsBattleSpeedIcon = Load("Assets/Art/UIAssets/SettingsOverlay/13_battle_speed_icon.png", SettingsBattleSpeedIcon);
            SettingsMotionReductionIcon = Load("Assets/Art/UIAssets/SettingsOverlay/14_motion_reduction_icon.png", SettingsMotionReductionIcon);
            SettingsTabSelected = Load("Assets/Art/UIAssets/SettingsOverlay/15_tab_selected.png", SettingsTabSelected);
            SettingsTabUnselectedDouble = Load("Assets/Art/UIAssets/SettingsOverlay/16_tab_unselected_double.png", SettingsTabUnselectedDouble);
            SettingsToggleTrackOff = Load("Assets/Art/UIAssets/SettingsOverlay/17_toggle_track_off.png", SettingsToggleTrackOff);
            SettingsToggleTrackOn = Load("Assets/Art/UIAssets/SettingsOverlay/18_toggle_track_on.png", SettingsToggleTrackOn);
            SettingsToggleKnob = Load("Assets/Art/UIAssets/SettingsOverlay/19_toggle_knob.png", SettingsToggleKnob);
            SettingsLogoutButton = Load("Assets/Art/UIAssets/SettingsOverlay/20_logout_button.png", SettingsLogoutButton);
            SettingsTermsIcon = Load("Assets/Art/UIAssets/SettingsOverlay/21_terms_icon.png", SettingsTermsIcon);
            SettingsPrivacyIcon = Load("Assets/Art/UIAssets/SettingsOverlay/22_privacy_icon.png", SettingsPrivacyIcon);
            SettingsLegalRowPanel = Load("Assets/Art/UIAssets/SettingsOverlay/23_legal_row_panel.png", SettingsLegalRowPanel);
            SettingsDataResetIcon = Load("Assets/Art/UIAssets/SettingsOverlay/24_data_reset_icon.png", SettingsDataResetIcon);
            SettingsDataResetPanel = Load("Assets/Art/UIAssets/SettingsOverlay/25_data_reset_panel.png", SettingsDataResetPanel);
            SettingsDeleteAllButton = Load("Assets/Art/UIAssets/SettingsOverlay/26_delete_all_button.png", SettingsDeleteAllButton);
            SettingsRoundIconPanel = Load("Assets/Art/UIAssets/SettingsOverlay/27_round_icon_panel.png", SettingsRoundIconPanel);
            InGameProfileCloseButton = Load("Assets/Art/UIAssets/InGameProfileOverlay/close_x_button.png", InGameProfileCloseButton);
            InGameProfilePassivePanel = Load("Assets/Art/UIAssets/InGameProfileOverlay/passive_panel_blank.png", InGameProfilePassivePanel);
            InGameProfileReadyButton = Load("Assets/Art/UIAssets/InGameProfileOverlay/ready_button_blank.png", InGameProfileReadyButton);
            InGameProfileReadyInactiveButton = Load("Assets/Art/UIAssets/InGameProfileOverlay/ready_inactive_button_blank.png", InGameProfileReadyInactiveButton);
            InGameProfileRunPanel = Load("Assets/Art/UIAssets/InGameProfileOverlay/run_panel_blank.png", InGameProfileRunPanel);
            InGameProfileSelectedTabCheck = LoadCommanderSprite("Assets/Art/UIAssets/InGameProfileOverlay/selected_tab_bottom_border_check_v2_1091x148.png");
            InGameProfileTabInactive = Load("Assets/Art/UIAssets/InGameProfileOverlay/tab_augment_blank.png", InGameProfileTabInactive);
            InGameProfileTabSelected = LoadCommanderSprite("Assets/Art/UIAssets/InGameProfileOverlay/tab_augment_selected_body_v2_1091x375.png");
            InGameProfileUltimateIconBorder = Load("Assets/Art/UIAssets/InGameProfileOverlay/ultimate_icon_border.png", InGameProfileUltimateIconBorder);
            InGameProfileUltimateProgressEmpty = Load("Assets/Art/UIAssets/InGameProfileOverlay/ultimate_progress_empty.png", InGameProfileUltimateProgressEmpty);
            InGameProfileUltimateProgressFull = Load("Assets/Art/UIAssets/InGameProfileOverlay/ultimate_progress_full.png", InGameProfileUltimateProgressFull);
            InGameProfileHandRecordBarFill = Load("Assets/Art/UIAssets/InGameProfileOverlay/rounded_bar_9slice_white_96x32.png", InGameProfileHandRecordBarFill);
            InGameProfileFontMaterial = InGameProfileFontMaterial != null
                ? InGameProfileFontMaterial
                : AssetDatabase.LoadAssetAtPath<Material>("Assets/Fonts/ONE Mobile Title Atlas Material_UIOutline.mat");
            FriendAddBasePanel = Load("Assets/Art/UIAssets/friendaddSheet/panel_friend_add_base.png", FriendAddBasePanel);
            FriendAddCloseButton = Load("Assets/Art/UIAssets/friendaddSheet/button_close_x.png", FriendAddCloseButton);
            FriendAddCopyButton = Load("Assets/Art/UIAssets/friendaddSheet/button_copy_blank.png", FriendAddCopyButton);
            FriendAddShareButton = Load("Assets/Art/UIAssets/friendaddSheet/button_share_blank.png", FriendAddShareButton);
            FriendAddRequestSendButton = Load("Assets/Art/UIAssets/friendaddSheet/button_request_send_blank.png", FriendAddRequestSendButton);
            FriendAddRequestEnvelope = Load("Assets/Art/UIAssets/friendaddSheet/icon_request_send_envelope.png", FriendAddRequestEnvelope);
            FriendAddRequestEnvelopeSmall = Load("Assets/Art/UIAssets/friendaddSheet/icon_request_send_envelope_small.png", FriendAddRequestEnvelopeSmall);
            FriendAddCodeDisplayPanel = Load("Assets/Art/UIAssets/friendaddSheet/panel_friend_code_display_blank.png", FriendAddCodeDisplayPanel);
            FriendAddCodeInputPanel = Load("Assets/Art/UIAssets/friendaddSheet/panel_friend_code_input_blank.png", FriendAddCodeInputPanel);
            FriendAddCodeInputOuterPanel = Load("Assets/Art/UIAssets/friendaddSheet/panel_friend_code_input_outer.png", FriendAddCodeInputOuterPanel);
            FriendAddMyCodeOuterPanel = Load("Assets/Art/UIAssets/friendaddSheet/panel_my_friend_code_outer.png", FriendAddMyCodeOuterPanel);

            EnsureDiceArray(ref DiceWhite);
            EnsureDiceArray(ref DiceYellow);
            EnsureDiceArray(ref DiceBlue);
            EnsureSpriteArray(ref DiceSpinFrames, 12);
            for (var i = 0; i < 6; i++)
            {
                DiceWhite[i] = Load($"Assets/Art/UIAssets/diceOverlay/dice_white_{i + 1}.png", DiceWhite[i]);
                DiceYellow[i] = Load($"Assets/Art/UIAssets/diceOverlay/dice_yellow_{i + 1}.png", DiceYellow[i]);
                DiceBlue[i] = Load($"Assets/Art/UIAssets/diceOverlay/dice_blue_{i + 1}.png", DiceBlue[i]);
            }

            for (var i = 0; i < DiceSpinFrames.Length; i++)
            {
                DiceSpinFrames[i] = Load(
                    $"Assets/Art/UIAssets/diceOverlay/DiceAnim/DiceSpin3DLoop/dice_3d_spin_loop_{i + 1:00}.png",
                    DiceSpinFrames[i]);
            }

            DiceSpinController = DiceSpinController != null
                ? DiceSpinController
                : AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/UIAssets/diceOverlay/DiceAnim/DiceSpin.controller");

        }

        private static void EnsureDiceArray(ref Sprite[] sprites)
        {
            EnsureSpriteArray(ref sprites, 6);
        }

        private static void EnsureSpriteArray(ref Sprite[] sprites, int size)
        {
            if (sprites == null || sprites.Length != size)
            {
                sprites = new Sprite[size];
            }
        }

        private static Sprite Load(string path, Sprite current)
        {
            return current != null ? current : AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite LoadCommanderSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null)
            {
                return sprite;
            }

            var expectedName = GetAssetNameWithoutExtension(path);
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (var i = 0; i < assets.Length; i++)
            {
                var candidate = assets[i] as Sprite;
                if (candidate != null && candidate.name == expectedName)
                {
                    return candidate;
                }
            }

            for (var i = 0; i < assets.Length; i++)
            {
                var candidate = assets[i] as Sprite;
                if (candidate != null)
                {
                    return candidate;
                }
            }

            return null;
        }

        private static string GetAssetNameWithoutExtension(string path)
        {
            var slashIndex = path.LastIndexOf('/');
            var fileName = slashIndex >= 0 ? path.Substring(slashIndex + 1) : path;
            var dotIndex = fileName.LastIndexOf('.');
            return dotIndex >= 0 ? fileName.Substring(0, dotIndex) : fileName;
        }
#endif
    }
}
