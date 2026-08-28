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

        internal GameObject CreateLeaderboardMockup(Transform parent)
        {
            var panel = CreatePanel("Leaderboard", parent, new Color(0f, 0f, 0f, 0f));
            Stretch(panel.GetComponent<RectTransform>());
            ApplySprite(panel.GetComponent<Image>(), skin != null ? skin.MainBackground : null, new Color(0.05f, 0.04f, 0.10f, 1f));
            AddPixelPanel(panel.transform, "LeaderboardBackdropDim", 0, 0, 1080, 1920, ChaosDiceUiPalette.Scrim, null);
            AddLeaderboardTopActions(panel.transform);

            var title = AddPixelPanel(panel.transform, "LeaderboardTitleGroup", 0, 805, 560, 132, new Color(0f, 0f, 0f, 0f), null);
            AddPixelImage(title.transform, "PawLeft", skin != null ? skin.LeaderboardPawTitleIcon : null, -186, 3, 62, 62, ChaosDiceUiPalette.FrameWood, true);
            AddPixelText(title.transform, "LeaderboardTitle", "순위", 0, 0, 270, 116, 64, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelImage(title.transform, "PawRight", skin != null ? skin.LeaderboardPawTitleIcon : null, 186, 3, 62, 62, ChaosDiceUiPalette.FrameWood, true);

            AddLeaderboardTabs(panel.transform);

            var list = CreateLeaderboardScrollContent(panel.transform).gameObject;
            const float firstRankY = 356f;
            AddLeaderboardRankRow(list.transform, 1, "nicknameA", 28, string.Empty, 0, firstRankY);
            AddLeaderboardRankRow(list.transform, 2, "nicknameB", 26, "친구요청", 1, firstRankY - LeaderboardRankRowStep);
            AddLeaderboardRankRow(list.transform, 3, "nicknameC", 24, "요청됨", 2, firstRankY - LeaderboardRankRowStep * 2f);
            AddLeaderboardRankRow(list.transform, 4, "nicknameD", 22, "친구", 3, firstRankY - LeaderboardRankRowStep * 3f);
            AddLeaderboardRankRow(list.transform, 5, "nicknameE", 21, string.Empty, 4, firstRankY - LeaderboardRankRowStep * 4f);

            AddPixelText(panel.transform, "PageDots", "....", 0, -386, 170, 36, 28, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
            AddLeaderboardMyRankRow(panel.transform);
            AddPixelText(panel.transform, "RankRule", "순위는 버틴 최고 웨이브 기준입니다.", 0, -700, 720, 52, 25, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
            AddPixelImage(panel.transform, "RankRulePawLeft", skin != null ? skin.LeaderboardPawTitleIcon : null, -314, -700, 30, 30, ChaosDiceUiPalette.Ink, true);
            AddPixelImage(panel.transform, "RankRulePawRight", skin != null ? skin.LeaderboardPawTitleIcon : null, 314, -700, 30, 30, ChaosDiceUiPalette.Ink, true);
            AddSizedBottomNav(panel.transform, LobbyScreenLeaderboard, 23);
            return panel;
        }

        private void AddLeaderboardTopActions(Transform parent)
        {
            var addButton = AddPixelPanel(parent, "ADD FRIEND", -470, 802, 112, 112, ChaosDiceUiPalette.BtnDisabled, skin != null ? skin.LeaderboardFriendAddButton : null);
            var add = addButton.AddComponent<Button>();
            add.targetGraphic = addButton.GetComponent<Image>();
            add.interactable = false;
            SetUiCommand(addButton, UiCommand.OpenFriendAdd);
            AddPixelImage(addButton.transform, "Icon", skin != null ? skin.LeaderboardAddFriendIcon : null, 0, 0, 64, 64, ChaosDiceUiPalette.TextDisabled, true);

            var requests = AddPixelPanel(parent, "REQUESTS", 355, 806, 260, 104, ChaosDiceUiPalette.BtnDisabled, skin != null ? skin.LeaderboardRequestInboxPanel : null);
            var requestButton = requests.AddComponent<Button>();
            requestButton.targetGraphic = requests.GetComponent<Image>();
            requestButton.interactable = false;
            SetUiCommand(requests, UiCommand.OpenFriendRequests);
            AddPixelImage(requests.transform, "EnvelopeIcon", skin != null ? skin.LeaderboardMessageEnvelope : null, -77, 2, 64, 48, Color.white, true);
            AddPixelText(requests.transform, "Text", "요청함", 38, 0, 126, 66, 32, ChaosDiceUiPalette.TextDisabled, TextAlignmentOptions.Center);
            var requestBadge = AddPixelImage(requests.transform, "Badge", skin != null ? skin.LeaderboardRequestBadgeRed : null, 110, 50, 58, 58, ChaosDiceUiPalette.NotifyBadge, true);
            requestBadge.gameObject.SetActive(false);
            var requestBadgeCount = AddPixelText(requests.transform, "BadgeCount", socialRequestCount.ToString(), 110, 50, 42, 42, 29, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
            requestBadgeCount.gameObject.SetActive(false);
        }

        internal void EnsureLeaderboardRowsVisible()
                {
                    if (leaderboardPanel == null)
                    {
                        return;
                    }

                    var list = FindChild(leaderboardPanel.transform, "LeaderboardList");
                    var viewport = FindChild(list != null ? list.transform : null, "Viewport");
                    var content = FindChild(viewport != null ? viewport.transform : null, "Content");
                    if (list == null || viewport == null || content == null)
                    {
                        return;
                    }

                    var scrollRect = list.GetComponent<ScrollRect>();
                    if (scrollRect != null)
                    {
                        scrollRect.viewport = viewport.GetComponent<RectTransform>();
                        scrollRect.content = content.GetComponent<RectTransform>();
                    }

                    var oldMask = viewport.GetComponent<Mask>();
                    if (oldMask != null)
                    {
                        oldMask.enabled = false;
                    }

                    if (viewport.GetComponent<RectMask2D>() == null)
                    {
                        viewport.AddComponent<RectMask2D>();
                    }

                    var prefab = Resources.Load<GameObject>(LeaderboardRankRowPrefabResourcePath);
                    var prefabRect = prefab != null ? prefab.GetComponent<RectTransform>() : null;
                    if (prefabRect == null)
                    {
                        Debug.LogError("[ChaosDiceRuntimeUI] Missing required UI row prefab at Resources/" + LeaderboardRankRowPrefabResourcePath + ".prefab", leaderboardPanel);
                        return;
                    }

                    for (var i = content.transform.childCount - 1; i >= 0; i--)
                    {
                        var child = content.transform.GetChild(i).gameObject;
                        if (child.name == "RankRowTemplate" || child.name.StartsWith("Rank", System.StringComparison.Ordinal))
                        {
                            child.name += "_Legacy";
                            child.SetActive(false);
                            DestroyUiObject(child);
                        }
                    }

                    var firstRankY = prefabRect.anchoredPosition.y;
                    var rowStep = prefabRect.sizeDelta.y + LeaderboardRankRowGap;
                    AddLeaderboardRankRow(content.transform, 1, "nicknameA", 28, string.Empty, 0, firstRankY);
                    AddLeaderboardRankRow(content.transform, 2, "nicknameB", 26, "친구요청", 1, firstRankY - rowStep);
                    AddLeaderboardRankRow(content.transform, 3, "nicknameC", 24, "요청됨", 2, firstRankY - rowStep * 2f);
                    AddLeaderboardRankRow(content.transform, 4, "nicknameD", 22, "친구", 3, firstRankY - rowStep * 3f);
                    AddLeaderboardRankRow(content.transform, 5, "nicknameE", 21, string.Empty, 4, firstRankY - rowStep * 4f);
                }

        private void AddLeaderboardTabs(Transform parent)
        {
            var tabs = AddPixelPanel(parent, "TabSelector", 0, 642, 720, 128, ChaosDiceUiPalette.PanelSunken, skin != null ? skin.LeaderboardTabAllActive : null);
            var tabsImage = tabs.GetComponent<Image>();
            if (tabsImage != null)
            {
                tabsImage.raycastTarget = false;
            }

            var allLabel = AddPixelText(tabs.transform, "ALL", "전체", -180, 0, 270, 90, 39, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var friendsLabel = AddPixelText(tabs.transform, "FRIENDS", "친구", 180, 0, 270, 90, 39, ChaosDiceUiPalette.TextDisabled, TextAlignmentOptions.Center);
            AddLeaderboardTabButton(allLabel, UiCommand.LeaderboardScopeGlobal);
            AddLeaderboardTabButton(friendsLabel, UiCommand.LeaderboardScopeFriends);
            friendsLabel.transform.parent.GetComponent<Button>().interactable = false;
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

            EnsureLeaderboardRowsVisible();
            var list = FindChild(leaderboardPanel.transform, "LeaderboardList");
            var viewport = FindChild(list != null ? list.transform : null, "Viewport");
            var content = FindChild(viewport != null ? viewport.transform : null, "Content");
            if (content == null)
            {
                return;
            }

            var names = leaderboardShowingFriends
                ? new[] { "nicknameD", "밤비냥", "루나캣", "모찌", "nicknameA" }
                : new[] { "nicknameA", "nicknameB", "nicknameC", "nicknameD", "nicknameE" };
            var waves = leaderboardShowingFriends
                ? new[] { 22, 20, 18, 16, 14 }
                : new[] { 28, 26, 24, 22, 21 };
            var actions = leaderboardShowingFriends
                ? new[] { "친구", "친구", "친구", "친구", "친구" }
                : new[] { string.Empty, "친구요청", "요청됨", "친구", string.Empty };
            var portraits = leaderboardShowingFriends
                ? new[] { 3, 2, 1, 4, 0 }
                : new[] { 0, 1, 2, 3, 4 };

            for (var i = 0; i < names.Length; i++)
            {
                var row = FindChild(content.transform, $"Rank{i + 1}");
                if (row != null)
                {
                    ApplyLeaderboardRankRowData(row, i + 1, names[i], waves[i], actions[i], portraits[i]);
                }
            }

            var myRank = FindChild(leaderboardPanel.transform, "MyRankRow");
            var myRankValue = FindFirstLabel(FindChild(myRank != null ? myRank.transform : null, "Rank"));
            if (myRankValue != null)
            {
                myRankValue.text = leaderboardShowingFriends ? "2" : "27";
            }

            var scrollRect = list != null ? list.GetComponent<ScrollRect>() : null;
            if (scrollRect != null)
            {
                scrollRect.normalizedPosition = new Vector2(0f, 1f);
            }
        }

        private Transform CreateLeaderboardScrollContent(Transform parent)
        {
            var list = AddPixelPanel(parent, "LeaderboardList", 0, 112, 980, 940, ChaosDiceUiPalette.PanelSunken, skin != null ? skin.LeaderboardPanelBackground : null);
            var scrollRect = list.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.inertia = true;
            scrollRect.scrollSensitivity = 45f;

            var viewport = AddPixelPanel(list.transform, "Viewport", 0, 0, 940, 900, new Color(1f, 1f, 1f, 0f), null);
            PlaceAnchored(viewport.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0, 0, 940, 900);
            var viewportImage = viewport.GetComponent<Image>();
            viewportImage.raycastTarget = true;
            viewport.AddComponent<RectMask2D>();

            var content = AddPixelPanel(viewport.transform, "Content", 0, 0, 940, 1180, new Color(1f, 1f, 1f, 0f), null);
            var contentImage = content.GetComponent<Image>();
            contentImage.raycastTarget = false;
            PlaceAnchored(content.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0, 0, 940, 1180);

            scrollRect.viewport = viewport.GetComponent<RectTransform>();
            scrollRect.content = content.GetComponent<RectTransform>();
            scrollRect.normalizedPosition = new Vector2(0f, 1f);
            return content.transform;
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

        private void AddLeaderboardWave(Transform parent, int wave)
        {
            var waveGroup = AddPixelPanel(parent, "Wave", 270.01f, 0, 348.6f, 88, new Color(1f, 1f, 1f, 0f), null);
            var image = waveGroup.GetComponent<Image>();
            image.raycastTarget = false;
            var layout = waveGroup.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.spacing = 0f;
            layout.padding = new RectOffset(0, 0, 0, 0);

            var label = AddPixelText(waveGroup.transform, "WaveLabel", "웨이브", 0, 0, 183.15f, 88, 34, InkText(), TextAlignmentOptions.Right);
            label.raycastTarget = false;
            var labelLayout = label.gameObject.AddComponent<LayoutElement>();
            labelLayout.preferredWidth = 183.15f;
            labelLayout.preferredHeight = 88f;

            var count = AddPixelText(waveGroup.transform, "WaveCount", wave.ToString(), 0, 0, 94.06f, 88, 54.11f, InkText(), TextAlignmentOptions.Left);
            count.raycastTarget = false;
            var countLayout = count.gameObject.AddComponent<LayoutElement>();
            countLayout.minWidth = 94.06f;
            countLayout.preferredHeight = 88f;
        }

        private void AddLeaderboardMyRankRow(Transform parent)
        {
            var mine = AddPixelPanel(parent, "MyRankRow", 0, -512, 980, 190, ChaosDiceUiPalette.PanelYellowSoft, skin != null ? skin.LeaderboardMyRankPanel : null);
            AddPixelText(mine.transform, "Rank", "27", -398, 0, 110, 112, 56, InkText(), TextAlignmentOptions.Center);
            AddLeaderboardPortrait(mine.transform, "Portrait", -235, 0, 0, 124, isSelf: true);
            AddPixelText(mine.transform, "Name", "나(닉네임)", -8, 0, 320, 90, 34, InkText(), TextAlignmentOptions.Left);
            AddPixelText(mine.transform, "Wave", "웨이브 12", 330, 0, 260, 90, 34, InkText(), TextAlignmentOptions.Right);
        }

        private void AddLeaderboardPortrait(Transform parent, string name, float x, float y, int commanderIndex, float size, bool isSelf = false)
        {
            var frame = AddPixelImage(parent, name + "Frame", skin != null ? skin.LeaderboardPortraitCircle : null, x, y, size, size, Color.white, true);
            Sprite portrait = null;
            if (skin != null)
            {
                if (isSelf)
                {
                    portrait = skin.GetAvatarSprite(SaveManager.LoadAvatarId());
                    if (portrait == null)
                    {
                        portrait = skin.LeaderboardPlayerPortrait;
                    }
                }
                else
                {
                    portrait = skin.GetCommanderPortraitSprite(commanderIndex);
                }
            }

            if (portrait == null && skin != null)
            {
                portrait = skin.IconCommanderUpgrade;
            }

            AddPixelImage(frame.transform, name + "Image", portrait, 0, 0, size, size, Color.white, true);
        }
    }
}
