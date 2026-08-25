using ChaosDice.UI;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private const string LobbyScreenMain = "Lobby";
        private const string LobbyScreenCommanderUpgrade = "CommanderUpgrade";
        private const string LobbyScreenLeaderboard = "Leaderboard";
        private const float LeaderboardRankRowGap = 8f;
        
        private const string LeaderboardRankRowPrefabResourcePath = "UI/Rows/LeaderboardRankRow";
        private const string FriendRequestRowPrefabResourcePath = "UI/Rows/FriendRequestRow";
        private const float LeaderboardRankRowStep = 180f + LeaderboardRankRowGap;
        private const string CommanderUpgradeBranchId = "passive";
        private const string CommanderUpgradeAbilityBranchId = "ultimate";
        // #19 v6 (2026-07-23): 값은 MetaConstants가 단일 소유한다 — 여기서 재정의하지 말 것.
        // ⚠️ 이 구 목업 화면들은 랭크별 비용 곡선을 모르고 정액 1종만 쓴다.
        //    실제 강화 경로는 OverlayV2(MetaConstants.RankCost(n) 사용)이며, 여기 값은
        //    목업 표시용 근사치다. RankCost(1)을 대표값으로 쓴다.
        private static readonly int CommanderUpgradeSilverBellCost = MetaConstants.RankCost(1);          // 100
        private static readonly int CommanderUpgradeAbilitySilverBellCost = MetaConstants.RankCost(1);   // 100
        private static readonly int CommanderUpgradeResetSilverBellCost = MetaConstants.SHARD_RESET_COST; // 500
        private const int CommanderUpgradeMaxRank = MetaConstants.MAX_RANK;                              // 5

        private GameObject commanderUpgradePanel;
        private GameObject commanderDetailUpgradeOverlayPanel;
        private GameObject leaderboardPanel;
        private GameObject profileOverlayPanel;
        private GameObject friendAddPanel;
        private GameObject friendRequestPanel;
        private GameObject pauseOverlayPanel;
        private GameObject settingsOverlayPanel;
        private GameObject mockupDiceOverlayPanel;
        private string activeLobbyScreen = LobbyScreenMain;
        private int commanderDetailUpgradeIndex;
        private int selectedDiceStake = 320;
        private int socialRequestCount = 3;
        private bool incomingFriendRequestsInitialized;
        private bool leaderboardShowingFriends;
        private readonly List<FriendRequestEntry> incomingFriendRequests = new List<FriendRequestEntry>();

        private struct FriendRequestEntry
        {
            public readonly string Nickname;
            public readonly string Code;
            public readonly int PortraitIndex;

            public FriendRequestEntry(string nickname, string code, int portraitIndex)
            {
                Nickname = nickname;
                Code = code;
                PortraitIndex = portraitIndex;
            }
        }

        private void BuildMockupScreens(Transform root)
        {
            commanderUpgradePanel = CreateCommanderUpgradeMockup(root);
            commanderDetailUpgradeOverlayPanel = CreateCommanderDetailUpgradeOverlay(commanderUpgradePanel.transform);
            SetVisible(commanderDetailUpgradeOverlayPanel, false);
            leaderboardPanel = CreateLeaderboardMockup(root);
            profileOverlayPanel = CreateProfileOverlayMockup(root);
            friendAddPanel = CreateFriendAddMockup(root);
            friendRequestPanel = CreateFriendRequestInboxPanel(root);
            pauseOverlayPanel = CreatePauseOverlayMockup(root);
            settingsOverlayPanel = CreateSettingsOverlay(root);
            mockupDiceOverlayPanel = CreateDiceOverlayMockup(root);
            ApplyMockupScreenEditPreview();
        }

        private void CacheMockupScreens()
        {
            commanderUpgradePanel = FindChild(canvas.transform, "CommanderUpgrade");
            commanderDetailUpgradeOverlayPanel = FindChild(commanderUpgradePanel != null ? commanderUpgradePanel.transform : null, "CommanderDetailUpgradeOverlay");
            leaderboardPanel = FindChild(canvas.transform, "Leaderboard");
            profileOverlayPanel = FindChild(canvas.transform, "ProfileOverlay");
            friendAddPanel = FindChild(canvas.transform, "FriendAddSheet");
            friendRequestPanel = FindChild(canvas.transform, "FriendRequestInbox");
            pauseOverlayPanel = FindChild(canvas.transform, "PauseOverlay");
            settingsOverlayPanel = FindChild(canvas.transform, "SettingsOverlay");
            avatarPickerPanel = FindChild(canvas.transform, "AvatarPickerOverlay");
            CacheSettingsOverlayReferences();
            mockupDiceOverlayPanel = FindChild(canvas.transform, "MockupDiceOverlay");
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

        private void ShowCommanderUpgradeScreen()
        {
            HideChuruNapPopover();
            activeLobbyScreen = LobbyScreenCommanderUpgrade;
            EnsureCommanderUpgradeRoster();
            BindButtonActions();
            ApplyMockupScreenRuntimeVisibility(GameState.CommanderSelect);
        }

        private void ShowLeaderboardScreen()
        {
            activeLobbyScreen = LobbyScreenLeaderboard;
            RefreshAvatarSurfaces();
            RefreshLeaderboardScope();
            ApplyMockupScreenRuntimeVisibility(GameState.CommanderSelect);
        }

        private void ShowGlobalLeaderboard()
        {
            leaderboardShowingFriends = false;
            RefreshLeaderboardScope();
        }

        private void ShowFriendsLeaderboard()
        {
            leaderboardShowingFriends = false;
            ShowSocialFeatureNotice();
            RefreshLeaderboardScope();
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

        private void OpenPauseOverlay()
        {
            if (manager != null)
            {
                GameLoopRequestBus.RequestPause();
            }

            SetVisible(pauseOverlayPanel, true);
        }

        private void ResumeFromPauseOverlay()
        {
            if (manager != null)
            {
                GameLoopRequestBus.RequestResume();
            }

            SetVisible(pauseOverlayPanel, false);
        }

        private void RestartFromUi()
        {
            if (!ChuruWallet.TrySpendRunCost())
            {
                ShowChuruNapPopover();
                return;
            }

            pendingRefreshAreas |= UiRefreshArea.LobbyCurrency | UiRefreshArea.Buttons;
            HideMockupOverlays();
            if (manager != null)
            {
                GameLoopRequestBus.RequestRestartRun();
            }
        }

        private void OpenMockupDiceOverlay()
        {
            var gold = GetAvailableGold();
            SelectDiceStake(gold >= 320 ? 320 : Mathf.Min(gold, 20));
            RollDicePreview();
            SetVisible(mockupDiceOverlayPanel, true);
        }

        private void ConfirmMockupDiceOverlay()
        {
            if (manager != null)
            {
                ShowGamble(GameLoopRequestBus.RequestGamble(selectedDiceStake));
            }

            SetVisible(mockupDiceOverlayPanel, false);
        }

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

        private int GetAvailableGold()
        {
            return manager != null && manager.Economy != null ? Mathf.Max(0, manager.Economy.Gold) : 100;
        }

        public void ReceiveFriendRequest(string nickname, string code, int portraitIndex = 2)
        {
            if (!incomingFriendRequestsInitialized)
            {
                incomingFriendRequests.Clear();
                incomingFriendRequestsInitialized = true;
            }

            if (string.IsNullOrWhiteSpace(nickname))
            {
                nickname = "\uBC24\uBE44\uB0E5";
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                code = "B7Q2-MK9P";
            }

            incomingFriendRequests.Add(new FriendRequestEntry(nickname, code, portraitIndex));
            RefreshFriendRequestInbox();
        }

        public void ReceiveBambiFriendRequest()
        {
            ReceiveFriendRequest("\uBC24\uBE44\uB0E5", "B7Q2-MK9P", 2);
        }

        private void EnsureDefaultIncomingFriendRequests()
        {
            if (incomingFriendRequestsInitialized && (Application.isPlaying || incomingFriendRequests.Count > 0))
            {
                return;
            }

            incomingFriendRequests.Clear();
            incomingFriendRequests.Add(new FriendRequestEntry("\uBC24\uBE44\uB0E5", "B7Q2-MK9P", 2));
            incomingFriendRequests.Add(new FriendRequestEntry("\uB8E8\uB098\uCEA3", "N4YA-7QK2", 1));
            incomingFriendRequests.Add(new FriendRequestEntry("\uBAA8\uCC0C", "C8PA-2ZLM", 4));
            incomingFriendRequestsInitialized = true;
        }

        private void RefreshFriendRequestInbox()
        {
            EnsureDefaultIncomingFriendRequests();
            socialRequestCount = incomingFriendRequests.Count;
            UpdateFriendRequestCountViews();

            if (friendRequestPanel == null)
            {
                return;
            }

            var card = FindChild(friendRequestPanel.transform, "FriendRequestCard");
            if (card == null)
            {
                return;
            }

            var rowsContent = EnsureFriendRequestRowsScroll(card.transform, incomingFriendRequests.Count);
            if (rowsContent == null)
            {
                return;
            }

            ClearChildren(rowsContent);
            var visibleCount = incomingFriendRequests.Count;
            for (var i = 0; i < visibleCount; i++)
            {
                var request = incomingFriendRequests[i];
                AddFriendRequestInboxRow(rowsContent, request.Nickname, request.Code, request.PortraitIndex, i, 210f - i * 210f);
            }
        }



        private void UpdateFriendRequestCountViews()
        {
            socialRequestCount = incomingFriendRequests.Count;
            RefreshMainLobbyNotificationBadgeVisualV2();

            if (friendRequestPanel != null)
            {
                var title = FindFirstLabel(FindChild(friendRequestPanel.transform, "Title"));
                if (title != null)
                {
                    title.text = $"\uCE5C\uAD6C \uC694\uCCAD ({socialRequestCount})";
                }
            }

            if (leaderboardPanel != null)
            {
                var requests = FindChild(leaderboardPanel.transform, "REQUESTS");
                var badge = FindChild(requests != null ? requests.transform : null, "Badge");
                var badgeCount = FindFirstLabel(FindChild(requests != null ? requests.transform : null, "BadgeCount"));
                if (badge != null)
                {
                    badge.SetActive(SocialFriendFeaturesEnabled && socialRequestCount > 0);
                }

                if (badgeCount != null)
                {
                    badgeCount.text = socialRequestCount.ToString();
                    badgeCount.gameObject.SetActive(SocialFriendFeaturesEnabled && socialRequestCount > 0);
                }
            }
        }

        private static void ClearChildren(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }

        private void SelectDiceStake(int stake)
        {
            var gold = GetAvailableGold();
            selectedDiceStake = Mathf.Clamp(stake, 1, Mathf.Max(1, gold));
            SetFirstLabelText("BetAmount", $"\uBCA0\uD305  {selectedDiceStake}");
            SetFirstLabelText("Gold", $"\uBCF4\uC720 \uACE8\uB4DC: {gold:N0}");
            SetFirstLabelText("Expected", $"\uC608\uC0C1 \uC815\uC0B0: {selectedDiceStake:N0} x 1.0 = {selectedDiceStake:N0} (+/-0)");
        }

        private void RollDicePreview()
        {
            if (mockupDiceOverlayPanel == null || skin == null)
            {
                return;
            }

            var strip = FindChild(mockupDiceOverlayPanel.transform, "DiceStrip");
            if (strip == null)
            {
                return;
            }

            var images = strip.GetComponentsInChildren<Image>(true);
            for (var i = 0; i < images.Length; i++)
            {
                var face = Random.Range(1, 7);
                images[i].sprite = skin.GetDiceSprite(face, i == 0 || i == 3);
                images[i].color = Color.white;
                images[i].enabled = images[i].sprite != null;
            }
        }

        private void UpgradeCurrentCommander()
        {
            if (manager == null)
            {
                return;
            }

            var upgraded = GameLoopRequestBus.RequestCommanderBranchUpgrade(selectedCommanderIndex, "passive", 60);
            var message = upgraded ? "\uB7AD\uD06C\uC5C5 \uC644\uB8CC" : "\uD30C\uD3B8\uC774 \uBD80\uC871\uD558\uAC70\uB098 \uCD5C\uB300 \uB7AD\uD06C\uC785\uB2C8\uB2E4";
            SetFirstLabelText("CommanderHero", message);
            EnsureCommanderUpgradeRoster();
            BindButtonActions();
        }

        private void RespondFriendRequest(int requestIndex)
        {
            EnsureDefaultIncomingFriendRequests();
            if (requestIndex < 0 || requestIndex >= incomingFriendRequests.Count)
            {
                return;
            }

            incomingFriendRequests.RemoveAt(requestIndex);
            RefreshFriendRequestInbox();
            BindButtonActions();
        }

        private void SetFirstLabelText(string objectName, string text)
        {
            if (canvas == null)
            {
                return;
            }

            var target = FindChild(canvas.transform, objectName);
            var label = FindFirstLabel(target);
            if (label != null)
            {
                label.text = text;
            }
        }

        private GameObject CreateCommanderUpgradeMockup(Transform parent)
        {
            var panel = CreatePanel("CommanderUpgrade", parent, new Color(0f, 0f, 0f, 0f));
            Stretch(panel.GetComponent<RectTransform>());
            ApplySprite(panel.GetComponent<Image>(), skin != null ? skin.MainBackground : null, ChaosDiceUiPalette.BgYard);

            if (!TryCloneMainLobbyTopResourceBar(panel.transform))
            {
                var lobbyTop = AddPixelPanel(panel.transform, "TopResourceBar", 0, 0, 1008, 152, ChaosDiceUiPalette.PanelCream, skin != null ? skin.TopResourceBar : null);
                lobbyTop.GetComponent<Image>().color = ChaosDiceUiPalette.PanelCream;
                PlaceAnchored(lobbyTop.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0, -28, 1008, 152);
                var goldSlot = AddPixelPanel(lobbyTop.transform, "SilverBellResourceSlot", 0, 0, 452, 86, ChaosDiceUiPalette.PanelCream, null);
                PlaceAnchored(goldSlot.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), -260, 0, 452, 86);
                AddPixelImage(goldSlot.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null, -154, 0, 70, 72, Color.white, true);
                AddPixelText(goldSlot.transform, "LobbySilverBellAmount", "125,680", 26, 0, 205, 62, 34, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            }

            EnsureLobbyChuruChip(panel.transform);
            AddPixelImage(panel.transform, "CommanderUpgradeTitleArt", skin != null ? skin.CommanderUpgradeTitle : null, 0, 595, 620, 158, Color.white, true);
            AddPixelImage(panel.transform, "TitlePawLeft", skin != null ? skin.LeaderboardPawTitleIcon : null, -360, 592, 62, 62, new Color(1f, 0.86f, 0.52f, 0.98f), true);
            AddPixelImage(panel.transform, "TitlePawRight", skin != null ? skin.LeaderboardPawTitleIcon : null, 360, 592, 62, 62, new Color(1f, 0.86f, 0.52f, 0.98f), true);

            AddCommanderUpgradeScroll(panel.transform);

            AddSizedBottomNav(panel.transform, LobbyScreenCommanderUpgrade, 23);
            return panel;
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

        private void EnsureCommanderDetailUpgradeOverlay()
        {
            if (commanderUpgradePanel == null)
            {
                return;
            }

            if (commanderDetailUpgradeOverlayPanel == null)
            {
                commanderDetailUpgradeOverlayPanel = FindChild(commanderUpgradePanel.transform, "CommanderDetailUpgradeOverlay");
            }

        }

        private GameObject CreateCommanderDetailUpgradeOverlay(Transform parent)
        {
            var overlay = AddPixelPanel(parent, "CommanderDetailUpgradeOverlay", 0, 0, 1080, 1780, ChaosDiceUiPalette.Scrim, null);
            var overlayRect = overlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = new Vector2(0.5f, 0f);
            overlayRect.anchorMax = new Vector2(0.5f, 0f);
            overlayRect.pivot = new Vector2(0.5f, 0.5f);
            overlayRect.anchoredPosition = new Vector2(0f, 890f);
            overlayRect.sizeDelta = new Vector2(1080f, 1780f);
            var overlayImage = overlay.GetComponent<Image>();
            if (overlayImage != null)
            {
                overlayImage.raycastTarget = true;
            }

            BuildCommanderDetailUpgradeOverlay(overlay.transform, Mathf.Clamp(commanderDetailUpgradeIndex, 0, GetCommanderProfiles().Length - 1));
            return overlay;
        }

        private void OpenCommanderDetailUpgrade(int commanderIndex)
        {
            var profiles = GetCommanderProfiles();
            if (profiles == null || profiles.Length == 0)
            {
                return;
            }

            commanderDetailUpgradeIndex = Mathf.Clamp(commanderIndex, 0, profiles.Length - 1);
            commanderDetailUltimateTab = false;
            EnsureCommanderDetailUpgradeOverlay();
            RefreshCommanderDetailUpgradeOverlay();
            SetVisible(commanderDetailUpgradeOverlayPanel, true);
        }

        private void RefreshCommanderDetailUpgradeOverlay()
        {
            if (commanderDetailUpgradeOverlayPanel == null)
            {
                return;
            }

            var profiles = GetCommanderProfiles();
            if (profiles == null || profiles.Length == 0)
            {
                return;
            }

            commanderDetailUpgradeIndex = Mathf.Clamp(commanderDetailUpgradeIndex, 0, profiles.Length - 1);
            var modal = FindChild(commanderDetailUpgradeOverlayPanel.transform, "DetailUpgradeModal");
            if (modal == null)
            {
                return;
            }

            RefreshCommanderDetailUpgradeOverlayParts(modal.transform, profiles[commanderDetailUpgradeIndex]);
        }

        private void RefreshCommanderDetailUpgradeOverlayParts(Transform modal, CommanderProfile commander)
        {
            RefreshCommanderDetailUpgradeOverlayPartsV2(modal, commander);
        }

        private void RefreshCommanderDetailSectionParts(Transform modal, string sectionName, string title, string progress, int rank, int cost, string commandName, string[] options)
        {
            var section = FindChild(modal, sectionName);
            if (section == null)
            {
                return;
            }

            SetChildLabelText(section.transform, "Title", title);
            SetChildLabelText(section.transform, "Progress", progress);
            for (var i = 0; i < 3 && i < options.Length; i++)
            {
                RefreshCommanderDetailOptionParts(section.transform, options[i], i);
            }

            var rankButton = FindChild(section.transform, commandName);
            if (rankButton != null)
            {
                SetChildImageSprite(rankButton.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null);
                SetChildLabelText(rankButton.transform, "Cost", cost.ToString());
                var button = rankButton.GetComponent<Button>();
                if (button != null)
                {
                    button.interactable = rank < CommanderUpgradeMaxRank && GetMetaSilverBellCount() >= cost;
                }
            }
        }

        private void RefreshCommanderDetailOptionParts(Transform section, string data, int optionIndex)
        {
            var option = FindChild(section, "Option" + (char)('A' + optionIndex));
            if (option == null)
            {
                return;
            }

            var parts = data.Split('|');
            SetChildLabelText(option.transform, "Title", parts.Length > 0 ? parts[0] : "Upgrade");
            SetChildLabelText(option.transform, "Amount", parts.Length > 1 ? parts[1] : "+1%");
            SetChildImageSprite(option.transform, "Icon", CommanderDetailOptionIcon(parts.Length > 2 ? parts[2] : "paw"));
        }

        private void SetInfoPillValue(Transform modal, string pillName, string value)
        {
            var pill = FindChild(modal, pillName);
            if (pill != null)
            {
                SetChildLabelText(pill.transform, "Value", value);
            }
        }

        private void SetInfoPillLabel(Transform modal, string pillName, string value)
        {
            var pill = FindChild(modal, pillName);
            if (pill != null)
            {
                SetChildLabelText(pill.transform, "Label", value);
            }
        }

        private void SetInfoPillIcon(Transform modal, string pillName, Sprite sprite)
        {
            var pill = FindChild(modal, pillName);
            if (pill != null)
            {
                SetChildImageSprite(pill.transform, "Icon", sprite);
            }
        }

        private void SetChildLabelText(Transform root, string childName, string value)
        {
            var child = FindChild(root, childName);
            var label = FindFirstLabel(child);
            if (label != null)
            {
                label.text = value;
            }
        }

        private void SetChildImageSprite(Transform root, string childName, Sprite sprite)
        {
            var child = FindChild(root, childName);
            var image = child != null ? child.GetComponent<Image>() : null;
            if (image != null)
            {
                image.sprite = sprite;
                image.color = sprite != null ? Color.white : image.color;
            }
        }

        private void BuildCommanderDetailUpgradeOverlay(Transform parent, int commanderIndex)
        {
            BuildCommanderDetailUpgradeOverlayV2(parent, commanderIndex);
        }





        private void CloseCommanderDetailUpgradeOverlay()
        {
            SetVisible(commanderDetailUpgradeOverlayPanel, false);
        }

        private void AddCommanderDetailOption(Transform parent, string data, int optionIndex, bool selected, float x, float y)
        {
            var parts = data.Split('|');
            var title = parts.Length > 0 ? parts[0] : "\uAC15\uD654";
            var amount = parts.Length > 1 ? parts[1] : "+1%";
            var iconKey = parts.Length > 2 ? parts[2] : "paw";
            var option = AddPixelPanel(parent, "Option" + (char)('A' + optionIndex), x, y, 255, 280, selected ? new Color(1f, 0.82f, 0.26f, 0.96f) : new Color(0.88f, 0.82f, 0.73f, 0.96f), skin != null ? skin.CommanderOverlayPassiveOption : null);
            if (selected)
            {
                AddPixelImage(option.transform, "CheckedBorder", skin != null ? skin.CommanderOverlayOptionCheckedBorder : null, 0, 0, 268, 294, Color.white, false);
            }

            var badge = AddPixelPanel(option.transform, "RankBadge", -92, 102, 60, 52, new Color(0.52f, 0.50f, 0.48f, 1f), skin != null ? skin.CommanderOverlayRankLetterBadge : null);
            AddPixelText(badge.transform, "Letter", ((char)('A' + optionIndex)).ToString(), 0, 0, 44, 42, 28, Color.white, TextAlignmentOptions.Center);
            AddPixelImage(option.transform, "Icon", CommanderDetailOptionIcon(iconKey), 0, 50, 112, 112, Color.white, true);
            AddPixelText(option.transform, "Title", title, 0, -54, 210, 54, 28, InkText(), TextAlignmentOptions.Center);
            AddPixelText(option.transform, "Amount", amount, 0, -98, 170, 52, 34, InkText(), TextAlignmentOptions.Center);
            AddCommanderProgressStars(option.transform, selected ? 2 : 1, 0, -132, 30, 28, 3);
        }

        private void AddCommanderProgressStars(Transform parent, int filled, float x, float y, float spacing, float size, int total)
        {
            var startX = x - spacing * (total - 1) * 0.5f;
            for (var i = 0; i < total; i++)
            {
                var color = i < filled ? new Color(1f, 0.66f, 0.08f, 1f) : new Color(0.88f, 0.75f, 0.52f, 0.55f);
                AddPixelText(parent, "Star" + (i + 1), "*", startX + i * spacing, y, size + 10f, size + 10f, size, color, TextAlignmentOptions.Center);
            }
        }

        private Sprite CommanderDetailOptionIcon(string key)
        {
            if (skin == null)
            {
                return null;
            }

            switch (key)
            {
                case "gold":
                    return skin.IconCurrencyChip;
                case "gem":
                    return skin.RuleTierIconPlatinum;
                case "time":
                    return skin.GameOverStopwatchIcon;
                case "dice":
                    return skin.DiceWhite != null && skin.DiceWhite.Length >= 6 ? skin.DiceWhite[5] : skin.IconDiceStart;
                case "reroll":
                    return skin.PauseRestartIcon;
                case "note":
                    return skin.ProfileEditPencilButton;
                default:
                    return skin.LeaderboardPawTitleIcon;
            }
        }

        private string[] CommanderDetailPassiveOptions(CommanderProfile commander)
        {
            switch (commander != null ? commander.Archetype : CommanderArchetype.BetSize)
            {
                case CommanderArchetype.ExtraRoll:
                    return new[] { "\uAE30\uBCF8 \uB9AC\uB864|+1\uD68C|reroll", "\uBB34\uB8CC \uB9AC\uB864|+2\uD68C|dice", "\uC720\uC9C0 \uD655\uB960|+8%|paw" };
                case CommanderArchetype.Jackpot:
                    return new[] { "\uC57C\uCD94 \uBC30\uC728|+4%|dice", "\uC7AD\uD31F \uD655\uB960|+6%|gem", "\uD3EC\uCE74 \uBC30\uC728|+3%|gold" };
                case CommanderArchetype.Downside:
                    return new[] { "\uD658\uAE09 \uBE44\uC728|+3%|gold", "\uC190\uC2E4 \uBCF4\uD638|+6%|paw", "\uBCF4\uD638 \uD69F\uC218|+1\uD68C|time" };
                case CommanderArchetype.DiceCraft:
                    return new[] { "6 \uD655\uB960\u2191|24.5%|dice", "\uCDA9\uC804 \uAC00\uC18D|+1\uCE78|time", "\uBD88\uC6B4 \uC644\uD654|1\uD68C|reroll" };
                case CommanderArchetype.Combo:
                    return new[] { "\uCF64\uBCF4 \uAC15\uD654|+5%|gold", "\uCF64\uBCF4 \uCDA9\uC804|+1\uCE78|dice", "\uC0C1\uD55C \uB3CC\uD30C|+16%|gem" };
                default:
                    return new[] { "\uAE30\uBCF8 \uBCA0\uD305|+2%|dice", "\uACE8\uB4DC \uBCA0\uD305|+4%|gold", "\uBCF4\uC11D \uBCA0\uD305|+3%|gem" };
            }
        }

        private string[] CommanderDetailAbilityOptions(CommanderProfile commander)
        {
            switch (commander != null ? commander.Archetype : CommanderArchetype.BetSize)
            {
                case CommanderArchetype.ExtraRoll:
                    return new[] { "\uBCF5\uAD6C \uD655\uB960|+3%|reroll", "\uC0AC\uC778 \uD6A8\uACFC|+6%|paw", "\uC9C0\uC18D \uC2DC\uAC04|+2\uCD08|time" };
                case CommanderArchetype.Jackpot:
                    return new[] { "\uC0AC\uC778 \uB4F1\uC7A5|+3%|note", "\uC7AD\uD31F \uD6A8\uACFC|+6%|gem", "\uBCF4\uB108\uC2A4 \uC2DC\uAC04|+2\uCD08|time" };
                case CommanderArchetype.Downside:
                    return new[] { "\uAD6C\uC81C \uD655\uB960|+3%|paw", "\uC0AC\uC778 \uD6A8\uACFC|+6%|gold", "\uC9C0\uC18D \uC2DC\uAC04|+2\uCD08|time" };
                case CommanderArchetype.DiceCraft:
                    return new[] { "\uAD81\uADF9 6 \uD655\uB960\u2191|52%|dice", "\uD3ED\uBC1C \uD68C\uC804|2\uCE78|time", "6 \uC5EC\uC6B4|+3%|paw" };
                case CommanderArchetype.Combo:
                    return new[] { "\uD3ED\uC8FC \uAC15\uD654|+35%|gold", "\uD3ED\uC8FC \uD68C\uC804|2\uCE78|reroll", "\uD3ED\uC8FC \uC774\uC6D4|1\uD68C|time" };
                default:
                    return new[] { "\uC0AC\uC778 \uB4F1\uC7A5|+3%|note", "\uC0AC\uC778 \uD6A8\uACFC|+6%|paw", "\uC0AC\uC778 \uC9C0\uC18D \uC2DC\uAC04|+2\uCD08|time" };
            }
        }

        private string GetCommanderPassiveTitle(CommanderProfile commander)
        {
            return commander != null && !string.IsNullOrEmpty(commander.GamblingStyleLabel) ? commander.GamblingStyleLabel + " \uAC15\uD654" : "\uBCA0\uD305\uBE44\uC728 \uAC15\uD654";
        }

        private string GetCommanderAbilityTitle(CommanderProfile commander)
        {
            if (commander == null || string.IsNullOrEmpty(commander.UltimateSummary))
            {
                return "\uC0AC\uC778 \uBCF4\uB108\uC2A4";
            }

            return "\uC0AC\uC778 \uBCF4\uB108\uC2A4";
        }

        private int GetMetaSilverBellCount()
        {
            if (manager == null)
            {
                return 2341;
            }

            var meta = manager.GetComponent<MetaProgressionManager>();
            return meta != null ? meta.SilverBell : 2341;
        }

        private int GetCommanderBranchRank(CommanderProfile commander, string branchId)
        {
            if (commander == null || manager == null)
            {
                return 0;
            }

            var meta = manager.GetComponent<MetaProgressionManager>();
            return meta != null ? meta.GetCommanderBranchRank(commander.Id, branchId) : 0;
        }

        private void UpgradeCommanderDetailBranch(string branchId, int silverBellCost)
        {
            if (manager == null)
            {
                return;
            }

            if (GameLoopRequestBus.RequestCommanderBranchUpgrade(commanderDetailUpgradeIndex, branchId, silverBellCost, CommanderUpgradeMaxRank))
            {
                EnsureCommanderUpgradeRoster();
                BindButtonActions();
                RefreshCommanderDetailUpgradeOverlay();
                RefreshLobbySilverBellAmountLabels();
            }
        }

        private void ResetCommanderDetailUpgrade()
        {
            if (manager == null)
            {
                return;
            }

            var profiles = GetCommanderProfiles();
            if (profiles == null || profiles.Length == 0)
            {
                return;
            }

            var commander = profiles[Mathf.Clamp(commanderDetailUpgradeIndex, 0, profiles.Length - 1)];
            var meta = manager.GetComponent<MetaProgressionManager>();
            if (commander == null || meta == null)
            {
                return;
            }

            var passiveRank = meta.GetCommanderBranchRank(commander.Id, CommanderUpgradeBranchId);
            var abilityRank = meta.GetCommanderBranchRank(commander.Id, CommanderUpgradeAbilityBranchId);
            if (passiveRank <= 0 && abilityRank <= 0)
            {
                return;
            }

            if (!meta.TrySpendSilverBell(CommanderUpgradeResetSilverBellCost))
            {
                return;
            }

            meta.SetCommanderBranchRank(commander.Id, CommanderUpgradeBranchId, 0);
            meta.SetCommanderBranchRank(commander.Id, CommanderUpgradeAbilityBranchId, 0);
            EnsureCommanderUpgradeRoster();
            BindButtonActions();
            RefreshCommanderDetailUpgradeOverlay();
            RefreshLobbySilverBellAmountLabels();
        }

        private void AddCommanderUpgradeScroll(Transform parent)
        {
            var commanders = GetCommanderProfiles();
            var scrollRoot = AddPixelPanel(parent, "CommanderUpgradeScroll", 0, -120, 1000, 1010, new Color(1f, 1f, 1f, 0f), null);
            var scrollRect = scrollRoot.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.inertia = true;
            scrollRect.scrollSensitivity = 42f;

            var viewport = AddPixelPanel(scrollRoot.transform, "Viewport", 0, 0, 1000, 1010, new Color(1f, 1f, 1f, 0f), null);
            viewport.AddComponent<RectMask2D>();
            scrollRect.viewport = viewport.GetComponent<RectTransform>();

            var rowCount = Mathf.Max(1, Mathf.CeilToInt(commanders.Length / 3f));
            var contentHeight = Mathf.Max(1010f, 36f + rowCount * 540f + (rowCount - 1) * 38f + 36f);
            var content = AddPixelPanel(viewport.transform, "Content", 0, 0, 1000, contentHeight, new Color(1f, 1f, 1f, 0f), null);
            scrollRect.content = content.GetComponent<RectTransform>();
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0.5f, 1f);
            contentRect.anchorMax = new Vector2(0.5f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            scrollRect.verticalNormalizedPosition = 1f;

            var grid = content.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(310f, 540f);
            grid.spacing = new Vector2(0f, 38f);
            grid.padding = new RectOffset(0, 0, 36, 36);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            FitCommanderUpgradeGridToContent(grid, contentRect, grid.constraintCount);

            PopulateCommanderUpgradeContent(content.transform);
        }

        private static void FitCommanderUpgradeGridToContent(GridLayoutGroup grid, RectTransform contentRect, int columnCount)
        {
            if (grid == null || contentRect == null || columnCount <= 0)
            {
                return;
            }

            var contentWidth = contentRect.rect.width;
            if (contentWidth <= 0.01f)
            {
                contentWidth = Mathf.Abs(contentRect.sizeDelta.x);
            }

            var cardWidth = grid.cellSize.x;
            if (contentWidth <= 0.01f || cardWidth <= 0.01f)
            {
                return;
            }

            var remainingWidth = Mathf.Max(0f, contentWidth - (cardWidth * columnCount));
            var spacingX = Mathf.Max(0, Mathf.FloorToInt(remainingWidth / (columnCount + 1f)));
            var horizontalPadding = Mathf.Max(0f, remainingWidth - (spacingX * (columnCount - 1)));
            var leftPadding = Mathf.RoundToInt(horizontalPadding * 0.5f);
            var rightPadding = Mathf.RoundToInt(horizontalPadding - leftPadding);

            grid.spacing = new Vector2(spacingX, grid.spacing.y);
            grid.padding = new RectOffset(leftPadding, rightPadding, grid.padding.top, grid.padding.bottom);
            grid.childAlignment = TextAnchor.UpperCenter;
        }

        private void EnsureCommanderUpgradeRoster()
        {
            if (commanderUpgradePanel == null)
            {
                return;
            }

            var existingScroll = FindChild(commanderUpgradePanel.transform, "CommanderUpgradeScroll");
            if (existingScroll == null)
            {
                RemoveLegacyCommanderUpgradeCards();
                AddCommanderUpgradeScroll(commanderUpgradePanel.transform);
                return;
            }

            var content = FindCommanderUpgradeContent(existingScroll.transform);
            if (content == null)
            {
                return;
            }

            SyncCommanderUpgradeCards(content, GetCommanderProfiles().Length);
        }

        private Transform FindCommanderUpgradeContent(Transform scrollRoot)
        {
            var content = FindChild(scrollRoot, "Content");
            return content != null ? content.transform : null;
        }

        private void PopulateCommanderUpgradeContent(Transform content)
        {
            if (content == null)
            {
                return;
            }

            ClearChildren(content);
            var commanders = GetCommanderProfiles();
            for (var i = 0; i < commanders.Length; i++)
            {
                AddCommanderRosterCard(content, commanders[i], i);
            }
        }

        private int CountCommanderUpgradeCards(Transform root)
        {
            if (root == null)
            {
                return 0;
            }

            var tags = root.GetComponentsInChildren<UiCommandTag>(true);
            var count = 0;
            for (var i = 0; i < tags.Length; i++)
            {
                if (tags[i].Command == UiCommand.CommanderCard)
                {
                    count++;
                }
            }

            return count;
        }

        private void SyncCommanderUpgradeCards(Transform content, int expected)
        {
            var actual = CountCommanderUpgradeCards(content);
            for (var i = content.childCount - 1; i >= 0 && actual > expected; i--)
            {
                var child = content.GetChild(i);
                var tag = child.GetComponent<UiCommandTag>();
                if (tag == null || tag.Command != UiCommand.CommanderCard)
                {
                    continue;
                }

                DestroyUiObject(child.gameObject);
                actual--;
            }

            var commanders = GetCommanderProfiles();
            for (var i = 0; i < content.childCount; i++)
            {
                var card = content.GetChild(i);
                var tag = card.GetComponent<UiCommandTag>();
                if (tag == null
                    || tag.Command != UiCommand.CommanderCard
                    || tag.Param < 0
                    || tag.Param >= commanders.Length)
                {
                    continue;
                }

                var commander = commanders[tag.Param];
                SetChildImageSprite(
                    card,
                    "CharacterFullBody",
                    CommanderUpgradeFullBody(commander));
                SetChildLabelText(
                    card,
                    "ProgressText",
                    GetCommanderUpgradeRank(commander) + "/" + CommanderUpgradeV2MasteryMaxRank);
            }

            if (actual >= expected)
            {
                return;
            }

            for (var i = actual; i < expected && i < commanders.Length; i++)
            {
                AddCommanderRosterCard(content, commanders[i], i);
            }
        }

        private void RemoveLegacyCommanderUpgradeCards()
        {
            for (var i = commanderUpgradePanel.transform.childCount - 1; i >= 0; i--)
            {
                var child = commanderUpgradePanel.transform.GetChild(i).gameObject;
                var tag = child.GetComponent<UiCommandTag>();
                var isLegacyCard = child.name == "DaebakCard"
                    || child.name == "RerollCard"
                    || child.name == "JackpotCard"
                    || child.name == "RefundCard"
                    || child.name == "CraftCard"
                    || child.name == "DiscountCard";
                if (isLegacyCard || tag != null && tag.Command == UiCommand.CommanderCard)
                {
                    DestroyUiObject(child);
                }
            }
        }

        private static void DestroyUiObject(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        private void AddCommanderRosterCard(Transform parent, CommanderProfile commander, int commanderIndex)
        {
            var masteryRank = GetCommanderUpgradeRank(commander);
            var card = AddPixelPanel(parent, CommanderUpgradeCardName(commander, commanderIndex), 0, 0, 310, 540, ChaosDiceUiPalette.PanelCream, skin != null ? skin.CommanderUpgradeCardPanel : null);
            card.GetComponent<Image>().color = ChaosDiceUiPalette.PanelCream;
            var cardButton = card.AddComponent<Button>();
            cardButton.targetGraphic = card.GetComponent<Image>();
            SetUiCommand(card, UiCommand.CommanderCard, commanderIndex);

            AddPixelImage(card.transform, "CharacterFullBody", CommanderUpgradeFullBody(commander), 0, 81, 246, 300, Color.white, true);
            AddPixelText(card.transform, "Name", commander.DisplayName, 0, -121, 230, 68, 68, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

            var tagPanel = AddPixelPanel(card.transform, "FeatureTag", 0, -176, 136, 42, Color.clear, null);
            AddPixelText(tagPanel.transform, "Text", GetCommanderStyle(commander), 0, 0, 120, 34, 22, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);

            AddPixelText(card.transform, "ProgressText", masteryRank + "/" + CommanderUpgradeV2MasteryMaxRank, 5, -225.3f, 146, 48, 34, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
        }

        private Sprite CommanderUpgradeFullBody(CommanderProfile commander)
        {
            if (skin == null || commander == null)
            {
                return null;
            }

            return skin.GetCommanderFullBodySprite(commander);
        }

        private int GetCommanderUpgradeRank(CommanderProfile commander)
        {
            if (commander == null || manager == null)
            {
                return 0;
            }

            var meta = manager.GetComponent<MetaProgressionManager>();
            return meta != null ? GetCommanderMasteryRankV2(commander) : 0;
        }

        private bool CanUpgradeCommander(CommanderProfile commander)
        {
            if (commander == null || manager == null)
            {
                return false;
            }

            var meta = manager.GetComponent<MetaProgressionManager>();
            if (meta == null)
            {
                return false;
            }

            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                var passiveRank = meta.GetCommanderBranchRank(commander.Id, CommanderBranchIdV2(false, i));
                var ultimateRank = meta.GetCommanderBranchRank(commander.Id, CommanderBranchIdV2(true, i));
                if (CanAffordCommanderBranchV2(meta, passiveRank) || CanAffordCommanderBranchV2(meta, ultimateRank))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool CanAffordCommanderBranchV2(MetaProgressionManager meta, int rank)
        {
            return rank < CommanderUpgradeV2BranchMaxRank && meta.SilverBell >= MetaConstants.RankCost(rank + 1);
        }

        private int GetCommanderInvestedBranchCountV2(CommanderProfile commander)
        {
            var count = 0;
            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                if (GetCommanderBranchRank(commander, CommanderBranchIdV2(false, i)) > 0) count++;
                if (GetCommanderBranchRank(commander, CommanderBranchIdV2(true, i)) > 0) count++;
            }

            return count;
        }

        private static string CommanderUpgradeCardName(CommanderProfile commander, int index)
        {
            var id = commander != null && !string.IsNullOrEmpty(commander.Id) ? commander.Id : "commander_" + index;
            return "CommanderCard_" + id;
        }



        private GameObject CreateLeaderboardMockup(Transform parent)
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

        private void EnsureLeaderboardRowsVisible()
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
                        Debug.LogError("[ChaosDiceRuntimeUI] Missing required UI row prefab at Resources/" + LeaderboardRankRowPrefabResourcePath + ".prefab", this);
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

        private void RefreshLeaderboardScope()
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

        private void AddLeaderboardRankRow(Transform parent, int rank, string nickname, int wave, string action, int portraitIndex, float y)
                {
                    var prefab = Resources.Load<GameObject>(LeaderboardRankRowPrefabResourcePath);
                    if (prefab == null)
                    {
                        Debug.LogError("[ChaosDiceRuntimeUI] Missing required UI row prefab at Resources/" + LeaderboardRankRowPrefabResourcePath + ".prefab", this);
                        return;
                    }

                    var row = Instantiate(prefab, parent, false);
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

        private GameObject CreateProfileOverlayMockup(Transform parent)
        {
            var overlay = CreateDimOverlay("ProfileOverlay", parent);
            var overlayButton = overlay.AddComponent<Button>();
            overlayButton.targetGraphic = overlay.GetComponent<Image>();
            SetUiCommand(overlay, UiCommand.CloseOverlay);
            BuildProfileOverlayMockupContents(overlay.transform);
            return overlay;
        }

        private void BuildProfileOverlayMockupContents(Transform overlay)
        {
            var profileCard = AddPixelPanel(overlay, "ProfileCard", 0f, 0f, 751f, 1392f, Color.white, skin != null ? skin.ProfileBasePanel : null);
            var headerSection = AddProfileSection(profileCard.transform, "HeaderSection");
            var identitySection = AddProfileSection(profileCard.transform, "IdentitySection");
            var friendCodeSection = AddProfileSection(profileCard.transform, "FriendCodeSection");
            var statsSection = AddProfileSection(profileCard.transform, "StatsSection");
            var menuSection = AddProfileSection(profileCard.transform, "MenuSection");

            var title = AddPixelText(headerSection, "Title", "\uB0B4 \uD504\uB85C\uD544", 0f, 628f, 420f, 82f, 54f, InkText(), TextAlignmentOptions.Center);
            ConfigureProfileText(title, 54f);

            var profileClose = AddPixelPanel(headerSection, "CLOSE", 314f, 626f, 58f, 58f, Color.white, skin != null ? skin.ProfileCloseButton : null);
            var profileCloseButton = profileClose.AddComponent<Button>();
            profileCloseButton.targetGraphic = profileClose.GetComponent<Image>();
            SetUiCommand(profileClose, UiCommand.CloseOverlay);

            AddPixelImage(identitySection, "AvatarBackplate", skin != null ? skin.ProfileImageCirclePanel : null, 0f, 406f, 342f, 352f, Color.white, true);
            AddPixelImage(identitySection, "AvatarCatCaptain", skin != null ? skin.ProfileAvatarCaptain : null, 0f, 406f, 267f, 352f, Color.white, true);

            var record = SaveManager.LoadPlayRecord();
            var profileName = AddPixelText(identitySection, "Name", ProfileDisplayName(), -42f, 190f, 390f, 84f, 58f, InkText(), TextAlignmentOptions.Center);
            ConfigureProfileText(profileName, 58f);

            var profileEdit = AddPixelPanel(identitySection, "EDIT NAME", 204f, 190f, 74f, 74f, Color.white, skin != null ? skin.ProfileEditPencilButton : null);
            var profileEditButton = profileEdit.AddComponent<Button>();
            profileEditButton.targetGraphic = profileEdit.GetComponent<Image>();
            SetUiCommand(profileEdit, UiCommand.None);
            profileEditButton.interactable = false;
            AddPixelImage(profileEdit.transform, "Icon", skin != null ? skin.ProfileEditIcon : null, 0f, 0f, 43f, 43f, Color.white, true);
            AddProfileDivider(identitySection, "NameFriendCodeDivider", skin != null ? skin.ProfileNameFriendCodeDivider : null, 128f, 668f, 6f);

            var friendCodeLabel = AddPixelText(friendCodeSection, "FriendCodeLabel", "\uCE5C\uAD6C \uCF54\uB4DC \u00B7 \uB2E4\uC74C \uC5C5\uB370\uC774\uD2B8\uC5D0 \uC5F4\uB824\uC694", -246f, 82f, 540f, 54f, 34f, InkText(), TextAlignmentOptions.Left);
            ConfigureProfileText(friendCodeLabel, 34f);

            var friendCode = AddPixelText(friendCodeSection, "FriendCode", "\uC900\uBE44 \uC911", -125f, 18f, 430f, 78f, 52f, ChaosDiceUiPalette.TextDisabled, TextAlignmentOptions.Left);
            ConfigureProfileText(friendCode, 52f);
            friendCode.characterSpacing = 2f;

            var copyButton = AddProfileIconButton(friendCodeSection, "COPY", "\uBCF5\uC0AC", skin != null ? skin.ProfileCopyButton : null, 158f, 18f, 112f, 78f, 33f, new Color(1f, 0.96f, 0.86f, 1f));
            copyButton.interactable = false;
            var shareButton = AddProfileIconButton(friendCodeSection, "SHARE", "\uACF5\uC720", skin != null ? skin.ProfileShareButton : null, 286f, 18f, 112f, 78f, 33f, new Color(1f, 0.96f, 0.86f, 1f));
            var shareColors = shareButton.colors;
            shareColors.disabledColor = Color.white;
            shareButton.colors = shareColors;
            shareButton.interactable = false;
            AddProfileDivider(friendCodeSection, "FriendCodeStatsDivider", skin != null ? skin.ProfileNameFriendCodeDivider : null, -64f, 668f, 6f);

            var statsTitle = AddPixelText(statsSection, "StatsTitle", "\uD1B5\uC0B0 \uAE30\uB85D", 0f, -114f, 300f, 62f, 41f, InkText(), TextAlignmentOptions.Center);
            ConfigureProfileText(statsTitle, 41f);

            AddProfileStatRow(statsSection, "BestWaveRow", skin != null ? skin.ProfileHighestWaveIcon : null, "\uCD5C\uACE0 \uC6E8\uC774\uBE0C", FormatProfileNumber(SaveManager.LoadHighScore()), -181f);
            AddProfileDivider(statsSection, "BestWaveDivider", skin != null ? skin.ProfileStatDivider : null, -222f, 650f, 4f);
            AddProfileStatRow(statsSection, "TotalPlayRow", skin != null ? skin.ProfileTotalPlayIcon : null, "\uCD1D \uD50C\uB808\uC774", FormatProfileNumber(record.TotalRuns) + "\uD310", -263f);
            AddProfileDivider(statsSection, "TotalPlayDivider", skin != null ? skin.ProfileStatDivider : null, -304f, 650f, 4f);
            AddProfileStatRow(statsSection, "CumulativeKillsRow", skin != null ? skin.ProfileCumulativeKillsIcon : null, "\uB204\uC801 \uCC98\uCE58", FormatProfileNumber(record.TotalKills), -345f);
            AddProfileDivider(statsSection, "CumulativeKillsDivider", skin != null ? skin.ProfileStatDivider : null, -386f, 650f, 4f);
            AddProfileStatRow(statsSection, "YachuCountRow", skin != null ? skin.ProfileYachuCountIcon : null, "\uC57C\uCD94 \uD1B5\uC0B0", FormatProfileNumber(record.YachtCount) + "\uD68C", -427f);
            AddProfileDivider(statsSection, "StatsMenuDivider", skin != null ? skin.ProfileNameFriendCodeDivider : null, -470f, 668f, 6f);

            AddProfileMenuRow(menuSection, "MAILBOX", "\uC6B0\uD3B8\uD568", skin != null ? skin.ProfileMailboxIcon : null, -526f, UiCommand.None, false);
            AddProfileDivider(menuSection, "MailboxSettingsDivider", skin != null ? skin.ProfileStatDivider : null, -575f, 650f, 4f);
            AddProfileMenuRow(menuSection, "SETTINGS", "\uC124\uC815", skin != null ? skin.ProfileSettingsIcon : null, -625f, UiCommand.SettingsOpen, false);
        }

        private static Transform AddProfileSection(Transform parent, string name)
        {
            var sectionObject = new GameObject(name, typeof(RectTransform));
            sectionObject.layer = parent.gameObject.layer;

            var sectionRect = sectionObject.GetComponent<RectTransform>();
            sectionRect.SetParent(parent, false);
            sectionRect.anchorMin = Vector2.zero;
            sectionRect.anchorMax = Vector2.one;
            sectionRect.offsetMin = Vector2.zero;
            sectionRect.offsetMax = Vector2.zero;
            sectionRect.localScale = Vector3.one;
            return sectionRect;
        }



        private void AddProfileStatRow(Transform parent, string name, Sprite icon, string label, string value, float y)
        {
            var row = AddPixelPanel(parent, name, 0f, y, 668f, 76f, new Color(0f, 0f, 0f, 0f), null);
            AddPixelImage(row.transform, "Icon", icon, -284f, 0f, 72f, 64f, Color.white, true);
            var labelText = AddPixelText(row.transform, "Label", label, -22f, 0f, 350f, 64f, 35f, InkText(), TextAlignmentOptions.Left);
            ConfigureProfileText(labelText, 35f);
            var valueText = AddPixelText(row.transform, "Value", value, 260f, 0f, 150f, 64f, 40f, InkText(), TextAlignmentOptions.Right);
            ConfigureProfileText(valueText, 40f);
        }

        private Button AddProfileIconButton(Transform parent, string commandName, string display, Sprite buttonSprite, float x, float y, float width, float height, float fontSize, Color textColor, UiCommand command = UiCommand.None, int param = 0)
        {
            var buttonObject = AddPixelPanel(parent, commandName, x, y, width, height, Color.white, buttonSprite);
            var buttonImage = buttonObject.GetComponent<Image>();
            if (buttonImage != null && buttonImage.sprite != null && buttonImage.sprite.border.sqrMagnitude > 0f)
            {
                buttonImage.type = Image.Type.Sliced;
            }

            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            SetUiCommand(buttonObject, command, param);
            var label = AddPixelText(buttonObject.transform, "Text", display, 0f, 0f, width - 12f, height - 8f, fontSize, textColor, TextAlignmentOptions.Center);
            ConfigureProfileText(label, fontSize);
            return button;
        }

        private void AddProfileMenuRow(Transform parent, string name, string label, Sprite icon, float y, UiCommand command, bool showNotification)
        {
            var row = AddPixelPanel(parent, name, 0f, y, 668f, 92f, new Color(0f, 0f, 0f, 0f), null);
            var button = row.AddComponent<Button>();
            button.targetGraphic = row.GetComponent<Image>();
            SetUiCommand(row, command);
            AddPixelImage(row.transform, "Icon", icon, -285f, 0f, 76f, 70f, Color.white, true);
            var labelText = AddPixelText(row.transform, "Label", label, -52f, 0f, 360f, 72f, 42f, InkText(), TextAlignmentOptions.Left);
            ConfigureProfileText(labelText, 42f);

            if (showNotification)
            {
                AddPixelImage(row.transform, "NotificationBadge", skin != null ? skin.ProfileNotificationBadge : null, 235f, 0f, 60f, 60f, Color.white, true);
                var badgeText = AddPixelText(row.transform, "NotificationCount", "3", 235f, 0f, 48f, 54f, 34f, Color.white, TextAlignmentOptions.Center);
                ConfigureProfileText(badgeText, 34f);
            }

            AddPixelImage(row.transform, "Chevron", skin != null ? skin.ProfileChevronRight : null, 306f, 0f, 30f, 54f, Color.white, true);
        }

        private void AddProfileDivider(Transform parent, string name, Sprite sprite, float y, float width, float height)
        {
            AddPixelImage(parent, name, sprite, 0f, y, width, height, Color.white, false);
        }

        private static void ConfigureProfileText(TextMeshProUGUI text, float size)
        {
            if (text == null)
            {
                return;
            }

            text.enableAutoSizing = false;
            text.fontSize = size;
            text.fontSizeMin = size;
            text.fontSizeMax = size;
            text.fontStyle = FontStyles.Bold;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
        }







        private GameObject CreateFriendAddMockup(Transform parent)
        {
            var overlay = CreateDimOverlay("FriendAddSheet", parent);
            var card = AddPixelPanel(overlay.transform, "FriendAddCard", 0, -430, 1040, 980, new Color(1f, 0.94f, 0.80f, 0.98f), skin != null ? skin.FriendAddBasePanel : null);
            AddPixelImage(card.transform, "TitlePawLeft", skin != null ? skin.LeaderboardPawTitleIcon : null, -260, 388, 52, 52, new Color(0.79f, 0.63f, 0.40f, 0.90f), true);
            AddPixelText(card.transform, "Title", "\uCE5C\uAD6C \uCD94\uAC00", 0, 388, 500, 112, 68, InkText(), TextAlignmentOptions.Center);
            AddPixelImage(card.transform, "TitlePawRight", skin != null ? skin.LeaderboardPawTitleIcon : null, 260, 388, 52, 52, new Color(0.79f, 0.63f, 0.40f, 0.90f), true);
            var close = AddPixelPanel(card.transform, "CLOSE", 438, 386, 109, 112, OrangeButton(), skin != null ? skin.FriendAddCloseButton : null);
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();
            SetUiCommand(close, UiCommand.CloseOverlay);

            var myCode = AddPixelPanel(card.transform, "MyFriendCodeSection", 0, 180, 970, 255, new Color(1f, 0.93f, 0.78f, 0.60f), skin != null ? skin.FriendAddMyCodeOuterPanel : null);
            AddPixelText(myCode.transform, "Label", "\uB0B4 \uCE5C\uAD6C \uCF54\uB4DC", -300, 74, 320, 64, 36, InkText(), TextAlignmentOptions.Left);
            AddPixelImage(myCode.transform, "LabelPaw", skin != null ? skin.LeaderboardPawTitleIcon : null, -115, 76, 34, 34, new Color(0.79f, 0.63f, 0.40f, 0.90f), true);
            var codeDisplay = AddPixelPanel(myCode.transform, "FriendCodeDisplay", -145, -28, 560, 145, new Color(1f, 0.94f, 0.82f, 0.98f), skin != null ? skin.FriendAddCodeDisplayPanel : null);
            AddPixelText(codeDisplay.transform, "CodeText", "K7P9-X2MQ", 0, 0, 520, 116, 52, InkText(), TextAlignmentOptions.Center);
            AddFriendAddButton(myCode.transform, "COPY", "\uBCF5\uC0AC", skin != null ? skin.FriendAddCopyButton : null, null, 245, -28, 142, 145, 30, Color.white, 0, UiCommand.CloseOverlay);
            AddFriendAddButton(myCode.transform, "SHARE", "\uACF5\uC720", skin != null ? skin.FriendAddShareButton : null, null, 405, -28, 144, 145, 30, Color.white, 0, UiCommand.CloseOverlay);

            var inputSection = AddPixelPanel(card.transform, "FriendCodeInputSection", 0, -210, 970, 500, new Color(1f, 0.93f, 0.78f, 0.56f), skin != null ? skin.FriendAddCodeInputOuterPanel : null);
            AddPixelText(inputSection.transform, "Label", "\uCE5C\uAD6C \uCF54\uB4DC \uC785\uB825", -292, 170, 360, 64, 36, InkText(), TextAlignmentOptions.Left);
            AddPixelImage(inputSection.transform, "LabelPaw", skin != null ? skin.LeaderboardPawTitleIcon : null, -83, 172, 34, 34, new Color(0.79f, 0.63f, 0.40f, 0.90f), true);
            var input = AddPixelPanel(inputSection.transform, "FriendCodeInput", 0, 72, 900, 110, new Color(1f, 0.96f, 0.86f, 0.98f), skin != null ? skin.FriendAddCodeInputPanel : null);
            AddPixelText(input.transform, "Placeholder", "ABCD-1234", 0, 0, 820, 84, 46, new Color(0.45f, 0.39f, 0.31f, 0.42f), TextAlignmentOptions.Center);
            AddPixelText(inputSection.transform, "InputHint", "\u3009  8\uC790\uB9AC \uCF54\uB4DC\uB97C \uC785\uB825\uD558\uC138\uC694  \u3008", 0, -22, 640, 54, 28, InkText(), TextAlignmentOptions.Center);
            AddFriendAddButton(inputSection.transform, "SEND REQUEST", "\uC694\uCCAD \uBCF4\uB0B4\uAE30", skin != null ? skin.FriendAddRequestSendButton : null, skin != null ? skin.FriendAddRequestEnvelope : null, 0, -150, 750, 145, 50, Color.white, -190, UiCommand.CloseOverlay);
            var infoIcon = AddPixelPanel(inputSection.transform, "InfoIcon", -275, -238, 38, 38, new Color(0.90f, 0.61f, 0.13f, 0.98f), null);
            AddPixelText(infoIcon.transform, "Text", "i", 0, 0, 26, 30, 24, Color.white, TextAlignmentOptions.Center);
            AddPixelText(inputSection.transform, "Help", "\uCF54\uB4DC\uB97C \uC785\uB825\uD558\uBA74 \uC694\uCCAD\uC744 \uBCF4\uB0BC \uC218 \uC788\uC5B4\uC694", 48, -238, 620, 52, 29, InkText(), TextAlignmentOptions.Center);
            return overlay;
        }

        private Button AddFriendAddButton(Transform parent, string commandName, string display, Sprite buttonSprite, Sprite iconSprite, float x, float y, float width, float height, float fontSize, Color textColor, float iconX, UiCommand command = UiCommand.None, int param = 0)
        {
            var buttonObject = AddPixelPanel(parent, commandName, x, y, width, height, Color.white, buttonSprite);
            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            SetUiCommand(buttonObject, command, param);
            if (iconSprite != null)
            {
                AddPixelImage(buttonObject.transform, "Icon", iconSprite, iconX, 0, 96, 76, Color.white, true);
            }

            var labelX = iconSprite != null ? 70f : 0f;
            var labelWidth = iconSprite != null ? width - 210f : width - 24f;
            var label = AddPixelText(buttonObject.transform, "Text", display, labelX, 0, labelWidth, height - 20f, fontSize, textColor, TextAlignmentOptions.Center);
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Max(18f, fontSize * 0.65f);
            label.fontSizeMax = fontSize;
            return button;
        }

        private GameObject CreateFriendRequestInboxPanel(Transform parent)
        {
            var overlay = CreateDimOverlay("FriendRequestInbox", parent);
            var card = AddPixelPanel(overlay.transform, "FriendRequestCard", 0, -270, 1048, 1010, new Color(1f, 0.94f, 0.80f, 0.98f), skin != null ? skin.RequestInboxPanel : null);
            AddPixelImage(card.transform, "EnvelopeIcon", skin != null ? skin.RequestInboxMessageEnvelope : null, -350, 412, 112, 82, Color.white, true);
            AddPixelText(card.transform, "Title", "친구 요청 (3)", 0, 405, 560, 100, 58, InkText(), TextAlignmentOptions.Center);

            var close = AddPixelPanel(card.transform, "CLOSE", 438, 410, 104, 104, OrangeButton(), skin != null ? skin.RequestInboxCloseButton : null);
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();
            SetUiCommand(close, UiCommand.CloseOverlay);

            AddFriendRequestInboxRow(card.transform, "밤비냥", "B7Q2-MK9P", 2, 0, 210f);
            var requestTemplate = FindChild(card.transform, "밤비냥");
            if (requestTemplate != null)
            {
                requestTemplate.name = "RequestRowTemplate";
                requestTemplate.SetActive(false);
            }

            var rowsContent = EnsureFriendRequestRowsScroll(card.transform, 3);
            if (rowsContent != null)
            {
                AddFriendRequestInboxRow(rowsContent, "밤비냥", "B7Q2-MK9P", 2, 0, 210f);
                AddFriendRequestInboxRow(rowsContent, "루나캣", "N4YA-7QK2", 1, 1, 0f);
                AddFriendRequestInboxRow(rowsContent, "모찌", "C8PA-2ZLM", 4, 2, -210f);
            }

            AddPixelText(card.transform, "Help", "받은 요청을 확인하고 수락할 수 있어요", 0, -430, 740, 58, 29, new Color(0.66f, 0.49f, 0.28f), TextAlignmentOptions.Center);
            return overlay;
        }

        private Transform EnsureFriendRequestRowsScroll(Transform card, int rowCount)
        {
            if (card == null)
            {
                return null;
            }

            var rowsRoot = FindChild(card, "RequestRows");
            if (rowsRoot == null)
            {
                rowsRoot = AddPixelPanel(card, "RequestRows", 0, 0, 930, 620, new Color(0f, 0f, 0f, 0f), null);
            }

            var rowsRect = rowsRoot.GetComponent<RectTransform>();
            var rowsImage = rowsRoot.GetComponent<Image>();
            if (rowsImage != null)
            {
                rowsImage.raycastTarget = true;
            }

            var scrollRect = rowsRoot.GetComponent<ScrollRect>();
            if (scrollRect == null)
            {
                scrollRect = rowsRoot.AddComponent<ScrollRect>();
            }

            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.inertia = true;
            scrollRect.scrollSensitivity = 42f;

            var viewport = FindChild(rowsRoot.transform, "Viewport");
            if (viewport == null)
            {
                viewport = AddPixelPanel(rowsRoot.transform, "Viewport", 0, 0, rowsRect != null ? rowsRect.sizeDelta.x : 930f, rowsRect != null ? rowsRect.sizeDelta.y : 620f, new Color(1f, 1f, 1f, 0f), null);
            }

            var viewportRect = viewport.GetComponent<RectTransform>();
            if (viewportRect != null && rowsRect != null)
            {
                Place(viewportRect, 0, 0, rowsRect.sizeDelta.x, rowsRect.sizeDelta.y);
            }

            var viewportImage = viewport.GetComponent<Image>();
            if (viewportImage != null)
            {
                viewportImage.raycastTarget = true;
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

            var content = FindChild(viewport.transform, "Content");
            if (content == null)
            {
                content = AddPixelPanel(viewport.transform, "Content", 0, 0, rowsRect != null ? rowsRect.sizeDelta.x : 930f, Mathf.Max(rowsRect != null ? rowsRect.sizeDelta.y : 620f, 420f + Mathf.Max(0, rowCount - 1) * 210f), new Color(1f, 1f, 1f, 0f), null);
            }

            var contentRect = content.GetComponent<RectTransform>();
            if (contentRect != null)
            {
                var width = rowsRect != null ? rowsRect.sizeDelta.x : 930f;
                var viewportHeight = rowsRect != null ? rowsRect.sizeDelta.y : 620f;
                var contentHeight = Mathf.Max(viewportHeight, 420f + Mathf.Max(0, rowCount - 1) * 210f);
                Place(contentRect, 0, 0, width, contentHeight);
            }

            var contentImage = content.GetComponent<Image>();
            if (contentImage != null)
            {
                contentImage.raycastTarget = false;
            }

            for (var i = rowsRoot.transform.childCount - 1; i >= 0; i--)
            {
                var child = rowsRoot.transform.GetChild(i).gameObject;
                if (child == viewport)
                {
                    continue;
                }

                DestroyUiObject(child);
            }

            scrollRect.viewport = viewport.GetComponent<RectTransform>();
            scrollRect.content = content.GetComponent<RectTransform>();
            scrollRect.verticalNormalizedPosition = 1f;
            return content.transform;
        }





        private void AddFriendRequestInboxRow(Transform parent, string nickname, string code, int portraitIndex, int requestIndex, float y)
                {
                    var prefab = Resources.Load<GameObject>(FriendRequestRowPrefabResourcePath);
                    if (prefab == null)
                    {
                        Debug.LogError("[ChaosDiceRuntimeUI] Missing required UI row prefab at Resources/" + FriendRequestRowPrefabResourcePath + ".prefab", this);
                        return;
                    }

                    var row = Instantiate(prefab, parent, false);
                    row.name = "FriendRequestRow_" + requestIndex;
                    row.SetActive(true);
                    var rowRect = row.GetComponent<RectTransform>();
                    if (rowRect == null)
                    {
                        Debug.LogError("[ChaosDiceRuntimeUI] FriendRequestRow prefab is missing RectTransform.", row);
                        DestroyUiObject(row);
                        return;
                    }

                    rowRect.anchoredPosition = new Vector2(rowRect.anchoredPosition.x, y);
                    ApplyFriendRequestRowData(row, nickname, code, portraitIndex, requestIndex);
                }

        private void ApplyFriendRequestRowData(GameObject row, string nickname, string code, int portraitIndex, int requestIndex)
        {
            if (row == null)
            {
                return;
            }

            var nameText = FindFirstLabel(FindChild(row.transform, "Name"));
            if (nameText != null)
            {
                nameText.text = nickname;
            }

            var codeText = FindFirstLabel(FindChild(row.transform, "CodeText"));
            if (codeText != null)
            {
                codeText.text = code;
            }

            var portraitImageObject = FindChild(row.transform, "PortraitImage");
            var portraitImage = portraitImageObject != null ? portraitImageObject.GetComponent<Image>() : null;
            if (portraitImage != null && skin != null)
            {
                portraitImage.sprite = skin.GetCommanderPortraitSprite(portraitIndex);
                portraitImage.color = portraitImage.sprite != null ? Color.white : portraitImage.color;
                portraitImage.preserveAspect = true;
            }

            SetFriendRequestCommand(FindChild(row.transform, "REJECT"), UiCommand.FriendReject, requestIndex);
            SetFriendRequestCommand(FindChild(row.transform, "ACCEPT"), UiCommand.FriendAccept, requestIndex);
        }

        private void SetFriendRequestCommand(GameObject buttonObject, UiCommand command, int requestIndex)
        {
            if (buttonObject == null || buttonObject.GetComponent<Button>() == null)
            {
                return;
            }

            SetUiCommand(buttonObject, command, requestIndex);
        }

        private GameObject CreatePauseOverlayMockup(Transform parent)
        {
            var overlay = CreateDimOverlay("PauseOverlay", parent);
            var pauseCard = AddPixelPanel(overlay.transform, "PauseCard", 0, 45, 780, 822, new Color(1f, 0.94f, 0.80f, 0.98f), skin != null ? skin.PausePanel : null);
            var titleGroup = AddPixelPanel(pauseCard.transform, "PauseTitle", 0, 310, 560, 112, new Color(0f, 0f, 0f, 0f), null);
            AddPixelImage(titleGroup.transform, "PauseIcon", skin != null ? skin.PauseIcon : null, -120, 0, 64, 86, InkText(), true);
            AddPixelText(titleGroup.transform, "TitleText", "\uC77C\uC2DC\uC815\uC9C0", 50, 0, 300, 100, 54, InkText(), TextAlignmentOptions.Center);
            AddPixelImage(titleGroup.transform, "PawLeft", skin != null ? skin.PausePawIcon : null, -220, -2, 48, 42, new Color(0.79f, 0.63f, 0.40f, 0.86f), true);
            AddPixelImage(titleGroup.transform, "PawRight", skin != null ? skin.PausePawIcon : null, 220, -2, 48, 42, new Color(0.79f, 0.63f, 0.40f, 0.86f), true);
            AddPauseButton(pauseCard.transform, "RESUME", "\uC7AC\uAC1C", skin != null ? skin.PauseResumeButton : null, skin != null ? skin.PauseResumeIcon : null, 0, 170, 660, 145, 48, Color.white, -112, 0, UiCommand.Resume);
            AddPauseButton(pauseCard.transform, "RETRY", "\uC7AC\uC2DC\uC791", skin != null ? skin.PauseRestartButton : null, skin != null ? skin.PauseRestartIcon : null, 0, 0, 660, 116, 38, InkText(), -100, 0, UiCommand.Retry);
            AddPauseButton(pauseCard.transform, "MAIN", "\uBA54\uC778\uC73C\uB85C \uB3CC\uC544\uAC00\uAE30", skin != null ? skin.PauseRestartButton : null, skin != null ? skin.PauseMainHomeIcon : null, 0, -150, 660, 116, 35, InkText(), -160, 18, UiCommand.ReturnToLobby);
            AddPauseButton(pauseCard.transform, "SETTINGS", "\uC124\uC815", skin != null ? skin.PauseRestartButton : null, skin != null ? skin.PauseOptionsIcon : null, 0, -300, 660, 116, 38, InkText(), -88, 0, UiCommand.SettingsOpen);
            return overlay;
        }

        private Button AddPauseButton(Transform parent, string commandName, string display, Sprite buttonSprite, Sprite iconSprite, float x, float y, float width, float height, float fontSize, Color textColor, float iconX, float labelX, UiCommand command)
        {
            var buttonObject = AddPixelPanel(parent, commandName, x, y, width, height, Color.white, buttonSprite);
            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            SetUiCommand(buttonObject, command);
            var iconSize = commandName == "RESUME" ? 88f : 66f;
            AddPixelImage(buttonObject.transform, "Icon", iconSprite, iconX, 0, iconSize, iconSize, textColor, true);
            var textWidth = commandName == "MAIN" ? 420f : 250f;
            var label = AddPixelText(buttonObject.transform, "Text", display, labelX, 0, textWidth, height - 22, fontSize, textColor, TextAlignmentOptions.Center);
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Max(20f, fontSize * 0.65f);
            label.fontSizeMax = fontSize;
            return button;
        }

        private GameObject CreateDiceOverlayMockup(Transform parent)
        {
            var overlay = CreateDimOverlay("MockupDiceOverlay", parent);
            var card = CreateCreamCard("DiceCard", overlay.transform, new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.93f));
            AddAnchoredLabel(card.transform, "Title", "야추 타임!", new Vector2(0.16f, 0.90f), new Vector2(0.84f, 0.99f), 54, TextAlignmentOptions.Center, InkText());
            MakeMockupButton(card.transform, "CLOSE", "X", new Vector2(0.86f, 0.90f), new Vector2(0.96f, 0.99f), OrangeButton(), UiCommand.CloseOverlay);
            AddAnchoredLabel(card.transform, "StepBet", "1. 베팅액 선택", new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.88f), 32, TextAlignmentOptions.Center, InkText());
            AddAnchoredLabel(card.transform, "Gold", "보유 골드: 100", new Vector2(0.18f, 0.76f), new Vector2(0.82f, 0.82f), 26, TextAlignmentOptions.Center, InkText());
            MakeMockupButton(card.transform, "MIN", "최소", new Vector2(0.16f, 0.70f), new Vector2(0.38f, 0.76f), CreamButton(), UiCommand.StakeMin);
            MakeMockupButton(card.transform, "HALF", "1/2", new Vector2(0.40f, 0.70f), new Vector2(0.60f, 0.76f), CreamButton(), UiCommand.StakeHalf);
            MakeMockupButton(card.transform, "ALLIN", "올인", new Vector2(0.62f, 0.70f), new Vector2(0.84f, 0.76f), OrangeButton(), UiCommand.StakeAll);
            AddAnchoredLabel(card.transform, "BetAmount", "베팅  320", new Vector2(0.28f, 0.62f), new Vector2(0.72f, 0.69f), 34, TextAlignmentOptions.Center, InkText());
            AddAnchoredLabel(card.transform, "StepDice", "2. 주사위 굴리기 (무료 2회)", new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.62f), 32, TextAlignmentOptions.Center, InkText());
            AddDiceStrip(card.transform);
            AddPayoutTable(card.transform);
            AddAnchoredLabel(card.transform, "Expected", "예상 정산: 320 x 1.0 = 320 (+/-0)", new Vector2(0.10f, 0.14f), new Vector2(0.90f, 0.20f), 27, TextAlignmentOptions.Center, new Color(0.28f, 0.49f, 0.19f));
            MakeMockupButton(card.transform, "ROLL", "굴리기 (2)", new Vector2(0.08f, 0.03f), new Vector2(0.48f, 0.12f), new Color(0.12f, 0.53f, 0.86f, 1f), UiCommand.DiceRollPreview);
            MakeMockupButton(card.transform, "ROLL CONFIRM", "확정", new Vector2(0.52f, 0.03f), new Vector2(0.92f, 0.12f), GreenButton(), UiCommand.DiceConfirmMockup);
            return overlay;
        }



















        private void AddDiceStrip(Transform parent)
        {
            var strip = CreatePanel("DiceStrip", parent, new Color(0f, 0f, 0f, 0f));
            Anchor(strip.GetComponent<RectTransform>(), new Vector2(0.08f, 0.47f), new Vector2(0.92f, 0.55f));
            var layout = strip.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            var faces = new[] { 4, 1, 5, 3, 2 };
            for (var i = 0; i < faces.Length; i++)
            {
                var image = AddIcon(strip.transform, $"Dice{faces[i]}", skin != null ? skin.GetDiceSprite(faces[i], i == 0 || i == 3) : null, 88);
                image.color = image.sprite != null ? Color.white : new Color(1f, 0.82f, 0.34f, 1f);
            }
        }

        private void AddPayoutTable(Transform parent)
        {
            var table = CreatePanel("PayoutTable", parent, new Color(1f, 0.95f, 0.84f, 0.78f));
            Anchor(table.GetComponent<RectTransform>(), new Vector2(0.12f, 0.22f), new Vector2(0.88f, 0.45f));
            var layout = table.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 10, 10);
            layout.spacing = 0;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            var rows = new[] { "야추!     x4.0", "스트레이트 x2.2", "포카인드  x1.5", "풀 하우스 x1.1", "트리플    x0.4", "투 페어   x0.2", "원 페어   x0.1", "꽝        x0" };
            foreach (var row in rows)
            {
                AddInkLabel(table.transform, row, 20, TextAlignmentOptions.Center).GetComponent<LayoutElement>().preferredHeight = 35;
            }
        }

        private GameObject CreateDimOverlay(string name, Transform parent)
        {
            var overlay = CreatePanel(name, parent, new Color(0f, 0f, 0f, 0.68f));
            Stretch(overlay.GetComponent<RectTransform>());
            return overlay;
        }

        private GameObject CreateCreamCard(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var card = CreatePanel(name, parent, new Color(1f, 0.94f, 0.78f, 0.98f));
            Anchor(card.GetComponent<RectTransform>(), min, max);
            return card;
        }

        private void AddIconBox(Transform parent, Vector2 min, Vector2 max)
        {
            var box = CreatePanel("PortraitBox", parent, new Color(0.18f, 0.13f, 0.25f, 1f));
            Anchor(box.GetComponent<RectTransform>(), min, max);
            AddIcon(box.transform, "PortraitIcon", skin != null ? skin.IconCommanderUpgrade : null, 90);
        }

        private TextMeshProUGUI AddInkLabel(Transform parent, string text, float size, TextAlignmentOptions alignment)
        {
            var label = AddLabel(parent, text, size, alignment);
            label.color = InkText();
            return label;
        }



        private TextMeshProUGUI AddAnchoredLabel(Transform parent, string name, string text, Vector2 min, Vector2 max, float size, TextAlignmentOptions alignment, Color color)
        {
            var holder = new GameObject(name, typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            Anchor(holder.GetComponent<RectTransform>(), min, max);
            var label = AddLabel(holder.transform, text, size, alignment);
            label.color = color;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Max(12, size * 0.58f);
            label.fontSizeMax = size;
            Stretch(label.GetComponent<RectTransform>());
            return label;
        }

        private Button MakeMockupButton(Transform parent, string commandName, string display, Vector2 min, Vector2 max, Color color, UiCommand command = UiCommand.None, int param = 0)
        {
            var go = CreatePanel(commandName, parent, color);
            Anchor(go.GetComponent<RectTransform>(), min, max);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            SetUiCommand(go, command, param);
            var label = AddLabel(go.transform, display, 28, TextAlignmentOptions.Center);
            label.color = color == GreenButton() || color == OrangeButton() ? Color.white : InkText();
            label.enableAutoSizing = true;
            label.fontSizeMin = 14;
            label.fontSizeMax = 30;
            Stretch(label.GetComponent<RectTransform>(), 8, 8, 4, 4);
            return button;
        }

        private static void SetVisible(GameObject target, bool visible)
        {
            if (target != null)
            {
                target.SetActive(visible);
            }
        }

        private static Color InkText()
        {
            return new Color(0.094f, 0.094f, 0.094f);
        }

        private static Color OnDarkText()
        {
            return new Color(0.988f, 0.941f, 0.894f);
        }

        private static Color DisabledText()
        {
            return new Color(0.557f, 0.522f, 0.475f);
        }

        private static Color CreamText()
        {
            return new Color(1f, 0.93f, 0.72f);
        }

        private static Color GreenButton()
        {
            return new Color(0.39f, 0.67f, 0.17f, 1f);
        }

        private static Color OrangeButton()
        {
            return new Color(0.96f, 0.62f, 0.08f, 1f);
        }

        private static Color CreamButton()
        {
            return new Color(1f, 0.92f, 0.78f, 1f);
        }
    }
}
