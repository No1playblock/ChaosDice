using System;
using System.Collections.Generic;
using ChaosDice;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Editor
{
    public static class UiCommandTagBackfill
    {
        // One-time migration only. Do not rerun after the first successful scene save.
        [MenuItem("Chaos Dice/One-Time/Backfill UiCommandTags")]
        public static void RunOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("UiCommandTagBackfill: Edit Mode에서만 실행할 수 있습니다.");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("UiCommandTagBackfill: 활성 씬을 찾을 수 없습니다.");
                return;
            }

            var buttons = CollectSceneButtons(scene);
            var missingCount = 0;
            for (var i = 0; i < buttons.Count; i++)
            {
                if (buttons[i].GetComponent<UiCommandTag>() == null)
                {
                    missingCount++;
                }
            }

            if (missingCount == 0)
            {
                Debug.LogWarning("UiCommandTagBackfill: 모든 버튼에 이미 태그가 있습니다. 이 마이그레이션은 다시 실행하지 마세요.");
                return;
            }

            Undo.SetCurrentGroupName("Backfill UiCommandTags");
            var undoGroup = Undo.GetCurrentGroup();
            var unmapped = new List<string>();
            var added = 0;
            for (var i = 0; i < buttons.Count; i++)
            {
                var button = buttons[i];
                var tag = button.GetComponent<UiCommandTag>();
                if (tag != null)
                {
                    continue;
                }

                int param;
                var command = ResolveCommand(button, out param);
                if (command == UiCommand.None)
                {
                    unmapped.Add(GetPath(button.transform));
                }

                tag = Undo.AddComponent<UiCommandTag>(button.gameObject);
                tag.Command = command;
                tag.Param = param;
                EditorUtility.SetDirty(tag);
                added++;
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError("UiCommandTagBackfill: 씬 저장에 실패했습니다.");
                return;
            }

            Debug.Log($"UiCommandTagBackfill: 누락 {added}개를 추가해 전체 {buttons.Count}개 버튼을 태그했습니다. None={unmapped.Count}. 다시 실행하지 마세요.\n" + string.Join("\n", unmapped));
        }

        private static List<Button> CollectSceneButtons(UnityEngine.SceneManagement.Scene scene)
        {
            var result = new List<Button>(128);
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                result.AddRange(roots[i].GetComponentsInChildren<Button>(true));
            }

            return result;
        }

        private static UiCommand ResolveCommand(Button button, out int param)
        {
            param = 0;
            var objectName = button.gameObject.name;
            switch (objectName)
            {
                case "<": param = -1; return UiCommand.CommanderStep;
                case ">": param = 1; return UiCommand.CommanderStep;
                case "START RUN": case "PLAY": return UiCommand.StartRun;
                case "START WAVE": return UiCommand.StartWave;
                case "ROLL TOWER": return UiCommand.RollTower;
                case "MERGE": return UiCommand.Merge;
                case "ULTIMATE": return UiCommand.Ultimate;
                case "RETRY": return UiCommand.Retry;
                case "DRAW_STEPPER_TOGGLE": case "PopOverBtn": return UiCommand.DrawStepperToggle;
                case "DRAW_LEVEL_MINUS": param = -1; return UiCommand.DrawLevelStep;
                case "DRAW_LEVEL_PLUS": param = 1; return UiCommand.DrawLevelStep;
                case "GAMBLE 40": return UiCommand.OpenGamble;
                case "DICE_ROLL": return UiCommand.DiceRoll;
                case "DICE_CONFIRM": return UiCommand.DiceConfirm;
                case "DICE_CLOSE": return UiCommand.DiceClose;
                case "DICE_STAKE_MINUS": param = -10; return UiCommand.StakeAdjust;
                case "DICE_STAKE_PLUS": param = 10; return UiCommand.StakeAdjust;
                case "MIN": return UiCommand.StakeMin;
                case "HALF": return UiCommand.StakeHalf;
                case "ALLIN": return UiCommand.StakeAll;
                case "ROLL": return UiCommand.DiceRollPreview;
                case "ROLL CONFIRM": return UiCommand.DiceConfirmMockup;
                case "COMMANDERS": return UiCommand.ShowCommanderUpgrade;
                case "LEADERBOARD": case "RANK": return UiCommand.ShowLeaderboard;
                case "ALL": return UiCommand.LeaderboardScopeGlobal;
                case "FRIENDS": return UiCommand.LeaderboardScopeFriends;
                case "LOBBY": case "HOME": case "MAIN": return UiCommand.ReturnToLobby;
                case "PROFILE": return UiCommand.OpenProfile;
                case "INGAME PROFILE": case "PortraitBorder": return UiCommand.OpenInGameProfile;
                case "RUN INFO CLOSE": case "RUN INFO DIM": return UiCommand.CloseInGameProfile;
                case "RUN INFO AUGMENT": param = 0; return UiCommand.ProfileTab;
                case "RUN INFO COMMANDER": param = 1; return UiCommand.ProfileTab;
                case "RUN INFO HANDS": param = 2; return UiCommand.ProfileTab;
                case "ADD FRIEND": return UiCommand.OpenFriendAdd;
                case "REQUESTS": return UiCommand.OpenFriendRequests;
                case "PAUSE": return UiCommand.Pause;
                case "RESUME": return UiCommand.Resume;
                case "RANK UP": return UiCommand.CommanderRankUp;
                case "DETAIL PASSIVE RANK UP": return UiCommand.DetailPassiveRankUp;
                case "DETAIL ABILITY RANK UP": return UiCommand.DetailAbilityRankUp;
                case "DETAIL RESET": return UiCommand.DetailReset;
                case "PASSIVE TAB": return UiCommand.TrackPassive;
                case "ULTIMATE TAB": return UiCommand.TrackUltimate;
                case "TRACK RESET": return UiCommand.TrackResetOpen;
                case "CANCEL": return UiCommand.TrackResetCancel;
                case "CONFIRM": return UiCommand.TrackResetConfirm;
                case "SETTINGS": return UiCommand.SettingsOpen;
                case "SETTINGS_BACK": return UiCommand.SettingsBack;
                case "SETTINGS_SPEED_1": param = 1; return UiCommand.SettingsSpeed;
                case "SETTINGS_SPEED_2": param = 2; return UiCommand.SettingsSpeed;
                case "SETTINGS_MOTION_TOGGLE": return UiCommand.SettingsMotionToggle;
                case "SETTINGS_LOGOUT": return UiCommand.SettingsLogout;
                case "SETTINGS_TERMS": return UiCommand.SettingsTerms;
                case "SETTINGS_PRIVACY": return UiCommand.SettingsPrivacy;
                case "SETTINGS_RESET": return UiCommand.SettingsResetOpen;
                case "SETTINGS_RESET_CANCEL": case "SETTINGS_RESET_CONFIRM": return UiCommand.SettingsResetClose;
                case "CLOSE": case "SEND REQUEST": case "COPY": case "SHARE": case "OPTIONS": return UiCommand.CloseOverlay;
                case "UPGRADE": param = ResolveBranchIndex(button.transform.parent); return UiCommand.BranchUpgrade;
                case "ACCEPT": param = ResolveFriendRequestIndex(button.transform); return UiCommand.FriendAccept;
                case "REJECT": param = ResolveFriendRequestIndex(button.transform); return UiCommand.FriendReject;
                case "Button": return HasAncestor(button.transform, "PopOverImage") ? UiCommand.DrawStepperToggle : UiCommand.None;
            }

            if (objectName.StartsWith("DICE_PRESET_", StringComparison.Ordinal))
            {
                param = ParseTrailingIndex(objectName);
                return UiCommand.StakePreset;
            }

            if (objectName.StartsWith("DICE_", StringComparison.Ordinal) && objectName.Length == 6)
            {
                param = ParseTrailingIndex(objectName);
                return UiCommand.DiceHold;
            }

            if (objectName.StartsWith("RuleCard_", StringComparison.Ordinal))
            {
                param = ParseTrailingIndex(objectName);
                return UiCommand.RuleChoice;
            }

            if (objectName.StartsWith("RuleRefresh_", StringComparison.Ordinal))
            {
                param = ParseTrailingIndex(objectName);
                return UiCommand.RuleRefresh;
            }

            if (objectName.StartsWith("CommanderCard_", StringComparison.Ordinal))
            {
                param = ResolveCommanderCardIndex(button.transform);
                return UiCommand.CommanderCard;
            }

            return UiCommand.None;
        }

        private static int ResolveBranchIndex(Transform parent)
        {
            if (parent == null) return 0;
            if (parent.name == "BranchCardB") return 1;
            if (parent.name == "BranchCardC") return 2;
            return 0;
        }

        private static int ResolveFriendRequestIndex(Transform button)
        {
            var row = button != null ? button.parent : null;
            if (row == null || row.name == "RequestRowTemplate") return -1;
            var parent = row.parent;
            if (parent == null) return 0;
            var requestIndex = 0;
            for (var i = 0; i < parent.childCount; i++)
            {
                var sibling = parent.GetChild(i);
                if (sibling == row) return requestIndex;
                if (sibling.GetComponentInChildren<Button>(true) != null) requestIndex++;
            }

            return 0;
        }

        private static int ResolveCommanderCardIndex(Transform card)
        {
            if (card == null || card.parent == null) return 0;
            var index = 0;
            for (var i = 0; i < card.parent.childCount; i++)
            {
                var sibling = card.parent.GetChild(i);
                if (sibling == card) return index;
                if (sibling.name.StartsWith("CommanderCard_", StringComparison.Ordinal)) index++;
            }

            return 0;
        }

        private static int ParseTrailingIndex(string value)
        {
            var underscore = value.LastIndexOf('_');
            int result;
            return underscore >= 0 && int.TryParse(value.Substring(underscore + 1), out result) ? result : 0;
        }

        private static bool HasAncestor(Transform transform, string ancestorName)
        {
            var current = transform;
            while (current != null)
            {
                if (current.name == ancestorName) return true;
                current = current.parent;
            }

            return false;
        }

        private static string GetPath(Transform transform)
        {
            var path = transform != null ? transform.name : "<null>";
            var parent = transform != null ? transform.parent : null;
            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }

            return path;
        }
    }
}
