using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ChaosDice.UI;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        internal const string TowerUpgradeUxVersionMarker = "TowerUpgradeUx_2026_08_03";
        private const float UpgradeSheetCenterY = -543f;

        private readonly GameObject[] boardSlotBackplates = new GameObject[SlotLayout.Count];
        private readonly GameObject[] towerUpgradeCards = new GameObject[3];
        private readonly TextMeshProUGUI[] towerUpgradeCardTexts = new TextMeshProUGUI[3];
        private readonly GameObject[] towerUpgradeBranchCards = new GameObject[2];
        private readonly TextMeshProUGUI[] towerUpgradeBranchTexts = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] towerUpgradeAxisLabels = new TextMeshProUGUI[4];
        private readonly TextMeshProUGUI[] towerUpgradeAxisValues = new TextMeshProUGUI[4];
        private readonly RectTransform[] towerUpgradeAxisFills = new RectTransform[4];
        private readonly GameObject[] towerUpgradeRailCells = new GameObject[SlotLayout.Count];
        private readonly TextMeshProUGUI[] towerUpgradeRailSlotLabels = new TextMeshProUGUI[SlotLayout.Count];
        private readonly TextMeshProUGUI[] towerUpgradeRailPriceLabels = new TextMeshProUGUI[SlotLayout.Count];

        private GameObject towerUpgradeOverlay;
        private GameObject towerUpgradeQuoteRoot;
        private GameObject towerUpgradeBranchRoot;
        private GameObject towerUpgradeChoiceRoot;
        private GameObject boardFullIndicator;
        private TextMeshProUGUI removeZoneText;
        private TextMeshProUGUI towerUpgradeTitle;
        private TextMeshProUGUI towerUpgradeStatus;
        private TextMeshProUGUI towerUpgradeTier;
        private TextMeshProUGUI towerUpgradePath;
        private TextMeshProUGUI towerUpgradePrice;
        private TextMeshProUGUI towerUpgradeWarning;
        private TextMeshProUGUI towerUpgradePaidCaption;
        private GameObject towerUpgradePayButton;
        private TextMeshProUGUI towerUpgradePayText;
        private GameObject towerUpgradeCloseButton;

        // TODO(data): branch copy is still UI-owned until branch names/descriptions move to balance data.
        private static readonly string[] BranchNames =
        {
            "연발 · 2회 공격", "삼연발 · 3회 공격", "정밀 · 두 번째 탄 강화",
            "추격 · 처치 연계", "연쇄추격 · 누적 추격", "광폭 · 공속 상승",
            "고관통", "초고관통", "광폭관통",
            "관통 폭발", "연쇄 폭발", "광역 폭발",
            "이중 장판", "삼중 장판", "지속 장판",
            "맹독 확산", "윤회", "흡혈"
        };

        private void EnsureBoardUpgradeUi()
        {
            if (runPanel == null) return;
            RemoveLegacyRollControlsUi();
            var field = FindChild(runPanel.transform, "PlayField");
            if (field == null) return;
            var slotRoot = FindChild(field.transform, "BoardSlotGrid");
            if (slotRoot == null)
            {
                AddBoardUpgradeUi(runPanel.transform, field.transform);
                return;
            }

            CacheBoardUpgradeUi(runPanel.transform, field.transform, slotRoot.transform);
        }

        private void RemoveLegacyRollControlsUi()
        {
            RemoveLegacyUiObject(FindChild(runPanel.transform, "Draw" + "Level" + "Stepper"));
            RemoveLegacyUiObject(FindChild(runPanel.transform, "DRAW_STEPPER_TOGGLE"));
        }

        private static void RemoveLegacyUiObject(GameObject target)
        {
            if (target == null) return;
            if (Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
        }

        private void CacheBoardUpgradeUi(Transform mainHud, Transform field, Transform slotRoot)
        {
            for (var childIndex = slotRoot.childCount - 1; childIndex >= 0; childIndex--)
            {
                var child = slotRoot.GetChild(childIndex);
                if (!child.name.StartsWith("BoardSlot_", System.StringComparison.Ordinal)) continue;
                if (!int.TryParse(child.name.Substring("BoardSlot_".Length), out var slotIndex)
                    || slotIndex < 0 || slotIndex >= SlotLayout.Count)
                {
                    DestroyUiObject(child.gameObject);
                }
            }

            var slotRootRect = slotRoot.GetComponent<RectTransform>();
            if (slotRootRect != null) slotRootRect.sizeDelta = new Vector2(1042f, 180f);
            for (var i = 0; i < boardSlotBackplates.Length; i++)
            {
                boardSlotBackplates[i] = FindChild(slotRoot, "BoardSlot_" + i);
                var rect = boardSlotBackplates[i] != null ? boardSlotBackplates[i].GetComponent<RectTransform>() : null;
                if (rect != null)
                {
                    rect.anchoredPosition = BoardSlotPosition(i);
                    rect.sizeDelta = new Vector2(170f, 170f);
                }

                var image = boardSlotBackplates[i] != null ? boardSlotBackplates[i].GetComponent<Image>() : null;
                if (image != null)
                {
                    image.color = Color.clear;
                    image.raycastTarget = false;
                    image.enabled = false;
                }

                var number = boardSlotBackplates[i] != null ? FindChild(boardSlotBackplates[i].transform, "SlotNumber") : null;
                if (number != null) DestroyUiObject(number);
            }

            boardFullIndicator = FindChild(field, "BoardFullIndicator");
            var removeZone = FindChild(field, "REMOVE_ZONE");
            removeZoneText = removeZone != null
                ? FindChild(removeZone.transform, "RemoveZoneText")?.GetComponentInChildren<TextMeshProUGUI>(true)
                : null;

            towerUpgradeOverlay = FindChild(mainHud, "TowerUpgradeOverlay");
            if (towerUpgradeOverlay == null)
            {
                BuildTowerUpgradeOverlay(mainHud);
                return;
            }

            ConfigureTowerUpgradeOverlayBlocker();

            var bakedSheet = FindChild(towerUpgradeOverlay.transform, "TowerUpgradeSheet");
            var bakedQuote = bakedSheet != null ? FindChild(bakedSheet.transform, "Quoting") : null;
            var bakedRailCell = bakedQuote != null ? FindChild(bakedQuote.transform, "RailCell_0") : null;
            var hasPriceRail = bakedRailCell != null && FindChild(bakedRailCell.transform, "PriceLabel") != null;
            if (FindChild(towerUpgradeOverlay.transform, TowerUpgradeUxVersionMarker) == null || !hasPriceRail)
            {
                RebuildTowerUpgradeOverlayChildren();
            }
            else
            {
                CacheTowerUpgradeOverlayReferences();
            }
        }

        private void AddBoardUpgradeUi(Transform mainHud, Transform field)
        {
            var slotRoot = AddPixelPanel(field, "BoardSlotGrid", 0, -135, 1042, 180, Color.clear, null);
            for (var i = 0; i < SlotLayout.Count; i++)
            {
                var position = BoardSlotPosition(i);
                var slot = AddPixelPanel(slotRoot.transform, "BoardSlot_" + i, position.x, position.y, 170, 170, Color.clear, null);
                var image = slot.GetComponent<Image>();
                image.raycastTarget = false;
                image.enabled = false;
                boardSlotBackplates[i] = slot;
            }

            boardFullIndicator = AddPixelPanel(field, "BoardFullIndicator", 0, 105, 560, 70, new Color(0.72f, 0.18f, 0.12f, 0.94f), null);
            AddPixelText(boardFullIndicator.transform, "Text", "보드 가득 참 · 판매로 자리 확보", 0, 0, 520, 56, 29, Color.white, TextAlignmentOptions.Center);
            var removeZone = AddPixelPanel(field, "REMOVE_ZONE", 0, -535, 410, 80, new Color(0.54f, 0.13f, 0.13f, 0.88f), null);
            removeZoneText = AddPixelText(removeZone.transform, "RemoveZoneText", "판매 구역 · 드래그", 0, 0, 380, 68, 25, Color.white, TextAlignmentOptions.Center);
            BuildTowerUpgradeOverlay(mainHud);
        }

        private void BuildTowerUpgradeOverlay(Transform mainHud)
        {
            towerUpgradeOverlay = new GameObject(
                "TowerUpgradeOverlay",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(CanvasGroup));
            towerUpgradeOverlay.transform.SetParent(mainHud, false);
            Stretch(towerUpgradeOverlay.GetComponent<RectTransform>());
            ConfigureTowerUpgradeOverlayBlocker();
            BuildTowerUpgradeOverlayChildren();
            towerUpgradeOverlay.SetActive(false);
        }

        private void ConfigureTowerUpgradeOverlayBlocker()
        {
            if (towerUpgradeOverlay == null) return;
            var rootImage = towerUpgradeOverlay.GetComponent<Image>() ?? towerUpgradeOverlay.AddComponent<Image>();
            rootImage.color = Color.clear;
            rootImage.raycastTarget = true;
            var group = towerUpgradeOverlay.GetComponent<CanvasGroup>();
            if (group == null) group = towerUpgradeOverlay.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.blocksRaycasts = true;
            group.interactable = true;
        }

        private void RebuildTowerUpgradeOverlayChildren()
        {
            if (towerUpgradeOverlay == null) return;
            for (var i = towerUpgradeOverlay.transform.childCount - 1; i >= 0; i--)
            {
                DestroyUiObject(towerUpgradeOverlay.transform.GetChild(i).gameObject);
            }
            BuildTowerUpgradeOverlayChildren();
        }

        internal void RetrofitTowerUpgradeOverlayForEditor()
        {
            EnsureBoardUpgradeUi();
        }

        private void BuildTowerUpgradeOverlayChildren()
        {
            var marker = new GameObject(TowerUpgradeUxVersionMarker, typeof(RectTransform));
            marker.transform.SetParent(towerUpgradeOverlay.transform, false);
            var sheet = AddPixelPanel(towerUpgradeOverlay.transform, "TowerUpgradeSheet", 0, UpgradeSheetCenterY, 1080, 834, ChaosDiceUiPalette.PanelCream, null);
            AddBorder(sheet, ChaosDiceUiPalette.Ink, 4f);
            AddPixelPanel(sheet.transform, "DragHandle", 0, 377, 140, 12, ChaosDiceUiPalette.Ink, null);
            towerUpgradeCloseButton = MakePixelButton(sheet.transform, "UPGRADE_CLOSE", "×", 464, 337, 88, 88, ChaosDiceUiPalette.BtnBuild, 48, null, UiCommand.UpgradeClose).gameObject;

            var avatar = AddPixelPanel(sheet.transform, "TowerPortraitFallback", -452, 265, 96, 96, ChaosDiceUiPalette.PanelSunken, null);
            AddBorder(avatar, ChaosDiceUiPalette.Ink, 3f);
            towerUpgradeTitle = AddPixelText(sheet.transform, "FactionName", "개체 강화", -80, 281, 470, 48, 34, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
            towerUpgradeStatus = AddPixelText(sheet.transform, "TowerStatus", string.Empty, -80, 239, 470, 38, 24, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);
            towerUpgradeTier = AddPixelText(sheet.transform, "TierBadge", string.Empty, 412, 281, 116, 48, 25, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            towerUpgradePath = AddPixelText(sheet.transform, "PathChip", string.Empty, 390, 231, 170, 38, 21, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);

            BuildQuotingRoot(sheet.transform);
            BuildBranchRoot(sheet.transform);
            BuildChoiceRoot(sheet.transform);
            CacheTowerUpgradeOverlayReferences();
        }

        private void BuildQuotingRoot(Transform sheet)
        {
            towerUpgradeQuoteRoot = AddPixelPanel(sheet, "Quoting", 0, 0, 1080, 834, Color.clear, null);
            towerUpgradeQuoteRoot.GetComponent<Image>().raycastTarget = false;
            AddPixelText(towerUpgradeQuoteRoot.transform, "SectionTitle", "강화 견적", 0, 309, 500, 46, 30, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var axisY = new[] { 231f, 187f, 143f, 99f };
            for (var i = 0; i < 4; i++)
            {
                towerUpgradeAxisLabels[i] = AddPixelText(towerUpgradeQuoteRoot.transform, "AxisLabel_" + i, string.Empty, -395, axisY[i], 210, 38, 22, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
                var track = AddPixelPanel(towerUpgradeQuoteRoot.transform, "AxisTrack_" + i, 30, axisY[i], 608, 18, ChaosDiceUiPalette.PanelSunken, null);
                var fill = AddPixelPanel(track.transform, "Fill", 0, 0, 608, 18, ChaosDiceUiPalette.BtnPrimaryCta, null);
                var fillRect = fill.GetComponent<RectTransform>();
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(0f, 1f);
                fillRect.pivot = new Vector2(0f, 0.5f);
                fillRect.anchoredPosition = Vector2.zero;
                towerUpgradeAxisFills[i] = fillRect;
                towerUpgradeAxisValues[i] = AddPixelText(towerUpgradeQuoteRoot.transform, "AxisValue_" + i, string.Empty, 425, axisY[i], 150, 38, 22, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Right);
            }

            AddPixelText(towerUpgradeQuoteRoot.transform, "RangeGlyphTodo", "⤢ 사거리 표식은 임시 문자입니다", 0, 65, 760, 30, 18, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
            var priceBox = AddPixelPanel(towerUpgradeQuoteRoot.transform, "PriceBox", 0, -26, 1000, 130, ChaosDiceUiPalette.PanelSunken, null);
            AddBorder(priceBox, ChaosDiceUiPalette.Ink, 2f);
            towerUpgradePrice = AddPixelText(priceBox.transform, "PriceText", string.Empty, 0, 0, 940, 104, 25, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelText(towerUpgradeQuoteRoot.transform, "RailCaption", "다음 강화 가격", 0, -117, 1000, 34, 21, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);
            var railX = new[] { -420f, -252f, -84f, 84f, 252f, 420f };
            for (var i = 0; i < SlotLayout.Count; i++)
            {
                var cell = AddPixelPanel(towerUpgradeQuoteRoot.transform, "RailCell_" + i, railX[i], -165, 160, 72, ChaosDiceUiPalette.PanelSunken, null);
                cell.GetComponent<Image>().raycastTarget = false;
                AddBorder(cell, ChaosDiceUiPalette.Ink, 2f);
                towerUpgradeRailSlotLabels[i] = AddPixelText(
                    cell.transform, "SlotLabel", $"슬롯 {i + 1}", 0, 18, 144, 28, 18, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
                towerUpgradeRailPriceLabels[i] = AddPixelText(
                    cell.transform, "PriceLabel", "빈칸", 0, -16, 144, 36, 24, ChaosDiceUiPalette.TextDisabled, TextAlignmentOptions.Center);
                towerUpgradeRailCells[i] = cell;
            }

            towerUpgradePayButton = MakePixelButton(towerUpgradeQuoteRoot.transform, "UPGRADE_PAY", "강화 시작", 0, -295, 1000, 160, ChaosDiceUiPalette.BtnPrimaryCta, 38, null, UiCommand.UpgradePay).gameObject;
            towerUpgradePayText = FindFirstLabel(towerUpgradePayButton);
        }

        private void BuildBranchRoot(Transform sheet)
        {
            towerUpgradeBranchRoot = AddPixelPanel(sheet, "BranchSelecting", 0, 0, 1080, 834, Color.clear, null);
            towerUpgradeBranchRoot.GetComponent<Image>().raycastTarget = false;
            AddPixelText(towerUpgradeBranchRoot.transform, "SectionTitle", "갈래 선택", 0, 309, 500, 46, 30, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            for (var i = 0; i < 2; i++)
            {
                var x = i == 0 ? -257f : 257f;
                var card = AddPixelPanel(towerUpgradeBranchRoot.transform, "BranchCard_" + i, x, -30, 486, 466, ChaosDiceUiPalette.PanelSunken, null);
                AddBorder(card, ChaosDiceUiPalette.Ink, 3f);
                var button = card.AddComponent<Button>();
                button.targetGraphic = card.GetComponent<Image>();
                SetUiCommand(card, UiCommand.UpgradeCard, i);
                towerUpgradeBranchTexts[i] = AddPixelText(card.transform, "Text", string.Empty, 0, 0, 438, 414, 25, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
                towerUpgradeBranchCards[i] = card;
            }
            towerUpgradeWarning = AddPixelText(towerUpgradeBranchRoot.transform, "Warning", "결제 완료 · 선택은 되돌릴 수 없습니다.", 0, -311, 1000, 52, 24, ChaosDiceUiPalette.Red, TextAlignmentOptions.Center);
            towerUpgradePaidCaption = AddPixelText(towerUpgradeBranchRoot.transform, "PaidCaption", string.Empty, 0, -371, 1000, 44, 21, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
        }

        private void BuildChoiceRoot(Transform sheet)
        {
            towerUpgradeChoiceRoot = AddPixelPanel(sheet, "Presenting", 0, 0, 1080, 834, Color.clear, null);
            towerUpgradeChoiceRoot.GetComponent<Image>().raycastTarget = false;
            AddPixelText(towerUpgradeChoiceRoot.transform, "SectionTitle", "강화 카드 선택", 0, 309, 500, 46, 30, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var cardX = new[] { -342f, 0f, 342f };
            for (var i = 0; i < 3; i++)
            {
                var card = AddPixelPanel(towerUpgradeChoiceRoot.transform, "ChoiceCard_" + i, cardX[i], -27, 316, 548, ChaosDiceUiPalette.PanelSunken, null);
                AddBorder(card, ChaosDiceUiPalette.Ink, 3f);
                var button = card.AddComponent<Button>();
                button.targetGraphic = card.GetComponent<Image>();
                SetUiCommand(card, UiCommand.UpgradeCard, i);
                AddPixelText(card.transform, "RankBadge", "RANK", 0, 242, 270, 38, 18, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
                AddPixelText(card.transform, "AxisIconFallback", "◆", 0, 88, 160, 160, 72, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
                towerUpgradeCardTexts[i] = AddPixelText(card.transform, "Text", string.Empty, 0, -84, 278, 270, 22, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
                towerUpgradeCards[i] = card;
            }
            AddPixelText(towerUpgradeChoiceRoot.transform, "PaidCaption", "결제 완료 · 카드 한 장을 선택하세요.", 0, -327, 1000, 44, 21, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
        }

        private void CacheTowerUpgradeOverlayReferences()
        {
            if (towerUpgradeOverlay == null) return;
            var sheet = FindChild(towerUpgradeOverlay.transform, "TowerUpgradeSheet");
            if (sheet == null) return;
            towerUpgradeTitle = FindFirstLabel(FindChild(sheet.transform, "FactionName"));
            towerUpgradeStatus = FindFirstLabel(FindChild(sheet.transform, "TowerStatus"));
            towerUpgradeTier = FindFirstLabel(FindChild(sheet.transform, "TierBadge"));
            towerUpgradePath = FindFirstLabel(FindChild(sheet.transform, "PathChip"));
            towerUpgradeCloseButton = FindChild(sheet.transform, "UPGRADE_CLOSE");
            towerUpgradeQuoteRoot = FindChild(sheet.transform, "Quoting");
            towerUpgradeBranchRoot = FindChild(sheet.transform, "BranchSelecting");
            towerUpgradeChoiceRoot = FindChild(sheet.transform, "Presenting");
            if (towerUpgradeQuoteRoot != null)
            {
                towerUpgradePrice = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "PriceText"));
                towerUpgradePayButton = FindChild(towerUpgradeQuoteRoot.transform, "UPGRADE_PAY");
                towerUpgradePayText = towerUpgradePayButton != null ? FindFirstLabel(towerUpgradePayButton) : null;
                for (var i = 0; i < 4; i++)
                {
                    towerUpgradeAxisLabels[i] = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "AxisLabel_" + i));
                    towerUpgradeAxisValues[i] = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "AxisValue_" + i));
                    var track = FindChild(towerUpgradeQuoteRoot.transform, "AxisTrack_" + i);
                    towerUpgradeAxisFills[i] = track != null ? FindChild(track.transform, "Fill")?.GetComponent<RectTransform>() : null;
                }
                for (var i = 0; i < SlotLayout.Count; i++)
                {
                    towerUpgradeRailCells[i] = FindChild(towerUpgradeQuoteRoot.transform, "RailCell_" + i);
                    towerUpgradeRailSlotLabels[i] = towerUpgradeRailCells[i] != null ? FindFirstLabel(FindChild(towerUpgradeRailCells[i].transform, "SlotLabel")) : null;
                    towerUpgradeRailPriceLabels[i] = towerUpgradeRailCells[i] != null ? FindFirstLabel(FindChild(towerUpgradeRailCells[i].transform, "PriceLabel")) : null;
                }
            }
            if (towerUpgradeBranchRoot != null)
            {
                towerUpgradeWarning = FindFirstLabel(FindChild(towerUpgradeBranchRoot.transform, "Warning"));
                towerUpgradePaidCaption = FindFirstLabel(FindChild(towerUpgradeBranchRoot.transform, "PaidCaption"));
                for (var i = 0; i < 2; i++)
                {
                    towerUpgradeBranchCards[i] = FindChild(towerUpgradeBranchRoot.transform, "BranchCard_" + i);
                    towerUpgradeBranchTexts[i] = towerUpgradeBranchCards[i] != null ? FindFirstLabel(FindChild(towerUpgradeBranchCards[i].transform, "Text")) : null;
                }
            }
            if (towerUpgradeChoiceRoot != null)
            {
                for (var i = 0; i < 3; i++)
                {
                    towerUpgradeCards[i] = FindChild(towerUpgradeChoiceRoot.transform, "ChoiceCard_" + i);
                    towerUpgradeCardTexts[i] = towerUpgradeCards[i] != null ? FindFirstLabel(FindChild(towerUpgradeCards[i].transform, "Text")) : null;
                }
            }
        }

        private static void AddBorder(GameObject target, Color color, float width)
        {
            var outline = target.GetComponent<Outline>() ?? target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(width, -width);
            outline.useGraphicAlpha = true;
        }

        private static Vector2 BoardSlotPosition(int slotIndex)
        {
            return new Vector2((slotIndex - (SlotLayout.Count - 1) * 0.5f) * 180f, 0f);
        }

        private void RefreshBoardUpgradeUi()
        {
            if (manager == null || manager.Board == null) return;
            for (var i = 0; i < boardSlotBackplates.Length; i++)
            {
                var image = boardSlotBackplates[i] != null ? boardSlotBackplates[i].GetComponent<Image>() : null;
                if (image == null) continue;
                image.color = Color.clear;
                image.raycastTarget = false;
                image.enabled = false;
            }
            if (boardFullIndicator != null) boardFullIndicator.SetActive(manager.Board.IsFull);
            if (removeZoneText != null)
            {
                removeZoneText.text = manager.Board.SellPreviewInvested > 0
                    ? $"투자 {manager.Board.SellPreviewInvested:N0} / 환급 {manager.Board.SellPreviewRefund:N0}"
                    : "판매 구역 · 드래그\n투자액의 50% 환급";
            }

            var upgrades = manager.Upgrades;
            if (towerUpgradeOverlay == null || upgrades == null) return;
            var visible = upgrades.Phase != UpgradePhase.Idle;
            towerUpgradeOverlay.SetActive(visible);
            if (!visible) return;
            towerUpgradeOverlay.transform.SetAsLastSibling();
            var tower = manager.Board.GetTowerAtSlot(upgrades.SelectedSlot);
            if (tower == null) return;
            var definition = manager.Board.GetDefinition(tower);
            if (definition == null) return;
            RefreshUpgradeHeader(tower, definition);

            var quoting = upgrades.Phase == UpgradePhase.Quoting;
            var branching = upgrades.Phase == UpgradePhase.BranchSelecting;
            towerUpgradeQuoteRoot.SetActive(quoting);
            towerUpgradeBranchRoot.SetActive(branching);
            towerUpgradeChoiceRoot.SetActive(!quoting && !branching);
            towerUpgradeCloseButton.SetActive(quoting);
            if (quoting) RefreshUpgradeQuote(tower, definition, upgrades);
            else if (branching) RefreshUpgradeBranches(tower, definition, upgrades);
            else RefreshUpgradeChoices(tower, definition, upgrades);
        }

        private void RefreshUpgradeHeader(TowerInstance tower, TowerDefinition definition)
        {
            towerUpgradeTitle.text = FactionName(tower.Faction);
            towerUpgradeStatus.text = $"슬롯 {tower.Slot + 1} · {AttackTypeName(definition.AttackType)}";
            towerUpgradeTier.text = $"TIER {tower.Tier}";
            towerUpgradePath.text = tower.Upgrade.Branch1 >= 0 || tower.Upgrade.Branch2 >= 0 ? "갈래 진행 중" : "기본 경로";
        }

        private void RefreshUpgradeQuote(TowerInstance tower, TowerDefinition definition, TowerUpgradeSystem upgrades)
        {
            var values = AxisValues(tower, definition, tower.Upgrade);
            for (var i = 0; i < 4; i++)
            {
                var axis = (AxisKind)i;
                towerUpgradeAxisLabels[i].text = AxisName(axis, tower.Faction);
                towerUpgradeAxisValues[i].text = FormatAxisValue(axis, tower.Faction, values[i]);
                SetAxisFill(towerUpgradeAxisFills[i], AxisMultiplier(tower.Upgrade, axis) / 10f);
            }
            var cost = upgrades.GetQuotedCost();
            var nextTier = tower.Tier + 1;
            var branchPreview = nextTier == UpgradeTuning.BranchTier1 || nextTier == UpgradeTuning.BranchTier2
                ? "\n이번 결제 후 갈래 선택"
                : string.Empty;
            towerUpgradePrice.text = $"{nextTier}번째 강화{branchPreview}\n가격 {cost:N0} 골드 · 결제 후 {manager.Economy.Gold - cost:N0} 골드";
            towerUpgradePayText.text = $"강화 시작 · {cost:N0}";
            var payButton = towerUpgradePayButton.GetComponent<Button>();
            payButton.interactable = manager.Economy.Gold >= cost;
            for (var i = 0; i < SlotLayout.Count; i++)
            {
                var occupant = manager.Board.GetTowerAtSlot(i);
                var nextPrice = occupant != null ? UpgradeTuning.UpgradeCost(occupant.Tier + 1) : -1;
                towerUpgradeRailSlotLabels[i].text = $"슬롯 {i + 1}";
                towerUpgradeRailPriceLabels[i].text = FormatRailPrice(occupant);
                towerUpgradeRailPriceLabels[i].color = nextPrice >= 0 && manager.Economy.Gold >= nextPrice
                    ? ChaosDiceUiPalette.TextBody
                    : ChaosDiceUiPalette.TextDisabled;
                var image = towerUpgradeRailCells[i].GetComponent<Image>();
                var selected = i == upgrades.SelectedSlot;
                image.color = selected ? ChaosDiceUiPalette.PanelCream : ChaosDiceUiPalette.PanelSunken;
                var outline = towerUpgradeRailCells[i].GetComponent<Outline>();
                if (outline != null)
                {
                    outline.effectColor = selected ? ChaosDiceUiPalette.HighlightSelect : ChaosDiceUiPalette.Ink;
                    var width = selected ? 8f : 2f;
                    outline.effectDistance = new Vector2(width, -width);
                }
            }
        }

        private static string FormatRailPrice(TowerInstance tower)
        {
            return tower != null ? $"{UpgradeTuning.UpgradeCost(tower.Tier + 1):N0}" : "빈칸";
        }

        private void RefreshUpgradeBranches(TowerInstance tower, TowerDefinition definition, TowerUpgradeSystem upgrades)
        {
            towerUpgradePaidCaption.text = $"결제 완료 · TIER {tower.Tier + 1}";
            for (var i = 0; i < 2; i++)
            {
                var option = upgrades.Options[i];
                var show = option != null;
                towerUpgradeBranchCards[i].SetActive(show);
                if (!show) continue;
                var id = Mathf.Clamp(option.BranchId, 0, BranchNames.Length - 1);
                towerUpgradeBranchTexts[i].text = $"갈래 {option.BranchId + 1}\n\n{BranchNames[id]}\n\n출력 목표 ×{UpgradeTuning.BranchPowerRatio:0.0}\n\n이 카드를 선택";
            }
        }

        private void RefreshUpgradeChoices(TowerInstance tower, TowerDefinition definition, TowerUpgradeSystem upgrades)
        {
            for (var i = 0; i < 3; i++)
            {
                var option = upgrades.Options[i];
                var show = option != null;
                towerUpgradeCards[i].SetActive(show);
                if (!show) continue;
                towerUpgradeCardTexts[i].text = FormatUpgradeOption(option, tower, definition);
            }
        }

        private static string FormatUpgradeOption(UpgradeOption option, TowerInstance tower, TowerDefinition definition)
        {
            var before = AxisValue(tower, definition, tower.Upgrade, option.GainAxis);
            var preview = CopyUpgradeState(tower.Upgrade);
            preview.AddGain(option.GainAxis, option.GainAmount);
            if (option.HasLoss) preview.AddCut(option.LossAxis);
            var after = AxisValue(tower, definition, preview, option.GainAxis);
            var fixedEffect = option.HasLoss ? "+149% / -15%" : "+120%";
            var loss = option.HasLoss ? $"\n손실 {AxisName(option.LossAxis, tower.Faction)}" : string.Empty;
            return $"{AxisName(option.GainAxis, tower.Faction)}\n{fixedEffect}{loss}\n\n실제 값\n{FormatAxisValue(option.GainAxis, tower.Faction, before)} → {FormatAxisValue(option.GainAxis, tower.Faction, after)}\n\n카드 전체를 눌러 선택";
        }

        private static UpgradeState CopyUpgradeState(UpgradeState value)
        {
            return new UpgradeState
            {
                DGain = value.DGain, SGain = value.SGain, MGain = value.MGain, RGain = value.RGain,
                DCut = value.DCut, SCut = value.SCut, MCut = value.MCut, RCut = value.RCut,
                Branch1 = value.Branch1, Branch2 = value.Branch2
            };
        }

        private static float[] AxisValues(TowerInstance tower, TowerDefinition definition, UpgradeState state)
        {
            return new[]
            {
                AxisValue(tower, definition, state, AxisKind.D),
                AxisValue(tower, definition, state, AxisKind.S),
                AxisValue(tower, definition, state, AxisKind.M),
                AxisValue(tower, definition, state, AxisKind.R)
            };
        }

        private static float AxisValue(TowerInstance tower, TowerDefinition definition, UpgradeState state, AxisKind axis)
        {
            switch (axis)
            {
                case AxisKind.D:
                    return (definition.AttackType == TowerAttackType.AreaDoT ? definition.DotTickDamage : definition.Damage) * state.DMult;
                case AxisKind.S:
                    var interval = definition.AttackType == TowerAttackType.AreaDoT ? definition.RedeployInterval : definition.FireInterval;
                    return 1f / UpgradeTuning.AttackInterval(interval, state);
                case AxisKind.M:
                    if (tower.Faction == TowerFaction.Alley) return UpgradeTuning.AlleyCritChance(definition.CritChance, state);
                    if (tower.Faction == TowerFaction.Sniper) return Mathf.Max(float.Epsilon, definition.BeamPathMult) * state.MMult;
                    return UpgradeTuning.WitchDuration(definition.DotDuration, state);
                case AxisKind.R:
                    return UpgradeTuning.TowerRange(definition.Range, state);
                default:
                    return 0f;
            }
        }

        private static float AxisMultiplier(UpgradeState state, AxisKind axis)
        {
            switch (axis)
            {
                case AxisKind.D: return state.DMult;
                case AxisKind.S: return state.SMult;
                case AxisKind.M: return state.MMult;
                case AxisKind.R: return state.RMult;
                default: return 1f;
            }
        }

        private static void SetAxisFill(RectTransform fill, float normalized)
        {
            if (fill == null) return;
            fill.sizeDelta = new Vector2(608f * Mathf.Clamp01(normalized), 0f);
        }

        private static string FormatAxisValue(AxisKind axis, TowerFaction faction, float value)
        {
            if (axis == AxisKind.M && faction == TowerFaction.Alley) return $"{value * 100f:0.#}%";
            if (axis == AxisKind.M && faction == TowerFaction.Sniper) return $"×{value:0.##}";
            if (axis == AxisKind.M && faction == TowerFaction.Witch) return $"{value:0.##}초";
            if (axis == AxisKind.S) return $"{value:0.##}/초";
            if (axis == AxisKind.R) return $"{value:0.##}m";
            return $"{value:0.##}";
        }

        private static string AxisName(AxisKind axis, TowerFaction faction)
        {
            switch (axis)
            {
                case AxisKind.D: return "D 피해";
                case AxisKind.S: return "S 공속";
                case AxisKind.R: return "R 사거리 ⤢"; // TODO(ux): replace temporary range glyph with owned icon asset.
                case AxisKind.M:
                    if (faction == TowerFaction.Alley) return "X 치명타 확률";
                    if (faction == TowerFaction.Sniper) return "X 빔 경로";
                    return "X 장판 지속";
                default: return "-";
            }
        }

        private static string FactionName(TowerFaction faction)
        {
            switch (faction)
            {
                case TowerFaction.Alley: return "골목파 개체 강화";
                case TowerFaction.Sniper: return "옥상파 개체 강화";
                default: return "마녀파 개체 강화";
            }
        }

        private static string FactionShortName(TowerFaction faction)
        {
            return faction == TowerFaction.Alley ? "골목" : faction == TowerFaction.Sniper ? "옥상" : "마녀";
        }

        private static string AttackTypeName(TowerAttackType attackType)
        {
            return attackType == TowerAttackType.Single ? "단일 사격" : attackType == TowerAttackType.PierceLine ? "관통 빔" : "지속 장판";
        }
    }
}
