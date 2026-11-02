using UnityEngine;

namespace ChaosDice
{
    public enum UiCommand
    {
        None = 0,

        StartRun = 1, StartWave = 2, RollTower = 3,
        UpgradePay = 4, Ultimate = 5, Retry = 6, UpgradeCard = 7, UpgradeClose = 8,

        CommanderStep,

        RuleChoice, RuleRefresh,

        OpenGamble, DiceRoll, DiceConfirm, DiceClose, DiceRollPreview, DiceConfirmMockup,
        DiceHold,
        StakePreset,
        StakeAdjust,
        StakeMin, StakeHalf, StakeAll,

        ReturnToLobby, ShowCommanderUpgrade, ShowLeaderboard,
        LeaderboardScopeGlobal, LeaderboardScopeFriends,

        CommanderCard,
        CommanderRankUp,
        BranchUpgrade,
        DetailPassiveRankUp, DetailAbilityRankUp, DetailReset,
        TrackPassive, TrackUltimate,
        TrackResetOpen, TrackResetCancel, TrackResetConfirm,

        OpenProfile, OpenInGameProfile, CloseInGameProfile,
        ProfileTab,
        OpenFriendAdd, OpenFriendRequests,
        FriendAccept, FriendReject,

        Pause, Resume,
        SettingsOpen, SettingsBack,
        SettingsSpeed,
        SettingsMotionToggle, SettingsLogout,
        SettingsTerms, SettingsPrivacy,
        SettingsResetOpen, SettingsResetClose,

        CloseOverlay,
        HudSpeedToggle,
        UpgradeRailSlot,
        UpgradeBranchSelect,
        UpgradeSell,
        UpgradeSellCancel,

        UpgradeSellConfirm,

        // 2026-08-20 아바타 선택 시트. 씬에 정수로 직렬화되므로 반드시 맨 끝에만 추가할 것.
        OpenAvatarPicker,
        AvatarSelect,
        AvatarApply,
        CloseAvatarPicker,
        GameOverShare,
    }

    [DisallowMultipleComponent]
    public sealed class UiCommandTag : MonoBehaviour
    {
        public UiCommand Command;
        public int Param;
    }
}
