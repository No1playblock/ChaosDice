using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private readonly GameObject[] boardSlotBackplates = new GameObject[SlotLayout.Count];
        private readonly GameObject[] towerUpgradeCards = new GameObject[3];
        private readonly TextMeshProUGUI[] towerUpgradeCardTexts = new TextMeshProUGUI[3];
        private GameObject towerUpgradeOverlay;
        private GameObject boardFullIndicator;
        private TextMeshProUGUI removeZoneText;
        private TextMeshProUGUI towerUpgradeTitle;
        private TextMeshProUGUI towerUpgradeStatus;
        private TextMeshProUGUI towerUpgradeAxes;
        private TextMeshProUGUI towerUpgradeWarning;
        private GameObject towerUpgradePayButton;
        private TextMeshProUGUI towerUpgradePayText;
        private GameObject towerUpgradeCloseButton;

        private static readonly string[] BranchNames =
        {
            "연발 · 2연타", "삼연발 · 3연타", "정밀 · 둘째 탄 치명타",
            "추격 · 처치 쿨다운 초기화", "연쇄추격 · 다음 탄 누적", "광폭 · 3초 공속 상승",
            "고관통 · 감쇠 0.78", "초고관통 · 감쇠 0.80", "광폭관통 · 관통 +2",
            "관통 폭발 · 선 끝 폭발", "연쇄폭발 · 최대 2회", "광역폭발 · 반경 ×2",
            "이중 장판 · 2개 유지", "삼중장판 · 3개+지속 연장", "지속장판 · 6초",
            "맹독 확산 · 파생 장판", "역병 · 파생 3세대", "농축독 · 파생 틱 100%"
        };

        private void EnsureBoardUpgradeUi()
        {
            if (runPanel == null)
            {
                return;
            }

            RemoveLegacyRollControlsUi();

            var field = FindChild(runPanel.transform, "PlayField");
            if (field == null)
            {
                return;
            }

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
            var stepper = FindChild(runPanel.transform, "Draw" + "Level" + "Stepper");
            var toggle = FindChild(runPanel.transform, "DRAW_STEPPER_TOGGLE");
            RemoveLegacyUiObject(stepper);
            RemoveLegacyUiObject(toggle);
        }

        private static void RemoveLegacyUiObject(GameObject target)
        {
            if (target == null) return;
            if (Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
        }

        private void CacheBoardUpgradeUi(Transform mainHud, Transform field, Transform slotRoot)
        {
            for (var i = 0; i < boardSlotBackplates.Length; i++)
            {
                boardSlotBackplates[i] = FindChild(slotRoot, "BoardSlot_" + i);
            }

            boardFullIndicator = FindChild(field, "BoardFullIndicator");
            var removeZone = FindChild(field, "REMOVE_ZONE");
            removeZoneText = removeZone != null
                ? FindChild(removeZone.transform, "RemoveZoneText")?.GetComponentInChildren<TextMeshProUGUI>(true)
                : null;

            towerUpgradeOverlay = FindChild(mainHud, "TowerUpgradeOverlay");
            if (towerUpgradeOverlay == null)
            {
                return;
            }

            towerUpgradeTitle = FindChild(towerUpgradeOverlay.transform, "Title")?.GetComponentInChildren<TextMeshProUGUI>(true);
            towerUpgradeStatus = FindChild(towerUpgradeOverlay.transform, "Status")?.GetComponentInChildren<TextMeshProUGUI>(true);
            towerUpgradeAxes = FindChild(towerUpgradeOverlay.transform, "Axes")?.GetComponentInChildren<TextMeshProUGUI>(true);
            towerUpgradeWarning = FindChild(towerUpgradeOverlay.transform, "Warning")?.GetComponentInChildren<TextMeshProUGUI>(true);
            towerUpgradePayButton = FindChild(towerUpgradeOverlay.transform, "UPGRADE_PAY");
            towerUpgradePayText = towerUpgradePayButton != null ? FindFirstLabel(towerUpgradePayButton) : null;
            towerUpgradeCloseButton = FindChild(towerUpgradeOverlay.transform, "UPGRADE_CLOSE");

            for (var i = 0; i < towerUpgradeCards.Length; i++)
            {
                var card = FindChild(towerUpgradeOverlay.transform, "UpgradeCard_" + i);
                towerUpgradeCards[i] = card;
                towerUpgradeCardTexts[i] = card != null
                    ? FindChild(card.transform, "Text")?.GetComponentInChildren<TextMeshProUGUI>(true)
                    : null;
            }
        }
        private void AddBoardUpgradeUi(Transform mainHud, Transform field)
        {
            var slotRoot = AddPixelPanel(field, "BoardSlotGrid", 0, -135, 760, 360, new Color(0f, 0f, 0f, 0f), null);
            for (var i = 0; i < SlotLayout.Count; i++)
            {
                var col = i % 4;
                var row = i / 4;
                var x = (col - 1.5f) * 172f;
                var y = (row == 0 ? -1f : 1f) * 82f;
                var slot = AddPixelPanel(slotRoot.transform, "BoardSlot_" + i, x, y, 142, 142, new Color(0.18f, 0.15f, 0.23f, 0.46f), null);
                var image = slot.GetComponent<Image>();
                image.raycastTarget = false;
                AddPixelText(slot.transform, "SlotNumber", (i + 1).ToString(), 0, 0, 82, 64, 28, new Color(1f, 0.92f, 0.78f, 0.54f), TextAlignmentOptions.Center);
                boardSlotBackplates[i] = slot;
            }

            boardFullIndicator = AddPixelPanel(field, "BoardFullIndicator", 0, 105, 560, 70, new Color(0.72f, 0.18f, 0.12f, 0.94f), null);
            AddPixelText(boardFullIndicator.transform, "Text", "보드 가득 · 판매로 자리 확보", 0, 0, 520, 56, 29, Color.white, TextAlignmentOptions.Center);

            var removeZone = AddPixelPanel(field, "REMOVE_ZONE", 0, -535, 410, 80, new Color(0.54f, 0.13f, 0.13f, 0.88f), null);
            removeZoneText = AddPixelText(removeZone.transform, "RemoveZoneText", "판매 구역 · 드래그", 0, 0, 380, 68, 25, Color.white, TextAlignmentOptions.Center);

            towerUpgradeOverlay = CreatePanel("TowerUpgradeOverlay", mainHud, new Color(0.03f, 0.02f, 0.06f, 0.72f));
            Stretch(towerUpgradeOverlay.GetComponent<RectTransform>());
            var sheet = AddPixelPanel(towerUpgradeOverlay.transform, "TowerUpgradeSheet", 0, -160, 1020, 1240, new Color(0.98f, 0.91f, 0.75f, 0.99f), null);
            towerUpgradeTitle = AddPixelText(sheet.transform, "Title", "타워 강화", 0, 480, 720, 92, 52, InkText(), TextAlignmentOptions.Center);
            towerUpgradeStatus = AddPixelText(sheet.transform, "Status", string.Empty, 0, 400, 820, 60, 30, InkText(), TextAlignmentOptions.Center);
            towerUpgradeAxes = AddPixelText(sheet.transform, "Axes", string.Empty, 0, 305, 860, 112, 28, InkText(), TextAlignmentOptions.Center);
            towerUpgradeWarning = AddPixelText(sheet.transform, "Warning", string.Empty, 0, 225, 820, 64, 26, new Color(0.66f, 0.16f, 0.12f, 1f), TextAlignmentOptions.Center);

            for (var i = 0; i < towerUpgradeCards.Length; i++)
            {
                var card = AddPixelPanel(sheet.transform, "UpgradeCard_" + i, (i - 1) * 320f, -95, 292, 500, new Color(0.30f, 0.22f, 0.42f, 0.98f), null);
                var button = card.AddComponent<Button>();
                button.targetGraphic = card.GetComponent<Image>();
                SetUiCommand(card, UiCommand.UpgradeCard, i);
                towerUpgradeCardTexts[i] = AddPixelText(card.transform, "Text", string.Empty, 0, 0, 250, 440, 27, Color.white, TextAlignmentOptions.Center);
                towerUpgradeCards[i] = card;
            }

            towerUpgradePayButton = MakePixelButton(sheet.transform, "UPGRADE_PAY", "강화 시작", 0, -245, 600, 126, new Color(0.90f, 0.50f, 0.10f, 1f), 38, null, UiCommand.UpgradePay).gameObject;
            towerUpgradePayText = FindFirstLabel(towerUpgradePayButton);
            towerUpgradeCloseButton = MakePixelButton(sheet.transform, "UPGRADE_CLOSE", "무료로 닫기", 0, -410, 430, 96, new Color(0.32f, 0.27f, 0.36f, 1f), 30, null, UiCommand.UpgradeClose).gameObject;
            towerUpgradeOverlay.SetActive(false);
        }

        private void RefreshBoardUpgradeUi()
        {
            if (manager == null || manager.Board == null)
            {
                return;
            }

            for (var i = 0; i < boardSlotBackplates.Length; i++)
            {
                var slot = boardSlotBackplates[i];
                if (slot == null) continue;
                var occupied = manager.Board.GetTowerAtSlot(i) != null;
                slot.GetComponent<Image>().color = occupied
                    ? new Color(0.34f, 0.27f, 0.18f, 0.30f)
                    : new Color(0.94f, 0.77f, 0.40f, 0.42f);
            }

            if (boardFullIndicator != null) boardFullIndicator.SetActive(manager.Board.IsFull);
            if (removeZoneText != null)
            {
                removeZoneText.text = manager.Board.SellPreviewInvested > 0
                    ? $"투입 {manager.Board.SellPreviewInvested:N0}  /  환급 {manager.Board.SellPreviewRefund:N0}"
                    : "판매 구역 · 드래그\n투입액의 50% 환급";
            }

            var upgrades = manager.Upgrades;
            if (towerUpgradeOverlay == null || upgrades == null)
            {
                return;
            }

            var visible = upgrades.Phase != UpgradePhase.Idle;
            towerUpgradeOverlay.SetActive(visible);
            if (!visible) return;
            towerUpgradeOverlay.transform.SetAsLastSibling();

            var tower = manager.Board.GetTowerAtSlot(upgrades.SelectedSlot);
            if (tower == null) return;
            var nextTier = tower.Tier + 1;
            towerUpgradeStatus.text = $"슬롯 {tower.Slot + 1} · 등급 {tower.Tier} → {nextTier}";
            towerUpgradeAxes.text = $"피해 D  ×{tower.Upgrade.DMult:0.00}    공속 S  ×{tower.Upgrade.SMult:0.00}    다중 M  ×{tower.Upgrade.MMult:0.00}";

            var quoting = upgrades.Phase == UpgradePhase.Quoting;
            towerUpgradeTitle.text = quoting ? "강화 견적" : upgrades.Phase == UpgradePhase.BranchSelecting ? "공격 방식 갈래 선택" : "강화 카드 선택";
            towerUpgradeWarning.text = quoting ? "결제 전에는 무료로 닫을 수 있습니다." : "결제 완료 · 선택은 되돌릴 수 없습니다.";
            towerUpgradePayButton.SetActive(quoting);
            towerUpgradeCloseButton.SetActive(quoting);
            if (quoting)
            {
                towerUpgradePayText.text = $"{upgrades.GetQuotedCost():N0} 골드 지불";
            }

            for (var i = 0; i < towerUpgradeCards.Length; i++)
            {
                var option = upgrades.Options[i];
                var show = !quoting && option != null;
                towerUpgradeCards[i].SetActive(show);
                if (!show) continue;
                var rect = towerUpgradeCards[i].GetComponent<RectTransform>();
                if (upgrades.Phase == UpgradePhase.BranchSelecting)
                {
                    Place(rect, i == 0 ? -230 : 230, -70, 410, 550);
                }
                else
                {
                    Place(rect, (i - 1) * 320f, -95, 292, 500);
                }
                towerUpgradeCardTexts[i].text = FormatUpgradeOption(option, nextTier);
            }
        }

        private static string FormatUpgradeOption(UpgradeOption option, int tier)
        {
            if (option.Kind == UpgradeCardKind.Branch)
            {
                var id = Mathf.Clamp(option.BranchId, 0, BranchNames.Length - 1);
                return $"갈래 {option.BranchId + 1}\n\n{BranchNames[id]}\n\n출력 목표 ×{UpgradeTuning.BranchPowerRatio:0.0}";
            }

            var gain = AxisName(option.GainAxis);
            if (!option.HasLoss)
            {
                return $"순수 {gain}\n\n이득  +{option.GainAmount:0.00}\n\n적용 후 강화 효과 e({tier})";
            }

            return $"특화 {gain}\n\n이득  +{option.GainAmount:0.00}\n\n<color=#AAAAAA>손실  {AxisName(option.LossAxis)} ×{UpgradeTuning.TradeoffCut:0.00}</color>";
        }

        private static string AxisName(AxisKind axis)
        {
            switch (axis)
            {
                case AxisKind.D: return "D 피해";
                case AxisKind.S: return "S 공속";
                case AxisKind.M: return "M 다중";
                default: return "-";
            }
        }
    }
}