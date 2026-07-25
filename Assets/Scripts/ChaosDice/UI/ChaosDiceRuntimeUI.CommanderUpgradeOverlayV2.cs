using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        // #19 v6 (2026-07-23): 값은 MetaConstants가 단일 소유한다 — 여기서 재정의하지 말 것.
        private const int CommanderUpgradeV2BranchMaxRank = MetaConstants.MAX_RANK;          // 5
        private const int CommanderUpgradeV2TrackMaxRank = MetaConstants.MAX_RANK * 3;       // 15 (트랙 3갈래)
        private const int CommanderUpgradeV2MasteryMaxRank = MetaConstants.MAX_RANK * 6;     // 30 (커맨더 6갈래)
        private const int CommanderUpgradeV2ResetCost = MetaConstants.SHARD_RESET_COST;      // 500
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
            var card = AddPixelPanel(parent, "DetailUpgradeModal", 0, 0, 984, 1840, new Color(1f, 0.94f, 0.80f, 0.99f), skin != null ? skin.CommanderOverlayMainPanel : null);

            var close = AddPixelPanel(card.transform, "CLOSE", -408, 820, 106, 106, OrangeButton(), skin != null ? skin.CommanderOverlayCloseButton : null);
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();
            SetUiCommand(close, UiCommand.CloseOverlay);
            closeButton.onClick.AddListener(CloseCommanderDetailUpgradeOverlay);

            AddPixelText(card.transform, "CommanderName", commander.DisplayName, 0, 814, 430, 94, 66, BrownText(), TextAlignmentOptions.Center);
            var currency = AddPixelPanel(card.transform, "SilverBellInfo", 326, 814, 286, 78, CreamButton(), skin != null ? skin.CommanderOverlayMasteryBar : null);
            AddPixelImage(currency.transform, "Icon", skin != null ? skin.IconPermanentBell : null, -92, 0, 54, 58, Color.white, true);
            AddPixelText(currency.transform, "Value", GetMetaSilverBellCount().ToString("N0"), 34, 0, 164, 58, 40, BrownText(), TextAlignmentOptions.Center);

            AddPixelImage(card.transform, "CommanderFullBody", CommanderUpgradeFullBody(commander), -236, 575, 430, 500, Color.white, true);
            AddPixelText(card.transform, "StyleTagline", GetCommanderStyle(commander), 230, 610, 390, 66, 38, BrownText(), TextAlignmentOptions.Center);
            var mastery = AddPixelPanel(card.transform, "MasteryInfo", 230, 515, 354, 92, CreamButton(), skin != null ? skin.CommanderOverlayMasteryBar : null);
            AddPixelText(mastery.transform, "Label", "숙련", -82, 0, 120, 62, 38, BrownText(), TextAlignmentOptions.Center);
            AddPixelText(mastery.transform, "Value", "0/18", 75, 0, 160, 62, 46, new Color(0.56f, 0.19f, 0.04f), TextAlignmentOptions.Center);

            var passiveTrackPanel = skin != null && skin.CommanderOverlayV2PassiveTrackPanel != null
                ? skin.CommanderOverlayV2PassiveTrackPanel
                : skin != null ? skin.CommanderOverlayV2PassiveActiveTabs : null;
            var tabs = AddPixelPanel(card.transform, "TrackTabs", 0, -259.02f, 984, 1231, Color.white, passiveTrackPanel);
            var passiveHit = AddPixelPanel(tabs.transform, "PASSIVE TAB", -215, 514, 450, 150, new Color(1f, 1f, 1f, 0f), null);
            var passiveButton = passiveHit.AddComponent<Button>();
            passiveButton.targetGraphic = passiveHit.GetComponent<Image>();
            SetUiCommand(passiveHit, UiCommand.TrackPassive);
            passiveButton.onClick.AddListener(() => SetCommanderDetailTrack(false));
            AddPixelText(passiveHit.transform, "PassiveTabLabel", "패시브", 0, 22, 300, 58, 42, BrownText(), TextAlignmentOptions.Center);
            AddPixelText(passiveHit.transform, "PassiveTabProgress", "강화 0/9", 0, -34, 260, 48, 30, new Color(0.52f, 0.18f, 0.06f), TextAlignmentOptions.Center);
            var ultimateHit = AddPixelPanel(tabs.transform, "ULTIMATE TAB", 225, 514, 450, 150, new Color(1f, 1f, 1f, 0f), null);
            var ultimateButton = ultimateHit.AddComponent<Button>();
            ultimateButton.targetGraphic = ultimateHit.GetComponent<Image>();
            SetUiCommand(ultimateHit, UiCommand.TrackUltimate);
            ultimateButton.onClick.AddListener(() => SetCommanderDetailTrack(true));
            AddPixelText(ultimateHit.transform, "UltimateTabLabel", "궁극", 0, 14.7f, 300, 58, 42, new Color(1f, 0.88f, 0.60f), TextAlignmentOptions.Center);
            AddPixelText(ultimateHit.transform, "UltimateTabProgress", "강화 0/9", 0, -41.3f, 260, 48, 30, new Color(1f, 0.82f, 0.30f), TextAlignmentOptions.Center);

            AddPixelText(card.transform, "TrackTitle", "어빌리티", 0, 204, 760, 66, 44, BrownText(), TextAlignmentOptions.Center);
            AddPixelText(card.transform, "TrackDescription", string.Empty, 0, 134, 830, 74, 29, BrownText(), TextAlignmentOptions.Center);
            var charge = AddPixelPanel(card.transform, "ChargeBadge", 0, 76, 510, 50, new Color(0.34f, 0.19f, 0.10f, 0.96f), skin != null ? skin.CommanderOverlayMasteryBar : null);
            AddPixelText(charge.transform, "Text", "도박을 12번 정산하면 궁극기가 준비돼요", 0, 0, 470, 40, 24, new Color(1f, 0.86f, 0.46f), TextAlignmentOptions.Center);

            for (var i = 0; i < 3; i++)
            {
                AddCommanderUpgradeV2BranchCard(card.transform, i, -77.01312f - i * 250.50714f);
            }

            var reset = AddPixelPanel(card.transform, "TRACK RESET", 0, -876, 590, 86, new Color(0.25f, 0.13f, 0.06f, 1f), skin != null ? skin.CommanderOverlayV2ResetButton : null);
            var resetButton = reset.AddComponent<Button>();
            resetButton.targetGraphic = reset.GetComponent<Image>();
            SetUiCommand(reset, UiCommand.TrackResetOpen);
            resetButton.onClick.AddListener(OpenCommanderTrackResetConfirmation);
            AddPixelText(reset.transform, "Text", "패시브 리셋", -54, 0, 300, 58, 35, new Color(1f, 0.91f, 0.66f), TextAlignmentOptions.Center);
            AddPixelImage(reset.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null, 143, 0, 48, 52, Color.white, true);
            AddPixelText(reset.transform, "Cost", CommanderUpgradeV2ResetCost.ToString(), 205, 0, 70, 54, 34, new Color(1f, 0.91f, 0.66f), TextAlignmentOptions.Center);
            AddPixelText(card.transform, "ResetHint", "현재 트랙의 강화만 초기화됩니다.", 0, -922, 560, 38, 23, new Color(0.56f, 0.39f, 0.20f), TextAlignmentOptions.Center);

            AddCommanderTrackResetConfirmation(card.transform);
            RefreshCommanderDetailUpgradeOverlayPartsV2(card.transform, commander);
        }

        private void AddCommanderUpgradeV2BranchCard(Transform parent, int index, float y)
        {
            var letter = ((char)('A' + index)).ToString();
            var branch = AddPixelPanel(parent, "BranchCard" + letter, 0, y, 900, 240.08f, Color.white, skin != null ? skin.CommanderOverlayV2BranchPanel : null);
            AddPixelImage(branch.transform, "Icon", null, -349.7f, 0, 137.4f, 137.4f, Color.white, true);
            var badge = AddPixelPanel(branch.transform, "LetterBadge", -228, 76, 48, 48, new Color(0.841f, 0.842f, 0.576f), skin != null ? skin.CommanderOverlayV2BranchLetterBadge : null);
            AddPixelText(badge.transform, "Text", letter, 0, 0, 40, 40, 25.1f, new Color(0.996f, 0.925f, 0.737f), TextAlignmentOptions.Center);
            AddPixelText(branch.transform, "Title", "갈래", 31, 75, 430, 54, 37, BrownText(), TextAlignmentOptions.Left);

            var pips = new GameObject("Pips", typeof(RectTransform));
            pips.transform.SetParent(branch.transform, false);
            Place(pips.GetComponent<RectTransform>(), 319.3f, 66, 170.31f, 52);
            var pip1 = AddPixelImage(pips.transform, "Level1", skin != null ? skin.CommanderOverlayV2BranchPipOff : null, 25, 1, 50, 50, Color.white, false);
            pip1.raycastTarget = true;
            PlaceAnchored(pip1.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 25, 1, 50, 50);
            var pip2 = AddPixelImage(pips.transform, "Level2", skin != null ? skin.CommanderOverlayV2BranchPipOff : null, 0, 0, 50, 50, Color.white, false);
            pip2.raycastTarget = true;
            PlaceAnchored(pip2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0, 0, 50, 50);
            var pip3 = AddPixelImage(pips.transform, "Level3", skin != null ? skin.CommanderOverlayV2BranchPipOff : null, -25, -1, 50, 50, Color.white, false);
            pip3.raycastTarget = true;
            PlaceAnchored(pip3.rectTransform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), -25, -1, 50, 50);

            // 🔴 미완 (2026-07-23, #19 v6): MAX_RANK가 3 → 5로 올랐는데 핍 이미지는 Level1~3만 있다.
            // SetCommanderUpgradeV2RankPips의 루프는 MAX_RANK까지 돌지만 Level4/Level5 자식이 없어
            // 조용히 건너뛴다 → 랭크 4·5를 올려도 핍이 3칸에서 멈춰 보인다(기능은 정상, 표시만 누락).
            // Level4/5를 여기서 추가하지 않은 이유: 이 컨테이너는 폭 170.31px에 50px 핍 3개를
            // 앵커(0/0.5/1)로 배치하는 구조라, 5개를 넣으면 250px가 필요해 겹친다.
            // 컨테이너 폭·핍 크기 재산정이 선행돼야 하며 이는 sizing 재측 대상이다
            // (design/ux/commander-upgrade-menu.md OQ12).
            // 그때까지는 텍스트 폴백(RankPipsV2)만 5칸을 정확히 렌더한다.

            AddPixelText(branch.transform, "Description", string.Empty, -48.0685f, 2.0705f, 407.863f, 75.86f, 27, BrownText(), TextAlignmentOptions.TopLeft);
            var next = AddPixelPanel(branch.transform, "NextValue", -117.79f, -70, 268.43f, 56, new Color(0.992f, 0.953f, 0.717f), skin != null ? skin.CommanderOverlayV2BranchNextValuePanel : null);
            AddPixelText(next.transform, "Text", "해금 -> 효과", 0, 0, 268.43f, 44, 27, new Color(0.52f, 0.20f, 0.06f), TextAlignmentOptions.Center);
            var upgrade = AddPixelPanel(branch.transform, "UPGRADE", 293.04f, -57, 247.93f, 82, Color.white, skin != null ? skin.CommanderOverlayV2UpgradeButton : null);
            var button = upgrade.AddComponent<Button>();
            button.targetGraphic = upgrade.GetComponent<Image>();
            SetUiCommand(upgrade, UiCommand.BranchUpgrade, index);
            var captured = index;
            button.onClick.AddListener(() => UpgradeCommanderDetailBranchV2(captured));
            var action = AddPixelText(upgrade.transform, "Action", "해금", -62.8f, 0, 112, 54, 32, Color.white, TextAlignmentOptions.Center);
            AddPixelImage(upgrade.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null, 36.2f, 0, 42, 48, Color.white, true);
            var cost = AddPixelText(upgrade.transform, "Cost", MetaConstants.RankCost(1).ToString(), 86.2f, 0, 64, 50, 29, Color.white, TextAlignmentOptions.Center);
            if (skin != null && skin.CommanderOverlayV2ButtonFontMaterial != null)
            {
                action.fontSharedMaterial = skin.CommanderOverlayV2ButtonFontMaterial;
                cost.fontSharedMaterial = skin.CommanderOverlayV2ButtonFontMaterial;
            }
        }

        private void AddCommanderTrackResetConfirmation(Transform parent)
        {
            var overlay = AddPixelPanel(parent, "TrackResetConfirmation", 0, 0, 984, 1840, new Color(0.08f, 0.04f, 0.10f, 0.72f), null);
            var panel = AddPixelPanel(overlay.transform, "Panel", 0, 0, 760, 410, new Color(1f, 0.94f, 0.80f, 1f), skin != null ? skin.CommanderOverlayMainPanel : null);
            AddPixelText(panel.transform, "Title", "트랙 강화를 초기화할까요?", 0, 112, 650, 68, 43, BrownText(), TextAlignmentOptions.Center);
            AddPixelText(panel.transform, "Body", "현재 트랙의 A/B/C 랭크만 0이 되고\n투자 방울에서 수수료 80을 뺀 만큼 돌려받습니다.", 0, 25, 640, 100, 29, BrownText(), TextAlignmentOptions.Center);
            var cancel = AddPixelPanel(panel.transform, "CANCEL", -170, -120, 280, 82, CreamButton(), skin != null ? skin.CommanderOverlayResetButton : null);
            var cancelButton = cancel.AddComponent<Button>();
            cancelButton.targetGraphic = cancel.GetComponent<Image>();
            SetUiCommand(cancel, UiCommand.TrackResetCancel);
            cancelButton.onClick.AddListener(() => SetVisible(overlay, false));
            AddPixelText(cancel.transform, "Text", "취소", 0, 0, 220, 54, 32, BrownText(), TextAlignmentOptions.Center);
            var confirm = AddPixelPanel(panel.transform, "CONFIRM", 170, -120, 280, 82, OrangeButton(), skin != null ? skin.CommanderOverlayV2UpgradeButton : null);
            var confirmButton = confirm.AddComponent<Button>();
            confirmButton.targetGraphic = confirm.GetComponent<Image>();
            SetUiCommand(confirm, UiCommand.TrackResetConfirm);
            confirmButton.onClick.AddListener(ResetCommanderDetailTrackV2);
            AddPixelText(confirm.transform, "Text", "초기화", 0, 0, 220, 54, 32, Color.white, TextAlignmentOptions.Center);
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
                SetLabelColor(tabs.transform, "PassiveTabLabel", commanderDetailUltimateTab ? new Color(1f, 0.88f, 0.60f) : BrownText());
                SetLabelColor(tabs.transform, "UltimateTabLabel", commanderDetailUltimateTab ? BrownText() : new Color(1f, 0.88f, 0.60f));
                SetLabelColor(tabs.transform, "PassiveTabProgress", commanderDetailUltimateTab ? new Color(1f, 0.82f, 0.30f) : new Color(0.52f, 0.18f, 0.06f));
                SetLabelColor(tabs.transform, "UltimateTabProgress", commanderDetailUltimateTab ? new Color(0.52f, 0.18f, 0.06f) : new Color(1f, 0.82f, 0.30f));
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
            SetChildLabelText(card.transform, "Description", rank == 0 ? "미해금 - 강화하면 열려요." : data.Description.Replace("{v}", current));
            SetCommanderUpgradeV2RankPips(card.transform, rank);

            var next = FindChild(card.transform, "NextValue");
            if (next != null)
            {
                var preview = rank >= CommanderUpgradeV2BranchMaxRank ? "최대 강화" : (rank == 0 ? "해금 -> " : "다음 -> ") + data.Values[Mathf.Clamp(rank, 0, data.Values.Length - 1)];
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
            for (var i = 0; i < 3; i++)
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
            for (var i = 0; i < 3; i++)
            {
                total += GetCommanderBranchRank(commander, CommanderBranchIdV2(ultimate, i));
            }

            return total;
        }

        private static string CommanderBranchIdV2(bool ultimate, int index)
        {
            return (ultimate ? "ultimate_" : "passive_") + (char)('a' + Mathf.Clamp(index, 0, 2));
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
                image.sprite = skin == null
                    ? null
                    : isUnlocked ? skin.CommanderOverlayV2BranchPipOn : skin.CommanderOverlayV2BranchPipOff;
                image.color = Color.white;
                image.preserveAspect = false;
                image.enabled = image.sprite != null;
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
