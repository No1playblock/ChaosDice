using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        // #19 v6 (2026-07-23): 값은 MetaConstants가 단일 소유한다 — 여기서 재정의하지 말 것.
        private static readonly string[] CommanderUpgradeV2PassiveBranchIds =
        {
            "passive_a", "passive_b", "passive_c"
        };
        private static readonly string[] CommanderUpgradeV2UltimateBranchIds =
        {
            "ultimate_a", "ultimate_b", "ultimate_c"
        };
        private static readonly int CommanderUpgradeV2BranchCount = CommanderUpgradeV2PassiveBranchIds.Length;
        private static readonly int CommanderUpgradeV2MasteryBranchCount = CommanderUpgradeV2PassiveBranchIds.Length + CommanderUpgradeV2UltimateBranchIds.Length;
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
            card.GetComponent<Image>().color = ChaosDiceUiPalette.PanelCream;

            var close = AddPixelPanel(card.transform, "CLOSE", -464, 886, 96, 96, OrangeButton(), skin != null ? skin.CommanderOverlayCloseButton : null);
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();
            SetUiCommand(close, UiCommand.CloseOverlay);
            closeButton.onClick.AddListener(CloseCommanderDetailUpgradeOverlay);

            AddPixelText(card.transform, "CommanderName", commander.DisplayName, 0, 883, 320, 76, 66, InkText(), TextAlignmentOptions.Center);
            var currency = AddPixelPanel(card.transform, "SilverBellInfo", 382, 882, 220, 80, Color.clear, null);
            currency.GetComponent<Image>().raycastTarget = false;
            AddPixelImage(currency.transform, "Icon", skin != null ? skin.IconPermanentBell : null, -70, 0, 74, 74, Color.white, true);
            AddPixelText(currency.transform, "Value", GetMetaSilverBellCount().ToString("N0"), 46, 0, 136, 72, 56, InkText(), TextAlignmentOptions.Center);

            var headerDivider = AddPixelPanel(card.transform, "HeaderDivider", 0, 814, 1080, 4, ChaosDiceUiPalette.FrameWood, null);
            headerDivider.GetComponent<Image>().color = ChaosDiceUiPalette.FrameWood;
            headerDivider.GetComponent<Image>().raycastTarget = false;

            AddPixelImage(card.transform, "CommanderFullBody", CommanderUpgradeFullBody(commander), -213, 532, 430, 546, Color.white, true);
            AddPixelText(card.transform, "StyleTagline", GetCommanderStyle(commander), 263, 597, 440, 80, 68, InkText(), TextAlignmentOptions.Center);
            var mastery = AddPixelPanel(card.transform, "MasteryInfo", 255, 475, 380, 120, ChaosDiceUiPalette.PanelBrownDeep, skin != null ? skin.CommanderOverlayMasteryBar : null);
            mastery.GetComponent<Image>().color = ChaosDiceUiPalette.PanelBrownDeep;
            var masteryPaw = skin != null && skin.CommanderOverlayPawDividerLeft != null
                ? skin.CommanderOverlayPawDividerLeft
                : skin != null ? skin.LeaderboardPawTitleIcon : null;
            AddPixelImage(mastery.transform, "PawIcon", masteryPaw, -136, 0, 104, 104, ChaosDiceUiPalette.TextOnDark, true);
            AddPixelText(mastery.transform, "Label", "숙련", -18, 0, 96, 64, 44, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
            AddPixelText(mastery.transform, "Value", "0/" + CommanderUpgradeV2MasteryMaxRank, 112, 0, 150, 64, 44, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);

            var tabs = AddPixelPanel(card.transform, "TrackTabs", 0, 176, 1010, 178, Color.clear, null);
            tabs.GetComponent<Image>().raycastTarget = false;
            var passiveFrame = AddPixelPanel(tabs.transform, "PassiveActiveFrame", -252, 0, 525, 178, ChaosDiceUiPalette.HighlightSelect, null);
            passiveFrame.GetComponent<Image>().raycastTarget = false;
            var ultimateFrame = AddPixelPanel(tabs.transform, "UltimateActiveFrame", 253, 0, 525, 178, ChaosDiceUiPalette.HighlightSelect, null);
            ultimateFrame.GetComponent<Image>().raycastTarget = false;
            SetVisible(passiveFrame, false);
            SetVisible(ultimateFrame, false);

            var passiveHit = AddPixelPanel(tabs.transform, "PASSIVE TAB", -252, 0, 505, 158, ChaosDiceUiPalette.PanelYellowSoft, null);
            var passiveButton = passiveHit.AddComponent<Button>();
            passiveButton.targetGraphic = passiveHit.GetComponent<Image>();
            SetUiCommand(passiveHit, UiCommand.TrackPassive);
            passiveButton.onClick.AddListener(() => SetCommanderDetailTrack(false));
            AddPixelText(passiveHit.transform, "PassiveTabLabel", "패시브", 0, 22, 300, 60, 52, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelText(passiveHit.transform, "PassiveTabProgress", "강화 0/" + CommanderUpgradeV2TrackMaxRank, 0, -37, 300, 46, 38, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var passiveBadge = AddPixelPanel(passiveHit.transform, "UpgradeBadge", 169, 55, 140, 66, ChaosDiceUiPalette.BtnPrimaryCta, null);
            AddPixelText(passiveBadge.transform, "Text", "❗강화", 0, 0, 120, 46, 32, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

            var ultimateHit = AddPixelPanel(tabs.transform, "ULTIMATE TAB", 253, 0, 505, 158, ChaosDiceUiPalette.PanelBrownDeep, null);
            var ultimateButton = ultimateHit.AddComponent<Button>();
            ultimateButton.targetGraphic = ultimateHit.GetComponent<Image>();
            SetUiCommand(ultimateHit, UiCommand.TrackUltimate);
            ultimateButton.onClick.AddListener(() => SetCommanderDetailTrack(true));
            AddPixelText(ultimateHit.transform, "UltimateTabLabel", "궁극", 0, 22, 300, 60, 52, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
            AddPixelText(ultimateHit.transform, "UltimateTabProgress", "강화 0/" + CommanderUpgradeV2TrackMaxRank, 0, -37, 300, 46, 38, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
            var ultimateBadge = AddPixelPanel(ultimateHit.transform, "UpgradeBadge", 169, 55, 140, 66, ChaosDiceUiPalette.BtnPrimaryCta, null);
            AddPixelText(ultimateBadge.transform, "Text", "❗강화", 0, 0, 120, 46, 32, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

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

            var trackInfo = AddPixelPanel(card.transform, "TrackInfo", 0, -62, 800, 110, Color.clear, null);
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
            var charge = AddPixelPanel(trackInfo.transform, "ChargeBadge", 0, 0, 560, 56, ChaosDiceUiPalette.PanelBrownDeep, skin != null ? skin.CommanderOverlayMasteryBar : null);
            charge.GetComponent<Image>().color = ChaosDiceUiPalette.PanelBrownDeep;
            var chargeLayout = charge.AddComponent<LayoutElement>();
            chargeLayout.preferredWidth = 560;
            chargeLayout.preferredHeight = 56;
            AddPixelText(charge.transform, "Text", commander.UltimateChargeDescription, 0, 0, 520, 46, 30, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);

            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                AddCommanderUpgradeV2BranchCard(card.transform, i, -236f - i * 238f);
            }

            var reset = AddPixelPanel(card.transform, "TRACK RESET", 0, -890, 650, 100, ChaosDiceUiPalette.PanelCream, skin != null ? skin.CommanderOverlayV2ResetButton : null);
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
            var branch = AddPixelPanel(parent, "BranchCard" + letter, 0, y, 1002, 226, ChaosDiceUiPalette.PanelSunken, skin != null ? skin.CommanderOverlayV2BranchPanel : null);
            branch.GetComponent<Image>().color = ChaosDiceUiPalette.PanelSunken;
            AddPixelImage(branch.transform, "Icon", null, -379, 0, 183, 183, Color.white, true);

            var titleRow = AddPixelPanel(branch.transform, "TitleRow", 9, 70, 520, 48, Color.clear, null);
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

            var divider = AddPixelPanel(branch.transform, "Divider", -30, -51, 450, 2, Color.clear, null);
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

            var next = AddPixelPanel(branch.transform, "NextValue", -50, -80, 400, 36, Color.clear, null);
            next.GetComponent<Image>().raycastTarget = false;
            AddPixelText(next.transform, "Text", "해금 → 효과", 0, 0, 400, 36, 34, ChaosDiceUiPalette.Brown, TextAlignmentOptions.Left);

            var upgrade = AddPixelPanel(branch.transform, "UPGRADE", 356, 0, 229, 166, Color.white, skin != null ? skin.CommanderOverlayV2UpgradeButton : null);
            var button = upgrade.AddComponent<Button>();
            button.targetGraphic = upgrade.GetComponent<Image>();
            SetUiCommand(upgrade, UiCommand.BranchUpgrade, index);
            var captured = index;
            button.onClick.AddListener(() => UpgradeCommanderDetailBranchV2(captured));
            upgrade.GetComponent<Image>().color = ChaosDiceUiPalette.BtnPrimaryCta;
            var action = AddPixelText(upgrade.transform, "Action", "해금", 0, 32, 180, 52, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelImage(upgrade.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null, -58, -32, 58, 58, Color.white, true);
            var cost = AddPixelText(upgrade.transform, "Cost", MetaConstants.RankCost(1).ToString(), 38, -32, 120, 52, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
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
            SetInfoPillValue(modal, "SilverBellInfo", GetMetaSilverBellCount().ToString("N0"));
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
                SetVisible(FindChild(passiveTab != null ? passiveTab.transform : null, "UpgradeBadge"), HasAffordableBranchV2(commander, false));
                SetVisible(FindChild(ultimateTab != null ? ultimateTab.transform : null, "UpgradeBadge"), HasAffordableBranchV2(commander, true));
            }

            SetChildLabelText(modal, "TrackTitle", GetCommanderAbilityNameV2(commander, commanderDetailUltimateTab));
            SetChildLabelText(modal, "TrackDescription", GetCommanderAbilityDescriptionV2(commander, commanderDetailUltimateTab));
            var descriptionLayout = FindChild(modal, "TrackDescription")?.GetComponent<LayoutElement>();
            if (descriptionLayout != null)
            {
                descriptionLayout.preferredHeight = commanderDetailUltimateTab ? 48f : 104f;
            }

            var charge = FindChild(modal, "ChargeBadge");
            if (charge != null)
            {
                SetChildLabelText(charge.transform, "Text", commander.UltimateChargeDescription);
                SetVisible(charge, commanderDetailUltimateTab);
            }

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
                    button.interactable = trackRank > 0 && GetMetaSilverBellCount() >= CommanderUpgradeV2ResetCost;
                }
            }
        }

        private bool HasAffordableBranchV2(CommanderProfile commander, bool ultimate)
        {
            if (commander == null)
            {
                return false;
            }

            var bells = GetMetaSilverBellCount();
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
            SetChildImageSprite(card.transform, "Icon", CommanderDetailOptionIcon(data.Icon));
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
                    button.interactable = rank < CommanderUpgradeV2BranchMaxRank && GetMetaSilverBellCount() >= cost;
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

        private void SetCommanderDetailTrack(bool ultimate)
        {
            commanderDetailUltimateTab = ultimate;
            RefreshCommanderDetailUpgradeOverlay();
        }

        private void UpgradeCommanderDetailBranchV2(int branchIndex)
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

        private void OpenCommanderTrackResetConfirmation()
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

        private void CloseCommanderTrackResetConfirmation()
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

        private void ResetCommanderDetailTrackV2()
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

        private int GetCommanderTrackRankV2(CommanderProfile commander, bool ultimate)
        {
            var total = 0;
            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                total += GetCommanderBranchRank(commander, CommanderBranchIdV2(ultimate, i));
            }

            return total;
        }

        private static string CommanderBranchIdV2(bool ultimate, int index)
        {
            var ids = ultimate ? CommanderUpgradeV2UltimateBranchIds : CommanderUpgradeV2PassiveBranchIds;
            return ids[Mathf.Clamp(index, 0, ids.Length - 1)];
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
                var desiredColor = isUnlocked ? ChaosDiceUiPalette.BtnPrimaryCta : ChaosDiceUiPalette.Ink;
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

        private string GetCommanderAbilityNameV2(CommanderProfile commander, bool ultimate)
        {
            if (commander == null)
            {
                return string.Empty;
            }

            return ultimate ? commander.UltimateName : commander.PassiveName;
        }

        private string GetCommanderAbilityDescriptionV2(CommanderProfile commander, bool ultimate)
        {
            if (commander == null)
            {
                return string.Empty;
            }

            return ultimate ? commander.UltimateDescription : commander.PassiveDescription;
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
