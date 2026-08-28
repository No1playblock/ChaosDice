using ChaosDice.UI;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    internal sealed class FriendScreen
    {
        private readonly System.Func<ChaosDiceUiSkin> skinAccessor;
        private readonly System.Func<GameObject> leaderboardPanelAccessor;
        private readonly System.Func<int> selectedCommanderIndexAccessor;
        private readonly System.Func<GameLoopManager> managerAccessor;
        private readonly System.Func<Canvas> canvasAccessor;
        private readonly System.Action bindButtonActions;
        private readonly System.Action refreshMainLobbyNotificationBadgeVisualV2;
        private readonly System.Action ensureCommanderUpgradeRoster;

        internal FriendScreen(
            System.Func<ChaosDiceUiSkin> skinAccessor,
            System.Func<GameObject> leaderboardPanelAccessor,
            System.Func<int> selectedCommanderIndexAccessor,
            System.Func<GameLoopManager> managerAccessor,
            System.Func<Canvas> canvasAccessor,
            bool socialFriendFeaturesEnabled,
            System.Action bindButtonActions,
            System.Action refreshMainLobbyNotificationBadgeVisualV2,
            System.Action ensureCommanderUpgradeRoster)
        {
            this.skinAccessor = skinAccessor ?? throw new System.ArgumentNullException(nameof(skinAccessor));
            this.leaderboardPanelAccessor = leaderboardPanelAccessor ?? throw new System.ArgumentNullException(nameof(leaderboardPanelAccessor));
            this.selectedCommanderIndexAccessor = selectedCommanderIndexAccessor ?? throw new System.ArgumentNullException(nameof(selectedCommanderIndexAccessor));
            this.managerAccessor = managerAccessor ?? throw new System.ArgumentNullException(nameof(managerAccessor));
            this.canvasAccessor = canvasAccessor ?? throw new System.ArgumentNullException(nameof(canvasAccessor));
            SocialFriendFeaturesEnabled = socialFriendFeaturesEnabled;
            this.bindButtonActions = bindButtonActions ?? throw new System.ArgumentNullException(nameof(bindButtonActions));
            this.refreshMainLobbyNotificationBadgeVisualV2 = refreshMainLobbyNotificationBadgeVisualV2 ?? throw new System.ArgumentNullException(nameof(refreshMainLobbyNotificationBadgeVisualV2));
            this.ensureCommanderUpgradeRoster = ensureCommanderUpgradeRoster ?? throw new System.ArgumentNullException(nameof(ensureCommanderUpgradeRoster));
        }

        private ChaosDiceUiSkin skin => skinAccessor();
        private GameObject leaderboardPanel => leaderboardPanelAccessor();
        private int selectedCommanderIndex => selectedCommanderIndexAccessor();
        private GameLoopManager manager => managerAccessor();
        private Canvas canvas => canvasAccessor();
        private readonly bool SocialFriendFeaturesEnabled;

        private void BindButtonActions() => bindButtonActions();
        private void RefreshMainLobbyNotificationBadgeVisualV2() => refreshMainLobbyNotificationBadgeVisualV2();
        private void EnsureCommanderUpgradeRoster() => ensureCommanderUpgradeRoster();

        private const string FriendRequestRowPrefabResourcePath = "UI/Rows/FriendRequestRow";
        private GameObject friendAddPanel;
        private GameObject friendRequestPanel;
        private int socialRequestCount = 3;
        private bool incomingFriendRequestsInitialized;
        private readonly List<FriendRequestEntry> incomingFriendRequests = new List<FriendRequestEntry>();

        internal GameObject FriendAddPanel
        {
            get => friendAddPanel;
            set => friendAddPanel = value;
        }

        internal GameObject FriendRequestPanel
        {
            get => friendRequestPanel;
            set => friendRequestPanel = value;
        }

        internal int SocialRequestCount => socialRequestCount;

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

        internal void RefreshFriendRequestInbox()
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

        internal void UpgradeCurrentCommander()
        {
            if (manager == null)
            {
                return;
            }

            var upgraded = GameLoopRequestBus.RequestCommanderBranchUpgrade(selectedCommanderIndex, "passive", 60);
            var message = upgraded ? "\uB7AD\uD06C\uC5C5 \uC644\uB8CC" : "\uD30C\uD3B8\uC774 \uBD80\uC871\uD558\uAC70\uB098 \uCD5C\uB300 \uB7AD\uD06C\uC785\uB2C8\uB2E4";
            SetFirstLabelText(canvas, "CommanderHero", message);
            EnsureCommanderUpgradeRoster();
            BindButtonActions();
        }

        internal void RespondFriendRequest(int requestIndex)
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

        internal GameObject CreateFriendAddMockup(Transform parent)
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

        internal GameObject CreateFriendRequestInboxPanel(Transform parent)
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

        internal void AddFriendRequestInboxRow(Transform parent, string nickname, string code, int portraitIndex, int requestIndex, float y)
                {
                    var prefab = Resources.Load<GameObject>(FriendRequestRowPrefabResourcePath);
                    if (prefab == null)
                    {
                        Debug.LogError("[ChaosDiceRuntimeUI] Missing required UI row prefab at Resources/" + FriendRequestRowPrefabResourcePath + ".prefab", friendRequestPanel);
                        return;
                    }

                    var row = Object.Instantiate(prefab, parent, false);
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
    }
}
