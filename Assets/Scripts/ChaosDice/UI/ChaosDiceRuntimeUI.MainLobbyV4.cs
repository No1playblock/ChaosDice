using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private void AddMainLobbyV4Profile(Transform lobby)
                {
                    if (lobby == null || FindChild(lobby, "LobbyProfile") != null)
                    {
                        return;
                    }

                    var profile = AddPixelPanel(lobby, "LobbyProfile", 0, 0, 300, 88, new Color(0f, 0f, 0f, 0f), null);
                    var profileRect = profile.GetComponent<RectTransform>();
                    profileRect.anchorMin = new Vector2(0f, 1f);
                    profileRect.anchorMax = new Vector2(0f, 1f);
                    profileRect.pivot = new Vector2(0f, 1f);
                    profileRect.anchoredPosition = new Vector2(24f, -16f);
                    profileRect.sizeDelta = new Vector2(300f, 88f);

                    AddPixelImage(profile.transform, "ProfilePortrait", skin != null ? skin.GetAvatarSprite(AvatarCatalog.DefaultAvatarId) : null, -106, 0, 92, 92, Color.white, true);
                    AddPixelImage(profile.transform, "ProfilePortraitBorder", skin != null ? skin.MainLobbyV4PortraitBorder : null, -106, 0, 112, 113, Color.white, true);
                    var name = AddPixelText(profile.transform, "ProfileName", "\uB0E5\uC774\uB300\uC7A5", 22, 0, 200, 44, 30, InkText(), TextAlignmentOptions.Left);
                    name.fontStyle = FontStyles.Bold;
                    name.overflowMode = TextOverflowModes.Ellipsis;
                    MakePixelButton(profile.transform, "PROFILE", string.Empty, 0, 0, 300, 88, new Color(1f, 1f, 1f, 0f), 1, null, UiCommand.OpenProfile);
                    EnsureLobbyNotificationBadgeVisualV2(lobby);
                }

        private void AddMainLobbyV4BottomNav(Transform parent, string selected, float bottom)
        {
            var nav = AddPixelPanel(parent, "NavBottomBar", 0, 0, 1040, 250, Color.white, skin != null ? skin.MainLobbyV4NavBackground : null);
            PlaceAnchored(nav.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0, bottom, 1040, 250);

            const float leftTabX = -338.26f;
            const float rightTabX = 339.05f;
            var selectedX = selected == LobbyScreenCommanderUpgrade ? leftTabX : selected == LobbyScreenLeaderboard ? rightTabX : 0f;
            var selectedTab = AddPixelPanel(nav.transform, "SelectedTab", selectedX, 0, 338, 230, Color.white, skin != null ? skin.MainLobbyV4NavSelectedTab : null);
            AddPixelText(selectedTab.transform, LobbySelectedPointerName, "▲", 0, 126, 56, 42, 38,
                ChaosDiceUiPalette.HighlightSelect, TextAlignmentOptions.Center).raycastTarget = false;
            AddMainLobbyV4NavTab(nav.transform, "COMMANDERS", "\uCEE4\uB9E8\uB354 \uAC15\uD654", skin != null ? skin.MainLobbyV4CommanderIcon : null, leftTabX, selected == LobbyScreenCommanderUpgrade);
            AddMainLobbyV4NavTab(nav.transform, "LOBBY", "\uBA54\uC778 \uB85C\uBE44", skin != null ? skin.MainLobbyV4LobbyIcon : null, 0f, selected == LobbyScreenMain);
            AddMainLobbyV4NavTab(nav.transform, "RANK", "\uC21C\uC704", skin != null ? skin.MainLobbyV4LeaderboardIcon : null, rightTabX, selected == LobbyScreenLeaderboard);
        }

        private void AddMainLobbyV4NavTab(Transform parent, string commandName, string display, Sprite icon, float x, bool selected)
        {
            var tab = AddPixelPanel(
                parent,
                commandName,
                x,
                0,
                338,
                230,
                selected ? new Color(0f, 0f, 0f, 0f) : Color.white,
                selected || skin == null ? null : skin.MainLobbyV4NavInactiveTab);
            var button = tab.AddComponent<Button>();
            button.targetGraphic = tab.GetComponent<Image>();
            var command = commandName == "COMMANDERS" ? UiCommand.ShowCommanderUpgrade
                : commandName == "RANK" ? UiCommand.ShowLeaderboard
                : UiCommand.ReturnToLobby;
            SetUiCommand(tab, command);
            AddPixelImage(tab.transform, commandName + "Icon", icon, 0, 36, 100, 100, Color.white, true);
            var text = AddPixelText(tab.transform, "Text", display, 0, -62.6f, 300, 58, 32, InkText(), TextAlignmentOptions.Center);
            text.enableAutoSizing = true;
            text.fontSizeMin = 22;
            text.fontSizeMax = 32;
        }
    }
}
