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
        private const string LobbyScreenMain = "Lobby";
        private const string LobbyScreenCommanderUpgrade = "CommanderUpgrade";
        private const string LobbyScreenLeaderboard = "Leaderboard";
        private const string LobbySelectedPointerName = "ActivePointer";

        private string activeLobbyScreen = LobbyScreenMain;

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


        private void ApplyMockupScreenRuntimeVisibility(GameState state)
        {
            if (state == GameState.CommanderSelect)
            {
                if (activeLobbyScreen == LobbyScreenLeaderboard)
                {
                    EnsureLeaderboardRowsVisible();
                }

                SetVisible(commanderPanel, activeLobbyScreen == LobbyScreenMain);
                SetVisible(commanderUpgradePanel, activeLobbyScreen == LobbyScreenCommanderUpgrade);
                SetVisible(leaderboardPanel, activeLobbyScreen == LobbyScreenLeaderboard);
                return;
            }

            SetVisible(commanderUpgradePanel, false);
            SetVisible(leaderboardPanel, false);
        }

        private void ReturnToLobby()
        {
            HideMockupOverlays();
            activeLobbyScreen = LobbyScreenMain;
            if (manager != null)
            {
                GameLoopRequestBus.RequestEnterCommanderSelect();
            }

            // Navigation must close GameOver immediately instead of waiting for
            // the end-of-frame snapshot refresh.
            RefreshAreas(UiRefreshArea.All);
        }

        private void ShowGameOverLeaderboard()
        {
            if (manager == null || manager.State != GameState.GameOver) return;
            HideMockupOverlays();
            GameLoopRequestBus.RequestEnterCommanderSelect();
            ShowLeaderboardScreen();
            RefreshAreas(UiRefreshArea.All);
        }

        private void ShareGameOverResult()
        {
            if (manager == null || manager.State != GameState.GameOver || manager.Score == null)
            {
                Debug.LogError("[ChaosDiceRuntimeUI] GameOver share result is unavailable.", this);
                return;
            }

            var result = "캣시노 디펜스 · " + manager.Score.WavesSurvived + "웨이브 생존!";
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                using (var intent = new AndroidJavaObject("android.content.Intent", intentClass.GetStatic<string>("ACTION_SEND")))
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    intent.Call<AndroidJavaObject>("setType", "text/plain");
                    intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), result);
                    using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, ""))
                        activity.Call("startActivity", chooser);
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[ChaosDiceRuntimeUI] GameOver share sheet could not open: " + exception.Message);
            }
#else
            GUIUtility.systemCopyBuffer = result;
#endif
        }

        private void RestartFromUi()
        {
            if (!ChuruWallet.TrySpendRunCost())
            {
                churuScreen?.ShowChuruNapPopover();
                return;
            }

            pendingRefreshAreas |= UiRefreshArea.LobbyCurrency | UiRefreshArea.Buttons;
            HideMockupOverlays();
            if (manager != null)
            {
                GameLoopRequestBus.RequestRestartRun();
            }
        }

        private bool TryCloneMainLobbyTopResourceBar(Transform commanderUpgradeRoot)
        {
            var root = commanderUpgradeRoot != null ? commanderUpgradeRoot.parent : null;
            var mainLobby = FindChild(root, "MainLobby");
            var sourceTopBar = FindChild(mainLobby != null ? mainLobby.transform : null, "TopResourceBar");
            if (sourceTopBar == null)
            {
                return false;
            }

            var clone = Instantiate(sourceTopBar, commanderUpgradeRoot, false);
            clone.name = "TopResourceBar";
            clone.transform.SetSiblingIndex(0);
            return true;
        }

    }
}
