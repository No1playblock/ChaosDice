using ChaosDice.UI;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    internal sealed class LeaderboardScreen
    {
        private readonly System.Func<ChaosDiceUiSkin> skinAccessor;
        private readonly System.Func<GameObject> leaderboardPanelAccessor;
        private readonly System.Func<bool> leaderboardShowingFriendsAccessor;
        private readonly System.Action<bool> leaderboardShowingFriendsSetter;
        private readonly System.Action<string> activeLobbyScreenSetter;
        private readonly System.Func<int> socialRequestCountAccessor;
        private readonly string LobbyScreenLeaderboard;
        private readonly bool SocialFriendFeaturesEnabled;
        private readonly System.Action<GameState> applyMockupScreenRuntimeVisibility;
        private readonly System.Action showSocialFeatureNotice;
        private readonly System.Action refreshAvatarSurfaces;
        private readonly System.Action<Transform, string, float> addSizedBottomNav;

        internal LeaderboardScreen(
            System.Func<ChaosDiceUiSkin> skinAccessor,
            System.Func<GameObject> leaderboardPanelAccessor,
            System.Func<bool> leaderboardShowingFriendsAccessor,
            System.Action<bool> leaderboardShowingFriendsSetter,
            System.Action<string> activeLobbyScreenSetter,
            System.Func<int> socialRequestCountAccessor,
            string lobbyScreenLeaderboard,
            bool socialFriendFeaturesEnabled,
            System.Action<GameState> applyMockupScreenRuntimeVisibility,
            System.Action showSocialFeatureNotice,
            System.Action refreshAvatarSurfaces,
            System.Action<Transform, string, float> addSizedBottomNav)
        {
            this.skinAccessor = skinAccessor ?? throw new System.ArgumentNullException(nameof(skinAccessor));
            this.leaderboardPanelAccessor = leaderboardPanelAccessor ?? throw new System.ArgumentNullException(nameof(leaderboardPanelAccessor));
            this.leaderboardShowingFriendsAccessor = leaderboardShowingFriendsAccessor ?? throw new System.ArgumentNullException(nameof(leaderboardShowingFriendsAccessor));
            this.leaderboardShowingFriendsSetter = leaderboardShowingFriendsSetter ?? throw new System.ArgumentNullException(nameof(leaderboardShowingFriendsSetter));
            this.activeLobbyScreenSetter = activeLobbyScreenSetter ?? throw new System.ArgumentNullException(nameof(activeLobbyScreenSetter));
            this.socialRequestCountAccessor = socialRequestCountAccessor ?? throw new System.ArgumentNullException(nameof(socialRequestCountAccessor));
            LobbyScreenLeaderboard = lobbyScreenLeaderboard ?? throw new System.ArgumentNullException(nameof(lobbyScreenLeaderboard));
            SocialFriendFeaturesEnabled = socialFriendFeaturesEnabled;
            this.applyMockupScreenRuntimeVisibility = applyMockupScreenRuntimeVisibility ?? throw new System.ArgumentNullException(nameof(applyMockupScreenRuntimeVisibility));
            this.showSocialFeatureNotice = showSocialFeatureNotice ?? throw new System.ArgumentNullException(nameof(showSocialFeatureNotice));
            this.refreshAvatarSurfaces = refreshAvatarSurfaces ?? throw new System.ArgumentNullException(nameof(refreshAvatarSurfaces));
            this.addSizedBottomNav = addSizedBottomNav ?? throw new System.ArgumentNullException(nameof(addSizedBottomNav));
        }

        private ChaosDiceUiSkin skin => skinAccessor();
        private GameObject leaderboardPanel => leaderboardPanelAccessor();
        private string activeLobbyScreen { set => activeLobbyScreenSetter(value); }
        private int socialRequestCount => socialRequestCountAccessor();

        private bool leaderboardShowingFriends
        {
            get => leaderboardShowingFriendsAccessor();
            set => leaderboardShowingFriendsSetter(value);
        }

        private void ApplyMockupScreenRuntimeVisibility(GameState state) =>
            applyMockupScreenRuntimeVisibility(state);
        private void ShowSocialFeatureNotice() => showSocialFeatureNotice();
        private void RefreshAvatarSurfaces() => refreshAvatarSurfaces();
        private void AddSizedBottomNav(Transform parent, string selected, float bottom) =>
            addSizedBottomNav(parent, selected, bottom);

        private const float LeaderboardRankRowGap = 8f;
        private const string LeaderboardRankRowPrefabResourcePath = "UI/Rows/LeaderboardRankRow";
        private const float LeaderboardRankRowStep = 180f + LeaderboardRankRowGap;


        internal void ShowLeaderboardScreen()
        {
            activeLobbyScreen = LobbyScreenLeaderboard;
            RefreshAvatarSurfaces();
            RefreshLeaderboardScope();
            ApplyMockupScreenRuntimeVisibility(GameState.CommanderSelect);
        }

        internal void ShowGlobalLeaderboard()
        {
            leaderboardShowingFriends = false;
            RefreshLeaderboardScope();
        }

        internal void ShowFriendsLeaderboard()
        {
            leaderboardShowingFriends = false;
            ShowSocialFeatureNotice();
            RefreshLeaderboardScope();
        }





        internal void EnsureLeaderboardRowsVisible()
                {
            // Saved authored rows are hidden by the explicit live-UI setup tool.
            // LiveLeaderboardView owns server rows; never create sample records here.
        }



        private void EnsureLeaderboardTabsInteractable()
        {
            if (leaderboardPanel == null)
            {
                return;
            }

            var tabs = FindChild(leaderboardPanel.transform, "TabSelector");
            if (tabs == null)
            {
                return;
            }

            var tabsImage = tabs.GetComponent<Image>();
            if (tabsImage != null)
            {
                tabsImage.raycastTarget = false;
            }

            var all = FindChild(tabs.transform, "ALL");
            var friends = FindChild(tabs.transform, "FRIENDS");
            AddLeaderboardTabButton(FindFirstLabel(all), UiCommand.LeaderboardScopeGlobal);
            AddLeaderboardTabButton(FindFirstLabel(friends), UiCommand.LeaderboardScopeFriends);
        }

        private void AddLeaderboardTabButton(TextMeshProUGUI label, UiCommand command)
        {
            if (label == null)
            {
                return;
            }

            label.raycastTarget = true;
            var buttonObject = label.transform.parent != null ? label.transform.parent.gameObject : label.gameObject;
            var button = buttonObject.GetComponent<Button>();
            if (button == null)
            {
                button = buttonObject.AddComponent<Button>();
            }

            button.targetGraphic = label;
            button.transition = Selectable.Transition.None;
            SetUiCommand(buttonObject, command);
        }

        internal void RefreshLeaderboardScope()
        {
            if (leaderboardPanel == null)
            {
                return;
            }

            EnsureLeaderboardTabsInteractable();
            var tabs = FindChild(leaderboardPanel.transform, "TabSelector");
            var tabsImage = tabs != null ? tabs.GetComponent<Image>() : null;
            if (tabsImage != null)
            {
                var selectedSprite = leaderboardShowingFriends
                    ? (skin != null ? skin.LeaderboardTabFriendActive : null)
                    : (skin != null ? skin.LeaderboardTabAllActive : null);
                ApplySprite(tabsImage, selectedSprite, new Color(0.06f, 0.06f, 0.09f, 0.92f));
                tabsImage.raycastTarget = false;
            }


        }



        internal void AddLeaderboardRankRow(Transform parent, int rank, string nickname, int wave, string action, int portraitIndex, float y)
                {
                    var prefab = Resources.Load<GameObject>(LeaderboardRankRowPrefabResourcePath);
                    if (prefab == null)
                    {
                        Debug.LogError("[ChaosDiceRuntimeUI] Missing required UI row prefab at Resources/" + LeaderboardRankRowPrefabResourcePath + ".prefab", leaderboardPanel);
                        return;
                    }

                    var row = Object.Instantiate(prefab, parent, false);
                    row.name = $"Rank{rank}";
                    row.SetActive(true);
                    var rowRect = row.GetComponent<RectTransform>();
                    if (rowRect == null)
                    {
                        Debug.LogError("[ChaosDiceRuntimeUI] LeaderboardRankRow prefab is missing RectTransform.", row);
                        DestroyUiObject(row);
                        return;
                    }

                    rowRect.anchoredPosition = new Vector2(rowRect.anchoredPosition.x, y);
                    ApplyLeaderboardRankRowData(row, rank, nickname, wave, action, portraitIndex);
                }

        private void ApplyLeaderboardRankRowData(GameObject row, int rank, string nickname, int wave, string action, int portraitIndex)
        {
            if (row == null)
            {
                return;
            }

            ApplyLeaderboardRankView(row, rank);

            var portraitImageObject = FindChild(row.transform, "PortraitImage");
            var portraitImage = portraitImageObject != null ? portraitImageObject.GetComponent<Image>() : null;
            if (portraitImage != null && skin != null)
            {
                portraitImage.sprite = skin.GetCommanderPortraitSprite(portraitIndex);
                portraitImage.color = portraitImage.sprite != null ? Color.white : portraitImage.color;
                portraitImage.preserveAspect = true;
            }

            var nameText = FindFirstLabel(FindChild(row.transform, "Name"));
            if (nameText != null)
            {
                nameText.text = nickname;
            }

            var waveLabel = FindFirstLabel(FindChild(row.transform, "WaveLabel"));
            if (waveLabel != null)
            {
                waveLabel.text = "\uC6E8\uC774\uBE0C";
            }

            var waveCount = FindFirstLabel(FindChild(row.transform, "WaveCount"));
            if (waveCount != null)
            {
                waveCount.text = wave.ToString();
            }

            ApplyLeaderboardAction(row.transform, action);
        }

        private void ApplyLeaderboardRankView(GameObject row, int rank)
        {
            var badgeObject = FindChild(row.transform, "RankBadge");
            var rankObject = FindChild(row.transform, "Rank");
            if (badgeObject != null)
            {
                var badge = badgeObject.GetComponent<Image>();
                if (badge != null)
                {
                    Sprite badgeSprite = null;
                    if (skin != null)
                    {
                        if (rank == 1)
                        {
                            badgeSprite = skin.LeaderboardRank1Icon;
                        }
                        else if (rank == 2)
                        {
                            badgeSprite = skin.LeaderboardRank2Icon;
                        }
                        else if (rank == 3)
                        {
                            badgeSprite = skin.LeaderboardRank3Icon;
                        }
                    }

                    badge.sprite = badgeSprite;
                    badge.color = badge.sprite != null ? Color.white : new Color(1f, 1f, 1f, 0f);
                }

                badgeObject.SetActive(rank <= 3);
            }

            if (rank <= 3)
            {
                if (rankObject != null)
                {
                    rankObject.SetActive(false);
                }

                return;
            }

            if (rankObject == null)
            {
                var sourceRect = badgeObject != null ? badgeObject.GetComponent<RectTransform>() : null;
                var x = sourceRect != null ? sourceRect.anchoredPosition.x : -386f;
                var y = sourceRect != null ? sourceRect.anchoredPosition.y : 2f;
                var width = sourceRect != null ? sourceRect.sizeDelta.x : 88f;
                var height = sourceRect != null ? sourceRect.sizeDelta.y : 140f;
                AddPixelText(row.transform, "Rank", rank.ToString(), x, y, width, height, 54, InkText(), TextAlignmentOptions.Center);
            }
            else
            {
                rankObject.SetActive(true);
                var label = FindFirstLabel(rankObject);
                if (label != null)
                {
                    label.text = rank.ToString();
                }
            }
        }

        private void ApplyLeaderboardAction(Transform row, string action)
        {
            RemoveLeaderboardActionButton(row, "ADD FRIEND");
            RemoveLeaderboardActionButton(row, "REQUEST SENT");
            RemoveLeaderboardActionButton(row, "FRIEND STATUS");
            if (!SocialFriendFeaturesEnabled)
            {
                return;
            }

            if (string.IsNullOrEmpty(action))
            {
                return;
            }

            Sprite actionSprite = null;
            var actionName = "FRIEND STATUS";
            var actionColor = new Color(0.42f, 0.68f, 0.16f, 1f);
            var textColor = Color.white;
            if (action == "\uCE5C\uAD6C\uC694\uCCAD")
            {
                actionSprite = skin != null ? skin.LeaderboardFriendRequestButton : null;
                actionName = "ADD FRIEND";
                actionColor = OrangeButton();
            }
            else if (action == "\uC694\uCCAD\uB428")
            {
                actionSprite = skin != null ? skin.LeaderboardRequestedButton : null;
                actionName = "REQUEST SENT";
                actionColor = new Color(0.68f, 0.68f, 0.68f, 1f);
                textColor = InkText();
            }
            else
            {
                actionSprite = skin != null ? skin.LeaderboardFriendStatusButton : null;
            }

            var button = AddPixelPanel(row, actionName, 160, 0, 158, 66, actionColor, actionSprite);
            var buttonComponent = button.AddComponent<Button>();
            buttonComponent.targetGraphic = button.GetComponent<Image>();
            SetUiCommand(button, actionName == "ADD FRIEND" ? UiCommand.OpenFriendAdd : UiCommand.None);
            AddPixelText(button.transform, "Text", action, 0, 0, 142, 52, 25, textColor, TextAlignmentOptions.Center);
        }

        private void RemoveLeaderboardActionButton(Transform row, string name)
        {
            var existing = FindChild(row, name);
            if (existing != null)
            {
                DestroyUiObject(existing);
            }
        }





    

    }
}
