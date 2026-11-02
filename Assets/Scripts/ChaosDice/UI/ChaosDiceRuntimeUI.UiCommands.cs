using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;
using static ChaosDice.RuntimeUiDomainQueries;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        /// <summary>비활성 버튼 서브트리의 불투명도. 배경만 흐려지고 글자·아이콘이 남는 것을 막는다.</summary>
        private const float DISABLED_BUTTON_ALPHA = 0.5f;

        private readonly List<Button>[] buttonsByCommand = new List<Button>[Enum.GetValues(typeof(UiCommand)).Length];

        internal static int GetUiTapVariant(UiCommand command)
        {
            switch (command)
            {
                case UiCommand.OpenGamble:
                case UiCommand.ShowCommanderUpgrade:
                case UiCommand.ShowLeaderboard:
                case UiCommand.CommanderCard:
                case UiCommand.OpenProfile:
                case UiCommand.OpenInGameProfile:
                case UiCommand.OpenFriendAdd:
                case UiCommand.OpenFriendRequests:
                case UiCommand.Pause:
                case UiCommand.SettingsOpen:
                case UiCommand.SettingsResetOpen:
                case UiCommand.TrackResetOpen:
                    return 1;

                case UiCommand.UpgradeClose:
                case UiCommand.DiceClose:
                case UiCommand.CloseInGameProfile:
                case UiCommand.Resume:
                case UiCommand.SettingsBack:
                case UiCommand.SettingsResetClose:
                case UiCommand.CloseOverlay:
                case UiCommand.TrackResetCancel:
                    return 2;

                case UiCommand.ReturnToLobby:
                case UiCommand.LeaderboardScopeGlobal:
                case UiCommand.LeaderboardScopeFriends:
                case UiCommand.ProfileTab:
                case UiCommand.TrackPassive:
                case UiCommand.TrackUltimate:
                    return 3;

                case UiCommand.DiceHold:
                case UiCommand.HudSpeedToggle:
                case UiCommand.SettingsSpeed:
                case UiCommand.SettingsMotionToggle:
                case UiCommand.UpgradeBranchSelect:
                    return 4;

                default:
                    return 0;
            }
        }


        private void ClearButtonCommandCache()
        {
            for (var i = 0; i < buttonsByCommand.Length; i++)
            {
                var list = buttonsByCommand[i];
                if (list != null)
                {
                    list.Clear();
                }
            }
        }

        private void CacheButtonCommand(UiCommand command, Button button)
        {
            if (button == null || command == UiCommand.None)
            {
                return;
            }

            var index = (int)command;
            if (index <= 0 || index >= buttonsByCommand.Length)
            {
                return;
            }

            var list = buttonsByCommand[index];
            if (list == null)
            {
                list = new List<Button>(command == UiCommand.StakePreset ? 3 : command == UiCommand.StakeAdjust ? 2 : 1);
                buttonsByCommand[index] = list;
            }

            list.Add(button);
        }

        private void SetButtonInteractable(UiCommand command, bool interactable)
        {
            var index = (int)command;
            if (index <= 0 || index >= buttonsByCommand.Length)
            {
                return;
            }

            var list = buttonsByCommand[index];
            if (list == null)
            {
                return;
            }

            for (var i = 0; i < list.Count; i++)
            {
                var button = list[i];
                if (button == null)
                {
                    continue;
                }

                button.interactable = interactable;
                ApplyDisabledFade(button, interactable);
            }
        }

        /// <summary>버튼 서브트리 전체를 흐린다.
        /// Unity의 ColorTint는 targetGraphic 하나만 틴트하므로 자식 아이콘·라벨이 선명하게 남는다.</summary>
        private static void ApplyDisabledFade(Button button, bool interactable)
        {
            var group = button.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = button.gameObject.AddComponent<CanvasGroup>();
            }

            group.alpha = interactable ? 1f : DISABLED_BUTTON_ALPHA;
        }

        private void BindCommand(Button button, UiCommand command, int param)
        {
            switch (command)
            {
                case UiCommand.None:
                    break;
                case UiCommand.StartRun:
                    button.onClick.AddListener(StartSelectedCommanderRun);
                    break;
                case UiCommand.StartWave:
                    button.onClick.AddListener(() =>
                    {
                        if (manager.State == GameState.PrepPhase)
                        {
                            GameLoopRequestBus.RequestStartWave();
                        }
                    });
                    break;
                case UiCommand.RollTower:
                    button.onClick.AddListener(GameLoopRequestBus.RequestRollTower);
                    break;
                case UiCommand.UpgradePay:
                    // Retired overlay payment command. Serialized enum ID stays stable.
                    break;
                case UiCommand.UpgradeCard:
                case UiCommand.UpgradeBranchSelect:
                    button.onClick.AddListener(() => GameLoopRequestBus.RequestUpgradeCard(param));
                    break;
                case UiCommand.UpgradeClose:
                    button.onClick.AddListener(GameLoopRequestBus.RequestUpgradeClose);
                    break;
                case UiCommand.UpgradeSell:
                    button.onClick.AddListener(GameLoopRequestBus.RequestUpgradeSell);
                    break;
                case UiCommand.UpgradeSellCancel:
                    button.onClick.AddListener(GameLoopRequestBus.RequestUpgradeSellCancel);
                    break;
                case UiCommand.UpgradeSellConfirm:
                    button.onClick.AddListener(() =>
                    {
                        if (!button.interactable) return;
                        button.interactable = false;
                        GameLoopRequestBus.RequestUpgradeSellConfirm();
                    });
                    break;
                case UiCommand.UpgradeRailSlot:
                    button.onClick.AddListener(() => GameLoopRequestBus.RequestUpgrade(param));
                    break;
                case UiCommand.Ultimate:
                    button.onClick.AddListener(GameLoopRequestBus.RequestUltimate);
                    break;
                case UiCommand.Retry:
                    button.onClick.AddListener(RestartFromUi);
                    break;
                case UiCommand.CommanderStep:
                    button.onClick.AddListener(() => ChangeCommander(param));
                    break;
                case UiCommand.RuleChoice:
                    button.onClick.AddListener(() => GameLoopRequestBus.RequestRuleChoice(param));
                    break;
                case UiCommand.RuleRefresh:
                    button.onClick.AddListener(() => RefreshRuleChoice(param));
                    break;
                case UiCommand.OpenGamble:
                    button.onClick.AddListener(OpenDiceOverlay);
                    break;
                case UiCommand.DiceRoll:
                    button.onClick.AddListener(RollDiceOverlay);
                    break;
                case UiCommand.DiceConfirm:
                    button.onClick.AddListener(ConfirmDiceOverlay);
                    break;
                case UiCommand.DiceClose:
                    button.onClick.AddListener(CloseDiceOverlay);
                    break;
                case UiCommand.DiceRollPreview:
                    button.onClick.AddListener(RollDicePreview);
                    break;
                case UiCommand.DiceConfirmMockup:
                    button.onClick.AddListener(ConfirmMockupDiceOverlay);
                    break;
                case UiCommand.DiceHold:
                    button.onClick.AddListener(() => ToggleOverlayDie(param));
                    break;
                case UiCommand.StakePreset:
                    button.onClick.AddListener(() => SelectDiceStakePreset(param));
                    break;
                case UiCommand.StakeAdjust:
                    button.onClick.AddListener(() => AdjustDiceStake(param));
                    break;
                case UiCommand.StakeMin:
                    button.onClick.AddListener(() => SelectDiceStake(20));
                    break;
                case UiCommand.StakeHalf:
                    button.onClick.AddListener(() => SelectDiceStake(GetAvailableGold(manager) / 2));
                    break;
                case UiCommand.StakeAll:
                    button.onClick.AddListener(() => SelectDiceStake(GetAvailableGold(manager)));
                    break;
                case UiCommand.ReturnToLobby:
                    button.onClick.AddListener(ReturnToLobby);
                    break;
                case UiCommand.ShowCommanderUpgrade:
                    button.onClick.AddListener(ShowCommanderUpgradeScreen);
                    break;
                case UiCommand.ShowLeaderboard:
                    button.onClick.AddListener(IsChildOf(button.transform, gameOverPanel != null ? gameOverPanel.transform : null)
                        ? (UnityEngine.Events.UnityAction)ShowGameOverLeaderboard
                        : ShowLeaderboardScreen);
                    break;
                case UiCommand.GameOverShare:
                    button.onClick.AddListener(ShareGameOverResult);
                    break;
                case UiCommand.LeaderboardScopeGlobal:
                    button.onClick.AddListener(ShowGlobalLeaderboard);
                    break;
                case UiCommand.LeaderboardScopeFriends:
                    button.onClick.AddListener(ShowFriendsLeaderboard);
                    break;
                case UiCommand.CommanderCard:
                    button.onClick.AddListener(() => OpenCommanderDetailUpgrade(param));
                    break;
                case UiCommand.CommanderRankUp:
                    button.onClick.AddListener(UpgradeCurrentCommander);
                    break;
                case UiCommand.BranchUpgrade:
                    button.onClick.AddListener(() => UpgradeCommanderDetailBranchV2(param));
                    break;
                case UiCommand.DetailPassiveRankUp:
                    button.onClick.AddListener(() => UpgradeCommanderDetailBranch(CommanderUpgradeBranchId, CommanderUpgradeSilverBellCost));
                    break;
                case UiCommand.DetailAbilityRankUp:
                    button.onClick.AddListener(() => UpgradeCommanderDetailBranch(CommanderUpgradeAbilityBranchId, CommanderUpgradeAbilitySilverBellCost));
                    break;
                case UiCommand.DetailReset:
                    button.onClick.AddListener(ResetCommanderDetailUpgrade);
                    break;
                case UiCommand.TrackPassive:
                    button.onClick.AddListener(() => SetCommanderDetailTrack(false));
                    break;
                case UiCommand.TrackUltimate:
                    button.onClick.AddListener(() => SetCommanderDetailTrack(true));
                    break;
                case UiCommand.TrackResetOpen:
                    button.onClick.AddListener(OpenCommanderTrackResetConfirmation);
                    break;
                case UiCommand.TrackResetCancel:
                    button.onClick.AddListener(CloseCommanderTrackResetConfirmation);
                    break;
                case UiCommand.TrackResetConfirm:
                    button.onClick.AddListener(ResetCommanderDetailTrackV2);
                    break;
                case UiCommand.OpenProfile:
                    button.onClick.AddListener(() =>
                    {
                        RefreshProfileOverlay();
                        SetVisible(profileOverlayPanel, true);
                    });
                    break;
                case UiCommand.OpenInGameProfile:
                    button.onClick.AddListener(OpenInGameProfileOverlay);
                    break;
                case UiCommand.CloseInGameProfile:
                    button.onClick.AddListener(CloseInGameProfileOverlay);
                    break;
                case UiCommand.ProfileTab:
                    button.onClick.AddListener(() => SetInGameProfileTab(param));
                    break;
                case UiCommand.OpenAvatarPicker:
                    button.onClick.AddListener(OpenAvatarPicker);
                    break;
                case UiCommand.AvatarSelect:
                    button.onClick.AddListener(() => SelectAvatarCell(param));
                    break;
                case UiCommand.AvatarApply:
                    button.onClick.AddListener(ApplyAvatarSelection);
                    break;
                case UiCommand.CloseAvatarPicker:
                    button.onClick.AddListener(CloseAvatarPicker);
                    break;
                case UiCommand.OpenFriendAdd:
                    button.onClick.AddListener(() => SetVisible(friendAddPanel, true));
                    break;
                case UiCommand.OpenFriendRequests:
                    button.onClick.AddListener(() =>
                    {
                        RefreshFriendRequestInbox();
                        SetVisible(friendRequestPanel, true);
                        BindButtonActions();
                    });
                    break;
                case UiCommand.FriendAccept:
                case UiCommand.FriendReject:
                    button.onClick.AddListener(() => RespondFriendRequest(param));
                    break;
                case UiCommand.Pause:
                    button.onClick.AddListener(OpenPauseOverlay);
                    break;
                case UiCommand.Resume:
                    button.onClick.AddListener(ResumeFromPauseOverlay);
                    break;
                case UiCommand.HudSpeedToggle:
                    button.onClick.AddListener(() => settingsScreen.SetSettingsGameSpeed(settingsScreen.CurrentGameSpeed() >= 2 ? 1 : 2));
                    break;
                case UiCommand.SettingsOpen:
                    button.onClick.AddListener(() =>
                    {
                        settingsScreen.OpenSettingsOverlay(IsChildOf(button.transform, pauseOverlayPanel != null ? pauseOverlayPanel.transform : null));
                        RefreshAvatarSurfaces();
                    });
                    break;
                case UiCommand.SettingsBack:
                    button.onClick.AddListener(settingsScreen.CloseSettingsOverlay);
                    break;
                case UiCommand.SettingsSpeed:
                    button.onClick.AddListener(() => settingsScreen.SetSettingsGameSpeed(param));
                    break;
                case UiCommand.SettingsMotionToggle:
                    button.onClick.AddListener(settingsScreen.ToggleSettingsReducedMotion);
                    break;
                case UiCommand.SettingsLogout:
                    button.onClick.AddListener(settingsScreen.LogoutFromSettings);
                    break;
                case UiCommand.SettingsTerms:
                    button.onClick.AddListener(() => Debug.LogWarning("SettingsOverlay: \uC11C\uBE44\uC2A4 \uC774\uC6A9\uC57D\uAD00 URL\uC774 \uC544\uC9C1 \uC124\uC815\uB418\uC9C0 \uC54A\uC558\uC2B5\uB2C8\uB2E4."));
                    break;
                case UiCommand.SettingsPrivacy:
                    button.onClick.AddListener(() => Debug.LogWarning("SettingsOverlay: \uAC1C\uC778\uC815\uBCF4 \uCC98\uB9AC\uBC29\uCE68 URL\uC774 \uC544\uC9C1 \uC124\uC815\uB418\uC9C0 \uC54A\uC558\uC2B5\uB2C8\uB2E4."));
                    break;
                case UiCommand.SettingsResetOpen:
                    button.onClick.AddListener(settingsScreen.OpenSettingsResetConfirmation);
                    break;
                case UiCommand.SettingsResetClose:
                    button.onClick.AddListener(settingsScreen.CloseSettingsResetConfirmation);
                    break;
                case UiCommand.CloseOverlay:
                    button.onClick.AddListener(HideMockupOverlays);
                    break;
                default:
                    Debug.LogWarning("Unhandled UiCommand: " + command);
                    break;
            }
        }
    }
}
