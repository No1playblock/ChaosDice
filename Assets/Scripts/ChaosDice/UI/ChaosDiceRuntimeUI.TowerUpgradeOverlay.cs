using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ChaosDice.UI;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        internal const string TowerUpgradeUxVersionMarker = "TowerUpgradeUx_2026_08_04_v5";
        private const float UpgradeSheetCenterY = -344f;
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
        private TextMeshProUGUI towerUpgradeChoicePaidCaption;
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
            "연발 - 2회 공격", "삼연발 - 3회 공격", "분산 사격 - 두 번째 탄이 다른 적",
            "집착 - 연속 명중 누적", "끈질김 - 중첩 유지", "생채기 - 출혈",
            "정렬 사격", "이중 관통선", "가중 관통",
            "관통 폭발", "연쇄 폭발", "광역 폭발",
            "점착 장판", "속박", "소용돌이",
            "맹독 확산", "역병", "농축독"
        };

        private void EnsureBoardUpgradeUi()
        {
            if (runPanel == null) return;
            var field = FindChild(runPanel.transform, "PlayField");
            if (field == null) return;

            var slotRoot = FindChild(field.transform, "BoardSlotGrid");
            if (slotRoot == null)
            {
                // Cold start only: runtime construction may create UI that does not exist.
                AddBoardUpgradeUi(runPanel.transform, field.transform);
                return;
            }

            // Existing UI is scene-owned. Runtime lookup must never re-apply authored values.
            CacheBoardUpgradeUiOnly();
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

        private void ApplyBoardUpgradeUiSpec(Transform mainHud, Transform field, Transform slotRoot)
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
            var legacyRemoveZone = FindChild(field.transform, "REMOVE_ZONE");
            if (legacyRemoveZone != null) DestroyUiObject(legacyRemoveZone);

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
            AddPixelText(boardFullIndicator.transform, "Text", "보드 가득 참 · 타워를 눌러 팔 수 있어요", 0, 0, 520, 56, 29, Color.white, TextAlignmentOptions.Center);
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
            // The editor command can run before runtime lifecycle caching has populated runPanel.
            // Resolve the existing overlay directly and keep this lookup path read-only.
            towerUpgradeOverlay = FindChild(transform, "TowerUpgradeOverlay");
            if (towerUpgradeOverlay == null)
            {
                Debug.LogError("TowerUpgradeOverlay 적용 실패: 기존 오버레이가 없습니다.");
                return;
            }

            var sheet = FindChild(towerUpgradeOverlay.transform, "TowerUpgradeSheet");
            var branch = sheet != null ? FindChild(sheet.transform, "BranchSelecting") : null;
            var presenting = sheet != null ? FindChild(sheet.transform, "Presenting") : null;
            if (sheet == null || branch == null || presenting == null)
            {
                Debug.LogError("TowerUpgradeOverlay 적용 실패: BranchSelecting 또는 Presenting 경로가 없습니다.");
                return;
            }

            // Human-triggered editor path only. This directive owns only Quoting/Selling;
            // BranchSelecting and Presenting remain untouched user-authored state.
            EnsureTowerUpgradeSellUiForEditor(sheet.transform);
            CacheTowerUpgradeOverlayReferences();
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
                1232f,
                ChaosDiceUiPalette.PanelCream,
                null);
            EnsureTowerUpgradeSellBackdrop();
            BuildQuotingRoot(sheet.transform);
            BuildBranchRoot(sheet.transform);
            BuildChoiceRoot(sheet.transform);
            BuildSellRoot(sheet.transform);
            CacheTowerUpgradeOverlayReferences();
            ApplyTowerUpgradeAssetSkin(sheet.transform);
        }

private void BuildQuotingRoot(Transform sheet)
        {
            towerUpgradeQuoteRoot = AddPixelPanel(sheet, "Quoting", 0f, 0f, 1080f, 1232f, Color.clear, null);
            towerUpgradeQuoteRoot.GetComponent<Image>().raycastTarget = false;

            var chromeSection = EnsureTowerUpgradeQuotingSection(towerUpgradeQuoteRoot.transform, "ChromeSection");
            var towerSummarySection = EnsureTowerUpgradeQuotingSection(towerUpgradeQuoteRoot.transform, "TowerSummarySection");
            var axisSection = EnsureTowerUpgradeQuotingSection(towerUpgradeQuoteRoot.transform, "AxisSection");
            var boardRailSection = EnsureTowerUpgradeQuotingSection(towerUpgradeQuoteRoot.transform, "BoardRailSection");
            var actionSection = EnsureTowerUpgradeQuotingSection(towerUpgradeQuoteRoot.transform, "ActionSection");
            ApplyCurrentTowerUpgradeQuotingLayout(towerUpgradeQuoteRoot.transform);

            var handle = AddPixelPanel(chromeSection, "DragHandle", 0f, 580f, 160f, 20f, ChaosDiceUiPalette.BtnSecondary, ChaosVisuals.CircleSprite);
            handle.GetComponent<Image>().raycastTarget = false;
            towerUpgradeCloseButton = MakePixelButton(chromeSection, "UPGRADE_CLOSE", "횞", 446f, 528f, 104f, 104f, Color.clear, 48, null, UiCommand.UpgradeClose).gameObject;
            var closeLabel = FindFirstLabel(towerUpgradeCloseButton);
            if (closeLabel != null) closeLabel.color = ChaosDiceUiPalette.Ink;

            var portraitRoot = AddPixelPanel(towerSummarySection, "TowerPortrait", -370f, -15f, 260f, 260f, ChaosDiceUiPalette.PanelSunken, ChaosVisuals.CircleSprite);
            portraitRoot.GetComponent<Image>().raycastTarget = false;
            AddBorder(portraitRoot, ChaosDiceUiPalette.Ink, 6f);
            towerUpgradePortraitBackground = portraitRoot.GetComponent<Image>();
            towerUpgradePortrait = AddPixelImage(portraitRoot.transform, "PortraitImage", null, 0f, 0f, 230f, 230f, Color.white, true);
            towerUpgradePortrait.raycastTarget = false;
            towerUpgradePortrait.gameObject.SetActive(false);

            towerUpgradeTitle = AddPixelText(towerSummarySection, "FactionName", "媛쒖껜 媛뺥솕", 75f, 32f, 550.3116f, 72.4948f, 64, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
            towerUpgradeStatus = AddPixelText(towerSummarySection, "TowerStatus", string.Empty, 82.5109f, -36f, 380f, 44.4948f, 36, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);
            var tierChip = AddPixelPanel(towerSummarySection, "TierBadge", -126.16f, -99f, 148f, 58.4948f, ChaosDiceUiPalette.HighlightSelect, null);
            tierChip.GetComponent<Image>().raycastTarget = false;
            towerUpgradeTier = AddPixelText(tierChip.transform, "Text", string.Empty, 0f, 0f, 132f, 48f, 28, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var pathChip = AddPixelPanel(towerSummarySection, "PathChip", 46.3f, -99f, 178f, 58.4948f, ChaosDiceUiPalette.PanelCream, null);
            pathChip.GetComponent<Image>().raycastTarget = false;
            towerUpgradePath = AddPixelText(pathChip.transform, "Text", string.Empty, 0f, 0f, 162f, 48f, 28, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            CreateTowerUpgradeSellButton(towerSummarySection);

            var axisY = new[] { 152.5f, 70.499f, -11.501f, -93.501f };
            for (var i = 0; i < QuotingAxisOrder.Length; i++)
            {
                var axisRow = new GameObject("Axis_" + i, typeof(RectTransform)).transform;
                axisRow.SetParent(axisSection, false);
                Place(axisRow.GetComponent<RectTransform>(), -186f, axisY[i], 612f, 56.119f);
                var iconSprite = skin != null && skin.TowerUpgradeAxisIcons != null && skin.TowerUpgradeAxisIcons.Length > i
                    ? skin.TowerUpgradeAxisIcons[i]
                    : null;
                towerUpgradeAxisIcons[i] = AddPixelImage(axisRow, "AxisIcon_" + i, iconSprite, -278f, 0f, 56f, 56.119f, Color.white, true);
                towerUpgradeAxisIcons[i].raycastTarget = false;
                towerUpgradeAxisIcons[i].gameObject.SetActive(iconSprite != null);
                towerUpgradeAxisLabels[i] = AddPixelText(axisRow, "AxisLabel_" + i, string.Empty, -134f, 0f, 180f, 44.119f, 36, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
                var track = AddPixelPanel(axisRow, "AxisTrack_" + i, 46f, 0f, 286f, 36.119f, ChaosDiceUiPalette.BgWallSlot, ChaosVisuals.CircleSprite);
                track.GetComponent<Image>().raycastTarget = false;
                var fill = AddPixelPanel(track.transform, "Fill", 0f, 0f, 286f, 30f, ChaosDiceUiPalette.HighlightSelect, ChaosVisuals.CircleSprite);
                fill.GetComponent<Image>().raycastTarget = false;
                var fillRect = fill.GetComponent<RectTransform>();
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(0f, 1f);
                fillRect.pivot = new Vector2(0f, 0.5f);
                fillRect.anchoredPosition = Vector2.zero;
                towerUpgradeAxisFills[i] = fillRect;
                towerUpgradeAxisValues[i] = AddPixelText(axisRow, "AxisValue_" + i, string.Empty, 234f, 0f, 120f, 40.119f, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Right);
            }
            towerUpgradeAxisNote = AddPixelText(axisSection, "AxisNote", string.Empty, -190f, -162.5f, 620f, 34.119f, 28, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);

            var priceBox = AddPixelPanel(axisSection, "PriceBox", 324f, 0.054f, 352f, 379.118f, ChaosDiceUiPalette.PanelSunken, null);
            priceBox.GetComponent<Image>().raycastTarget = false;
            towerUpgradePriceTitle = AddPixelText(priceBox.transform, "PriceTitle", string.Empty, 0f, 129f, 300f, 44f, 36, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            towerUpgradeBranchChip = AddPixelPanel(priceBox.transform, "BranchChip", 0f, 62f, 260f, 68f, ChaosDiceUiPalette.HighlightSelect, null);
            towerUpgradeBranchChip.GetComponent<Image>().raycastTarget = false;
            var branchIcon = AddPixelImage(towerUpgradeBranchChip.transform, "BranchIcon", null, -92f, 0f, 56f, 50f, Color.white, true);
            branchIcon.raycastTarget = false;
            AddPixelText(towerUpgradeBranchChip.transform, "Text", "\uAC08\uB798 \uACE0\uB974\uAE30", 22f, 0f, 180f, 48f, 36, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
/*
            AddPixelText(towerUpgradeBranchChip.transform, "Text", "媛덈옒 怨좊Ⅴ湲?, 22f, 0f, 180f, 48f, 36, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
*/
            var priceValue = AddPixelPanel(priceBox.transform, "PriceValue", 0f, -39f, 267.891f, 92f, Color.clear, null);
            priceValue.GetComponent<Image>().raycastTarget = false;
            towerUpgradePriceCoin = AddPixelImage(priceValue.transform, "PriceCoin", skin != null ? skin.InGameHudGoldIcon : null, -88f, 0f, 82f, 82f, Color.white, true);
            towerUpgradePriceCoin.raycastTarget = false;
            towerUpgradePriceCoin.gameObject.SetActive(towerUpgradePriceCoin.sprite != null);
            towerUpgradePriceValue = AddPixelText(priceValue.transform, "Value", string.Empty, 38f, 0f, 200f, 92f, 88, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var divider = AddPixelPanel(priceBox.transform, "PriceDivider", 0f, -109f, 280f, 3f, ChaosDiceUiPalette.Ink, null);
            divider.GetComponent<Image>().raycastTarget = false;
            towerUpgradePriceAfter = AddPixelText(priceBox.transform, "PriceAfter", string.Empty, 0f, -148f, 280f, 40f, 28, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);

            AddPixelText(boardRailSection, "RailCaption", "??蹂대뱶", 0f, 115f, 1000f, 39.52f, 44, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
            for (var i = 0; i < SlotLayout.Count; i++)
            {
                var railX = (i - (SlotLayout.Count - 1) * 0.5f) * 168f;
                var cell = AddPixelPanel(boardRailSection, "RailCell_" + i, railX, -31f, 160f, 209.52f, ChaosDiceUiPalette.PanelSunken, null);
                var cellImage = cell.GetComponent<Image>();
                cellImage.raycastTarget = true;
                var cellButton = cell.AddComponent<Button>();
                cellButton.targetGraphic = cellImage;
                cellButton.transition = Selectable.Transition.None;
                SetUiCommand(cell, UiCommand.UpgradeRailSlot, i);
                towerUpgradeRailPortraits[i] = AddPixelImage(cell.transform, "Portrait", null, -31.9668f, 27.1962f, 86.0664f, 113.1276f, Color.white, true);
                towerUpgradeRailPortraits[i].raycastTarget = false;
                towerUpgradeRailPortraits[i].gameObject.SetActive(false);
                towerUpgradeRailSlotLabels[i] = AddPixelText(cell.transform, "Tier", string.Empty, 42.0493f, -7.6076f, 56.9608f, 43.52f, 36, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Right);
                towerUpgradeRailCoins[i] = AddPixelImage(cell.transform, "PriceCoin", skin != null ? skin.InGameHudGoldIcon : null, -50.6f, -58.6f, 44f, 43.52f, Color.white, true);
                towerUpgradeRailCoins[i].raycastTarget = false;
                towerUpgradeRailCoins[i].gameObject.SetActive(false);
                towerUpgradeRailPriceLabels[i] = AddPixelText(cell.transform, "Price", "鍮꾩뙂", 19.6161f, -57.6f, 90.1678f, 45.52f, 44, ChaosDiceUiPalette.TextDisabled, TextAlignmentOptions.Right);
                towerUpgradeRailCells[i] = cell;
            }

            towerUpgradePayButton = MakePixelButton(actionSection, "UPGRADE_PAY", "媛뺥솕?섍린", 0f, -493f, 1000f, 160f, ChaosDiceUiPalette.BtnBuild, 80, null, UiCommand.UpgradePay).gameObject;
            towerUpgradePayText = FindFirstLabel(towerUpgradePayButton);
            if (towerUpgradePayText != null) towerUpgradePayText.color = ChaosDiceUiPalette.TextOnDark;
        }
        private static Transform EnsureTowerUpgradeQuotingSection(Transform quoting, string sectionName)
        {
            if (quoting == null)
            {
                return null;
            }

            var existing = quoting.Find(sectionName);
            var section = existing != null
                ? existing
                : new GameObject(sectionName, typeof(RectTransform)).transform;
            if (section.parent != quoting)
            {
                section.SetParent(quoting, false);
            }

            var rect = section.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            return section;
        }

        private static void EnsureTowerUpgradeQuotingSectionHierarchy(Transform quoting)
        {
            if (quoting == null) return;

            var chromeSection = EnsureTowerUpgradeQuotingSection(quoting, "ChromeSection");
            var towerSummarySection = EnsureTowerUpgradeQuotingSection(quoting, "TowerSummarySection");
            var axisSection = EnsureTowerUpgradeQuotingSection(quoting, "AxisSection");
            var boardRailSection = EnsureTowerUpgradeQuotingSection(quoting, "BoardRailSection");
            var actionSection = EnsureTowerUpgradeQuotingSection(quoting, "ActionSection");

            MoveTowerUpgradeQuotingChildren(quoting, chromeSection, "DragHandle", "UPGRADE_CLOSE");
            MoveTowerUpgradeQuotingChildren(quoting, towerSummarySection, "TowerPortrait", "FactionName", "TowerStatus", "TierBadge", "PathChip", "SellButton");

            for (var i = 0; i < QuotingAxisOrder.Length; i++)
            {
                var axisRow = axisSection.Find("Axis_" + i);
                if (axisRow == null)
                {
                    axisRow = new GameObject("Axis_" + i, typeof(RectTransform)).transform;
                    axisRow.SetParent(axisSection, false);
                }
                MoveTowerUpgradeQuotingChildren(quoting, axisRow, "AxisIcon_" + i, "AxisLabel_" + i, "AxisTrack_" + i, "AxisValue_" + i);
                axisRow.SetSiblingIndex(i + 1);
            }
            MoveTowerUpgradeQuotingChildren(quoting, axisSection, "AxisNote", "PriceBox");
            MoveTowerUpgradeQuotingChildren(quoting, boardRailSection, "RailCaption");
            for (var i = 0; i < SlotLayout.Count; i++)
            {
                MoveTowerUpgradeQuotingChildren(quoting, boardRailSection, "RailCell_" + i);
            }
            MoveTowerUpgradeQuotingChildren(quoting, actionSection, "UPGRADE_PAY");

            var legacyPriceSection = quoting.Find("PriceSection");
            if (legacyPriceSection != null && legacyPriceSection.childCount == 0)
            {
                DestroyUiObject(legacyPriceSection.gameObject);
            }

            chromeSection.SetSiblingIndex(0);
            towerSummarySection.SetSiblingIndex(1);
            axisSection.SetSiblingIndex(2);
            boardRailSection.SetSiblingIndex(3);
            actionSection.SetSiblingIndex(4);
            ApplyCurrentTowerUpgradeQuotingLayout(quoting);
        }

        private static void ApplyCurrentTowerUpgradeQuotingLayout(Transform quoting)
        {
            if (quoting == null) return;

            PlaceQuotingChild(quoting, "ChromeSection", 0f, 0f, 1080f, 1232f);
            PlaceQuotingChild(quoting, "TowerSummarySection", 0f, 456.7526f, 1080f, 318.4948f);
            PlaceQuotingChild(quoting, "AxisSection", 0f, 99.946f, 1080f, 395.1179f);
            PlaceQuotingChild(quoting, "BoardRailSection", 0f, -249.37f, 1080f, 303.52f);
            PlaceQuotingChild(quoting, "ActionSection", 0f, 0f, 1080f, 1232f);

            PlaceQuotingChild(quoting, "TowerPortrait", -370f, -15f, 260f, 260f);
            PlaceQuotingChild(quoting, "FactionName", 75f, 32f, 550.3116f, 72.4948f);
            PlaceQuotingChild(quoting, "TowerStatus", 82.5109f, -36f, 380f, 44.4948f);
            PlaceQuotingChild(quoting, "TierBadge", -126.16f, -99f, 148f, 58.4948f);
            PlaceQuotingChild(quoting, "PathChip", 46.3f, -99f, 178f, 58.4948f);
            PlaceQuotingChild(quoting, "SellButton", 380f, -105f, 240f, 88f);

            var axisY = new[] { 152.5f, 70.499f, -11.501f, -93.501f };
            for (var i = 0; i < QuotingAxisOrder.Length; i++)
            {
                PlaceQuotingChild(quoting, "Axis_" + i, -186f, axisY[i], 612f, 56.119f);
                PlaceQuotingChild(quoting, "AxisIcon_" + i, -278f, 0f, 56f, 56.119f);
                PlaceQuotingChild(quoting, "AxisLabel_" + i, -134f, 0f, 180f, 44.119f);
                PlaceQuotingChild(quoting, "AxisTrack_" + i, 46f, 0f, 286f, 36.119f);
                PlaceQuotingChild(quoting, "AxisValue_" + i, 234f, 0f, 120f, 40.119f);
            }
            PlaceQuotingChild(quoting, "AxisNote", -190f, -162.5f, 620f, 34.119f);
            PlaceQuotingChild(quoting, "PriceBox", 324f, 0.054f, 352f, 379.118f);
            PlaceQuotingChild(quoting, "PriceValue", 0f, -39f, 267.891f, 92f);
            PlaceQuotingChild(quoting, "PriceAfter", 0f, -148f, 280f, 40f);

            PlaceQuotingChild(quoting, "RailCaption", 0f, 115f, 1000f, 39.52f);
            for (var i = 0; i < SlotLayout.Count; i++)
            {
                var railX = (i - (SlotLayout.Count - 1) * 0.5f) * 168f;
                var cell = FindChild(quoting, "RailCell_" + i);
                if (cell == null) continue;
                Place(cell.GetComponent<RectTransform>(), railX, -31f, 160f, 209.52f);
                PlaceQuotingChild(cell.transform, "Portrait", -31.9668f, 27.1962f, 86.0664f, 113.1276f);
                var tierRoot = FindChild(cell.transform, "Tier");
                var priceRoot = FindChild(cell.transform, "Price");
                PlaceQuotingChild(cell.transform, "Tier", 42.0493f, -7.6076f, 56.9608f, 43.52f);
                PlaceQuotingChild(cell.transform, "PriceCoin", -50.6f, -58.6f, 44f, 43.52f);
                PlaceQuotingChild(cell.transform, "Price", 19.6161f, -57.6f, 90.1678f, 45.52f);
                StretchRailCellLabel(FindFirstLabel(tierRoot));
                StretchRailCellLabel(FindFirstLabel(priceRoot));
            }
        }

        private static void PlaceQuotingChild(Transform root, string childName, float x, float y, float width, float height)
        {
            var child = FindChild(root, childName);
            if (child == null) return;
            var rect = child.GetComponent<RectTransform>();
            if (rect != null) Place(rect, x, y, width, height);
        }

        private static void MoveTowerUpgradeQuotingChildren(Transform quoting, Transform section, params string[] childNames)
        {
            if (quoting == null || section == null || childNames == null) return;

            for (var i = 0; i < childNames.Length; i++)
            {
                var childObject = FindChild(quoting, childNames[i]);
                if (childObject == null || childObject.transform == section || childObject.transform.parent == section) continue;
                childObject.transform.SetParent(section, false);
            }
        }
        private void BuildBranchRoot(Transform sheet)
        {
            towerUpgradeBranchRoot = AddPixelPanel(sheet, "BranchSelecting", 0f, 0f, 1080f, 1232f, Color.clear, null);
            towerUpgradeBranchRoot.GetComponent<Image>().raycastTarget = false;
            for (var i = 0; i < 2; i++)
            {
                var x = i == 0 ? -257f : 257f;
                var card = AddPixelPanel(towerUpgradeBranchRoot.transform, "BranchCard_" + i, x, 6f, 486f, 736f, ChaosDiceUiPalette.PanelSunken, null);
                AddBorder(card, ChaosDiceUiPalette.Ink, 6f);
                var button = card.AddComponent<Button>();
                button.targetGraphic = card.GetComponent<Image>();
                SetUiCommand(card, UiCommand.UpgradeCard, i);
                towerUpgradeBranchCards[i] = card;
            }

            towerUpgradeWarning = AddPixelText(
                towerUpgradeBranchRoot.transform,
                "Warning",
                "고르지 않은 쪽은 이 판이 끝날 때까지 잠깁니다",
                0f, -426f, 840f, 56f, 44,
                ChaosDiceUiPalette.Red,
                TextAlignmentOptions.Center);
            towerUpgradePaidCaption = AddPixelText(
                towerUpgradeBranchRoot.transform,
                "PaidCaption",
                string.Empty,
                0f, -503f, 1000f, 34f, 28,
                ChaosDiceUiPalette.TextSecondary,
                TextAlignmentOptions.Center);
        }

        private void BuildChoiceRoot(Transform sheet)
        {
            towerUpgradeChoiceRoot = AddPixelPanel(sheet, "Presenting", 0f, 0f, 1080f, 1232f, Color.clear, null);
            towerUpgradeChoiceRoot.GetComponent<Image>().raycastTarget = false;
            var cardX = new[] { -342f, 0f, 342f };
            for (var i = 0; i < 3; i++)
            {
                var card = AddPixelPanel(towerUpgradeChoiceRoot.transform, "ChoiceCard_" + i, cardX[i], -44f, 316f, 836f, ChaosDiceUiPalette.PanelSunken, null);
                AddBorder(card, ChaosDiceUiPalette.Ink, 6f);
                var button = card.AddComponent<Button>();
                button.targetGraphic = card.GetComponent<Image>();
                SetUiCommand(card, UiCommand.UpgradeCard, i);
                towerUpgradeCards[i] = card;

                var illustrationsGroup = new GameObject("IllustrationsGroup", typeof(RectTransform));
                illustrationsGroup.transform.SetParent(card.transform, false);
                Place(illustrationsGroup.GetComponent<RectTransform>(), 0f, 0f, 316f, 836f);

                var statsGroup = new GameObject("StatsGroup", typeof(RectTransform));
                statsGroup.transform.SetParent(card.transform, false);
                Place(statsGroup.GetComponent<RectTransform>(), 0f, 0f, 316f, 836f);

                var gainRow = new GameObject("GainRow", typeof(RectTransform));
                gainRow.transform.SetParent(statsGroup.transform, false);
                Place(gainRow.GetComponent<RectTransform>(), 0f, -302f, 264f, 40f);

                var lossRow = new GameObject("LossRow", typeof(RectTransform));
                lossRow.transform.SetParent(statsGroup.transform, false);
                Place(lossRow.GetComponent<RectTransform>(), 0f, -358f, 264f, 40f);
            }

            towerUpgradeChoicePaidCaption = AddPixelText(
                towerUpgradeChoiceRoot.transform,
                "PaidCaption",
                string.Empty,
                0f, -503f, 1000f, 34f, 28,
                ChaosDiceUiPalette.TextSecondary,
                TextAlignmentOptions.Center);
        }

        private void CacheTowerUpgradeOverlayReferences()
        {
            if (towerUpgradeOverlay == null) return;
            var sheet = FindChild(towerUpgradeOverlay.transform, "TowerUpgradeSheet");
            if (sheet == null) return;
            towerUpgradeQuoteRoot = FindChild(sheet.transform, "Quoting");
            towerUpgradeBranchRoot = FindChild(sheet.transform, "BranchSelecting");
            towerUpgradeChoiceRoot = FindChild(sheet.transform, "Presenting");
            CacheTowerUpgradeSellReferences(sheet.transform);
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
                    towerUpgradeRailPortraits[i] = towerUpgradeRailCells[i] != null ? FindChild(towerUpgradeRailCells[i].transform, "Portrait")?.GetComponent<Image>() : null;
                    towerUpgradeRailSlotLabels[i] = towerUpgradeRailCells[i] != null ? FindFirstLabel(FindChild(towerUpgradeRailCells[i].transform, "Tier")) : null;
                    towerUpgradeRailCoins[i] = towerUpgradeRailCells[i] != null ? FindChild(towerUpgradeRailCells[i].transform, "PriceCoin")?.GetComponent<Image>() : null;
                    towerUpgradeRailPriceLabels[i] = towerUpgradeRailCells[i] != null ? FindFirstLabel(FindChild(towerUpgradeRailCells[i].transform, "Price")) : null;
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
                towerUpgradeChoicePaidCaption = FindFirstLabel(FindChild(towerUpgradeChoiceRoot.transform, "PaidCaption"));
                for (var i = 0; i < 3; i++)
                {
                    towerUpgradeCards[i] = FindChild(towerUpgradeChoiceRoot.transform, "ChoiceCard_" + i);
                    towerUpgradeCardTexts[i] = towerUpgradeCards[i] != null ? FindFirstLabel(FindChild(towerUpgradeCards[i].transform, "Text")) : null;
                }
            }
            CacheTowerUpgradeBranchPresentingAssetReferences();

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

            var upgrades = manager.Upgrades;
            if (towerUpgradeOverlay == null || upgrades == null) return;
            var visible = upgrades.Phase != UpgradePhase.Idle;
            towerUpgradeOverlay.SetActive(visible);
            if (!visible) return;
            var tower = manager.Board.GetTowerAtSlot(upgrades.SelectedSlot);
            if (tower == null) return;
            var definition = manager.Board.GetDefinition(tower);
            if (definition == null) return;
            RefreshUpgradeHeader(tower, definition);

            var quoting = upgrades.Phase == UpgradePhase.Quoting;
            var branching = upgrades.Phase == UpgradePhase.BranchSelecting;
            var presenting = upgrades.Phase == UpgradePhase.Presenting;
            var selling = upgrades.Phase == UpgradePhase.Selling;
            if (towerUpgradeQuoteRoot != null) towerUpgradeQuoteRoot.SetActive(quoting);
            if (towerUpgradeBranchRoot != null) towerUpgradeBranchRoot.SetActive(branching);
            if (towerUpgradeChoiceRoot != null) towerUpgradeChoiceRoot.SetActive(presenting);
            if (towerUpgradeSellRoot != null) towerUpgradeSellRoot.SetActive(selling);
            if (towerUpgradeSellBackdrop != null) towerUpgradeSellBackdrop.SetActive(selling);
            if (towerUpgradeCloseButton != null) towerUpgradeCloseButton.SetActive(quoting);
            if (quoting) RefreshUpgradeQuote(tower, definition, upgrades);
            else if (branching) RefreshUpgradeBranches(tower, definition, upgrades);
            else if (presenting) RefreshUpgradeChoices(tower, definition, upgrades);
            else if (selling) RefreshUpgradeSell(tower, definition);
        }

        private void RefreshUpgradeHeader(TowerInstance tower, TowerDefinition definition)
        {
            towerUpgradeTitle.text = FactionName(tower.Faction);
            towerUpgradeStatus.text = $"슬롯 {tower.Slot + 1} · {AttackTypeShort(definition.AttackType)}";
            towerUpgradeTier.text = tower.Tier <= 0 ? "◇ 기본" : $"◇ {tower.Tier}등급";
            var branchCount = (tower.Upgrade.Branch1 >= 0 ? 1 : 0) + (tower.Upgrade.Branch2 >= 0 ? 1 : 0);
            towerUpgradePath.text = branchCount == 0 ? "◇ 갈래 없음" : branchCount == 1 ? "◇ 갈래 1/2" : "◇ 갈래 2/2";
            var pathChip = towerUpgradePath.transform.parent.GetComponent<Image>();
            if (pathChip != null)
            {
                pathChip.color = ChaosDiceUiPalette.PanelCream;
            }

            if (towerUpgradePortraitBackground != null)
            {
                towerUpgradePortraitBackground.color = new Color(definition.Color.r, definition.Color.g, definition.Color.b, 1f);
            }
            if (towerUpgradePortrait != null)
            {
                var portraitSprite = GetTowerUpgradePortrait(tower.Faction);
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
                var iconSprite = TowerUpgradeAxisIcon(axis, tower.Faction);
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
            RefreshTowerUpgradeSellQuote(tower);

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
                    }
                    continue;
                }

                if (tierLabel != null)
                {
                    tierLabel.gameObject.SetActive(true);
                    tierLabel.text = $"◇ {occupant.Tier}";
                    tierLabel.color = enabledTierColor;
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
                }

                if (portrait != null)
                {
                    var sprite = GetTowerUpgradePortrait(occupant.Faction);
                    portrait.sprite = sprite;
                    portrait.color = selected || affordable ? Color.white : new Color(0.45f, 0.45f, 0.45f, 1f);
                    portrait.gameObject.SetActive(sprite != null);
                }
            }

            RefreshTowerUpgradeAssetQuote(canPay, upgrades.SelectedSlot);
        }

        private Sprite GetTowerUpgradePortrait(TowerFaction faction)
        {
            Sprite portrait = null;
            if (skin != null)
            {
                switch (faction)
                {
                    case TowerFaction.Alley:
                        portrait = skin.TowerUpgradePortraitAlley;
                        break;
                    case TowerFaction.Sniper:
                        portrait = skin.TowerUpgradePortraitSniper;
                        break;
                    case TowerFaction.Witch:
                        portrait = skin.TowerUpgradePortraitWitch;
                        break;
                }
            }

            return portrait != null
                ? portrait
                : manager != null && manager.ObjectPool != null
                    ? manager.ObjectPool.GetTowerIdleSprite(faction)
                    : null;
        }

        private static void StretchRailCellLabel(TextMeshProUGUI label)
        {
            if (label == null) return;

            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }
        private static string FormatRailPrice(TowerInstance tower)
        {
            return tower != null ? $"{UpgradeTuning.UpgradeCost(tower.Tier + 1):N0}" : "빈칸";
        }

        private void RefreshUpgradeBranches(TowerInstance tower, TowerDefinition definition, TowerUpgradeSystem upgrades)
        {
            if (tower == null || upgrades == null || upgrades.PaidCost <= 0)
            {
                Debug.LogError("TowerUpgradeOverlay BranchSelecting 갱신 실패: 결제 데이터가 없습니다.");
                return;
            }
            if (towerUpgradePaidCaption == null)
            {
                Debug.LogError("TowerUpgradeOverlay BranchSelecting 갱신 실패: PaidCaption이 없습니다.");
                return;
            }

            towerUpgradePaidCaption.text = $"{upgrades.PaidCost:N0}골드는 이미 지불됐어요. 하나를 고르면 닫힙니다";
            for (var i = 0; i < towerUpgradeBranchCards.Length; i++)
            {
                var option = upgrades.Options[i];
                if (towerUpgradeBranchCards[i] != null) towerUpgradeBranchCards[i].SetActive(option != null);
            }
            RefreshTowerUpgradeAssetBranches(tower, upgrades);
        }

        private void RefreshUpgradeChoices(TowerInstance tower, TowerDefinition definition, TowerUpgradeSystem upgrades)
        {
            if (tower == null || definition == null || upgrades == null || upgrades.PaidCost <= 0)
            {
                Debug.LogError("TowerUpgradeOverlay Presenting 갱신 실패: 결제 또는 타워 데이터가 없습니다.");
                return;
            }
            if (towerUpgradeChoicePaidCaption == null)
            {
                Debug.LogError("TowerUpgradeOverlay Presenting 갱신 실패: PaidCaption이 없습니다.");
                return;
            }

            towerUpgradeChoicePaidCaption.text = $"{upgrades.PaidCost:N0}골드는 이미 지불됐어요. 리롤은 없습니다";
            for (var i = 0; i < towerUpgradeCards.Length; i++)
            {
                var option = upgrades.Options[i];
                if (towerUpgradeCards[i] != null) towerUpgradeCards[i].SetActive(option != null);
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
            var purePercent = Mathf.RoundToInt((UpgradeTuning.TierScale - 1f) * 100f);
            var tradeoffPercent = Mathf.RoundToInt((UpgradeTuning.TradeoffGain - 1f) * 100f);
            var cutPercent = Mathf.RoundToInt((1f - UpgradeTuning.TradeoffCut) * 100f);
            var fixedEffect = option.HasLoss
                ? $"+{tradeoffPercent}% / -{cutPercent}%"
                : $"+{purePercent}%";
            var loss = option.HasLoss ? $"\n손실 {AxisName(option.LossAxis, tower.Faction)}" : string.Empty;
            return $"{AxisName(option.GainAxis, tower.Faction)}\n{fixedEffect}{loss}\n\n실제 값\n{FormatAxisValue(option.GainAxis, tower.Faction, before)} -> {FormatAxisValue(option.GainAxis, tower.Faction, after)}\n\n카드 전체를 눌러 선택";
        }

        private static UpgradeState CopyUpgradeState(UpgradeState value)
        {
            return new UpgradeState
            {
                DGain = value.DGain, SGain = value.SGain, MGain = value.MGain, RGain = value.RGain,
                DCut = value.DCut, SCut = value.SCut, MCut = value.MCut, RCut = value.RCut,
                DPicks = value.DPicks, SPicks = value.SPicks, MPicks = value.MPicks, RPicks = value.RPicks,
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
                    if (tower.Faction == TowerFaction.Sniper) return UpgradeTuning.SniperPierceCount(definition.BasePierceCount, state);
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
            if (faction == TowerFaction.Sniper) return "한 발로 더 많은 적을 꿰뚫는다.";
            return "장판이 오래 남는다.";
        }
        private static void SetAxisFill(RectTransform fill, float normalized)
        {
            if (fill == null) return;
            fill.sizeDelta = new Vector2(286f * Mathf.Clamp01(normalized), 0f);
        }

        private static string FormatAxisValue(AxisKind axis, TowerFaction faction, float value)
        {
            if (axis == AxisKind.D) return Mathf.RoundToInt(value).ToString();
            if (axis == AxisKind.S) return $"{value:0.00}";
            if (axis == AxisKind.R) return $"{value:0.0}";
            if (axis == AxisKind.M && faction == TowerFaction.Alley) return $"{value * 100f:0.0}%";
            if (axis == AxisKind.M && faction == TowerFaction.Sniper) return $"{Mathf.RoundToInt(value)}명";
            if (axis == AxisKind.M && faction == TowerFaction.Witch) return $"{value:0.0}초";
            return $"{value:0.0}";
        }

        private static string FormatTowerUpgradeCardAxisValue(AxisKind axis, TowerFaction faction, float value)
        {
            if (axis == AxisKind.D) return Mathf.RoundToInt(value).ToString();
            if (axis == AxisKind.S) return $"{value:0.00}";
            if (axis == AxisKind.R) return $"{value:0.0}";
            if (axis == AxisKind.M && faction == TowerFaction.Alley) return $"{value * 100f:0.0}";
            if (axis == AxisKind.M && faction == TowerFaction.Sniper) return $"{Mathf.RoundToInt(value)}명";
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
                    if (faction == TowerFaction.Sniper) return "관통";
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
