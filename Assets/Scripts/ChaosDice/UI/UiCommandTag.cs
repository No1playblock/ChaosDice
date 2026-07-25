using UnityEngine;

namespace ChaosDice
{
    public enum UiCommand
    {
        None = 0,

        StartRun, StartWave, RollTower, Merge, Ultimate, Retry,
        DrawStepperToggle, DrawLevelStep,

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
    }

    [DisallowMultipleComponent]
    public sealed class UiCommandTag : MonoBehaviour
    {
        public UiCommand Command;
        public int Param;
    }
}
