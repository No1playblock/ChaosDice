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
        public Sprite IconChuru;

        public Sprite[] CommanderFullBodies = new Sprite[6];
        public Sprite[] CommanderNapBodies = new Sprite[6];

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
        public Sprite[] TowerUpgradeAxisIcons = new Sprite[4];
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
        public Sprite LeaderboardAddFriendIcon;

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
        public Sprite LeaderboardPlayerPortrait;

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

        public Sprite RuleRefreshIcon;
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

public Sprite GetCommanderNapSprite(int index)
        {
            if (CommanderNapBodies == null || index < 0 || index >= CommanderNapBodies.Length)
            {
                return null;
            }

            return CommanderNapBodies[index];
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
            MainBackground = Load("Assets/Art/UIAssets/Main/background_lobby_yard_1080x1920.png", MainBackground);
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
            MainLobbyV4StyleBadge = Load("Assets/Art/UIAssets/Main/commander_style_badge_9slice.png", MainLobbyV4StyleBadge);
            MainLobbyV4PreviousButton = Load("Assets/Art/UIAssets/Main/button_commander_prev.png", MainLobbyV4PreviousButton);
            MainLobbyV4NextButton = Load("Assets/Art/UIAssets/Main/button_commander_next.png", MainLobbyV4NextButton);
            MainLobbyV4GameStartButton = Load("Assets/Art/UIAssets/Main/button_start_9slice.png", MainLobbyV4GameStartButton);
            MainLobbyV4NavBackground = Load("Assets/Art/UIAssets/Main/new/bottom_nav_background_panel.png", MainLobbyV4NavBackground);
            MainLobbyV4NavInactiveTab = Load("Assets/Art/UIAssets/Main/new/bottom_nav_background_panel_350x230_Final.png", MainLobbyV4NavInactiveTab);
            MainLobbyV4NavSelectedTab = Load("Assets/Art/UIAssets/Main/new/bottom_nav_tab_selected_blank_redrawn_350x230.png", MainLobbyV4NavSelectedTab);
            MainLobbyV4CommanderIcon = Load("Assets/Art/UIAssets/Main/icon_nav_upgrade.png", MainLobbyV4CommanderIcon);
            MainLobbyV4LobbyIcon = Load("Assets/Art/UIAssets/Main/icon_nav_lobby.png", MainLobbyV4LobbyIcon);
            MainLobbyV4LeaderboardIcon = Load("Assets/Art/UIAssets/Main/icon_nav_ranking.png", MainLobbyV4LeaderboardIcon);
            MainLobbyV4PortraitBorder = Load("Assets/Art/UIAssets/Main/profile_avatar_border.png", MainLobbyV4PortraitBorder);
            IconPermanentBell = Load("Assets/Art/UIAssets/Main/icon_currency_bell.png", IconPermanentBell);
            IconChuru = Load("Assets/Art/UIAssets/Main/icon_currency_churu_open_70.png", IconChuru);

            var commanders = ChaosDiceDefaults.CreateCommanders();
            EnsureSpriteArray(ref CommanderFullBodies, commanders.Length);
            EnsureSpriteArray(ref CommanderNapBodies, commanders.Length);

            EnsureSpriteArray(ref CommanderPortraits, commanders.Length);
            for (var i = 0; i < commanders.Length; i++)
            {
                var commander = commanders[i];
                CommanderFullBodies[i] = LoadCommanderSprite(commander.FullBodySpritePath) ?? CommanderFullBodies[i];
                CommanderPortraits[i] = LoadCommanderSprite(commander.PortraitSpritePath) ?? CommanderPortraits[i];
            }

            CommanderUpgradeCardPanel = Load("Assets/Art/UIAssets/CommanderUpgrade/panel_commander_card_9slice.png", CommanderUpgradeCardPanel);
            CommanderUpgradeFeatureTagPanel = Load("Assets/Art/UIAssets/CommanderUpgrade/badge_upgrade_available_9slice.png", CommanderUpgradeFeatureTagPanel);
            CommanderUpgradeTitle = Load("Assets/Art/UIAssets/CommanderUpgrade/commander_upgrade_title.png", CommanderUpgradeTitle);
            CommanderUpgradeArrowBadge = Load("Assets/Art/UIAssets/CommanderUpgrade/icon_upgrade_arrow.png", CommanderUpgradeArrowBadge);
            EnsureSpriteArray(ref CommanderUpgradeFullBodies, commanders.Length);
            for (var i = 0; i < commanders.Length; i++)
            {
                CommanderUpgradeFullBodies[i] = LoadCommanderSprite(commanders[i].FullBodySpritePath) ?? CommanderUpgradeFullBodies[i];
            }

            CommanderOverlayMainPanel = Load("Assets/Art/UIAssets/CommanderOverlayV2/panel_screen_9slice.png", CommanderOverlayMainPanel);
            CommanderOverlayMasteryBar = Load("Assets/Art/UIAssets/CommanderOverlayV2/panel_mastery_pill_9slice.png", CommanderOverlayMasteryBar);
            CommanderOverlayPassiveSection = Load("Assets/Art/UIAssets/CommanderOverlayV2/panel_content_9slice.png", CommanderOverlayPassiveSection);
            CommanderOverlayPassiveOption = Load("Assets/Art/UIAssets/CommanderOverlay/panel_passive_option_blank.png", CommanderOverlayPassiveOption);
            CommanderOverlayOptionCheckedBorder = Load("Assets/Art/UIAssets/CommanderOverlay/border_option_checked.png", CommanderOverlayOptionCheckedBorder);
            CommanderOverlayRankLetterBadge = Load("Assets/Art/UIAssets/CommanderOverlay/badge_rank_letter_blank.png", CommanderOverlayRankLetterBadge);
            CommanderOverlayRankUpButton = Load("Assets/Art/UIAssets/CommanderOverlayV2/button_upgrade_9slice.png", CommanderOverlayRankUpButton);
            CommanderOverlayResetButton = Load("Assets/Art/UIAssets/CommanderOverlayV2/button_reset_9slice.png", CommanderOverlayResetButton);
            CommanderOverlayCloseButton = Load("Assets/Art/UIAssets/CommanderOverlayV2/button_close.png", CommanderOverlayCloseButton);
            CommanderOverlayPawDividerLeft = Load("Assets/Art/UIAssets/CommanderOverlay/ornament_paw_divider_left.png", CommanderOverlayPawDividerLeft);
            CommanderOverlayPawDividerRight = Load("Assets/Art/UIAssets/CommanderOverlay/ornament_paw_divider_right.png", CommanderOverlayPawDividerRight);
            CommanderOverlayV2PassiveActiveTabs = Load("Assets/Art/UIAssets/CommanderOverlayV2/01_tabs_passive_active_panel.png", CommanderOverlayV2PassiveActiveTabs);
            CommanderOverlayV2UltimateActiveTabs = Load("Assets/Art/UIAssets/CommanderOverlayV2/02_tabs_ultimate_active_panel.png", CommanderOverlayV2UltimateActiveTabs);
            CommanderOverlayV2PassiveTrackPanel = Load("Assets/Art/UIAssets/CommanderOverlayV2/panel_content_9slice.png", CommanderOverlayV2PassiveTrackPanel);
            CommanderOverlayV2UltimateTrackPanel = Load("Assets/Art/UIAssets/CommanderOverlayV2/panel_content_9slice.png", CommanderOverlayV2UltimateTrackPanel);
            CommanderOverlayV2BranchPanel = Load("Assets/Art/UIAssets/CommanderOverlayV2/panel_upgrade_row_9slice.png", CommanderOverlayV2BranchPanel);
            CommanderOverlayV2NextValuePanel = Load("Assets/Art/UIAssets/CommanderOverlayV2/04_next_value_panel.png", CommanderOverlayV2NextValuePanel);
            CommanderOverlayV2BranchLetterBadge = Load("Assets/Art/UIAssets/CommanderOverlay/ultimate_icon_border.png", CommanderOverlayV2BranchLetterBadge);
            CommanderOverlayV2BranchPipOff = Load("Assets/Art/UIAssets/CommanderOverlayV2/level_diamond_empty.png", CommanderOverlayV2BranchPipOff);
            CommanderOverlayV2BranchPipOn = Load("Assets/Art/UIAssets/CommanderOverlayV2/level_diamond_filled.png", CommanderOverlayV2BranchPipOn);
            CommanderOverlayV2BranchNextValuePanel = Load("Assets/Art/UIAssets/CommanderOverlay/07_next_value_panel_reference_270x56.png", CommanderOverlayV2BranchNextValuePanel);
            CommanderOverlayV2UpgradeButton = Load("Assets/Art/UIAssets/CommanderOverlayV2/button_upgrade_v2_9slice.png", CommanderOverlayV2UpgradeButton);
            CommanderOverlayV2ResetButton = Load("Assets/Art/UIAssets/CommanderOverlayV2/button_reset_9slice.png", CommanderOverlayV2ResetButton);
            CommanderOverlayV2ButtonFontMaterial = CommanderOverlayV2ButtonFontMaterial != null
                ? CommanderOverlayV2ButtonFontMaterial
                : AssetDatabase.LoadAssetAtPath<Material>("Assets/Fonts/BMJUA_ttf Atlas Material_Outline.mat");

            InGameHudBackground = Load("Assets/Art/UIAssets/InGameHUD/battlefield_background_flat_daylight_v8_1080x1920.png", InGameHudBackground);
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

            ButtonRoll = Load("Assets/Art/UIAssets/diceOverlay/button_roll_9slice.png", ButtonRoll);
            ButtonConfirm = Load("Assets/Art/UIAssets/diceOverlay/button_confirm_9slice.png", ButtonConfirm);
            ButtonAllIn = Load("Assets/Art/UIAssets/diceOverlay/button_minimum_selected_9slice.png", ButtonAllIn);
            ButtonMin = Load("Assets/Art/UIAssets/diceOverlay/button_minimum_9slice.png", ButtonMin);
            ButtonMinusBlank = Load("Assets/Art/UIAssets/diceOverlay/button_minimum_9slice.png", ButtonMinusBlank);
            ButtonStakeMinus = Load("Assets/Art/UIAssets/diceOverlay/button_stepper_minus.png", ButtonStakeMinus);
            ButtonStakePlus = Load("Assets/Art/UIAssets/diceOverlay/button_stepper_plus.png", ButtonStakePlus);
            ButtonClose = Load("Assets/Art/UIAssets/diceOverlay/icon_close.png", ButtonClose);
            DiceBettingTitlePanel = Load("Assets/Art/UIAssets/diceOverlay/panel_betting_9slice.png", DiceBettingTitlePanel);
            DiceRollIcon = Load("Assets/Art/UIAssets/diceOverlay/icon_roll_die.png", DiceRollIcon);
            DiceConfirmIcon = Load("Assets/Art/UIAssets/diceOverlay/icon_confirm.png", DiceConfirmIcon);
            DiceHeldCheckIcon = Load("Assets/Art/UIAssets/diceOverlay/ReferenceCheckIcon.png", DiceHeldCheckIcon);
            DiceBorder = Load("Assets/Art/UIAssets/diceOverlay/dice_held_frame.png", DiceBorder);
            DiceSliderEmpty = Load("Assets/Art/UIAssets/diceOverlay/slider_track_9slice.png", DiceSliderEmpty);
            DiceSliderFull = Load("Assets/Art/UIAssets/diceOverlay/slider_track_full_9slice.png", DiceSliderFull);
            ProgressEmpty = Load("Assets/Art/UIAssets/diceOverlay/slider_track_9slice.png", ProgressEmpty);
            ProgressFull = Load("Assets/Art/UIAssets/diceOverlay/slider_track_full_9slice.png", ProgressFull);
            DiceOverlayBase = Load("Assets/Art/UIAssets/diceOverlay/panel_modal_9slice.png", DiceOverlayBase);
            DiceBettingPanel = Load("Assets/Art/UIAssets/diceOverlay/panel_betting_9slice.png", DiceBettingPanel);
            DiceExpectedPayoutPanel = Load("Assets/Art/UIAssets/diceOverlay/panel_section_9slice.png", DiceExpectedPayoutPanel);
            DiceMultiplierTableOuter = Load("Assets/Art/UIAssets/diceOverlay/panel_settlement_9slice.png", DiceMultiplierTableOuter);
            DiceMultiplierTableRow = Load("Assets/Art/UIAssets/diceOverlay/panel_multiplier_table_row.png", DiceMultiplierTableRow);
            DiceMultiplierTableRowGreen = Load("Assets/Art/UIAssets/diceOverlay/payout_row_achieved_9slice.png", DiceMultiplierTableRowGreen);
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
            LeaderboardBottomNavBackPanel = Load("Assets/Art/UIAssets/LeaderBoards/bottom_nav_bar_9slice.png", LeaderboardBottomNavBackPanel);
            LeaderboardBottomTabActive = Load("Assets/Art/UIAssets/LeaderBoards/bottom_nav_button_selected_9slice.png", LeaderboardBottomTabActive);
            LeaderboardBottomTabCommanderInactive = Load("Assets/Art/UIAssets/LeaderBoards/bottom_nav_button_inactive_9slice.png", LeaderboardBottomTabCommanderInactive);
            LeaderboardBottomTabInactive = Load("Assets/Art/UIAssets/LeaderBoards/bottom_nav_button_inactive_9slice.png", LeaderboardBottomTabInactive);
            LeaderboardBottomTabMainLobbyInactive = Load("Assets/Art/UIAssets/LeaderBoards/bottom_nav_button_inactive_9slice.png", LeaderboardBottomTabMainLobbyInactive);
            LeaderboardBottomTabRankingActive = Load("Assets/Art/UIAssets/LeaderBoards/bottom_nav_button_selected_9slice.png", LeaderboardBottomTabRankingActive);
            LeaderboardAddFriendIcon = Load("Assets/Art/UIAssets/LeaderBoards/icon_add_friend.png", LeaderboardAddFriendIcon);

            LeaderboardFriendAddButton = Load("Assets/Art/UIAssets/LeaderBoards/header_button_9slice.png", LeaderboardFriendAddButton);
            LeaderboardFriendRequestButton = Load("Assets/Art/UIAssets/LeaderBoards/chip_friend_request_9slice.png", LeaderboardFriendRequestButton);
            LeaderboardFriendStatusButton = Load("Assets/Art/UIAssets/LeaderBoards/chip_friend_9slice.png", LeaderboardFriendStatusButton);
            LeaderboardRequestedButton = Load("Assets/Art/UIAssets/LeaderBoards/chip_request_sent_9slice.png", LeaderboardRequestedButton);
            LeaderboardPawTitleIcon = Load("Assets/Art/UIAssets/LeaderBoards/icon_paw_crest.png", LeaderboardPawTitleIcon);
            LeaderboardMessageEnvelope = Load("Assets/Art/UIAssets/LeaderBoards/icon_request_inbox.png", LeaderboardMessageEnvelope);
            LeaderboardRequestBadgeRed = Load("Assets/Art/UIAssets/LeaderBoards/request_count_badge.png", LeaderboardRequestBadgeRed);
            LeaderboardRank1Icon = Load("Assets/Art/UIAssets/LeaderBoards/rank_medal_1.png", LeaderboardRank1Icon);
            LeaderboardRank2Icon = Load("Assets/Art/UIAssets/LeaderBoards/rank_medal_2.png", LeaderboardRank2Icon);
            LeaderboardRank3Icon = Load("Assets/Art/UIAssets/LeaderBoards/rank_medal_3.png", LeaderboardRank3Icon);
            LeaderboardPanelBackground = Load("Assets/Art/UIAssets/LeaderBoards/leaderboard_list_panel.png", LeaderboardPanelBackground);
            LeaderboardMyRankPanel = Load("Assets/Art/UIAssets/LeaderBoards/row_self_sticky_9slice.png", LeaderboardMyRankPanel);
            LeaderboardPlayerPortrait = Load("Assets/Art/UIAssets/LeaderBoards/portrait_cat_player.png", LeaderboardPlayerPortrait);

            LeaderboardPortraitCircle = Load("Assets/Art/UIAssets/LeaderBoards/avatar_frame_border_only.png", LeaderboardPortraitCircle);
            LeaderboardRankRowPanel = Load("Assets/Art/UIAssets/LeaderBoards/Final/panel_rank_row.png", LeaderboardRankRowPanel);
            LeaderboardRequestInboxPanel = Load("Assets/Art/UIAssets/LeaderBoards/header_button_9slice.png", LeaderboardRequestInboxPanel);
            LeaderboardTabAllActive = Load("Assets/Art/UIAssets/LeaderBoards/segment_group_global_selected.png", LeaderboardTabAllActive);
            LeaderboardTabFriendActive = Load("Assets/Art/UIAssets/LeaderBoards/segment_group_friends_selected.png", LeaderboardTabFriendActive);
            RequestInboxAcceptButton = Load("Assets/Art/UIAssets/FriendRequestInbox/button_accept_9slice.png", RequestInboxAcceptButton);
            RequestInboxCloseButton = Load("Assets/Art/UIAssets/FriendRequestInbox/icon_close.png", RequestInboxCloseButton);
            RequestInboxCodeKeyIcon = Load("Assets/Art/UIAssets/FriendRequestInbox/FriendCodeKeyIcon.png", RequestInboxCodeKeyIcon);
            RequestInboxPanel = Load("Assets/Art/UIAssets/FriendRequestInbox/panel_bottom_sheet_9slice.png", RequestInboxPanel);
            RequestInboxMessageEnvelope = Load("Assets/Art/UIAssets/FriendRequestInbox/MessageEnvelopeIcon.png", RequestInboxMessageEnvelope);
            RequestInboxProfilePanel = Load("Assets/Art/UIAssets/FriendRequestInbox/ProfileImagePanel.png", RequestInboxProfilePanel);
            RequestInboxRejectButton = Load("Assets/Art/UIAssets/FriendRequestInbox/button_decline_9slice.png", RequestInboxRejectButton);
            RequestInboxRowPanel = Load("Assets/Art/UIAssets/FriendRequestInbox/card_request_9slice.png", RequestInboxRowPanel);
            RuleTitleAugmentSelect = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/title_augment_select.png", RuleTitleAugmentSelect);
            RuleCardGold = LoadReplacement("Assets/Art/UIAssets/RuleSelectOverlay/Replacement/card_frame_gold_9slice_330x592.png", RuleCardGold);
            RuleCardSilver = LoadReplacement("Assets/Art/UIAssets/RuleSelectOverlay/Replacement/card_frame_silver_9slice_330x592.png", RuleCardSilver);
            RuleCardPlatinum = LoadReplacement("Assets/Art/UIAssets/RuleSelectOverlay/Replacement/card_frame_platinum_9slice_330x592.png", RuleCardPlatinum);
            RuleRefreshGold = LoadReplacement("Assets/Art/UIAssets/RuleSelectOverlay/Replacement/button_refresh_gold_9slice_185x95.png", RuleRefreshGold);
            RuleRefreshSilver = LoadReplacement("Assets/Art/UIAssets/RuleSelectOverlay/Replacement/button_refresh_silver_9slice_185x95.png", RuleRefreshSilver);

            RuleRefreshIcon = LoadReplacement("Assets/Art/UIAssets/RuleSelectOverlay/Replacement/icon_refresh.png", RuleRefreshIcon);
            RuleRefreshPlatinum = LoadReplacement("Assets/Art/UIAssets/RuleSelectOverlay/Replacement/button_refresh_platinum_9slice_185x95.png", RuleRefreshPlatinum);
            RuleBadgeGold = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/badge_gold.png", RuleBadgeGold);
            RuleBadgeSilver = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/badge_silver.png", RuleBadgeSilver);
            RuleBadgePlatinum = Load("Assets/Art/UIAssets/RuleSelectOverlay/Final/badge_platinum.png", RuleBadgePlatinum);
            RuleTierIconGold = LoadReplacement("Assets/Art/UIAssets/RuleSelectOverlay/Replacement/tier_badge_gold.png", RuleTierIconGold);
            RuleTierIconSilver = LoadReplacement("Assets/Art/UIAssets/RuleSelectOverlay/Replacement/tier_badge_silver.png", RuleTierIconSilver);
            RuleTierIconPlatinum = LoadReplacement("Assets/Art/UIAssets/RuleSelectOverlay/Replacement/tier_badge_platinum.png", RuleTierIconPlatinum);
            PausePanel = Load("Assets/Art/UIAssets/PauseOverlay/PausePanel.png", PausePanel);
            PauseResumeButton = Load("Assets/Art/UIAssets/PauseOverlay/ResumeButton.png", PauseResumeButton);
            PauseRestartButton = Load("Assets/Art/UIAssets/PauseOverlay/RestartButton.png", PauseRestartButton);
            PauseIcon = Load("Assets/Art/UIAssets/PauseOverlay/PauseIcon_Simple.png", PauseIcon);
            PausePawIcon = Load("Assets/Art/UIAssets/PauseOverlay/PawIcon.png", PausePawIcon);
            PauseResumeIcon = Load("Assets/Art/UIAssets/PauseOverlay/ResumeIcon_Simple.png", PauseResumeIcon);
            PauseRestartIcon = Load("Assets/Art/UIAssets/PauseOverlay/RestartIcon_Simple.png", PauseRestartIcon);
            PauseMainHomeIcon = Load("Assets/Art/UIAssets/PauseOverlay/MainHomeIcon_Simple.png", PauseMainHomeIcon);
            PauseOptionsIcon = Load("Assets/Art/UIAssets/PauseOverlay/OptionsIcon.png", PauseOptionsIcon);
            ProfileBasePanel = Load("Assets/Art/UIAssets/ProfileOverlay/panel_profile_modal_9slice.png", ProfileBasePanel);
            ProfileImageCirclePanel = Load("Assets/Art/UIAssets/ProfileOverlay/avatar_backplate.png", ProfileImageCirclePanel);
            ProfilePawIcon = Load("Assets/Art/UIAssets/ProfileOverlay/ProfilePawIcon.png", ProfilePawIcon);
            ProfileCloseButton = Load("Assets/Art/UIAssets/ProfileOverlay/icon_close.png", ProfileCloseButton);
            ProfileEditPencilButton = Load("Assets/Art/UIAssets/ProfileOverlay/button_edit_9slice.png", ProfileEditPencilButton);
            ProfileIdIcon = Load("Assets/Art/UIAssets/ProfileOverlay/IDIcon.png", ProfileIdIcon);
            ProfileFriendCodePanel = Load("Assets/Art/UIAssets/ProfileOverlay/FriendCodePanel.png", ProfileFriendCodePanel);
            ProfileCopyButton = Load("Assets/Art/UIAssets/ProfileOverlay/button_action_primary_9slice.png", ProfileCopyButton);
            ProfileShareButton = Load("Assets/Art/UIAssets/ProfileOverlay/button_action_secondary_9slice.png", ProfileShareButton);
            ProfileHighestWaveIcon = Load("Assets/Art/UIAssets/ProfileOverlay/stat_best_wave.png", ProfileHighestWaveIcon);
            ProfileHighestWavePanel = Load("Assets/Art/UIAssets/ProfileOverlay/HighestWavePanel.png", ProfileHighestWavePanel);
            ProfileTotalPlayIcon = Load("Assets/Art/UIAssets/ProfileOverlay/stat_total_play.png", ProfileTotalPlayIcon);
            ProfileCumulativeKillsIcon = Load("Assets/Art/UIAssets/ProfileOverlay/stat_total_kill.png", ProfileCumulativeKillsIcon);
            ProfileSettingsButton = Load("Assets/Art/UIAssets/ProfileOverlay/SettingsButton.png", ProfileSettingsButton);
            ProfileSettingsIcon = Load("Assets/Art/UIAssets/ProfileOverlay/icon_settings.png", ProfileSettingsIcon);
            SettingsBodyPanel = Load("Assets/Art/UIAssets/SettingsOverlay/panel_screen_9slice.png", SettingsBodyPanel);
            SettingsHeaderPanel = Load("Assets/Art/UIAssets/SettingsOverlay/header_bar_9slice.png", SettingsHeaderPanel);
            SettingsBackButton = Load("Assets/Art/UIAssets/SettingsOverlay/icon_back.png", SettingsBackButton);
            SettingsCategoryOrnamentLeft = Load("Assets/Art/UIAssets/SettingsOverlay/04_category_ornament_left.png", SettingsCategoryOrnamentLeft);
            SettingsCategoryOrnamentRight = Load("Assets/Art/UIAssets/SettingsOverlay/05_category_ornament_right.png", SettingsCategoryOrnamentRight);
            SettingsBgmNormal = Load("Assets/Art/UIAssets/SettingsOverlay/icon_audio.png", SettingsBgmNormal);
            SettingsBgmMuted = Load("Assets/Art/UIAssets/SettingsOverlay/icon_audio.png", SettingsBgmMuted);
            SettingsSfxTwoWaves = Load("Assets/Art/UIAssets/SettingsOverlay/icon_audio.png", SettingsSfxTwoWaves);
            SettingsSfxOneWave = Load("Assets/Art/UIAssets/SettingsOverlay/icon_audio.png", SettingsSfxOneWave);
            SettingsSfxMuted = Load("Assets/Art/UIAssets/SettingsOverlay/icon_audio.png", SettingsSfxMuted);
            SettingsVolumeProgressEmpty = Load("Assets/Art/UIAssets/SettingsOverlay/slider_track_empty_9slice.png", SettingsVolumeProgressEmpty);
            SettingsVolumeProgressFull = Load("Assets/Art/UIAssets/SettingsOverlay/slider_track_fill_9slice.png", SettingsVolumeProgressFull);
            SettingsBattleSpeedIcon = Load("Assets/Art/UIAssets/SettingsOverlay/icon_gameplay.png", SettingsBattleSpeedIcon);
            SettingsMotionReductionIcon = Load("Assets/Art/UIAssets/SettingsOverlay/icon_gameplay.png", SettingsMotionReductionIcon);
            SettingsTabSelected = Load("Assets/Art/UIAssets/SettingsOverlay/15_tab_selected.png", SettingsTabSelected);
            SettingsTabUnselectedDouble = Load("Assets/Art/UIAssets/SettingsOverlay/16_tab_unselected_double.png", SettingsTabUnselectedDouble);
            SettingsToggleTrackOff = Load("Assets/Art/UIAssets/SettingsOverlay/17_toggle_track_off.png", SettingsToggleTrackOff);
            SettingsToggleTrackOn = Load("Assets/Art/UIAssets/SettingsOverlay/18_toggle_track_on.png", SettingsToggleTrackOn);
            SettingsToggleKnob = Load("Assets/Art/UIAssets/SettingsOverlay/19_toggle_knob.png", SettingsToggleKnob);
            SettingsLogoutButton = Load("Assets/Art/UIAssets/SettingsOverlay/button_neutral_9slice.png", SettingsLogoutButton);
            SettingsTermsIcon = Load("Assets/Art/UIAssets/SettingsOverlay/21_terms_icon.png", SettingsTermsIcon);
            SettingsPrivacyIcon = Load("Assets/Art/UIAssets/SettingsOverlay/22_privacy_icon.png", SettingsPrivacyIcon);
            SettingsLegalRowPanel = Load("Assets/Art/UIAssets/SettingsOverlay/panel_section_9slice.png", SettingsLegalRowPanel);
            SettingsDataResetIcon = Load("Assets/Art/UIAssets/SettingsOverlay/icon_warning.png", SettingsDataResetIcon);
            SettingsDataResetPanel = Load("Assets/Art/UIAssets/SettingsOverlay/panel_data_delete.png", SettingsDataResetPanel);
            SettingsDeleteAllButton = Load("Assets/Art/UIAssets/SettingsOverlay/button_danger_9slice.png", SettingsDeleteAllButton);
            SettingsRoundIconPanel = Load("Assets/Art/UIAssets/SettingsOverlay/slider_knob.png", SettingsRoundIconPanel);
            InGameProfileCloseButton = Load("Assets/Art/UIAssets/InGameProfileOverlay/RunInfo/icon_close.png", InGameProfileCloseButton);
            InGameProfilePassivePanel = Load("Assets/Art/UIAssets/InGameProfileOverlay/RunInfo/info_card_9slice.png", InGameProfilePassivePanel);
            InGameProfileReadyButton = Load("Assets/Art/UIAssets/InGameProfileOverlay/ready_button_blank.png", InGameProfileReadyButton);
            InGameProfileReadyInactiveButton = Load("Assets/Art/UIAssets/InGameProfileOverlay/ready_inactive_button_blank.png", InGameProfileReadyInactiveButton);
            InGameProfileRunPanel = Load("Assets/Art/UIAssets/InGameProfileOverlay/RunInfo/panel_sheet_9slice.png", InGameProfileRunPanel);
            InGameProfileSelectedTabCheck = LoadCommanderSprite("Assets/Art/UIAssets/InGameProfileOverlay/selected_tab_bottom_border_check_v2_1091x148.png");
            InGameProfileTabInactive = Load("Assets/Art/UIAssets/InGameProfileOverlay/RunInfo/tab_normal_9slice.png", InGameProfileTabInactive);
            InGameProfileTabSelected = Load("Assets/Art/UIAssets/InGameProfileOverlay/RunInfo/tab_selected.png", InGameProfileTabSelected);
            InGameProfileUltimateIconBorder = Load("Assets/Art/UIAssets/InGameProfileOverlay/ultimate_icon_border.png", InGameProfileUltimateIconBorder);
            InGameProfileUltimateProgressEmpty = Load("Assets/Art/UIAssets/InGameProfileOverlay/ultimate_progress_empty.png", InGameProfileUltimateProgressEmpty);
            InGameProfileUltimateProgressFull = Load("Assets/Art/UIAssets/InGameProfileOverlay/ultimate_progress_full.png", InGameProfileUltimateProgressFull);
            InGameProfileHandRecordBarFill = Load("Assets/Art/UIAssets/InGameProfileOverlay/HandHistory/chart_bar_fill_tintable_9slice.png", InGameProfileHandRecordBarFill);
            InGameProfileFontMaterial = InGameProfileFontMaterial != null
                ? InGameProfileFontMaterial
                : AssetDatabase.LoadAssetAtPath<Material>("Assets/Fonts/BMJUA_ttf Atlas Material_UIOutline.mat");
            FriendAddBasePanel = Load("Assets/Art/UIAssets/friendaddSheet/panel_bottom_sheet_9slice.png", FriendAddBasePanel);
            FriendAddCloseButton = Load("Assets/Art/UIAssets/friendaddSheet/icon_close.png", FriendAddCloseButton);
            FriendAddCopyButton = Load("Assets/Art/UIAssets/friendaddSheet/button_secondary_square_9slice.png", FriendAddCopyButton);
            FriendAddShareButton = Load("Assets/Art/UIAssets/friendaddSheet/button_secondary_square_9slice.png", FriendAddShareButton);
            FriendAddRequestSendButton = Load("Assets/Art/UIAssets/friendaddSheet/button_send_request_9slice.png", FriendAddRequestSendButton);
            FriendAddRequestEnvelope = Load("Assets/Art/UIAssets/friendaddSheet/icon_friend_add.png", FriendAddRequestEnvelope);
            FriendAddRequestEnvelopeSmall = Load("Assets/Art/UIAssets/friendaddSheet/icon_request_send_envelope_small.png", FriendAddRequestEnvelopeSmall);
            FriendAddCodeDisplayPanel = Load("Assets/Art/UIAssets/friendaddSheet/panel_my_code_9slice.png", FriendAddCodeDisplayPanel);
            FriendAddCodeInputPanel = Load("Assets/Art/UIAssets/friendaddSheet/panel_friend_code_input_9slice.png", FriendAddCodeInputPanel);
            FriendAddCodeInputOuterPanel = Load("Assets/Art/UIAssets/friendaddSheet/panel_friend_code_input_outer.png", FriendAddCodeInputOuterPanel);
            FriendAddMyCodeOuterPanel = Load("Assets/Art/UIAssets/friendaddSheet/panel_my_friend_code_outer.png", FriendAddMyCodeOuterPanel);

            EnsureDiceArray(ref DiceWhite);
            EnsureDiceArray(ref DiceYellow);
            EnsureDiceArray(ref DiceBlue);
            EnsureSpriteArray(ref DiceSpinFrames, 12);
            for (var i = 0; i < 6; i++)
            {
                DiceWhite[i] = Load($"Assets/Art/UIAssets/diceOverlay/dice_face_{i + 1}.png", DiceWhite[i]);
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



        private static Sprite LoadReplacement(string path, Sprite current)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? current;
        }
        private static Sprite Load(string path, Sprite current)
        {
            return current != null ? current : AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite LoadCommanderSprite(string path)
        {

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

            Sprite largestSprite = null;
            var largestArea = 0f;
            for (var i = 0; i < assets.Length; i++)
            {
                var candidate = assets[i] as Sprite;
                if (candidate == null)
                {
                    continue;
                }

                var area = candidate.rect.width * candidate.rect.height;
                if (largestSprite == null || area > largestArea)
                {
                    largestSprite = candidate;
                    largestArea = area;
                }
            }

            return largestSprite != null ? largestSprite : AssetDatabase.LoadAssetAtPath<Sprite>(path);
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
