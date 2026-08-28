using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;
using static ChaosDice.CommanderQueries;
using static ChaosDice.RuntimeUiDomainQueries;

namespace ChaosDice
{
    internal sealed partial class CommanderScreen
    {
        private readonly System.Func<ChaosDiceUiSkin> skinAccessor;
        private readonly System.Func<GameLoopManager> managerAccessor;
        private readonly System.Func<GameObject> commanderPanelAccessor;
        private readonly System.Func<ChuruScreen> churuScreenAccessor;
        private readonly System.Func<int> socialRequestCountAccessor;
        private readonly System.Action<string> activeLobbyScreenSetter;
        private readonly System.Action bindButtonActions;
        private readonly System.Action refreshLobbySilverBellAmountLabels;
        private readonly System.Func<Transform, bool> tryCloneMainLobbyTopResourceBar;
        private readonly System.Action<GameState> applyMockupScreenRuntimeVisibility;
        private readonly System.Action<Transform, string, float> addSizedBottomNav;
        private readonly System.Func<string, Sprite> abilityIconSprite;
        private readonly System.Action<bool> markLobbyVisualV2Dirty;

        internal CommanderScreen(
            System.Func<ChaosDiceUiSkin> skinAccessor,
            System.Func<GameLoopManager> managerAccessor,
            System.Func<GameObject> commanderPanelAccessor,
            System.Func<ChuruScreen> churuScreenAccessor,
            System.Func<int> socialRequestCountAccessor,
            System.Action<string> activeLobbyScreenSetter,
            string lobbyScreenCommanderUpgrade,
            string lobbySelectedPointerName,
            System.Action bindButtonActions,
            System.Action refreshLobbySilverBellAmountLabels,
            System.Func<Transform, bool> tryCloneMainLobbyTopResourceBar,
            System.Action<GameState> applyMockupScreenRuntimeVisibility,
            System.Action<Transform, string, float> addSizedBottomNav,
            System.Func<string, Sprite> abilityIconSprite,
            System.Action<bool> markLobbyVisualV2Dirty)
        {
            this.skinAccessor = skinAccessor ?? throw new System.ArgumentNullException(nameof(skinAccessor));
            this.managerAccessor = managerAccessor ?? throw new System.ArgumentNullException(nameof(managerAccessor));
            this.commanderPanelAccessor = commanderPanelAccessor ?? throw new System.ArgumentNullException(nameof(commanderPanelAccessor));
            this.churuScreenAccessor = churuScreenAccessor ?? throw new System.ArgumentNullException(nameof(churuScreenAccessor));
            this.socialRequestCountAccessor = socialRequestCountAccessor ?? throw new System.ArgumentNullException(nameof(socialRequestCountAccessor));
            this.activeLobbyScreenSetter = activeLobbyScreenSetter ?? throw new System.ArgumentNullException(nameof(activeLobbyScreenSetter));
            LobbyScreenCommanderUpgrade = lobbyScreenCommanderUpgrade ?? throw new System.ArgumentNullException(nameof(lobbyScreenCommanderUpgrade));
            LobbySelectedPointerName = lobbySelectedPointerName ?? throw new System.ArgumentNullException(nameof(lobbySelectedPointerName));
            this.bindButtonActions = bindButtonActions ?? throw new System.ArgumentNullException(nameof(bindButtonActions));
            this.refreshLobbySilverBellAmountLabels = refreshLobbySilverBellAmountLabels ?? throw new System.ArgumentNullException(nameof(refreshLobbySilverBellAmountLabels));
            this.tryCloneMainLobbyTopResourceBar = tryCloneMainLobbyTopResourceBar ?? throw new System.ArgumentNullException(nameof(tryCloneMainLobbyTopResourceBar));
            this.applyMockupScreenRuntimeVisibility = applyMockupScreenRuntimeVisibility ?? throw new System.ArgumentNullException(nameof(applyMockupScreenRuntimeVisibility));
            this.addSizedBottomNav = addSizedBottomNav ?? throw new System.ArgumentNullException(nameof(addSizedBottomNav));
            this.abilityIconSprite = abilityIconSprite ?? throw new System.ArgumentNullException(nameof(abilityIconSprite));
            this.markLobbyVisualV2Dirty = markLobbyVisualV2Dirty ?? throw new System.ArgumentNullException(nameof(markLobbyVisualV2Dirty));
        }

        private ChaosDiceUiSkin skin => skinAccessor();
        private GameLoopManager manager => managerAccessor();
        private GameObject commanderPanel => commanderPanelAccessor();
        private ChuruScreen churuScreen => churuScreenAccessor();
        private int socialRequestCount => socialRequestCountAccessor();
        private string activeLobbyScreen { set => activeLobbyScreenSetter(value); }
        private readonly string LobbyScreenCommanderUpgrade;
        private readonly string LobbySelectedPointerName;

        private void BindButtonActions() => bindButtonActions();
        private void RefreshLobbySilverBellAmountLabels() => refreshLobbySilverBellAmountLabels();
        private bool TryCloneMainLobbyTopResourceBar(Transform commanderUpgradeRoot) =>
            tryCloneMainLobbyTopResourceBar(commanderUpgradeRoot);
        private void ApplyMockupScreenRuntimeVisibility(GameState state) =>
            applyMockupScreenRuntimeVisibility(state);
        private void AddSizedBottomNav(Transform parent, string selected, float bottom) =>
            addSizedBottomNav(parent, selected, bottom);
        private Sprite AbilityIconSprite(string key) => abilityIconSprite(key);
        private void MarkLobbyVisualV2Dirty(bool changed) => markLobbyVisualV2Dirty(changed);

        private CommanderProfile[] GetCommanderProfiles() => CommanderQueries.GetCommanderProfiles(manager);
        private int GetCommanderBranchRank(CommanderProfile commander, string branchId) =>
            CommanderQueries.GetCommanderBranchRank(manager, commander, branchId);
        private int GetCommanderTrackRankV2(CommanderProfile commander, bool ultimate) =>
            CommanderQueries.GetCommanderTrackRankV2(manager, commander, ultimate);
        private int GetCommanderMasteryRankV2(CommanderProfile commander) =>
            CommanderQueries.GetCommanderMasteryRankV2(manager, commander);

        internal GameObject CommanderUpgradePanel
        {
            get => commanderUpgradePanel;
            set => commanderUpgradePanel = value;
        }

        internal GameObject CommanderDetailUpgradeOverlayPanel
        {
            get => commanderDetailUpgradeOverlayPanel;
            set => commanderDetailUpgradeOverlayPanel = value;
        }

        // #19 v6 (2026-07-23): 값은 MetaConstants가 단일 소유한다 — 여기서 재정의하지 말 것.
        private const int CommanderUpgradeV2BranchMaxRank = MetaConstants.MAX_RANK;
        private static readonly int CommanderUpgradeV2TrackMaxRank = MetaConstants.MAX_RANK * CommanderUpgradeV2BranchCount;
        private static readonly int CommanderUpgradeV2MasteryMaxRank = MetaConstants.MAX_RANK * CommanderUpgradeV2MasteryBranchCount;
        private const int CommanderUpgradeV2ResetCost = MetaConstants.SHARD_RESET_COST;
        private bool commanderDetailUltimateTab;

        private void BuildCommanderDetailUpgradeOverlayV2(Transform parent, int commanderIndex)
        {
            var profiles = GetCommanderProfiles();
            if (profiles == null || profiles.Length == 0)
            {
                return;
            }

            commanderIndex = Mathf.Clamp(commanderIndex, 0, profiles.Length - 1);
            var commander = profiles[commanderIndex];
            var card = AddPixelPanel(parent, "DetailUpgradeModal", 0, 0, 1080, 1920, ChaosDiceUiPalette.PanelCream, skin != null ? skin.CommanderOverlayMainPanel : null);
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = Vector2.zero;
            cardRect.anchorMax = Vector2.one;
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.offsetMin = new Vector2(40f, 42.04492f);
            cardRect.offsetMax = new Vector2(-40f, 12.04492f);
            card.GetComponent<Image>().color = ChaosDiceUiPalette.PanelCream;

            var close = AddPixelPanel(card.transform, "CLOSE", 0, 0, 96, 96, OrangeButton(), skin != null ? skin.CommanderOverlayCloseButton : null);
            var closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = Vector2.one;
            closeRect.anchorMax = Vector2.one;
            closeRect.pivot = new Vector2(0.5f, 0.5f);
            closeRect.anchoredPosition = new Vector2(-85f, -82f);
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();
            SetUiCommand(close, UiCommand.CloseOverlay);
            closeButton.onClick.AddListener(CloseCommanderDetailUpgradeOverlay);

            AddPixelText(card.transform, "CommanderName", commander.DisplayName, 0, 795.6906f, 351.8506f, 115.7212f, 102, InkText(), TextAlignmentOptions.Center);

            var headerDivider = AddPixelPanel(card.transform, "HeaderDivider", 0, 735.83f, 969.9f, 4, ChaosDiceUiPalette.FrameWood, null);
            headerDivider.GetComponent<Image>().color = ChaosDiceUiPalette.FrameWood;
            headerDivider.GetComponent<Image>().raycastTarget = false;

            AddPixelImage(card.transform, "CommanderFullBody", CommanderUpgradeFullBody(commander), -228.52f, 499.2635f, 342.9548f, 435.4729f, Color.white, true);
            AddPixelText(card.transform, "StyleTagline", GetCommanderStyle(commander), 263, 597, 440, 80, 68, InkText(), TextAlignmentOptions.Center);
            var mastery = AddPixelPanel(card.transform, "MasteryInfo", 255, 475, 326.095f, 87.4065f, ChaosDiceUiPalette.PanelBrownDeep, skin != null ? skin.CommanderOverlayMasteryBar : null);
            mastery.GetComponent<Image>().color = ChaosDiceUiPalette.PanelBrownDeep;
            var masteryPaw = skin != null && skin.CommanderOverlayPawDividerLeft != null
                ? skin.CommanderOverlayPawDividerLeft
                : skin != null ? skin.LeaderboardPawTitleIcon : null;
            AddPixelImage(mastery.transform, "PawIcon", masteryPaw, -138.1f, 0, 104, 104, ChaosDiceUiPalette.TextOnDark, true);
            AddPixelText(mastery.transform, "Label", "숙련", -42.9f, 0, 96, 64, 44, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
            AddPixelText(mastery.transform, "Value", "0/" + CommanderUpgradeV2MasteryMaxRank, 87.1f, 0, 150, 64, 44, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);

            var tabs = AddPixelPanel(card.transform, "TrackTabs", 0, 176, 966, 178, Color.clear, null);
            tabs.GetComponent<Image>().raycastTarget = false;

            var passiveHit = AddPixelPanel(tabs.transform, "PASSIVE TAB", -215.06f, 0, 426.61f, 158, CommanderDetailSelectedTabColorV2, null);
            var passiveButton = passiveHit.AddComponent<Button>();
            passiveButton.targetGraphic = passiveHit.GetComponent<Image>();
            SetUiCommand(passiveHit, UiCommand.TrackPassive);
            passiveButton.onClick.AddListener(() => SetCommanderDetailTrack(false));
            AddPixelText(passiveHit.transform, "PassiveTabLabel", "패시브", 0, 22, 300, 60, 52, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelText(passiveHit.transform, "PassiveTabProgress", "강화 0/" + CommanderUpgradeV2TrackMaxRank, 0, -37, 300, 46, 38, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var passiveBadge = AddPixelPanel(passiveHit.transform, "UpgradeBadge", 128, 66, 123.0768f, 52.3003f, ChaosDiceUiPalette.BtnPrimaryCta, null);
            AddPixelText(passiveBadge.transform, "Text", "❗강화", 0, 0, 120, 46, 32, Color.white, TextAlignmentOptions.Center);

            var ultimateHit = AddPixelPanel(tabs.transform, "ULTIMATE TAB", 213.88f, 0, 427.76f, 158, Color.white, null);
            var ultimateButton = ultimateHit.AddComponent<Button>();
            ultimateButton.targetGraphic = ultimateHit.GetComponent<Image>();
            SetUiCommand(ultimateHit, UiCommand.TrackUltimate);
            ultimateButton.onClick.AddListener(() => SetCommanderDetailTrack(true));
            AddPixelText(ultimateHit.transform, "UltimateTabLabel", "궁극", 0, 22, 300, 60, 52, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelText(ultimateHit.transform, "UltimateTabProgress", "강화 0/" + CommanderUpgradeV2TrackMaxRank, 0, -37, 300, 46, 38, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var ultimateBadge = AddPixelPanel(ultimateHit.transform, "UpgradeBadge", 128, 66, 123.0768f, 52.3003f, ChaosDiceUiPalette.BtnPrimaryCta, null);
            AddPixelText(ultimateBadge.transform, "Text", "❗강화", 0, 0, 120, 46, 32, Color.white, TextAlignmentOptions.Center);

            var titleRow = AddPixelPanel(card.transform, "TrackTitleRow", 0, 33, 700, 64, Color.clear, null);
            titleRow.GetComponent<Image>().raycastTarget = false;
            var titleRowLayout = titleRow.AddComponent<HorizontalLayoutGroup>();
            titleRowLayout.childAlignment = TextAnchor.MiddleCenter;
            titleRowLayout.spacing = 18;
            titleRowLayout.childControlWidth = true;
            titleRowLayout.childControlHeight = false;
            titleRowLayout.childForceExpandWidth = false;
            titleRowLayout.childForceExpandHeight = false;

            var titlePawLeftSprite = skin != null && skin.CommanderOverlayPawDividerLeft != null
                ? skin.CommanderOverlayPawDividerLeft
                : skin != null ? skin.LeaderboardPawTitleIcon : null;
            var titlePawLeft = AddPixelImage(titleRow.transform, "PawLeft", titlePawLeftSprite, 0, 0, 58, 58, ChaosDiceUiPalette.FrameWood, true);
            var titlePawLeftLayout = titlePawLeft.gameObject.AddComponent<LayoutElement>();
            titlePawLeftLayout.preferredWidth = 58;
            titlePawLeftLayout.preferredHeight = 58;

            var trackTitle = AddLabel(titleRow.transform, "어빌리티", 56, TextAlignmentOptions.Center);
            trackTitle.gameObject.name = "TrackTitle";
            trackTitle.color = ChaosDiceUiPalette.TextBody;
            trackTitle.enableAutoSizing = true;
            trackTitle.fontSizeMin = 30.8f;
            trackTitle.fontSizeMax = 56;
            trackTitle.enableWordWrapping = false;
            var trackTitleLayout = trackTitle.GetComponent<LayoutElement>();
            trackTitleLayout.preferredHeight = 64;
            trackTitleLayout.flexibleWidth = 0;
            var trackTitleFitter = trackTitle.gameObject.AddComponent<ContentSizeFitter>();
            trackTitleFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            trackTitleFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            var titlePawRightSprite = skin != null && skin.CommanderOverlayPawDividerRight != null
                ? skin.CommanderOverlayPawDividerRight
                : skin != null ? skin.LeaderboardPawTitleIcon : null;
            var titlePawRight = AddPixelImage(titleRow.transform, "PawRight", titlePawRightSprite, 0, 0, 58, 58, ChaosDiceUiPalette.FrameWood, true);
            var titlePawRightLayout = titlePawRight.gameObject.AddComponent<LayoutElement>();
            titlePawRightLayout.preferredWidth = 58;
            titlePawRightLayout.preferredHeight = 58;

            var trackInfo = AddPixelPanel(card.transform, "TrackInfo", 0, -49.8737f, 800, 85.7473f, Color.clear, null);
            trackInfo.GetComponent<Image>().raycastTarget = false;
            var trackInfoLayout = trackInfo.AddComponent<VerticalLayoutGroup>();
            trackInfoLayout.childAlignment = TextAnchor.MiddleCenter;
            trackInfoLayout.spacing = 6;
            trackInfoLayout.childControlWidth = true;
            trackInfoLayout.childControlHeight = true;
            trackInfoLayout.childForceExpandWidth = false;
            trackInfoLayout.childForceExpandHeight = false;
            var trackDescription = AddPixelText(trackInfo.transform, "TrackDescription", string.Empty, 0, 0, 800, 104, 38, InkText(), TextAlignmentOptions.Center);
            var trackDescriptionLayout = trackDescription.transform.parent.gameObject.AddComponent<LayoutElement>();
            trackDescriptionLayout.preferredWidth = 800;
            trackDescriptionLayout.preferredHeight = 104;

            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                AddCommanderUpgradeV2BranchCard(card.transform, i, -204f - i * 205f);
            }

            var reset = AddPixelPanel(card.transform, "TRACK RESET", 0, -784, 650, 100, ChaosDiceUiPalette.PanelCream, skin != null ? skin.CommanderOverlayV2ResetButton : null);
            reset.GetComponent<Image>().color = ChaosDiceUiPalette.PanelCream;
            var resetButton = reset.AddComponent<Button>();
            resetButton.targetGraphic = reset.GetComponent<Image>();
            SetUiCommand(reset, UiCommand.TrackResetOpen);
            resetButton.onClick.AddListener(OpenCommanderTrackResetConfirmation);
            var resetIcon = AddPixelText(reset.transform, "ResetIcon", "↻", -230, 0, 60, 60, 48, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            if (resetIcon.font == null || !resetIcon.font.HasCharacter('↻'))
            {
                SetVisible(resetIcon.transform.parent.gameObject, false);
            }
            AddPixelText(reset.transform, "Text", "패시브 리셋", -63, 0, 260, 60, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelText(reset.transform, "Dot", "·", 76, 0, 24, 60, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelImage(reset.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null, 136, 0, 58, 58, Color.white, true);
            AddPixelText(reset.transform, "Cost", CommanderUpgradeV2ResetCost.ToString(), 220, 0, 120, 54, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

            AddCommanderTrackResetConfirmation(card.transform);
            RefreshCommanderDetailUpgradeOverlayPartsV2(card.transform, commander);
        }

        private void AddCommanderUpgradeV2BranchCard(Transform parent, int index, float y)
        {
            var letter = ((char)('A' + index)).ToString();
            var branch = AddPixelPanel(parent, "BranchCard" + letter, 0, y, 880, 200, ChaosDiceUiPalette.PanelSunken, skin != null ? skin.CommanderOverlayV2BranchPanel : null);
            branch.GetComponent<Image>().color = ChaosDiceUiPalette.PanelSunken;
            AddPixelImage(branch.transform, "Icon", null, -338, 0, 147.25f, 147.2499f, Color.white, true);

            var titleRow = AddPixelPanel(branch.transform, "TitleRow", -10.25f, 55.6f, 479.5f, 48, Color.clear, null);
            titleRow.GetComponent<Image>().raycastTarget = false;
            var titleRowLayout = titleRow.AddComponent<HorizontalLayoutGroup>();
            titleRowLayout.childAlignment = TextAnchor.MiddleLeft;
            titleRowLayout.spacing = 34;
            titleRowLayout.childControlWidth = true;
            titleRowLayout.childControlHeight = false;
            titleRowLayout.childForceExpandWidth = false;
            titleRowLayout.childForceExpandHeight = false;

            var title = AddLabel(titleRow.transform, "갈래", 44, TextAlignmentOptions.Left);
            title.gameObject.name = "Title";
            title.color = ChaosDiceUiPalette.TextBody;
            title.enableAutoSizing = true;
            title.fontSizeMin = 24.2f;
            title.fontSizeMax = 44;
            title.enableWordWrapping = false;
            var titleLayout = title.GetComponent<LayoutElement>();
            titleLayout.preferredHeight = 48;
            titleLayout.flexibleWidth = 0;
            var titleFitter = title.gameObject.AddComponent<ContentSizeFitter>();
            titleFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            titleFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            var pips = new GameObject("Pips", typeof(RectTransform));
            pips.transform.SetParent(titleRow.transform, false);
            Place(pips.GetComponent<RectTransform>(), 0, 0, 182, 48);
            var pipsLayout = pips.AddComponent<LayoutElement>();
            pipsLayout.preferredWidth = 182;
            pipsLayout.preferredHeight = 48;
            EnsureCommanderUpgradeV2RankPipCount(branch.transform);

            var description = AddPixelText(branch.transform, "Description", string.Empty, -11, -2, 481, 78, 36, InkText(), TextAlignmentOptions.Left);
            description.overflowMode = TextOverflowModes.Ellipsis;

            var divider = AddPixelPanel(branch.transform, "Divider", -30, -47.5f, 450, 2, Color.clear, null);
            divider.GetComponent<Image>().raycastTarget = false;
            var dividerLayout = divider.AddComponent<HorizontalLayoutGroup>();
            dividerLayout.childAlignment = TextAnchor.MiddleCenter;
            dividerLayout.spacing = 8;
            dividerLayout.childControlWidth = false;
            dividerLayout.childControlHeight = false;
            dividerLayout.childForceExpandWidth = false;
            dividerLayout.childForceExpandHeight = false;
            for (var dashIndex = 0; dashIndex < 20; dashIndex++)
            {
                var dash = AddPixelImage(divider.transform, "Dash" + dashIndex, null, 0, 0, 14, 2, ChaosDiceUiPalette.FrameWood, false);
                dash.color = ChaosDiceUiPalette.FrameWood;
            }

            var next = AddPixelPanel(branch.transform, "NextValue", -27.5f, -68.6f, 445, 27.3789f, Color.clear, null);
            next.GetComponent<Image>().raycastTarget = false;
            AddPixelText(next.transform, "Text", "해금 → 효과", 0, 0, 445, 36, 34, ChaosDiceUiPalette.Brown, TextAlignmentOptions.Left);

            var upgrade = AddPixelPanel(branch.transform, "UPGRADE", 316.6f, 0, 206.8951f, 139.9479f, Color.white, skin != null ? skin.CommanderOverlayV2UpgradeButton : null);
            var button = upgrade.AddComponent<Button>();
            button.targetGraphic = upgrade.GetComponent<Image>();
            SetUiCommand(upgrade, UiCommand.BranchUpgrade, index);
            var captured = index;
            button.onClick.AddListener(() => UpgradeCommanderDetailBranchV2(captured));
            upgrade.GetComponent<Image>().color = ChaosDiceUiPalette.BtnPrimaryCta;
            var action = AddPixelText(upgrade.transform, "Action", "해금", 0, 32, 180, 52, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelImage(upgrade.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null, -51, -23, 58, 58, Color.white, true);
            var cost = AddPixelText(upgrade.transform, "Cost", MetaConstants.RankCost(1).ToString(), 34, -23, 112, 52, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            if (skin != null && skin.CommanderOverlayV2ButtonFontMaterial != null)
            {
                action.fontSharedMaterial = skin.CommanderOverlayV2ButtonFontMaterial;
                cost.fontSharedMaterial = skin.CommanderOverlayV2ButtonFontMaterial;
            }
        }

        private void AddCommanderTrackResetConfirmation(Transform parent)
        {
            var overlay = AddPixelPanel(parent, "TrackResetConfirmation", 0, 0, 1080, 1920, ChaosDiceUiPalette.Scrim, null);
            var panel = AddPixelPanel(overlay.transform, "Panel", 0, 0, 760, 410, ChaosDiceUiPalette.PanelCream, skin != null ? skin.CommanderOverlayMainPanel : null);
            panel.GetComponent<Image>().color = ChaosDiceUiPalette.PanelCream;
            AddPixelText(panel.transform, "Title", "트랙 강화를 초기화할까요?", 0, 112, 650, 68, 43, InkText(), TextAlignmentOptions.Center);
            AddPixelText(panel.transform, "Body", "현재 트랙의 A/B/C 랭크만 0이 되고\n투자 방울에서 수수료 " + CommanderUpgradeV2ResetCost + "을 뺀 만큼 돌려받습니다.", 0, 25, 640, 100, 29, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var cancel = AddPixelPanel(panel.transform, "CANCEL", -170, -120, 280, 82, CreamButton(), skin != null ? skin.CommanderOverlayResetButton : null);
            var cancelButton = cancel.AddComponent<Button>();
            cancelButton.targetGraphic = cancel.GetComponent<Image>();
            SetUiCommand(cancel, UiCommand.TrackResetCancel);
            cancelButton.onClick.AddListener(() => SetVisible(overlay, false));
            AddPixelText(cancel.transform, "Text", "취소", 0, 0, 220, 54, 32, InkText(), TextAlignmentOptions.Center);
            var confirm = AddPixelPanel(panel.transform, "CONFIRM", 170, -120, 280, 82, OrangeButton(), skin != null ? skin.CommanderOverlayV2UpgradeButton : null);
            var confirmButton = confirm.AddComponent<Button>();
            confirmButton.targetGraphic = confirm.GetComponent<Image>();
            SetUiCommand(confirm, UiCommand.TrackResetConfirm);
            confirmButton.onClick.AddListener(ResetCommanderDetailTrackV2);
            AddPixelText(confirm.transform, "Text", "초기화", 0, 0, 220, 54, 32, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            SetVisible(overlay, false);
        }

        private void RefreshCommanderDetailUpgradeOverlayPartsV2(Transform modal, CommanderProfile commander)
        {
            if (modal == null || commander == null)
            {
                return;
            }

            var passiveRank = GetCommanderTrackRankV2(commander, false);
            var ultimateRank = GetCommanderTrackRankV2(commander, true);
            SetChildImageSprite(modal, "CommanderFullBody", CommanderUpgradeFullBody(commander));
            SetChildLabelText(modal, "CommanderName", commander.DisplayName);
            SetChildLabelText(modal, "StyleTagline", GetCommanderStyle(commander));
            SetInfoPillValue(modal, "MasteryInfo", (passiveRank + ultimateRank) + "/" + CommanderUpgradeV2MasteryMaxRank);

            var tabs = FindChild(modal, "TrackTabs");
            if (tabs != null)
            {
                SetChildLabelText(tabs.transform, "PassiveTabProgress", "강화 " + passiveRank + "/" + CommanderUpgradeV2TrackMaxRank);
                SetChildLabelText(tabs.transform, "UltimateTabProgress", "강화 " + ultimateRank + "/" + CommanderUpgradeV2TrackMaxRank);
                var passiveTab = FindChild(tabs.transform, "PASSIVE TAB");
                var ultimateTab = FindChild(tabs.transform, "ULTIMATE TAB");
                ApplyCommanderDetailTabVisualV2(passiveTab, !commanderDetailUltimateTab);
                ApplyCommanderDetailTabVisualV2(ultimateTab, commanderDetailUltimateTab);
                UseSharedCommanderDetailTabSpriteV2(passiveTab, ultimateTab);
                SetVisible(FindChild(passiveTab != null ? passiveTab.transform : null, "UpgradeBadge"), HasAffordableBranchV2(commander, false));
                SetVisible(FindChild(ultimateTab != null ? ultimateTab.transform : null, "UpgradeBadge"), HasAffordableBranchV2(commander, true));
            }

            SetChildLabelText(modal, "TrackTitle", GetCommanderAbilityNameV2(commander, commanderDetailUltimateTab));
            SetChildLabelText(modal, "TrackDescription", GetCommanderAbilityDescriptionV2(commander, commanderDetailUltimateTab));

            var branches = GetCommanderBranchesV2(commander, commanderDetailUltimateTab);
            for (var i = 0; i < branches.Length; i++)
            {
                RefreshCommanderUpgradeV2BranchCard(modal, commander, i, branches[i]);
            }

            var reset = FindChild(modal, "TRACK RESET");
            if (reset != null)
            {
                SetChildLabelText(reset.transform, "Text", (commanderDetailUltimateTab ? "궁극" : "패시브") + " 리셋");
                SetChildImageSprite(reset.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null);
                SetChildLabelText(reset.transform, "Cost", CommanderUpgradeV2ResetCost.ToString());
                var button = reset.GetComponent<Button>();
                if (button != null)
                {
                    var trackRank = commanderDetailUltimateTab ? ultimateRank : passiveRank;
                    button.interactable = trackRank > 0 && GetMetaSilverBellCount(manager) >= CommanderUpgradeV2ResetCost;
                }
            }
        }

        private bool HasAffordableBranchV2(CommanderProfile commander, bool ultimate)
        {
            if (commander == null)
            {
                return false;
            }

            var bells = GetMetaSilverBellCount(manager);
            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                var rank = GetCommanderBranchRank(commander, CommanderBranchIdV2(ultimate, i));
                if (rank < CommanderUpgradeV2BranchMaxRank && bells >= MetaConstants.RankCost(rank + 1))
                {
                    return true;
                }
            }

            return false;
        }


        // 메타 강화 3축 — A 효과강화 / B 효율·회전 / C 고유 (커맨더-어빌리티-데이터.md §R8)
        private static string MetaBranchIconKey(int index)
        {
            switch (index)
            {
                case 0: return "meta_amplify";
                case 1: return "meta_cycle";
                case 2: return "meta_unique";
                default: return null;
            }
        }

        private void RefreshCommanderUpgradeV2BranchCard(Transform modal, CommanderProfile commander, int index, CommanderBranchDisplay data)
        {
            var letter = ((char)('A' + index)).ToString();
            var card = FindChild(modal, "BranchCard" + letter);
            if (card == null)
            {
                return;
            }

            var rank = GetCommanderBranchRank(commander, CommanderBranchIdV2(commanderDetailUltimateTab, index));
            SetChildLabelText(card.transform, "Title", data.Name);
            SetChildImageSprite(card.transform, "Icon", AbilityIconSprite(MetaBranchIconKey(index)));
            var current = rank > 0 && data.Values != null && data.Values.Length >= rank ? data.Values[rank - 1] : string.Empty;
            SetChildLabelText(card.transform, "Description", rank == 0 ? "미해금 — 강화하면 열려요." : data.Description.Replace("{v}", current));
            SetLabelColor(card.transform, "Description", rank == 0 ? ChaosDiceUiPalette.TextDisabled : ChaosDiceUiPalette.TextBody);
            SetCommanderUpgradeV2RankPips(card.transform, rank);

            var next = FindChild(card.transform, "NextValue");
            if (next != null)
            {
                var preview = rank >= CommanderUpgradeV2BranchMaxRank ? "최대 강화" : (rank == 0 ? "해금 → " : "다음 → ") + data.Values[Mathf.Clamp(rank, 0, data.Values.Length - 1)];
                SetChildLabelText(next.transform, "Text", preview);
            }

            var upgrade = FindChild(card.transform, "UPGRADE");
            if (upgrade != null)
            {
                var cost = MetaConstants.RankCost(rank + 1);   // 현재 랭크 -> 다음 랭크 비용 (#19 F2)
                SetChildLabelText(upgrade.transform, "Action", rank >= CommanderUpgradeV2BranchMaxRank ? "MAX" : rank == 0 ? "해금" : "강화");
                SetChildLabelText(upgrade.transform, "Cost", rank >= CommanderUpgradeV2BranchMaxRank ? string.Empty : cost.ToString());
                SetChildImageSprite(upgrade.transform, "SilverBellIcon", rank >= CommanderUpgradeV2BranchMaxRank ? null : (skin != null ? skin.IconPermanentBell : null));
                var button = upgrade.GetComponent<Button>();
                if (button != null)
                {
                    button.interactable = rank < CommanderUpgradeV2BranchMaxRank && GetMetaSilverBellCount(manager) >= cost;
                }
            }
        }

        private void SetLabelColor(Transform root, string childName, Color color)
        {
            var child = FindChild(root, childName);
            var label = FindFirstLabel(child);
            if (label != null)
            {
                label.color = color;
            }
        }

        internal void SetCommanderDetailTrack(bool ultimate)
        {
            commanderDetailUltimateTab = ultimate;
            RefreshCommanderDetailUpgradeOverlay();
        }

        internal void UpgradeCommanderDetailBranchV2(int branchIndex)
        {
            var profiles = GetCommanderProfiles();
            if (manager == null || profiles == null || profiles.Length == 0)
            {
                return;
            }

            var commander = profiles[Mathf.Clamp(commanderDetailUpgradeIndex, 0, profiles.Length - 1)];
            var branchId = CommanderBranchIdV2(commanderDetailUltimateTab, branchIndex);
            var rank = GetCommanderBranchRank(commander, branchId);
            var cost = MetaConstants.RankCost(rank + 1);   // 현재 랭크 -> 다음 랭크 비용 (#19 F2)
            if (GameLoopRequestBus.RequestCommanderBranchUpgrade(commanderDetailUpgradeIndex, branchId, cost, CommanderUpgradeV2BranchMaxRank))
            {
                RefreshCommanderUpgradeV2BranchPipsImmediately(branchIndex, rank + 1);
                EnsureCommanderUpgradeRoster();
                BindButtonActions();
                RefreshCommanderDetailUpgradeOverlay();
                RefreshLobbySilverBellAmountLabels();
            }
        }

        internal void OpenCommanderTrackResetConfirmation()
        {
            if (commanderDetailUpgradeOverlayPanel == null)
            {
                return;
            }

            var confirmation = FindChild(commanderDetailUpgradeOverlayPanel.transform, "TrackResetConfirmation");
            if (confirmation != null)
            {
                SetVisible(confirmation, true);
            }
        }

        internal void CloseCommanderTrackResetConfirmation()
        {
            if (commanderDetailUpgradeOverlayPanel == null)
            {
                return;
            }

            var confirmation = FindChild(commanderDetailUpgradeOverlayPanel.transform, "TrackResetConfirmation");
            if (confirmation != null)
            {
                SetVisible(confirmation, false);
            }
        }

        internal void ResetCommanderDetailTrackV2()
        {
            var profiles = GetCommanderProfiles();
            if (manager == null || profiles == null || profiles.Length == 0)
            {
                return;
            }

            var commander = profiles[Mathf.Clamp(commanderDetailUpgradeIndex, 0, profiles.Length - 1)];
            var meta = manager.GetComponent<MetaProgressionManager>();
            if (commander == null || meta == null || !meta.TrySpendSilverBell(CommanderUpgradeV2ResetCost))
            {
                return;
            }

            var refund = 0;
            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                var branchId = CommanderBranchIdV2(commanderDetailUltimateTab, i);
                var rank = meta.GetCommanderBranchRank(commander.Id, branchId);
                if (rank > 0)
                {
                    refund += MetaConstants.CumulativeCost(rank);   // 랭크 0->rank 누적 투자액 (#19 F2)
                    meta.SetCommanderBranchRank(commander.Id, branchId, 0);
                }
            }

            if (refund > 0)
            {
                meta.AddSilverBell(refund);
            }

            var confirmation = FindChild(commanderDetailUpgradeOverlayPanel.transform, "TrackResetConfirmation");
            if (confirmation != null)
            {
                SetVisible(confirmation, false);
            }

            EnsureCommanderUpgradeRoster();
            BindButtonActions();
            RefreshCommanderDetailUpgradeOverlay();
            RefreshLobbySilverBellAmountLabels();
        }

        private static string RankPipsV2(int rank)
        {
            var sb = new System.Text.StringBuilder();
            for (var level = 1; level <= CommanderUpgradeV2BranchMaxRank; level++)
            {
                if (level > 1) sb.Append(' ');
                sb.Append(level <= rank ? "[X]" : "[ ]");
            }

            return sb.ToString();
        }

        private void SetCommanderUpgradeV2RankPips(Transform card, int rank)
        {
            var pips = FindChild(card, "Pips");
            if (pips == null)
            {
                return;
            }

            rank = Mathf.Clamp(rank, 0, CommanderUpgradeV2BranchMaxRank);
            var foundImagePip = false;
            for (var level = 1; level <= CommanderUpgradeV2BranchMaxRank; level++)
            {
                var pip = FindChild(pips.transform, "Level" + level);
                var image = pip != null ? pip.GetComponent<Image>() : null;
                if (image == null)
                {
                    continue;
                }

                foundImagePip = true;
                var isUnlocked = level <= rank;
                var desiredSprite = skin == null
                    ? null
                    : isUnlocked ? skin.CommanderOverlayV2BranchPipOn : skin.CommanderOverlayV2BranchPipOff;
                var desiredColor = isUnlocked ? CommanderDetailSelectedTabColorV2 : Color.white;
                if (image.sprite != desiredSprite) image.sprite = desiredSprite;
                if (image.color != desiredColor) image.color = desiredColor;
                if (image.preserveAspect) image.preserveAspect = false;
                var desiredEnabled = desiredSprite != null;
                if (image.enabled != desiredEnabled) image.enabled = desiredEnabled;
            }

            if (!foundImagePip)
            {
                SetChildLabelText(card, "Pips", RankPipsV2(rank));
            }
        }

        private void RefreshCommanderUpgradeV2BranchPipsImmediately(int branchIndex, int rank)
        {
            var modal = FindChild(commanderDetailUpgradeOverlayPanel != null ? commanderDetailUpgradeOverlayPanel.transform : null, "DetailUpgradeModal");
            var branch = FindChild(modal != null ? modal.transform : null, "BranchCard" + (char)('A' + Mathf.Clamp(branchIndex, 0, 2)));
            if (branch != null)
            {
                SetCommanderUpgradeV2RankPips(branch.transform, rank);
            }
        }

        private CommanderBranchDisplay[] GetCommanderBranchesV2(CommanderProfile commander, bool ultimate)
        {
            if (commander == null)
            {
                return new CommanderBranchDisplay[0];
            }

            return ultimate
                ? commander.UltimateBranches ?? new CommanderBranchDisplay[0]
                : commander.PassiveBranches ?? new CommanderBranchDisplay[0];
        }
    }
}
