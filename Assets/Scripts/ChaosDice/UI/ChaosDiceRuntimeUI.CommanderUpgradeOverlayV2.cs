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
            var card = AddPixelPanel(parent, "DetailUpgradeModal", 0, 0, 984, 1840, ChaosDiceUiPalette.PanelCream, skin != null ? skin.CommanderOverlayMainPanel : null);
            card.GetComponent<Image>().color = ChaosDiceUiPalette.PanelCream;

            var close = AddPixelPanel(card.transform, "CLOSE", -408, 820, 106, 106, OrangeButton(), skin != null ? skin.CommanderOverlayCloseButton : null);
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();
            SetUiCommand(close, UiCommand.CloseOverlay);
            closeButton.onClick.AddListener(CloseCommanderDetailUpgradeOverlay);

            AddPixelText(card.transform, "CommanderName", commander.DisplayName, 0, 814, 430, 94, 66, InkText(), TextAlignmentOptions.Center);
            var currency = AddPixelPanel(card.transform, "SilverBellInfo", 326, 814, 286, 78, CreamButton(), skin != null ? skin.CommanderOverlayMasteryBar : null);
            AddPixelImage(currency.transform, "Icon", skin != null ? skin.IconPermanentBell : null, -92, 0, 54, 58, Color.white, true);
            AddPixelText(currency.transform, "Value", GetMetaSilverBellCount().ToString("N0"), 34, 0, 164, 58, 40, InkText(), TextAlignmentOptions.Center);

            AddPixelImage(card.transform, "CommanderFullBody", CommanderUpgradeFullBody(commander), -236, 575, 430, 500, Color.white, true);
            AddPixelText(card.transform, "StyleTagline", GetCommanderStyle(commander), 230, 610, 390, 66, 38, InkText(), TextAlignmentOptions.Center);
            var mastery = AddPixelPanel(card.transform, "MasteryInfo", 230, 515, 354, 92, ChaosDiceUiPalette.PanelBrownDeep, skin != null ? skin.CommanderOverlayMasteryBar : null);
            mastery.GetComponent<Image>().color = ChaosDiceUiPalette.PanelBrownDeep;
            AddPixelText(mastery.transform, "Label", "숙련", -82, 0, 120, 62, 38, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
            AddPixelText(mastery.transform, "Value", "0/" + CommanderUpgradeV2MasteryMaxRank, 75, 0, 160, 62, 46, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);

            var passiveTrackPanel = skin != null && skin.CommanderOverlayV2PassiveTrackPanel != null
                ? skin.CommanderOverlayV2PassiveTrackPanel
                : skin != null ? skin.CommanderOverlayV2PassiveActiveTabs : null;
            var tabs = AddPixelPanel(card.transform, "TrackTabs", 0, -259.02f, 984, 1231, Color.white, passiveTrackPanel);
            var passiveHit = AddPixelPanel(tabs.transform, "PASSIVE TAB", -215, 514, 450, 150, ChaosDiceUiPalette.PanelYellowSoft, null);
            var passiveButton = passiveHit.AddComponent<Button>();
            passiveButton.targetGraphic = passiveHit.GetComponent<Image>();
            SetUiCommand(passiveHit, UiCommand.TrackPassive);
            passiveButton.onClick.AddListener(() => SetCommanderDetailTrack(false));
            AddPixelText(passiveHit.transform, "PassiveTabLabel", "패시브", 0, 22, 300, 58, 42, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelText(passiveHit.transform, "PassiveTabProgress", "강화 0/" + CommanderUpgradeV2TrackMaxRank, 0, -34, 260, 48, 30, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var ultimateHit = AddPixelPanel(tabs.transform, "ULTIMATE TAB", 225, 514, 450, 150, ChaosDiceUiPalette.PanelBrownDeep, null);
            var ultimateButton = ultimateHit.AddComponent<Button>();
            ultimateButton.targetGraphic = ultimateHit.GetComponent<Image>();
            SetUiCommand(ultimateHit, UiCommand.TrackUltimate);
            ultimateButton.onClick.AddListener(() => SetCommanderDetailTrack(true));
            AddPixelText(ultimateHit.transform, "UltimateTabLabel", "궁극", 0, 14.7f, 300, 58, 42, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
            AddPixelText(ultimateHit.transform, "UltimateTabProgress", "강화 0/" + CommanderUpgradeV2TrackMaxRank, 0, -41.3f, 260, 48, 30, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);

            AddPixelText(card.transform, "TrackTitle", "어빌리티", 0, 204, 760, 66, 44, InkText(), TextAlignmentOptions.Center);
            AddPixelText(card.transform, "TrackDescription", string.Empty, 0, 134, 830, 74, 29, InkText(), TextAlignmentOptions.Center);
            var charge = AddPixelPanel(card.transform, "ChargeBadge", 0, 76, 510, 50, ChaosDiceUiPalette.PanelBrownDeep, skin != null ? skin.CommanderOverlayMasteryBar : null);
            charge.GetComponent<Image>().color = ChaosDiceUiPalette.PanelBrownDeep;
            AddPixelText(charge.transform, "Text", commander.UltimateChargeDescription, 0, 0, 470, 40, 24, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);

            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                AddCommanderUpgradeV2BranchCard(card.transform, i, -77.01312f - i * 250.50714f);
            }

            var reset = AddPixelPanel(card.transform, "TRACK RESET", 0, -876, 590, 86, ChaosDiceUiPalette.PanelCream, skin != null ? skin.CommanderOverlayV2ResetButton : null);
            reset.GetComponent<Image>().color = ChaosDiceUiPalette.PanelCream;
            var resetButton = reset.AddComponent<Button>();
            resetButton.targetGraphic = reset.GetComponent<Image>();
            SetUiCommand(reset, UiCommand.TrackResetOpen);
            resetButton.onClick.AddListener(OpenCommanderTrackResetConfirmation);
            AddPixelText(reset.transform, "Text", "패시브 리셋", -54, 0, 300, 58, 35, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelImage(reset.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null, 143, 0, 48, 52, Color.white, true);
            AddPixelText(reset.transform, "Cost", CommanderUpgradeV2ResetCost.ToString(), 205, 0, 70, 54, 34, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelText(card.transform, "ResetHint", "현재 트랙의 강화만 초기화됩니다.", 0, -922, 560, 38, 23, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);

            AddCommanderTrackResetConfirmation(card.transform);
            RefreshCommanderDetailUpgradeOverlayPartsV2(card.transform, commander);
        }

        private void AddCommanderUpgradeV2BranchCard(Transform parent, int index, float y)
        {
            var letter = ((char)('A' + index)).ToString();
            var branch = AddPixelPanel(parent, "BranchCard" + letter, 0, y, 900, 240.08f, Color.white, skin != null ? skin.CommanderOverlayV2BranchPanel : null);
            AddPixelImage(branch.transform, "Icon", null, -349.7f, 0, 137.4f, 137.4f, Color.white, true);
            var badge = AddPixelPanel(branch.transform, "LetterBadge", -228, 76, 48, 48, new Color(0.841f, 0.842f, 0.576f), skin != null ? skin.CommanderOverlayV2BranchLetterBadge : null);
            AddPixelText(badge.transform, "Text", letter, 0, 0, 40, 40, 25.1f, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelText(branch.transform, "Title", "갈래", 31, 75, 430, 54, 37, InkText(), TextAlignmentOptions.Left);

            var pips = new GameObject("Pips", typeof(RectTransform));
            pips.transform.SetParent(branch.transform, false);
            Place(pips.GetComponent<RectTransform>(), 319.3f, 66, 170.31f, 52);
            EnsureCommanderUpgradeV2RankPipCount(branch.transform);

            AddPixelText(branch.transform, "Description", string.Empty, -48.0685f, 2.0705f, 407.863f, 75.86f, 27, InkText(), TextAlignmentOptions.TopLeft);
            var next = AddPixelPanel(branch.transform, "NextValue", -117.79f, -70, 268.43f, 56, ChaosDiceUiPalette.PanelSunken, skin != null ? skin.CommanderOverlayV2BranchNextValuePanel : null);
            next.GetComponent<Image>().color = ChaosDiceUiPalette.PanelSunken;
            AddPixelText(next.transform, "Text", "해금 → 효과", 0, 0, 268.43f, 44, 27, ChaosDiceUiPalette.Brown, TextAlignmentOptions.Center);
            var upgrade = AddPixelPanel(branch.transform, "UPGRADE", 293.04f, -57, 247.93f, 82, Color.white, skin != null ? skin.CommanderOverlayV2UpgradeButton : null);
            var button = upgrade.AddComponent<Button>();
            button.targetGraphic = upgrade.GetComponent<Image>();
            SetUiCommand(upgrade, UiCommand.BranchUpgrade, index);
            var captured = index;
            button.onClick.AddListener(() => UpgradeCommanderDetailBranchV2(captured));
            upgrade.GetComponent<Image>().color = ChaosDiceUiPalette.BtnPrimaryCta;
            var action = AddPixelText(upgrade.transform, "Action", "해금", -62.8f, 0, 112, 54, 32, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelImage(upgrade.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null, 36.2f, 0, 42, 48, Color.white, true);
            var cost = AddPixelText(upgrade.transform, "Cost", MetaConstants.RankCost(1).ToString(), 86.2f, 0, 64, 50, 29, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            if (skin != null && skin.CommanderOverlayV2ButtonFontMaterial != null)
            {
                action.fontSharedMaterial = skin.CommanderOverlayV2ButtonFontMaterial;
                cost.fontSharedMaterial = skin.CommanderOverlayV2ButtonFontMaterial;
            }
        }

        private void AddCommanderTrackResetConfirmation(Transform parent)
        {
            var overlay = AddPixelPanel(parent, "TrackResetConfirmation", 0, 0, 984, 1840, ChaosDiceUiPalette.Scrim, null);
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
                var image = tabs.GetComponent<Image>();
                if (image != null)
                {
                    image.sprite = commanderDetailUltimateTab
                        ? (skin != null && skin.CommanderOverlayV2UltimateTrackPanel != null
                            ? skin.CommanderOverlayV2UltimateTrackPanel
                            : skin != null ? skin.CommanderOverlayV2UltimateActiveTabs : null)
                        : (skin != null && skin.CommanderOverlayV2PassiveTrackPanel != null
                            ? skin.CommanderOverlayV2PassiveTrackPanel
                            : skin != null ? skin.CommanderOverlayV2PassiveActiveTabs : null);
                    image.color = Color.white;
                }

                SetChildLabelText(tabs.transform, "PassiveTabProgress", "강화 " + passiveRank + "/" + CommanderUpgradeV2TrackMaxRank);
                SetChildLabelText(tabs.transform, "UltimateTabProgress", "강화 " + ultimateRank + "/" + CommanderUpgradeV2TrackMaxRank);
                ApplyCommanderDetailTabVisualV2(FindChild(tabs.transform, "PASSIVE TAB"), !commanderDetailUltimateTab);
                ApplyCommanderDetailTabVisualV2(FindChild(tabs.transform, "ULTIMATE TAB"), commanderDetailUltimateTab);
            }

            SetChildLabelText(modal, "TrackTitle", GetCommanderAbilityNameV2(commander, commanderDetailUltimateTab));
            SetChildLabelText(modal, "TrackDescription", GetCommanderAbilityDescriptionV2(commander, commanderDetailUltimateTab));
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
                EnsureCommanderUpgradeRoster(true);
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

            EnsureCommanderUpgradeRoster(true);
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
                var desiredColor = isUnlocked ? ChaosDiceUiPalette.HighlightSelect : ChaosDiceUiPalette.Ink;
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
