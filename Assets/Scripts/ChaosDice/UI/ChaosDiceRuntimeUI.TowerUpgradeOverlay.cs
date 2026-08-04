using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ChaosDice.UI;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        internal const string TowerUpgradeUxVersionMarker = "TowerUpgradeUx_2026_08_04_v4";
        private const float UpgradeSheetCenterY = -543f;
        private static readonly AxisKind[] QuotingAxisOrder =
        {
            AxisKind.D, AxisKind.S, AxisKind.R, AxisKind.M
        };

        private readonly GameObject[] boardSlotBackplates = new GameObject[SlotLayout.Count];
        private readonly GameObject[] towerUpgradeCards = new GameObject[3];
        private readonly TextMeshProUGUI[] towerUpgradeCardTexts = new TextMeshProUGUI[3];
        private readonly GameObject[] towerUpgradeBranchCards = new GameObject[2];
        private readonly TextMeshProUGUI[] towerUpgradeBranchTexts = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] towerUpgradeAxisLabels = new TextMeshProUGUI[4];
        private readonly TextMeshProUGUI[] towerUpgradeAxisValues = new TextMeshProUGUI[4];
        private readonly Image[] towerUpgradeAxisIcons = new Image[4];
        private readonly RectTransform[] towerUpgradeAxisFills = new RectTransform[4];
        private readonly GameObject[] towerUpgradeRailCells = new GameObject[SlotLayout.Count];
        private readonly TextMeshProUGUI[] towerUpgradeRailSlotLabels = new TextMeshProUGUI[SlotLayout.Count];
        private readonly TextMeshProUGUI[] towerUpgradeRailPriceLabels = new TextMeshProUGUI[SlotLayout.Count];
        private readonly Image[] towerUpgradeRailCoins = new Image[SlotLayout.Count];
        private readonly Image[] towerUpgradeBranchIllustrations = new Image[2];
        private readonly Image[] towerUpgradeChoiceIllustrations = new Image[3];
        private readonly Image[] towerUpgradeChoiceMinusIcons = new Image[3];
        private readonly TextMeshProUGUI[] towerUpgradeChoiceRankTexts = new TextMeshProUGUI[3];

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
        private Image towerUpgradePortraitBackground;
        private Image towerUpgradePortrait;
        private TextMeshProUGUI towerUpgradePriceTitle;
        private GameObject towerUpgradeBranchChip;
        private Image towerUpgradePriceCoin;
        private TextMeshProUGUI towerUpgradePriceValue;
        private TextMeshProUGUI towerUpgradePriceAfter;
        private TextMeshProUGUI towerUpgradeAxisNote;
        private TextMeshProUGUI towerUpgradeWarning;
        private TextMeshProUGUI towerUpgradePaidCaption;
        private GameObject towerUpgradePayButton;
        private TextMeshProUGUI towerUpgradePayText;
        private GameObject towerUpgradeCloseButton;
        private Image towerUpgradeBranchPortrait;
        private Image towerUpgradeChoicePortrait;
        private TextMeshProUGUI towerUpgradeBranchHeaderTitle;
        private TextMeshProUGUI towerUpgradeBranchHeaderStatus;
        private TextMeshProUGUI towerUpgradeChoiceHeaderTitle;
        private TextMeshProUGUI towerUpgradeChoiceHeaderStatus;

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

        private void CacheBoardUpgradeUiOnly()
        {
            if (runPanel == null) return;
            var field = FindChild(runPanel.transform, "PlayField");
            if (field == null) return;

            var slotRoot = FindChild(field.transform, "BoardSlotGrid");
            for (var i = 0; i < boardSlotBackplates.Length; i++)
            {
                boardSlotBackplates[i] = slotRoot != null
                    ? FindChild(slotRoot.transform, "BoardSlot_" + i)
                    : null;
            }

            boardFullIndicator = FindChild(field.transform, "BoardFullIndicator");
            var removeZone = FindChild(field.transform, "REMOVE_ZONE");
            removeZoneText = removeZone != null
                ? FindChild(removeZone.transform, "RemoveZoneText")?.GetComponentInChildren<TextMeshProUGUI>(true)
                : null;

            towerUpgradeOverlay = FindChild(runPanel.transform, "TowerUpgradeOverlay");
            if (towerUpgradeOverlay != null)
            {
                CacheTowerUpgradeOverlayReferences();
            }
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

            boardFullIndicator = FindChild(field.transform, "BoardFullIndicator");
            var removeZone = FindChild(field.transform, "REMOVE_ZONE");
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
            if (bakedSheet == null)
            {
                RebuildTowerUpgradeOverlayChildren();
                return;
            }

            var bakedQuote = FindChild(bakedSheet.transform, "Quoting");
            var hasQuotingV2 = bakedQuote != null
                && FindChild(bakedQuote.transform, "PriceTitle") != null
                && FindChild(bakedQuote.transform, "AxisIcon_0") != null
                && FindChild(bakedQuote.transform, "PriceCoin") != null;
            if (FindChild(towerUpgradeOverlay.transform, TowerUpgradeUxVersionMarker) == null)
            {
                RebuildTowerUpgradeOverlayChildren();
            }
            else if (!hasQuotingV2)
            {
                RebuildTowerUpgradeQuoting(bakedSheet.transform);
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

        private void RebuildTowerUpgradeQuoting(Transform sheet)
        {
            if (towerUpgradeOverlay == null || sheet == null) return;

            for (var i = towerUpgradeOverlay.transform.childCount - 1; i >= 0; i--)
            {
                var child = towerUpgradeOverlay.transform.GetChild(i);
                if (child.name.StartsWith("TowerUpgradeUx_", System.StringComparison.Ordinal))
                {
                    DestroyUiObject(child.gameObject);
                }
            }

            var marker = new GameObject(TowerUpgradeUxVersionMarker, typeof(RectTransform));
            marker.transform.SetParent(towerUpgradeOverlay.transform, false);

            var legacyHeaderNames = new[]
            {
                "DragHandle", "UPGRADE_CLOSE", "TowerPortraitFallback", "TowerPortrait",
                "FactionName", "TowerStatus", "TierBadge", "PathChip"
            };
            for (var i = 0; i < legacyHeaderNames.Length; i++)
            {
                var legacy = FindChild(sheet, legacyHeaderNames[i]);
                if (legacy != null && legacy.transform.parent == sheet)
                {
                    DestroyUiObject(legacy);
                }
            }

            var existingQuote = FindChild(sheet, "Quoting");
            if (existingQuote != null) DestroyUiObject(existingQuote);
            BuildQuotingRoot(sheet);
            ApplyTowerUpgradeAssetSkin(sheet);
            CacheTowerUpgradeOverlayReferences();
        }
        internal void RetrofitTowerUpgradeOverlayForEditor()
        {
            EnsureBoardUpgradeUi();
        }

private void BuildTowerUpgradeOverlayChildren()
        {
            var marker = new GameObject(TowerUpgradeUxVersionMarker, typeof(RectTransform));
            marker.transform.SetParent(towerUpgradeOverlay.transform, false);
            var sheet = AddPixelPanel(
                towerUpgradeOverlay.transform,
                "TowerUpgradeSheet",
                0f,
                UpgradeSheetCenterY,
                1080f,
                834f,
                ChaosDiceUiPalette.PanelCream,
                null);
            BuildQuotingRoot(sheet.transform);
            BuildBranchRoot(sheet.transform);
            BuildChoiceRoot(sheet.transform);
            CacheTowerUpgradeOverlayReferences();
            ApplyTowerUpgradeAssetSkin(sheet.transform);
        }

private void BuildQuotingRoot(Transform sheet)
        {
            towerUpgradeQuoteRoot = AddPixelPanel(sheet, "Quoting", 0f, 0f, 1080f, 834f, Color.clear, null);
            towerUpgradeQuoteRoot.GetComponent<Image>().raycastTarget = false;

            var handle = AddPixelPanel(towerUpgradeQuoteRoot.transform, "DragHandle", 0f, 377f, 140f, 12f, ChaosDiceUiPalette.BtnSecondary, ChaosVisuals.CircleSprite);
            handle.GetComponent<Image>().raycastTarget = false;
            towerUpgradeCloseButton = MakePixelButton(towerUpgradeQuoteRoot.transform, "UPGRADE_CLOSE", "×", 464f, 331f, 88f, 88f, Color.clear, 48, null, UiCommand.UpgradeClose).gameObject;
            var closeLabel = FindFirstLabel(towerUpgradeCloseButton);
            if (closeLabel != null) closeLabel.color = ChaosDiceUiPalette.Ink;

            var portraitRoot = AddPixelPanel(towerUpgradeQuoteRoot.transform, "TowerPortrait", -452f, 303f, 96f, 96f, ChaosDiceUiPalette.PanelSunken, ChaosVisuals.CircleSprite);
            portraitRoot.GetComponent<Image>().raycastTarget = false;
            AddBorder(portraitRoot, ChaosDiceUiPalette.Ink, 6f);
            towerUpgradePortraitBackground = portraitRoot.GetComponent<Image>();
            towerUpgradePortrait = AddPixelImage(portraitRoot.transform, "PortraitImage", null, 0f, 0f, 78f, 78f, Color.white, true);
            towerUpgradePortrait.raycastTarget = false;
            towerUpgradePortrait.gameObject.SetActive(false);

            towerUpgradeTitle = AddPixelText(towerUpgradeQuoteRoot.transform, "FactionName", "개체 강화", -80f, 325f, 560f, 52f, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
            towerUpgradeStatus = AddPixelText(towerUpgradeQuoteRoot.transform, "TowerStatus", string.Empty, -80f, 281f, 560f, 30f, 28, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);
            var tierChip = AddPixelPanel(towerUpgradeQuoteRoot.transform, "TierBadge", -292f, 231f, 176f, 48f, ChaosDiceUiPalette.HighlightSelect, null);
            tierChip.GetComponent<Image>().raycastTarget = false;
            towerUpgradeTier = AddPixelText(tierChip.transform, "Text", string.Empty, 0f, 0f, 160f, 40f, 28, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var pathChip = AddPixelPanel(towerUpgradeQuoteRoot.transform, "PathChip", -80f, 231f, 200f, 48f, ChaosDiceUiPalette.BtnDisabled, null);
            pathChip.GetComponent<Image>().raycastTarget = false;
            towerUpgradePath = AddPixelText(pathChip.transform, "Text", string.Empty, 0f, 0f, 184f, 40f, 28, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

            var axisY = new[] { 167f, 123f, 79f, 35f };
            for (var i = 0; i < QuotingAxisOrder.Length; i++)
            {
                var iconSprite = skin != null && skin.TowerUpgradeAxisIcons != null && skin.TowerUpgradeAxisIcons.Length > i
                    ? skin.TowerUpgradeAxisIcons[i]
                    : null;
                towerUpgradeAxisIcons[i] = AddPixelImage(towerUpgradeQuoteRoot.transform, "AxisIcon_" + i, iconSprite, -474f, axisY[i], 32f, 32f, Color.white, true);
                towerUpgradeAxisIcons[i].raycastTarget = false;
                towerUpgradeAxisIcons[i].gameObject.SetActive(iconSprite != null);
                towerUpgradeAxisLabels[i] = AddPixelText(towerUpgradeQuoteRoot.transform, "AxisLabel_" + i, string.Empty, -372f, axisY[i], 156f, 32f, 28, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
                var track = AddPixelPanel(towerUpgradeQuoteRoot.transform, "AxisTrack_" + i, -112f, axisY[i], 332f, 32f, ChaosDiceUiPalette.BgWallSlot, ChaosVisuals.CircleSprite);
                track.GetComponent<Image>().raycastTarget = false;
                var fill = AddPixelPanel(track.transform, "Fill", 0f, 0f, 332f, 32f, ChaosDiceUiPalette.HighlightSelect, ChaosVisuals.CircleSprite);
                fill.GetComponent<Image>().raycastTarget = false;
                var fillRect = fill.GetComponent<RectTransform>();
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(0f, 1f);
                fillRect.pivot = new Vector2(0f, 0.5f);
                fillRect.anchoredPosition = Vector2.zero;
                towerUpgradeAxisFills[i] = fillRect;
                towerUpgradeAxisValues[i] = AddPixelText(towerUpgradeQuoteRoot.transform, "AxisValue_" + i, string.Empty, 112f, axisY[i], 96f, 32f, 28, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Right);
            }
            towerUpgradeAxisNote = AddPixelText(towerUpgradeQuoteRoot.transform, "AxisNote", string.Empty, -170f, 1f, 660f, 24f, 22, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);

            var priceBox = AddPixelPanel(towerUpgradeQuoteRoot.transform, "PriceBox", 340f, 86f, 320f, 194f, ChaosDiceUiPalette.PanelSunken, null);
            priceBox.GetComponent<Image>().raycastTarget = false;
            towerUpgradePriceTitle = AddPixelText(priceBox.transform, "PriceTitle", string.Empty, 0f, 69f, 288f, 30f, 36, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
            towerUpgradeBranchChip = AddPixelPanel(priceBox.transform, "BranchChip", 0f, 25f, 288f, 48f, ChaosDiceUiPalette.HighlightSelect, null);
            towerUpgradeBranchChip.GetComponent<Image>().raycastTarget = false;
            AddPixelText(towerUpgradeBranchChip.transform, "Text", "갈래 갈림길", 0f, 0f, 272f, 40f, 28, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var priceValue = AddPixelPanel(priceBox.transform, "PriceValue", 0f, -29f, 288f, 52f, Color.clear, null);
            priceValue.GetComponent<Image>().raycastTarget = false;
            towerUpgradePriceCoin = AddPixelImage(priceValue.transform, "PriceCoin", skin != null ? skin.InGameHudGoldIcon : null, -90f, 0f, 40f, 40f, Color.white, true);
            towerUpgradePriceCoin.raycastTarget = false;
            towerUpgradePriceCoin.gameObject.SetActive(towerUpgradePriceCoin.sprite != null);
            towerUpgradePriceValue = AddPixelText(priceValue.transform, "Value", string.Empty, 28f, 0f, 190f, 52f, 56, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var divider = AddPixelPanel(priceBox.transform, "PriceDivider", 0f, -59f, 288f, 3f, ChaosDiceUiPalette.Ink, null);
            divider.GetComponent<Image>().raycastTarget = false;
            towerUpgradePriceAfter = AddPixelText(priceBox.transform, "PriceAfter", string.Empty, 0f, -77f, 288f, 26f, 28, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);

            AddPixelText(towerUpgradeQuoteRoot.transform, "RailCaption", "내 보드", 0f, -51f, 1000f, 24f, 22, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
            for (var i = 0; i < SlotLayout.Count; i++)
            {
                var railX = (i - (SlotLayout.Count - 1) * 0.5f) * 168f;
                var cell = AddPixelPanel(towerUpgradeQuoteRoot.transform, "RailCell_" + i, railX, -107f, 160f, 72f, ChaosDiceUiPalette.PanelSunken, null);
                cell.GetComponent<Image>().raycastTarget = false;
                towerUpgradeRailPortraits[i] = AddPixelImage(cell.transform, "Portrait", null, -48f, 0f, 48f, 48f, Color.white, true);
                towerUpgradeRailPortraits[i].raycastTarget = false;
                towerUpgradeRailPortraits[i].gameObject.SetActive(false);
                towerUpgradeRailSlotLabels[i] = AddPixelText(cell.transform, "Tier", string.Empty, 28f, 14f, 88f, 28f, 28, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Right);
                towerUpgradeRailCoins[i] = AddPixelImage(cell.transform, "PriceCoin", skin != null ? skin.InGameHudGoldIcon : null, -4f, -17f, 22f, 22f, Color.white, true);
                towerUpgradeRailCoins[i].raycastTarget = false;
                towerUpgradeRailCoins[i].gameObject.SetActive(false);
                towerUpgradeRailPriceLabels[i] = AddPixelText(cell.transform, "Price", "빈칸", 28f, -17f, 88f, 22f, 22, ChaosDiceUiPalette.TextDisabled, TextAlignmentOptions.Right);
                towerUpgradeRailCells[i] = cell;
            }

            towerUpgradePayButton = MakePixelButton(towerUpgradeQuoteRoot.transform, "UPGRADE_PAY", "강화하기", 0f, -247f, 1000f, 160f, ChaosDiceUiPalette.BtnBuild, 44, null, UiCommand.UpgradePay).gameObject;
            towerUpgradePayText = FindFirstLabel(towerUpgradePayButton);
            if (towerUpgradePayText != null) towerUpgradePayText.color = ChaosDiceUiPalette.TextOnDark;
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
            towerUpgradeQuoteRoot = FindChild(sheet.transform, "Quoting");
            towerUpgradeBranchRoot = FindChild(sheet.transform, "BranchSelecting");
            towerUpgradeChoiceRoot = FindChild(sheet.transform, "Presenting");
            if (towerUpgradeQuoteRoot != null)
            {
                towerUpgradeTitle = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "FactionName"));
                towerUpgradeStatus = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "TowerStatus"));
                towerUpgradeTier = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "TierBadge"));
                towerUpgradePath = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "PathChip"));
                towerUpgradeCloseButton = FindChild(towerUpgradeQuoteRoot.transform, "UPGRADE_CLOSE");
                var portraitRoot = FindChild(towerUpgradeQuoteRoot.transform, "TowerPortrait");
                towerUpgradePortraitBackground = portraitRoot != null ? portraitRoot.GetComponent<Image>() : null;
                towerUpgradePortrait = portraitRoot != null ? FindChild(portraitRoot.transform, "PortraitImage")?.GetComponent<Image>() : null;
                towerUpgradePriceTitle = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "PriceTitle"));
                towerUpgradeBranchChip = FindChild(towerUpgradeQuoteRoot.transform, "BranchChip");
                towerUpgradePriceCoin = FindChild(towerUpgradeQuoteRoot.transform, "PriceValue") != null
                    ? FindChild(FindChild(towerUpgradeQuoteRoot.transform, "PriceValue").transform, "PriceCoin")?.GetComponent<Image>()
                    : null;
                towerUpgradePriceValue = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "PriceValue"));
                towerUpgradePriceAfter = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "PriceAfter"));
                towerUpgradeAxisNote = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "AxisNote"));
                towerUpgradePayButton = FindChild(towerUpgradeQuoteRoot.transform, "UPGRADE_PAY");
                towerUpgradePayText = towerUpgradePayButton != null ? FindFirstLabel(towerUpgradePayButton) : null;
                for (var i = 0; i < QuotingAxisOrder.Length; i++)
                {
                    towerUpgradeAxisIcons[i] = FindChild(towerUpgradeQuoteRoot.transform, "AxisIcon_" + i)?.GetComponent<Image>();
                    towerUpgradeAxisLabels[i] = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "AxisLabel_" + i));
                    towerUpgradeAxisValues[i] = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "AxisValue_" + i));
                    var track = FindChild(towerUpgradeQuoteRoot.transform, "AxisTrack_" + i);
                    towerUpgradeAxisFills[i] = track != null ? FindChild(track.transform, "Fill")?.GetComponent<RectTransform>() : null;
                }
                for (var i = 0; i < SlotLayout.Count; i++)
                {
                    towerUpgradeRailCells[i] = FindChild(towerUpgradeQuoteRoot.transform, "RailCell_" + i);
                    towerUpgradeRailSlotLabels[i] = towerUpgradeRailCells[i] != null ? FindFirstLabel(FindChild(towerUpgradeRailCells[i].transform, "SlotLabel")) : null;
                    towerUpgradeRailCoins[i] = towerUpgradeRailCells[i] != null ? FindChild(towerUpgradeRailCells[i].transform, "PriceCoin")?.GetComponent<Image>() : null;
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

            ApplyTowerUpgradeAssetSkin(sheet.transform);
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
            towerUpgradeStatus.text = $"슬롯 {tower.Slot + 1} · {AttackTypeShort(definition.AttackType)}";
            towerUpgradeTier.text = tower.Tier <= 0 ? "기본" : $"{tower.Tier}등급";
            var branchCount = (tower.Upgrade.Branch1 >= 0 ? 1 : 0) + (tower.Upgrade.Branch2 >= 0 ? 1 : 0);
            towerUpgradePath.text = branchCount == 0 ? "갈래 없음" : branchCount == 1 ? "갈래 1/2" : "갈래 2/2";
            var pathChip = towerUpgradePath.transform.parent.GetComponent<Image>();
            if (pathChip != null)
            {
                pathChip.color = branchCount == 0 ? ChaosDiceUiPalette.BtnDisabled : ChaosDiceUiPalette.BgWallSlot;
            }

            if (towerUpgradePortraitBackground != null)
            {
                towerUpgradePortraitBackground.color = new Color(definition.Color.r, definition.Color.g, definition.Color.b, 1f);
            }
            if (towerUpgradePortrait != null)
            {
                var portraitSprite = manager != null && manager.ObjectPool != null
                    ? manager.ObjectPool.GetTowerIdleSprite(tower.Faction)
                    : null;
                towerUpgradePortrait.sprite = portraitSprite;
                towerUpgradePortrait.color = Color.white;
                towerUpgradePortrait.gameObject.SetActive(portraitSprite != null);
            }
            RefreshTowerUpgradeAssetHeader(tower, definition);
        }

private void RefreshUpgradeQuote(TowerInstance tower, TowerDefinition definition, TowerUpgradeSystem upgrades)
        {
            var values = AxisValues(tower, definition, tower.Upgrade);
            for (var i = 0; i < QuotingAxisOrder.Length; i++)
            {
                var axis = QuotingAxisOrder[i];
                towerUpgradeAxisLabels[i].text = AxisName(axis, tower.Faction);
                towerUpgradeAxisValues[i].text = FormatAxisValue(axis, tower.Faction, values[(int)axis]);
                SetAxisFill(towerUpgradeAxisFills[i], AxisMultiplier(tower.Upgrade, axis) / 10f);
                var iconSprite = skin != null && skin.TowerUpgradeAxisIcons != null && skin.TowerUpgradeAxisIcons.Length > i
                    ? skin.TowerUpgradeAxisIcons[i]
                    : null;
                if (towerUpgradeAxisIcons[i] != null)
                {
                    towerUpgradeAxisIcons[i].sprite = iconSprite;
                    towerUpgradeAxisIcons[i].color = Color.white;
                    towerUpgradeAxisIcons[i].gameObject.SetActive(iconSprite != null);
                }
            }
            towerUpgradeAxisNote.text = AxisNote(tower.Faction);

            var cost = upgrades.GetQuotedCost();
            var nextTier = tower.Tier + 1;
            towerUpgradePriceTitle.text = $"{nextTier}번째 강화";
            towerUpgradeBranchChip.SetActive(UpgradeTuning.IsBranchTier(nextTier));
            towerUpgradePriceValue.text = $"{cost:N0}";
            towerUpgradePriceAfter.text = $"지불 후 {manager.Economy.Gold - cost:N0}";
            if (towerUpgradePriceCoin != null)
            {
                towerUpgradePriceCoin.sprite = skin != null && skin.TowerUpgradeCoin != null ? skin.TowerUpgradeCoin : skin != null ? skin.InGameHudGoldIcon : null;
                towerUpgradePriceCoin.color = Color.white;
                towerUpgradePriceCoin.gameObject.SetActive(towerUpgradePriceCoin.sprite != null);
            }

            towerUpgradePayText.text = "강화하기";
            var payButton = towerUpgradePayButton.GetComponent<Button>();
            var canPay = manager.Economy.Gold >= cost;
            payButton.interactable = canPay;

            for (var i = 0; i < SlotLayout.Count; i++)
            {
                var occupant = manager.Board.GetTowerAtSlot(i);
                var hasTower = occupant != null;
                var nextPrice = hasTower ? UpgradeTuning.UpgradeCost(occupant.Tier + 1) : -1;
                var affordable = hasTower && manager.Economy.Gold >= nextPrice;
                var selected = hasTower && i == upgrades.SelectedSlot;
                var enabledTierColor = selected || affordable ? ChaosDiceUiPalette.TextBody : ChaosDiceUiPalette.TextDisabled;
                var enabledPriceColor = selected || affordable ? ChaosDiceUiPalette.TextSecondary : ChaosDiceUiPalette.TextDisabled;

                var tierLabel = towerUpgradeRailSlotLabels[i];
                var priceLabel = towerUpgradeRailPriceLabels[i];
                var coin = towerUpgradeRailCoins[i];
                var portrait = towerUpgradeRailPortraits[i];

                if (!hasTower)
                {
                    if (tierLabel != null) tierLabel.gameObject.SetActive(false);
                    if (coin != null) coin.gameObject.SetActive(false);
                    if (portrait != null) portrait.gameObject.SetActive(false);
                    if (priceLabel != null)
                    {
                        priceLabel.gameObject.SetActive(true);
                        priceLabel.text = "빈칸";
                        priceLabel.color = ChaosDiceUiPalette.TextDisabled;
                        priceLabel.fontSize = 22f;
                        priceLabel.alignment = TextAlignmentOptions.Center;
                        Place(priceLabel.rectTransform, 0f, 0f, 144f, 28f);
                    }
                    continue;
                }

                if (tierLabel != null)
                {
                    tierLabel.gameObject.SetActive(true);
                    tierLabel.text = $"◈ {occupant.Tier}";
                    tierLabel.color = enabledTierColor;
                    tierLabel.alignment = TextAlignmentOptions.Right;
                    Place(tierLabel.rectTransform, 28f, 14f, 88f, 28f);
                }

                var hideCoinForOverflow = nextPrice >= 10000;
                if (coin != null)
                {
                    coin.sprite = skin != null && skin.TowerUpgradeCoin != null ? skin.TowerUpgradeCoin : skin != null ? skin.InGameHudGoldIcon : null;
                    coin.color = selected || affordable ? Color.white : new Color(0.48f, 0.48f, 0.48f, 1f);
                    coin.gameObject.SetActive(!hideCoinForOverflow && coin.sprite != null);
                }
                if (priceLabel != null)
                {
                    priceLabel.gameObject.SetActive(true);
                    priceLabel.text = $"{nextPrice:N0}";
                    priceLabel.color = enabledPriceColor;
                    priceLabel.fontSize = 22f;
                    priceLabel.alignment = TextAlignmentOptions.Right;
                    Place(priceLabel.rectTransform, hideCoinForOverflow ? 28f : 40f, -17f, hideCoinForOverflow ? 88f : 64f, 22f);
                }

                if (portrait != null)
                {
                    var sprite = manager.ObjectPool != null ? manager.ObjectPool.GetTowerIdleSprite(occupant.Faction) : null;
                    if (occupant.Faction == TowerFaction.Sniper && skin != null && skin.TowerUpgradePortraitSniper != null)
                    {
                        sprite = skin.TowerUpgradePortraitSniper;
                    }
                    portrait.sprite = sprite;
                    portrait.preserveAspect = true;
                    portrait.color = selected || affordable ? Color.white : new Color(0.45f, 0.45f, 0.45f, 1f);
                    portrait.gameObject.SetActive(sprite != null);
                }
            }

            RefreshTowerUpgradeAssetQuote(canPay, upgrades.SelectedSlot);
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
            RefreshTowerUpgradeAssetBranches(tower, upgrades);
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
            RefreshTowerUpgradeAssetChoices(tower, definition, upgrades);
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

        private static string AxisNote(TowerFaction faction)
        {
            if (faction == TowerFaction.Alley) return "크리가 자주 터진다.";
            if (faction == TowerFaction.Sniper) return "빔이 벽을 튕긴다.";
            return "장판이 오래 남는다.";
        }
        private static void SetAxisFill(RectTransform fill, float normalized)
        {
            if (fill == null) return;
            fill.sizeDelta = new Vector2(332f * Mathf.Clamp01(normalized), 0f);
        }

        private static string FormatAxisValue(AxisKind axis, TowerFaction faction, float value)
        {
            if (axis == AxisKind.D) return Mathf.RoundToInt(value).ToString();
            if (axis == AxisKind.S) return $"{value:0.00}";
            if (axis == AxisKind.R) return $"{value:0.0}";
            if (axis == AxisKind.M && faction == TowerFaction.Alley) return $"{value * 100f:0.0}%";
            if (axis == AxisKind.M && faction == TowerFaction.Sniper) return $"{value:0.0}회";
            if (axis == AxisKind.M && faction == TowerFaction.Witch) return $"{value:0.0}초";
            return $"{value:0.0}";
        }

        private static string AxisName(AxisKind axis, TowerFaction faction)
        {
            switch (axis)
            {
                case AxisKind.D: return "공격력";
                case AxisKind.S: return "공격속도";
                case AxisKind.R: return "사거리";
                case AxisKind.M:
                    if (faction == TowerFaction.Alley) return "치명타";
                    if (faction == TowerFaction.Sniper) return "반사";
                    return "지속시간";
                default: return "-";
            }
        }

        private static string FactionName(TowerFaction faction)
        {
            switch (faction)
            {
                case TowerFaction.Alley: return "골목 길냥이";
                case TowerFaction.Sniper: return "품종묘 저격수";
                default: return "흑묘 주술단";
            }
        }

        private static string FactionShortName(TowerFaction faction)
        {
            return faction == TowerFaction.Alley ? "길냥이" : faction == TowerFaction.Sniper ? "저격수" : "흑묘";
        }

        private static string AttackTypeShort(TowerAttackType attackType)
        {
            return attackType == TowerAttackType.Single ? "단일" : attackType == TowerAttackType.PierceLine ? "관통" : "장판";
        }

    }
}
