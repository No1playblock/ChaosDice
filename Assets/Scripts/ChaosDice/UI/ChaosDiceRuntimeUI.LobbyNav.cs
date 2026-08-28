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


        private void ApplyMockupScreenEditPreview()
        {
            activeLobbyScreen = LobbyScreenMain;
            SetVisible(commanderUpgradePanel, false);
            SetVisible(leaderboardPanel, false);
            HideMockupOverlays();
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

        private void AddLeaderboardNavButton(Transform parent, string commandName, string display, Sprite icon, Sprite tabSprite, float x, bool selected)
        {
            var tab = AddPixelPanel(parent, commandName, x, 0, 340, 160, selected ? ChaosDiceUiPalette.HighlightSelect : ChaosDiceUiPalette.PanelSunken, tabSprite);
            var button = tab.AddComponent<Button>();
            button.targetGraphic = tab.GetComponent<Image>();
            var command = commandName == "COMMANDERS" ? UiCommand.ShowCommanderUpgrade
                : commandName == "RANK" ? UiCommand.ShowLeaderboard
                : UiCommand.ReturnToLobby;
            SetUiCommand(tab, command);
            AddPixelImage(tab.transform, commandName + "Icon", icon, 0, 34, 70, 70, ChaosDiceUiPalette.Ink, true);
            AddPixelText(tab.transform, "Text", display, 0, -42, 260, 54, 30, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
        }
    }
}
