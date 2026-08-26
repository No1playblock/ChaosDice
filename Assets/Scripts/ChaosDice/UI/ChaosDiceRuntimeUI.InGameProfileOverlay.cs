using System.Collections.Generic;
using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private GameObject inGameProfileOverlayPanel;
        private int inGameProfileTab;
        private const float HandRecordBarCenterX = 70f;
        private const float HandRecordBarMaxWidth = 430f;
        private const float HandRecordBarMinWidth = 96f;
        private const float HandRecordBarHeight = 32f;
        private const float HandRecordBarLeftX = HandRecordBarCenterX - HandRecordBarMaxWidth * 0.5f;
        private const float HandRecordRowSpacing = 91f;
        private const float HandRecordRowDividerWidth = 850f;
        private const float HandRecordRowDividerHeight = 3f;
        private const float InGameProfileTabWidth = 292f;
        private const float InGameProfileSelectedTabY = 480f;
        private const float InGameProfileSelectedTabHeight = 124f;
        private const float InGameProfileInactiveTabY = 489.4319f;
        private const float InGameProfileInactiveTabHeight = 105.1361f;
        private const float InGameProfileSelectedLabelY = 11.1384f;
        private const float InGameProfileSelectedLabelHeight = 90.3108f;
        private const float InGameProfileInactiveLabelY = 3f;
        private const float InGameProfileInactiveLabelHeight = 62f;
        private const float InGameProfileSelectedCheckWidth = 255.5991f;
        private const float InGameProfileSelectedCheckHeight = 8f;
        private const float InGameProfileSelectedCheckXOffset = -2f;
        private const float InGameProfileSelectedCheckY = 456.4f;
        private const float InGameProfileSelectedPointerY = 400f;
        private const float InGameProfileContentY = -185f;
        private const float InGameProfileContentHeight = 1090f;
        private const float InGameProfileAugmentSlotTopY = 383.91052f;
        private const float InGameProfileAugmentSlotBottomY = -355.01367f;
        private const float InGameProfileAugmentSlotHeight = 214.5617f;
        private const string RunInfoLayoutV2Marker = "_RunInfoLayoutV2";

        private void EnsureInGameProfileOverlay()
        {
            if (canvas == null)
            {
                return;
            }

            if (inGameProfileOverlayPanel == null)
            {
                inGameProfileOverlayPanel = FindChild(canvas.transform, "InGameProfileOverlay");
            }
        }

        private void ApplyInGameProfileTypography()
        {
            if (inGameProfileOverlayPanel == null)
            {
                return;
            }

            var fontMaterial = skin != null ? skin.InGameProfileFontMaterial : null;
            var labels = inGameProfileOverlayPanel.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (var i = 0; i < labels.Length; i++)
            {
                var label = labels[i];
                label.fontStyle |= FontStyles.Bold;
                if (fontMaterial != null && label.fontSharedMaterial != fontMaterial)
                {
                    label.fontSharedMaterial = fontMaterial;
                    label.UpdateMeshPadding();
                }
            }
        }

        private GameObject CreateInGameProfileOverlay(Transform parent)
        {
            var overlay = CreatePanel("InGameProfileOverlay", parent, new Color(0f, 0f, 0f, 0f));
            Stretch(overlay.GetComponent<RectTransform>());
            ConfigureLayerCanvas(overlay, 52, true);

            var dim = AddPixelPanel(overlay.transform, "RUN INFO DIM", 0, 0, 1080, 1920, new Color(0.01f, 0.01f, 0.02f, 0.55f), null);
            Stretch(dim.GetComponent<RectTransform>());
            var dimButton = dim.AddComponent<Button>();
            dimButton.targetGraphic = dim.GetComponent<Image>();
            SetUiCommand(dim, UiCommand.CloseInGameProfile);
            dimButton.onClick.AddListener(CloseInGameProfileOverlay);

            var sheet = AddPixelPanel(overlay.transform, "RunInfoSheet", 0, -70, 980, 1510, new Color(1f, 0.95f, 0.82f, 1f), skin != null ? skin.InGameProfileRunPanel : null);
            var grabHandle = AddPixelPanel(sheet.transform, "GrabHandle", 0, 661, 140, 12, ChaosDiceUiPalette.BtnSecondary, null);
            grabHandle.GetComponent<Image>().raycastTarget = false;
            AddPixelImage(sheet.transform, "TitlePawLeft", skin != null ? skin.LeaderboardPawTitleIcon : null, -205, 600, 50, 50, new Color(0.76f, 0.55f, 0.26f), true);
            AddPixelText(sheet.transform, "Title", "내 런", 0, 600, 380, 92, 64, InkText(), TextAlignmentOptions.Center);
            AddPixelImage(sheet.transform, "TitlePawRight", skin != null ? skin.LeaderboardPawTitleIcon : null, 205, 600, 50, 50, new Color(0.76f, 0.55f, 0.26f), true);

            var close = AddPixelPanel(sheet.transform, "RUN INFO CLOSE", 402, 600, 104, 104, Color.clear, null);
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();
            SetUiCommand(close, UiCommand.CloseInGameProfile);
            closeButton.onClick.AddListener(CloseInGameProfileOverlay);

            AddInGameProfileTabButton(sheet.transform, "RUN INFO AUGMENT", "증강", -302);
            AddInGameProfileTabButton(sheet.transform, "RUN INFO COMMANDER", "커맨더", 0);
            AddInGameProfileTabButton(sheet.transform, "RUN INFO HANDS", "족보 기록", 302);
            AddPixelPanel(sheet.transform, "ContentDivider", 0, 380, 900, 4, ChaosDiceUiPalette.PanelSunken, null);

            var augment = CreatePanel("AugmentContent", sheet.transform, new Color(0f, 0f, 0f, 0f));
            Place(augment.GetComponent<RectTransform>(), 0, InGameProfileContentY, 900, InGameProfileContentHeight);
            BuildInGameAugmentContent(augment.transform);

            var commander = CreatePanel("CommanderContent", sheet.transform, new Color(0f, 0f, 0f, 0f));
            Place(commander.GetComponent<RectTransform>(), 0, InGameProfileContentY, 900, InGameProfileContentHeight);
            BuildInGameCommanderContent(commander.transform);

            var hands = CreatePanel("HandRecordContent", sheet.transform, new Color(0f, 0f, 0f, 0f));
            Place(hands.GetComponent<RectTransform>(), 0, InGameProfileContentY, 900, InGameProfileContentHeight);
            BuildInGameHandRecordContent(hands.transform);

            return overlay;
        }

        private void AddInGameProfileTabButton(Transform parent, string name, string label, float x)
        {
            var selected = name == "RUN INFO AUGMENT";
            var tab = AddPixelPanel(parent, name, x,
                selected ? InGameProfileSelectedTabY : InGameProfileInactiveTabY,
                InGameProfileTabWidth, selected ? InGameProfileSelectedTabHeight : InGameProfileInactiveTabHeight,
                selected ? Color.white : new Color(0.9411765f, 0.89411765f, 0.84705883f, 1f),
                selected && skin != null ? skin.InGameProfileTabSelected : skin != null ? skin.InGameProfileTabInactive : null);
            var button = tab.AddComponent<Button>();
            button.targetGraphic = tab.GetComponent<Image>();
            SetUiCommand(tab, UiCommand.ProfileTab, name == "RUN INFO COMMANDER" ? 1 : name == "RUN INFO HANDS" ? 2 : 0);
            if (name == "RUN INFO AUGMENT") button.onClick.AddListener(() => SetInGameProfileTab(0));
            else if (name == "RUN INFO COMMANDER") button.onClick.AddListener(() => SetInGameProfileTab(1));
            else button.onClick.AddListener(() => SetInGameProfileTab(2));
            AddPixelText(tab.transform, "Label", label, 0,
                selected ? InGameProfileSelectedLabelY : InGameProfileInactiveLabelY, 240,
                selected ? InGameProfileSelectedLabelHeight : InGameProfileInactiveLabelHeight,
                39, CreamText(), TextAlignmentOptions.Center);
            AddPixelPanel(parent, GetInGameProfileSelectedCheckName(name), x + InGameProfileSelectedCheckXOffset,
                InGameProfileSelectedCheckY, InGameProfileSelectedCheckWidth, InGameProfileSelectedCheckHeight, ChaosDiceUiPalette.Ink, null);
            AddPixelText(parent, GetInGameProfileSelectedPointerName(name), "▼", x, InGameProfileSelectedPointerY,
                40f, 24f, 24f, ChaosDiceUiPalette.Ink, TextAlignmentOptions.Center);
        }

        private void BuildInGameAugmentContent(Transform parent)
        {
            AddPixelText(parent, "SectionTitle", "내 증강", -190, 505, 500, 64, 40, InkText(), TextAlignmentOptions.Left);
            var badge = AddPixelPanel(parent, "AugmentCountBadge", 330, 505, 178, 62, new Color(0.23f, 0.12f, 0.04f, 0.98f), skin != null ? skin.InGameHudScorePanel : null);
            AddPixelText(badge.transform, "Value", "0/" + WaveSystem.RuleDraftWaves.Count, 0, 0, 150, 48, 32, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
            var slotCount = WaveSystem.RuleDraftWaves.Count;
            var slotSpacing = GetInGameProfileAugmentSlotSpacing(slotCount);
            for (var i = 0; i < slotCount; i++)
            {
                var slot = AddPixelPanel(parent, "AugmentSlot" + i, 0, InGameProfileAugmentSlotTopY - i * slotSpacing,
                    850, InGameProfileAugmentSlotHeight, new Color(1f, 0.94f, 0.80f, 1f), skin != null ? skin.InGameProfilePassivePanel : null);
                AddPixelImage(slot.transform, "Icon", skin != null ? skin.RuleTierIconSilver : null, -315, 0, 132, 132, Color.white, true);
                AddPixelText(slot.transform, "Plus", "+", -350, 0, 120, 120, 64, new Color(0.78f, 0.52f, 0.16f), TextAlignmentOptions.Center);
                AddPixelText(slot.transform, "Name", "W" + WaveSystem.RuleDraftWaves[i] + "에 획득", -17, 49, 430, 56, 36, InkText(), TextAlignmentOptions.Left);
                AddPixelText(slot.transform, "Description", string.Empty, 16.5f, -36, 497, 74, 27, InkText(), TextAlignmentOptions.Left);
            }
            AddPixelText(parent, "Footer", "읽기 전용 - 증강은 드래프트에서 획득", 0, -520, 700, 48, 26, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
        }

        private void BuildInGameCommanderContent(Transform parent)
        {
            AddPixelImage(parent, "CommanderFullBody", null, -225, 255, 420, 545, Color.white, true);
            AddPixelText(parent, "CommanderName", "대박", 225, 340, 360, 82, 56, InkText(), TextAlignmentOptions.Center);
            var style = AddPixelPanel(parent, "CommanderStyle", 225, 250, 380, 64, ChaosDiceUiPalette.BtnPrimaryCta, null);
            AddPixelText(style.transform, "Text", "큰 베팅 한 방", 0, 0, 350, 52, 26, InkText(), TextAlignmentOptions.Center);

            var passive = AddPixelPanel(parent, "PassiveBlock", 0, -60, 850, 218, new Color(1f, 0.94f, 0.80f, 1f), skin != null ? skin.InGameProfilePassivePanel : null);
            AddPixelImage(passive.transform, "Icon", skin != null ? skin.LeaderboardPawTitleIcon : null, -344, 0, 126, 126, new Color(0.95f, 0.63f, 0.08f), true);
            AddPixelText(passive.transform, "Title", "패시브", -62, 48, 530, 58, 38, InkText(), TextAlignmentOptions.Left);
            AddPixelText(passive.transform, "Description", string.Empty, -45, -37, 600, 86, 27, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);
            AddPixelText(passive.transform, "Rank", "강화 0/" + (MetaConstants.MAX_RANK * 3), 312, 48, 180, 48, 26, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);

            var ultimate = AddPixelPanel(parent, "UltimateBlock", 0, -335, 850, 302, new Color(1f, 0.94f, 0.80f, 1f), skin != null ? skin.InGameProfilePassivePanel : null);
            AddPixelImage(ultimate.transform, "IconBorder", skin != null ? skin.InGameProfileUltimateIconBorder : null, -340, 42, 150, 150, Color.white, true);
            AddPixelImage(ultimate.transform, "Icon", skin != null ? skin.RuleTierIconPlatinum : null, -340, 42, 112, 112, Color.white, true);
            AddPixelText(ultimate.transform, "Title", "궁극기", -60, 92, 540, 58, 38, InkText(), TextAlignmentOptions.Left);
            AddPixelText(ultimate.transform, "Description", string.Empty, -44, 29, 605, 66, 27, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);
            AddPixelPanel(ultimate.transform, "ProgressEmpty", -55, -92, 504, 48, ChaosDiceUiPalette.BgWallSlot, null);
            AddPixelText(ultimate.transform, "ProgressText", "0/" + CommanderAbilitySystem.UltimateChargeMax, 265, -92, 130, 52, 29, InkText(), TextAlignmentOptions.Center);
            var ready = AddPixelPanel(ultimate.transform, "ReadyState", 265, -92, 170, 64, ChaosDiceUiPalette.UltReady, skin != null ? skin.InGameProfileReadyButton : null);
            AddPixelText(ready.transform, "Text", "READY", 0, 0, 145, 50, 23, InkText(), TextAlignmentOptions.Center);
            ready.SetActive(false);
            EnsureUltimateChargeSegments(ultimate.transform);
            AddPixelText(parent, "Footer", "읽기 전용 - 인게임에서 발동", 0, -520, 700, 48, 26, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
        }

        private void BuildInGameHandRecordContent(Transform parent)
        {
            AddPixelText(parent, "SectionTitle", "이번 런", -200, 505, 400, 64, 41, InkText(), TextAlignmentOptions.Left);
            var totalBadge = AddPixelPanel(parent, "RunTotalChip", 320, 505, 180, 52, ChaosDiceUiPalette.BtnBuild, null);
            AddPixelText(totalBadge.transform, "Value", "총 0회", 0, 0, 160, 42, 24, ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
            for (var i = 0; i < HandRecordDisplayOrder.Length; i++)
            {
                var rank = HandRecordDisplayOrder[i];
                var row = CreatePanel("HandRow" + i, parent, new Color(0f, 0f, 0f, 0f));
                Place(row.GetComponent<RectTransform>(), 0, 430 - i * HandRecordRowSpacing, 820, 78);
                AddPixelImage(row.transform, "Icon", HandRecordIcon(rank), -350, 0, 62, 62, Color.white, true);
                AddPixelText(row.transform, "Name", HandRankDisplayName((int)rank), -250, 0, 190, 54, 31, InkText(), TextAlignmentOptions.Left);
                AddPixelPanel(row.transform, "BarBack", HandRecordBarCenterX, 0, HandRecordBarMaxWidth, HandRecordBarHeight, ChaosDiceUiPalette.BgWallSlot, skin != null ? skin.InGameProfileUltimateProgressEmpty : null);
                var fill = AddPixelPanel(row.transform, "BarFill", HandRecordBarLeftX, 0, HandRecordBarMinWidth, HandRecordBarHeight, CombatHud.HandBarColor(rank), skin != null ? skin.InGameProfileHandRecordBarFill : null);
                var fillImage = fill.GetComponent<Image>();
                fillImage.type = Image.Type.Sliced;
                fillImage.fillCenter = true;
                fillImage.color = CombatHud.HandBarColor(rank);
                fillImage.raycastTarget = false;
                fill.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
                fill.SetActive(false);
                AddPixelText(row.transform, "Count", "0회", 350, 0, 100, 50, 30, InkText(), TextAlignmentOptions.Right);

                if (i < HandRecordDisplayOrder.Length - 1)
                {
                    var dividerY = 430f - (i + 0.5f) * HandRecordRowSpacing;
                    var divider = AddPixelPanel(parent, "HandRowDivider" + i, 0, dividerY,
                        HandRecordRowDividerWidth, HandRecordRowDividerHeight,
                        ChaosDiceUiPalette.PanelSunken, null);
                    divider.GetComponent<Image>().raycastTarget = false;
                }
            }

            AddPixelText(parent, "SummaryTitle", "통산 요약", -200, -265, 400, 56, 38, InkText(), TextAlignmentOptions.Left);
            var summary = CreatePanel("LifetimeSummary", parent, Color.clear);
            Place(summary.GetComponent<RectTransform>(), 0, 0, 900, 1090);
            EnsureLifetimeSummaryCard(summary.transform, "LifetimeCardYacht", "YachtCard", "Yacht", "👑", -287, "0회");
            EnsureLifetimeSummaryCard(summary.transform, "LifetimeCardHighest", "HighestCard", "Highest", "🪙", 0, "0");
            EnsureLifetimeSummaryCard(summary.transform, "LifetimeCardTotal", "TotalCard", "Total", "🎲", 287, "0회");
            AddPixelText(parent, "RunWave", "현재 런 · 웨이브 1", 0, -470, 430, 42, 24, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
            AddPixelText(parent, "EmptyState", "아직 도박 기록이 없어요", 0, 100, 600, 64, 28, ChaosDiceUiPalette.TextDisabled, TextAlignmentOptions.Center);
        }

        /// <summary>씬 베이크본·런타임 생성본에 sizing 명세 좌표를 멱등 적용한다. 색은 만지지 않는다.</summary>
        private void ApplyRunInfoLayoutV2()
        {
            if (inGameProfileOverlayPanel == null)
            {
                return;
            }

            var overlay = inGameProfileOverlayPanel.transform;
            var dim = FindChild(overlay, "RUN INFO DIM");
            if (dim != null)
            {
                Stretch(dim.GetComponent<RectTransform>());
            }

            var sheet = FindChild(overlay, "RunInfoSheet");
            if (sheet == null)
            {
                return;
            }

            var layoutMarker = FindChild(sheet.transform, RunInfoLayoutV2Marker);
            if (layoutMarker != null)
            {
                ApplyRunInfoAuthoredTabAndAugmentLayout(sheet.transform);
                return;
            }

            if (layoutMarker == null)
            {
                var marker = new GameObject(RunInfoLayoutV2Marker, typeof(RectTransform));
                marker.transform.SetParent(sheet.transform, false);
                marker.SetActive(false);

                if (FindChild(sheet.transform, "GrabHandle") == null)
                {
                    var handle = AddPixelPanel(sheet.transform, "GrabHandle", 0f, 661f, 140f, 12f, Color.white, null);
                    handle.GetComponent<Image>().raycastTarget = false;
                }
                if (FindChild(sheet.transform, "TitlePawLeft") == null)
                {
                    AddPixelImage(sheet.transform, "TitlePawLeft", skin != null ? skin.LeaderboardPawTitleIcon : null,
                        -205f, 600f, 50f, 50f, Color.white, false);
                }
                if (FindChild(sheet.transform, "TitlePawRight") == null)
                {
                    AddPixelImage(sheet.transform, "TitlePawRight", skin != null ? skin.LeaderboardPawTitleIcon : null,
                        205f, 600f, 50f, 50f, Color.white, false);
                }
            }

            Place(sheet.GetComponent<RectTransform>(), 0f, -70f, 980f, 1510f);
            EnsureSizedPanel(sheet.transform, "GrabHandle", 0f, 661f, 140f, 12f, ChaosDiceUiPalette.BtnSecondary);
            PlaceNamed(sheet.transform, "TitlePawLeft", -205f, 600f, 50f, 50f);
            PlaceNamed(sheet.transform, "Title", 0f, 600f, 380f, 92f);
            PlaceNamed(sheet.transform, "TitlePawRight", 205f, 600f, 50f, 50f);
            PlaceNamed(sheet.transform, "RUN INFO CLOSE", 402f, 600f, 104f, 104f);
            EnsureSizedPanel(sheet.transform, "ContentDivider", 0f, 380f, 900f, 4f, ChaosDiceUiPalette.PanelSunken);

            var augment = FindChild(sheet.transform, "AugmentContent");
            if (augment != null)
            {
                Place(augment.GetComponent<RectTransform>(), 0f, InGameProfileContentY, 900f, InGameProfileContentHeight);
                PlaceNamed(augment.transform, "SectionTitle", -190f, 505f, 500f, 64f);
                PlaceNamed(augment.transform, "AugmentCountBadge", 330f, 505f, 178f, 62f);
                PlaceNamed(augment.transform, "Footer", 0f, -520f, 700f, 48f);
            }
            ApplyRunInfoAuthoredTabAndAugmentLayout(sheet.transform);

            var commander = FindChild(sheet.transform, "CommanderContent");
            if (commander != null)
            {
                Place(commander.GetComponent<RectTransform>(), 0f, InGameProfileContentY, 900f, InGameProfileContentHeight);
                PlaceNamed(commander.transform, "CommanderFullBody", -225f, 255f, 420f, 545f);
                PlaceNamed(commander.transform, "CommanderName", 225f, 340f, 360f, 82f);
                var style = FindChild(commander.transform, "CommanderStyle");
                if (style != null)
                {
                    Place(style.GetComponent<RectTransform>(), 225f, 250f, 380f, 64f);
                    PlaceNamed(style.transform, "Text", 0f, 0f, 350f, 52f);
                }

                var passive = FindChild(commander.transform, "PassiveBlock");
                if (passive != null)
                {
                    Place(passive.GetComponent<RectTransform>(), 0f, -60f, 850f, 218f);
                    PlaceNamed(passive.transform, "Icon", -344f, 0f, 126f, 126f);
                    PlaceNamed(passive.transform, "IconDisc", -344f, 0f, 136f, 136f);
                    PlaceNamed(passive.transform, "Title", -62f, 48f, 530f, 58f);
                    PlaceNamed(passive.transform, "Description", -45f, -37f, 600f, 86f);
                    PlaceNamed(passive.transform, "Rank", 312f, 48f, 180f, 48f);
                }

                var ultimate = FindChild(commander.transform, "UltimateBlock");
                if (ultimate != null)
                {
                    Place(ultimate.GetComponent<RectTransform>(), 0f, -335f, 850f, 302f);
                    PlaceNamed(ultimate.transform, "IconBorder", -340f, 42f, 150f, 150f);
                    PlaceNamed(ultimate.transform, "Icon", -340f, 42f, 112f, 112f);
                    PlaceNamed(ultimate.transform, "Title", -60f, 92f, 540f, 58f);
                    PlaceNamed(ultimate.transform, "Description", -44f, 29f, 605f, 66f);
                    PlaceNamed(ultimate.transform, "ProgressText", 265f, -92f, 130f, 52f);
                    PlaceNamed(ultimate.transform, "ReadyState", 265f, -92f, 170f, 64f);
                    EnsureUltimateChargeSegments(ultimate.transform);
                }
                PlaceNamed(commander.transform, "Footer", 0f, -520f, 700f, 48f);
            }

            var hands = FindChild(sheet.transform, "HandRecordContent");
            if (hands != null)
            {
                Place(hands.GetComponent<RectTransform>(), 0f, InGameProfileContentY, 900f, InGameProfileContentHeight);
                PlaceNamed(hands.transform, "SectionTitle", -200f, 505f, 400f, 64f);
                var badge = FindChild(hands.transform, "RunTotalChip");
                if (badge == null)
                {
                    badge = FindChild(hands.transform, "TotalCountBadge");
                    if (badge != null) badge.name = "RunTotalChip";
                }
                if (badge == null)
                {
                    badge = EnsureSizedPanel(hands.transform, "RunTotalChip", 320f, 505f, 180f, 52f, ChaosDiceUiPalette.BtnBuild);
                }
                Place(badge.GetComponent<RectTransform>(), 320f, 505f, 180f, 52f);
                combatHud.EnsureText(badge.transform, "Value", "총 0회", 0f, 0f, 160f, 42f, 24f,
                    ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
                for (var i = 0; i < HandRecordDisplayOrder.Length; i++)
                {
                    PlaceNamed(hands.transform, "HandRow" + i, 0f, 430f - i * HandRecordRowSpacing, 820f, 78f);
                    if (i < HandRecordDisplayOrder.Length - 1)
                    {
                        PlaceNamed(hands.transform, "HandRowDivider" + i, 0f,
                            430f - (i + 0.5f) * HandRecordRowSpacing,
                            HandRecordRowDividerWidth, HandRecordRowDividerHeight);
                    }
                }

                combatHud.EnsureText(hands.transform, "SummaryTitle", "통산 요약", -200f, -265f, 400f, 56f, 38f,
                    ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
                var summary = FindChild(hands.transform, "LifetimeSummary");
                if (summary == null)
                {
                    summary = CreatePanel("LifetimeSummary", hands.transform, Color.clear);
                }
                Place(summary.GetComponent<RectTransform>(), 0f, 0f, 900f, 1090f);
                var summaryImage = summary.GetComponent<Image>();
                if (summaryImage != null)
                {
                    summaryImage.color = Color.clear;
                    summaryImage.raycastTarget = false;
                }
                EnsureLifetimeSummaryCard(summary.transform, "LifetimeCardYacht", "YachtCard", "Yacht", "👑", -287f, "0회");
                EnsureLifetimeSummaryCard(summary.transform, "LifetimeCardHighest", "HighestCard", "Highest", "🪙", 0f, "0");
                EnsureLifetimeSummaryCard(summary.transform, "LifetimeCardTotal", "TotalCard", "Total", "🎲", 287f, "0회");
                var runWave = FindChild(hands.transform, "RunWave");
                if (runWave != null && runWave.transform.parent != hands.transform)
                {
                    runWave.transform.SetParent(hands.transform, false);
                }
                PlaceNamed(hands.transform, "RunWave", 0f, -470f, 430f, 42f);
                combatHud.EnsureText(hands.transform, "EmptyState", "아직 도박 기록이 없어요", 0f, 100f, 600f, 64f, 28f,
                    ChaosDiceUiPalette.TextDisabled, TextAlignmentOptions.Center);
                SetVisible(FindChild(hands.transform, "EmptyState"), false);
            }
        }

        private GameObject EnsureSizedPanel(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            var panel = FindChild(parent, name);
            if (panel == null)
            {
                panel = AddPixelPanel(parent, name, x, y, width, height, color, null);
            }
            else
            {
                Place(panel.GetComponent<RectTransform>(), x, y, width, height);
                var image = panel.GetComponent<Image>();
                if (image == null)
                {
                    image = panel.AddComponent<Image>();
                    image.color = color;
                }
                image.raycastTarget = false;
            }
            return panel;
        }

        private void EnsureUltimateChargeSegments(Transform ultimate)
        {
            EnsureUltimateChargeSegments(ultimate, CommanderAbilitySystem.UltimateChargeMax);
        }

        private void EnsureUltimateChargeSegments(Transform ultimate, int requestedCount)
        {
            if (ultimate == null)
            {
                return;
            }

            var progressEmptyTransform = ultimate.Find("ProgressEmpty");
            if (progressEmptyTransform == null)
            {
                var legacyTrack = ultimate.Find("ChargeTrack");
                if (legacyTrack != null)
                {
                    legacyTrack.name = "ProgressEmpty";
                    progressEmptyTransform = legacyTrack;
                }
            }
            if (progressEmptyTransform == null)
            {
                progressEmptyTransform = AddPixelPanel(ultimate, "ProgressEmpty", -55f, -92f, 504f, 48f,
                    Color.white, null).transform;
            }
            progressEmptyTransform.gameObject.SetActive(true);
            Place(progressEmptyTransform.GetComponent<RectTransform>(), -55f, -92f, 504f, 48f);
            var progressEmptyImage = progressEmptyTransform.GetComponent<Image>();
            if (progressEmptyImage != null) progressEmptyImage.raycastTarget = false;

            RemoveLayoutObject(FindChild(ultimate, "ProgressFull"));
            var duplicateTrack = ultimate.Find("ChargeTrack");
            if (duplicateTrack != null) RemoveLayoutObject(duplicateTrack.gameObject);

            var count = Mathf.Max(1, requestedCount);
            var gap = 8f;
            var width = (504f - gap * (count - 1)) / count;
            const string segmentPrefix = "UltSegment_";
            for (var childIndex = ultimate.childCount - 1; childIndex >= 0; childIndex--)
            {
                var child = ultimate.GetChild(childIndex);
                if (!child.name.StartsWith(segmentPrefix)) continue;
                int segmentIndex;
                if (!int.TryParse(child.name.Substring(segmentPrefix.Length), out segmentIndex) || segmentIndex >= count)
                {
                    RemoveLayoutObject(child.gameObject);
                }
            }

            for (var i = 0; i < count; i++)
            {
                var segmentName = segmentPrefix + i;
                var segmentTransform = ultimate.Find(segmentName);
                var segment = segmentTransform != null
                    ? segmentTransform.gameObject
                    : AddPixelPanel(ultimate, segmentName, 0f, -92f, width, 48f, Color.white, null);
                var x = -55f - 252f + width * 0.5f + i * (width + gap);
                Place(segment.GetComponent<RectTransform>(), x, -92f, width, 48f);
                var image = segment.GetComponent<Image>();
                if (image != null) image.raycastTarget = false;
                segment.SetActive(false);
            }
        }

        private static void RemoveLayoutObject(GameObject target)
        {
            if (target == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(target);
            else UnityEngine.Object.DestroyImmediate(target);
        }

        private void EnsureLifetimeSummaryCard(
            Transform summary,
            string cardName,
            string legacyCardName,
            string valueName,
            string icon,
            float x,
            string initialValue)
        {
            var existingValue = FindChild(summary, valueName);
            var card = FindChild(summary, cardName);
            if (card == null)
            {
                card = FindChild(summary, legacyCardName);
                if (card != null) card.name = cardName;
            }
            if (card == null)
            {
                card = AddPixelPanel(summary, cardName, x, -360f, 276f, 150f, ChaosDiceUiPalette.PanelSunken,
                    skin != null ? skin.InGameProfilePassivePanel : null);
            }
            Place(card.GetComponent<RectTransform>(), x, -360f, 276f, 150f);

            var header = FindChild(card.transform, "Header");
            if (header == null)
            {
                header = AddPixelPanel(card.transform, "Header", 0f, 53f, 276f, 44f, ChaosDiceUiPalette.PanelBrownDeep, null);
                AddPixelText(header.transform, "Icon", icon, -100f, 0f, 40f, 40f, 22f,
                    ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
            }
            Place(header.GetComponent<RectTransform>(), 0f, 53f, 276f, 44f);
            PlaceNamed(header.transform, "Icon", -100f, 0f, 40f, 40f);

            if (existingValue != null)
            {
                existingValue.transform.SetParent(card.transform, false);
                Place(existingValue.GetComponent<RectTransform>(), 0f, -22f, 240f, 62f);
            }
            else if (FindChild(card.transform, valueName) == null)
            {
                AddPixelText(card.transform, valueName, initialValue, 0f, -22f, 240f, 62f, 56f,
                    ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            }
            PlaceNamed(card.transform, valueName, 0f, -22f, 240f, 62f);
        }

        private void ApplyRunInfoAuthoredTabAndAugmentLayout(Transform sheet)
        {
            var tabNames = new[] { "RUN INFO AUGMENT", "RUN INFO COMMANDER", "RUN INFO HANDS" };
            var tabX = new[] { -302f, 0f, 302f };
            for (var i = 0; i < tabNames.Length; i++)
            {
                var tab = FindChild(sheet, tabNames[i]);
                if (tab == null) continue;
                ApplyInGameProfileTabGeometry(tab, tabNames[i], i == inGameProfileTab, tabX[i]);
            }

            var augment = FindChild(sheet, "AugmentContent");
            if (augment == null) return;

            var slotCount = WaveSystem.RuleDraftWaves.Count;
            var slotSpacing = GetInGameProfileAugmentSlotSpacing(slotCount);
            for (var i = 0; i < slotCount; i++)
            {
                var slot = FindChild(augment.transform, "AugmentSlot" + i);
                if (slot == null) continue;
                Place(slot.GetComponent<RectTransform>(), 0f,
                    InGameProfileAugmentSlotTopY - i * slotSpacing, 850f, InGameProfileAugmentSlotHeight);
                PlaceNamed(slot.transform, "Icon", -315f, 0f, 132f, 132f);
                PlaceNamed(slot.transform, "Plus", -350f, 0f, 120f, 120f);
                PlaceNamed(slot.transform, "Name", -17f, 49f, 430f, 56f);
                PlaceNamed(slot.transform, "Description", 16.5f, -36f, 497f, 74f);
            }
        }

        private void ApplyInGameProfileTabGeometry(GameObject buttonRoot, string name, bool selected, float x)
        {
            var tabRect = buttonRoot != null ? buttonRoot.GetComponent<RectTransform>() : null;
            if (tabRect == null) return;

            Place(tabRect, x,
                selected ? InGameProfileSelectedTabY : InGameProfileInactiveTabY,
                InGameProfileTabWidth,
                selected ? InGameProfileSelectedTabHeight : InGameProfileInactiveTabHeight);
            PlaceNamed(buttonRoot.transform, "Label", 0f,
                selected ? InGameProfileSelectedLabelY : InGameProfileInactiveLabelY,
                240f,
                selected ? InGameProfileSelectedLabelHeight : InGameProfileInactiveLabelHeight);

            var selectedCheck = EnsureInGameProfileSelectedCheck(buttonRoot, name);
            if (selectedCheck != null)
            {
                Place(selectedCheck.GetComponent<RectTransform>(),
                    x + InGameProfileSelectedCheckXOffset, InGameProfileSelectedCheckY,
                    InGameProfileSelectedCheckWidth, InGameProfileSelectedCheckHeight);
            }

            var pointer = FindChild(buttonRoot.transform.parent, GetInGameProfileSelectedPointerName(name));
            if (pointer != null)
            {
                Place(pointer.GetComponent<RectTransform>(), x, InGameProfileSelectedPointerY, 40f, 24f);
            }
        }

        private static float GetInGameProfileAugmentSlotSpacing(int slotCount)
        {
            return slotCount > 1
                ? (InGameProfileAugmentSlotTopY - InGameProfileAugmentSlotBottomY) / (slotCount - 1)
                : 0f;
        }

        private void OpenInGameProfileOverlay()
        {
            if (manager == null || (manager.State != GameState.PrepPhase && manager.State != GameState.WaveCombat))
            {
                return;
            }

            if (diceOverlayPanel != null && diceOverlayPanel.activeSelf || rulePanel != null && rulePanel.activeSelf)
            {
                return;
            }

            EnsureInGameProfileOverlay();
            inGameProfileTab = 0;
            RefreshInGameProfileOverlayData();
            SetInGameProfileTab(0);
            SetVisible(inGameProfileOverlayPanel, true);
        }

        private void CloseInGameProfileOverlay()
        {
            SetVisible(inGameProfileOverlayPanel, false);
        }

        private void SetInGameProfileTab(int tab)
        {
            if (combatHud == null)
            {
                InitializeCombatHud();
            }

            inGameProfileTab = Mathf.Clamp(tab, 0, 2);
            if (inGameProfileOverlayPanel == null) return;
            SetVisible(FindChild(inGameProfileOverlayPanel.transform, "AugmentContent"), inGameProfileTab == 0);
            SetVisible(FindChild(inGameProfileOverlayPanel.transform, "CommanderContent"), inGameProfileTab == 1);
            SetVisible(FindChild(inGameProfileOverlayPanel.transform, "HandRecordContent"), inGameProfileTab == 2);
            RefreshInGameProfileTabButton("RUN INFO AUGMENT", 0);
            RefreshInGameProfileTabButton("RUN INFO COMMANDER", 1);
            RefreshInGameProfileTabButton("RUN INFO HANDS", 2);
            RefreshInGameProfileOverlayData();
        }

        private void RefreshInGameProfileTabButton(string name, int tab)
        {
            var buttonRoot = FindChild(inGameProfileOverlayPanel.transform, name);
            if (buttonRoot == null) return;
            var selected = inGameProfileTab == tab;
            var x = tab == 0 ? -302f : tab == 1 ? 0f : 302f;
            ApplyInGameProfileTabGeometry(buttonRoot, name, selected, x);
            var image = buttonRoot.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = selected
                    ? (skin != null ? skin.InGameProfileTabSelected : null)
                    : (skin != null ? skin.InGameProfileTabInactive : null);
                image.color = selected
                    ? Color.white
                    : new Color(0.9411765f, 0.89411765f, 0.84705883f, 1f);
            }

            SetVisible(FindChild(buttonRoot.transform.parent, GetInGameProfileSelectedCheckName(name)), selected);
            SetVisible(FindChild(inGameProfileOverlayPanel.transform, GetInGameProfileSelectedPointerName(name)), selected);
        }

        private static string GetInGameProfileSelectedCheckName(string tabName)
        {
            return tabName + " SelectedUnderline";
        }

        private static string GetInGameProfileSelectedPointerName(string tabName)
        {
            return tabName + " SelectedPointer";
        }

        private GameObject EnsureInGameProfileSelectedCheck(GameObject buttonRoot, string tabName)
        {
            if (buttonRoot == null || buttonRoot.transform.parent == null)
            {
                return null;
            }

            var sheet = buttonRoot.transform.parent;
            var checkName = GetInGameProfileSelectedCheckName(tabName);
            var selectedCheck = FindChild(sheet, checkName);
            if (selectedCheck == null)
            {
                selectedCheck = FindChild(sheet, tabName + " SelectedCheck");
                if (selectedCheck != null) selectedCheck.name = checkName;
            }

            if (selectedCheck == null)
            {
                selectedCheck = FindChild(buttonRoot.transform, "SelectedCheck");
                if (selectedCheck != null)
                {
                    selectedCheck.name = checkName;
                    selectedCheck.transform.SetParent(sheet, false);
                }
            }
            if (selectedCheck == null)
            {
                selectedCheck = AddPixelPanel(sheet, checkName, buttonRoot.GetComponent<RectTransform>().anchoredPosition.x,
                    InGameProfileSelectedCheckY, InGameProfileSelectedCheckWidth, InGameProfileSelectedCheckHeight,
                    ChaosDiceUiPalette.Ink, null);
            }

            var tabRect = buttonRoot.GetComponent<RectTransform>();
            var checkRect = selectedCheck.GetComponent<RectTransform>();
            if (tabRect != null && checkRect != null)
            {
                Place(checkRect, tabRect.anchoredPosition.x + InGameProfileSelectedCheckXOffset, InGameProfileSelectedCheckY,
                    InGameProfileSelectedCheckWidth, InGameProfileSelectedCheckHeight);
            }

            var image = selectedCheck.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = null;
                image.raycastTarget = false;
            }

            var pointerName = GetInGameProfileSelectedPointerName(tabName);
            var pointer = combatHud.EnsureText(sheet, pointerName, "▼", tabRect != null ? tabRect.anchoredPosition.x : 0f,
                InGameProfileSelectedPointerY, 40f, 24f, 24f, ChaosDiceUiPalette.Ink, TextAlignmentOptions.Center);
            pointer.raycastTarget = false;
            selectedCheck.transform.SetAsLastSibling();
            pointer.transform.SetAsLastSibling();
            return selectedCheck;
        }

        private void RefreshInGameProfileOverlay()
        {
            if (inGameProfileOverlayPanel == null || manager == null) return;
            var allowed = manager.State == GameState.PrepPhase || manager.State == GameState.WaveCombat;
            var blocked = diceOverlayPanel != null && diceOverlayPanel.activeSelf || rulePanel != null && rulePanel.activeSelf;
            if (!allowed || blocked)
            {
                SetVisible(inGameProfileOverlayPanel, false);
                return;
            }

            if (inGameProfileOverlayPanel.activeSelf)
            {
                var dim = FindChild(inGameProfileOverlayPanel.transform, "RUN INFO DIM");
                var image = dim != null ? dim.GetComponent<Image>() : null;
                if (image != null) image.color = new Color(0.01f, 0.01f, 0.02f, 0.55f);
                RefreshInGameProfileOverlayData();
            }
        }

        private void RefreshInGameProfileOverlayData()
        {
            if (inGameProfileOverlayPanel == null || manager == null) return;
            RefreshInGameAugments();
            RefreshInGameCommanderInfo();
            RefreshInGameHandRecords();
        }

        private void RefreshInGameAugments()
        {
            var root = FindChild(inGameProfileOverlayPanel.transform, "AugmentContent");
            if (root == null) return;
            var rules = manager.Rules != null ? manager.Rules.ActiveRules : null;
            var slotCount = WaveSystem.RuleDraftWaves.Count;
            var count = rules != null ? Mathf.Min(rules.Count, slotCount) : 0;
            SetChildLabelText(root.transform, "AugmentCountBadge", count + "/" + slotCount);
            for (var i = 0; i < slotCount; i++)
            {
                var slot = FindChild(root.transform, "AugmentSlot" + i);
                if (slot == null) continue;
                var filled = i < count;
                var rule = filled ? rules[i] : null;
                var wave = WaveSystem.RuleDraftWaves[i];
                var wavesLeft = Mathf.Max(0, wave - manager.CurrentWave);
                var isNext = !filled && i == count && wavesLeft > 0;

                SetVisible(FindChild(slot.transform, "Plus"), !filled);
                SetVisible(FindChild(slot.transform, "Icon"), filled);
                SetVisible(FindChild(slot.transform, "Description"), filled);
                SetVisible(FindChild(slot.transform, "RarityChip"), filled);
                SetVisible(FindChild(slot.transform, "BranchChip"), filled);
                SetVisible(FindChild(slot.transform, "NextWaveChip"), isNext);

                if (filled)
                {
                    SetChildImageSprite(slot.transform, "Icon", AugmentFamilySprite(rule.IconId));
                    SetChildLabelText(slot.transform, "Name", rule.RuleName);
                    SetChildLabelText(slot.transform, "Description", rule.Description);
                    SetChildLabelText(slot.transform, "RarityChip", GetRuleTierName(rule.Tier));
                    SetChildLabelText(slot.transform, "BranchChip", GetRuleSynergyTagDisplayName(rule.SynergyTag));
                }
                else
                {
                    SetChildLabelText(slot.transform, "Name", "W" + wave + "에 획득");
                    SetChildLabelText(slot.transform, "Description", string.Empty);
                    if (isNext) SetChildLabelText(slot.transform, "NextWaveChip", wavesLeft + "웨이브 후");
                }
            }
        }

        private void RefreshInGameCommanderInfo()
        {
            var root = FindChild(inGameProfileOverlayPanel.transform, "CommanderContent");
            if (root == null) return;
            var commander = manager.SelectedCommander;
            if (commander == null)
            {
                var profiles = GetCommanderProfiles();
                commander = profiles[Mathf.Clamp(selectedCommanderIndex, 0, profiles.Length - 1)];
            }
            SetChildImageSprite(root.transform, "CommanderFullBody", skin != null ? skin.GetCommanderFullBodySprite(commander) : null);
            SetChildLabelText(root.transform, "CommanderName", commander.DisplayName);
            SetChildLabelText(root.transform, "CommanderStyle", GetCommanderStyle(commander));
            var passive = FindChild(root.transform, "PassiveBlock");
            var ultimate = FindChild(root.transform, "UltimateBlock");
            if (passive != null)
            {
                SetChildLabelText(passive.transform, "Title", "패시브 · " + GetCommanderAbilityNameV2(commander, false));
                SetChildLabelText(passive.transform, "Description", GetCommanderAbilityDescriptionV2(commander, false));
                SetChildLabelText(passive.transform, "Rank", "강화 " + GetCommanderTrackRankV2(commander, false) + "/" + (MetaConstants.MAX_RANK * 3));
            }
            if (ultimate != null)
            {
                SetChildLabelText(ultimate.transform, "Title", "궁극기 · " + GetCommanderAbilityNameV2(commander, true));
                SetChildLabelText(ultimate.transform, "Description", GetCommanderAbilityDescriptionV2(commander, true));

                var charge = manager.CommanderAbility != null ? manager.CommanderAbility.UltimateCharge : 0;
                var max = manager.CommanderAbility != null ? manager.CommanderAbility.UltimateChargeNeeded : CommanderAbilitySystem.UltimateChargeMax;
                for (var i = 0; i < max; i++)
                {
                    SetVisible(FindChild(ultimate.transform, "UltSegment_" + i), i < charge);
                }

                var ready = FindChild(ultimate.transform, "ReadyState");
                var progressText = FindChild(ultimate.transform, "ProgressText");
                var isReady = max > 0 && charge >= max;
                SetVisible(progressText, !isReady);
                SetVisible(ready, isReady);
                if (!isReady) SetChildLabelText(ultimate.transform, "ProgressText", charge + "/" + max);
                if (ready != null)
                {
                    if (isReady)
                    {
                        var image = ready.GetComponent<Image>();
                        if (image != null)
                        {
                            image.sprite = skin != null ? skin.InGameProfileReadyButton : null;
                            image.color = ChaosDiceUiPalette.UltReady;
                        }
                        SetTextColor(ready.transform, "Text", ChaosDiceUiPalette.TextBody);
                    }
                    SetChildLabelText(ready.transform, "Text", "READY");
                }
            }
        }

        private void RefreshInGameHandRecords()
        {
            var root = FindChild(inGameProfileOverlayPanel.transform, "HandRecordContent");
            if (root == null || manager.PlayRecord == null) return;
            var counts = manager.PlayRecord.GetRunHandCounts();
            var maxCount = 1;
            var totalCount = 0;
            for (var i = 0; i < counts.Count; i++)
            {
                maxCount = Mathf.Max(maxCount, counts[i]);
                totalCount += counts[i];
            }

            SetChildLabelText(root.transform, "RunTotalChip", "총 " + totalCount.ToString("N0") + "회");
            var hasRecords = totalCount > 0;
            for (var i = 0; i < HandRecordDisplayOrder.Length; i++)
            {
                var rank = HandRecordDisplayOrder[i];
                var row = FindChild(root.transform, "HandRow" + i);
                SetVisible(row, hasRecords);
                if (i < HandRecordDisplayOrder.Length - 1)
                {
                    SetVisible(FindChild(root.transform, "HandRowDivider" + i), hasRecords);
                }
                if (row == null) continue;
                var rankIndex = (int)rank;
                var value = rankIndex < counts.Count ? counts[rankIndex] : 0;
                SetChildLabelText(row.transform, "Name", HandRankDisplayName(rankIndex));
                SetChildLabelText(row.transform, "Count", value + "회");
                var bar = FindChild(row.transform, "BarFill");
                var image = bar != null ? bar.GetComponent<Image>() : null;
                if (image != null)
                {
                    image.color = CombatHud.HandBarColor(rank);
                    bar.SetActive(value > 0);
                    if (value > 0)
                    {
                        var ratio = Mathf.Clamp01((float)value / maxCount);
                        var width = Mathf.Lerp(HandRecordBarMinWidth, HandRecordBarMaxWidth, ratio);
                        var barRect = bar.GetComponent<RectTransform>();
                        barRect.pivot = new Vector2(0f, 0.5f);
                        barRect.anchoredPosition = new Vector2(HandRecordBarLeftX, 0f);
                        barRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                        barRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, HandRecordBarHeight);
                    }
                }
            }

            var record = manager.PlayRecord.GetPlayRecord();
            var summary = FindChild(root.transform, "LifetimeSummary");
            SetVisible(FindChild(root.transform, "SummaryTitle"), hasRecords);
            SetVisible(summary, hasRecords);
            SetVisible(FindChild(root.transform, "RunTotalChip"), hasRecords);
            SetVisible(FindChild(root.transform, "EmptyState"), !hasRecords);
            if (summary != null)
            {
                SetChildLabelText(summary.transform, "Yacht", record.YachtCount.ToString("N0") + "회");
                SetChildLabelText(summary.transform, "Highest", record.HighestPayout.ToString("N0"));
                SetChildLabelText(summary.transform, "Total", record.TotalGambles.ToString("N0") + "회");
                SetChildLabelText(summary.transform, "RunWave", "현재 런 · 웨이브 " + manager.CurrentWave);
            }
        }

        private Sprite HandRecordIcon(HandRank rank)
        {
            if (skin == null) return null;
            if (rank == HandRank.Yacht) return skin.RuleTierIconGold;
            if (rank == HandRank.FourKind || rank == HandRank.Straight || rank == HandRank.FullHouse)
            {
                return skin.RuleTierIconPlatinum;
            }

            if (rank == HandRank.None) return skin.PauseRestartIcon;
            var index = Mathf.Clamp((int)rank - 1, 0, skin.DiceWhite != null ? skin.DiceWhite.Length - 1 : 0);
            return skin.DiceWhite != null && skin.DiceWhite.Length > 0 ? skin.DiceWhite[index] : skin.IconDiceStart;
        }

        private static string HandRankDisplayName(int index)
        {
            switch ((HandRank)Mathf.Clamp(index, 0, RunHandLog.RankCount - 1))
            {
                case HandRank.OnePair: return "원페어";
                case HandRank.TwoPair: return "투페어";
                case HandRank.Triple: return "트리플";
                case HandRank.Straight: return "스트레이트";
                case HandRank.FullHouse: return "풀하우스";
                case HandRank.FourKind: return "포카인드";
                case HandRank.Yacht: return "야추";
                default: return "꽝";
            }
        }



        /// <summary>GDD F2 표시 순서. 행 위치와 HandRank 인덱스를 분리한다.</summary>
        private static readonly HandRank[] HandRecordDisplayOrder =
        {
            HandRank.Yacht,
            HandRank.FourKind,
            HandRank.Straight,
            HandRank.FullHouse,
            HandRank.Triple,
            HandRank.TwoPair,
            HandRank.OnePair,
            HandRank.None
        };

        private RectTransform inGameProfileReadyRect;

        /// <summary>씬 베이크본과 런타임 생성본에 동일한 런 정보 비주얼을 멱등 적용한다.</summary>
        private RectTransform RetrofitRunInfoVisuals()
        {
            if (inGameProfileOverlayPanel == null)
            {
                return null;
            }

            ApplyRunInfoLayoutV2();
            var root = inGameProfileOverlayPanel.transform;
            CombatHud.SetImageFallback(root, "RunInfoSheet", ChaosDiceUiPalette.PanelCream);
            CombatHud.SetImageColor(root, "GrabHandle", ChaosDiceUiPalette.BtnSecondary);
            CombatHud.SetImageColor(root, "ContentDivider", ChaosDiceUiPalette.PanelSunken);

            var close = FindChild(root, "RUN INFO CLOSE");
            if (close != null)
            {
                CombatHud.SetInvisibleGraphic(close);
                combatHud.EnsureText(close.transform, "Glyph", "×", 0f, 0f, 72f, 72f, 48f,
                    ChaosDiceUiPalette.Ink, TextAlignmentOptions.Center);
                CombatHud.SetButtonTransitionNone(close);
            }

            var tabNames = new[] { "RUN INFO AUGMENT", "RUN INFO COMMANDER", "RUN INFO HANDS" };
            for (var i = 0; i < tabNames.Length; i++)
            {
                var tab = FindChild(root, tabNames[i]);
                if (tab == null) continue;
                var image = tab.GetComponent<Image>();
                if (image != null)
                {
                    image.color = i == inGameProfileTab
                        ? Color.white
                        : new Color(0.9411765f, 0.89411765f, 0.84705883f, 1f);
                }
                CombatHud.SetFirstLabelColor(tab, ChaosDiceUiPalette.TextBody);
                CombatHud.SetButtonTransitionNone(tab);
                CombatHud.SetImageColor(root, GetInGameProfileSelectedCheckName(tabNames[i]), ChaosDiceUiPalette.Ink);
                SetTextColor(root, GetInGameProfileSelectedPointerName(tabNames[i]), ChaosDiceUiPalette.Ink);
            }

            RetrofitAugmentVisuals(root);
            RetrofitCommanderVisuals(root);
            RetrofitHandRecordVisuals(root);
            return inGameProfileReadyRect;
        }

        private void RetrofitAugmentVisuals(Transform overlayRoot)
        {
            var root = FindChild(overlayRoot, "AugmentContent");
            if (root == null) return;

            CombatHud.SetImageColor(root.transform, "AugmentCountBadge", ChaosDiceUiPalette.BtnBuild);
            SetTextColor(root.transform, "AugmentCountBadge", ChaosDiceUiPalette.TextOnDark);
            SetTextColor(root.transform, "Footer", ChaosDiceUiPalette.TextSecondary);

            for (var i = 0; i < WaveSystem.RuleDraftWaves.Count; i++)
            {
                var slot = FindChild(root.transform, "AugmentSlot" + i);
                if (slot == null) continue;
                CombatHud.SetImageFallback(slot, ChaosDiceUiPalette.PanelSunken);
                SetTextColor(slot.transform, "Plus", ChaosDiceUiPalette.TextDisabled);
                combatHud.EnsureAugmentChip(slot.transform, "RarityChip", 176f, 52f, 112f,
                    ChaosDiceUiPalette.RaritySilver, "실버");
                combatHud.EnsureAugmentChip(slot.transform, "BranchChip", 316f, 52f, 132f,
                    ChaosDiceUiPalette.BtnBuild, "광역");
                combatHud.EnsureAugmentChip(slot.transform, "NextWaveChip", 280f, -52f, 190f,
                    ChaosDiceUiPalette.HighlightSelect, "다음 슬롯");
            }
        }

        private void RetrofitCommanderVisuals(Transform overlayRoot)
        {
            var root = FindChild(overlayRoot, "CommanderContent");
            if (root == null) return;

            var style = FindChild(root.transform, "CommanderStyle");
            if (style != null)
            {
                var styleImage = CombatHud.GetOrAddComponent<Image>(style);
                styleImage.color = ChaosDiceUiPalette.BtnPrimaryCta;
                styleImage.raycastTarget = false;
                CombatHud.SetFirstLabelColor(style, ChaosDiceUiPalette.TextBody);
            }

            var passive = FindChild(root.transform, "PassiveBlock");
            if (passive != null)
            {
                CombatHud.SetImageFallback(passive, ChaosDiceUiPalette.PanelSunken);
                var icon = FindChild(passive.transform, "Icon");
                var disc = FindChild(passive.transform, "IconDisc");
                if (disc == null)
                {
                    disc = AddPixelPanel(passive.transform, "IconDisc", -344f, 0f, 136f, 136f,
                        ChaosDiceUiPalette.PanelBrownDeep, null);
                    if (icon != null) disc.transform.SetSiblingIndex(icon.transform.GetSiblingIndex());
                }
                CombatHud.SetImageColor(passive.transform, "IconDisc", ChaosDiceUiPalette.PanelBrownDeep);
                CombatHud.SetImageColor(passive.transform, "Icon", ChaosDiceUiPalette.CreamLight);
                SetTextColor(passive.transform, "Description", ChaosDiceUiPalette.TextSecondary);
                SetTextColor(passive.transform, "Rank", ChaosDiceUiPalette.TextSecondary);
            }

            var ultimate = FindChild(root.transform, "UltimateBlock");
            if (ultimate != null)
            {
                CombatHud.SetImageFallback(ultimate, ChaosDiceUiPalette.PanelSunken);
                SetTextColor(ultimate.transform, "Description", ChaosDiceUiPalette.TextSecondary);

                CombatHud.SetImageColor(ultimate.transform, "ProgressEmpty", ChaosDiceUiPalette.BgWallSlot);
                for (var i = 0; i < CommanderAbilitySystem.UltimateChargeMax; i++)
                {
                    CombatHud.SetImageColor(ultimate.transform, "UltSegment_" + i, ChaosDiceUiPalette.UltGaugeFill);
                }

                var ready = FindChild(ultimate.transform, "ReadyState");
                if (ready != null)
                {
                    CombatHud.SetImageColor(ready, ChaosDiceUiPalette.UltReady);
                    SetTextColor(ready.transform, "Text", ChaosDiceUiPalette.TextBody);
                    inGameProfileReadyRect = ready.GetComponent<RectTransform>();
                    var outline = CombatHud.GetOrAddComponent<Outline>(ready);
                    CombatHud.ConfigureOutline(outline, ChaosDiceUiPalette.UltReady, 8f);
                    if (!Application.isPlaying || manager == null || manager.CommanderAbility == null)
                    {
                        ready.SetActive(false);
                    }
                }
            }

            SetTextColor(root.transform, "Footer", ChaosDiceUiPalette.TextSecondary);
        }

        private void RetrofitHandRecordVisuals(Transform overlayRoot)
        {
            var root = FindChild(overlayRoot, "HandRecordContent");
            if (root == null) return;

            CombatHud.SetImageColor(root.transform, "RunTotalChip", ChaosDiceUiPalette.BtnBuild);
            SetTextColor(root.transform, "RunTotalChip", ChaosDiceUiPalette.TextOnDark);
            for (var position = 0; position < HandRecordDisplayOrder.Length; position++)
            {
                var rank = HandRecordDisplayOrder[position];
                var row = FindChild(root.transform, "HandRow" + position);
                if (row == null) continue;
                SetChildLabelText(row.transform, "Name", HandRankDisplayName((int)rank));
                var icon = FindChild(row.transform, "Icon");
                if (icon != null)
                {
                    var image = icon.GetComponent<Image>();
                    if (image != null)
                    {
                        image.sprite = HandRecordIcon(rank);
                        image.color = ChaosDiceUiPalette.Ink;
                    }
                }
                CombatHud.SetImageFallback(row.transform, "BarBack", ChaosDiceUiPalette.BgWallSlot);
                CombatHud.SetImageColor(row.transform, "BarFill", CombatHud.HandBarColor(rank));
                if (position < HandRecordDisplayOrder.Length - 1)
                {
                    CombatHud.SetImageColor(root.transform, "HandRowDivider" + position, ChaosDiceUiPalette.PanelSunken);
                    CombatHud.SetRectHeight(root.transform, "HandRowDivider" + position, HandRecordRowDividerHeight);
                }
            }

            var summary = FindChild(root.transform, "LifetimeSummary");
            if (summary != null)
            {
                foreach (var cardName in new[] { "LifetimeCardYacht", "LifetimeCardHighest", "LifetimeCardTotal" })
                {
                    var card = FindChild(summary.transform, cardName);
                    CombatHud.SetImageFallback(card, ChaosDiceUiPalette.PanelSunken);
                    CombatHud.SetImageColor(card != null ? card.transform : null, "Header", ChaosDiceUiPalette.PanelBrownDeep);
                    SetTextColor(card != null ? card.transform : null, "Icon", ChaosDiceUiPalette.TextOnDark);
                }
                SetTextColor(summary.transform, "Yacht", ChaosDiceUiPalette.TextBody);
                SetTextColor(summary.transform, "Highest", ChaosDiceUiPalette.TextBody);
                SetTextColor(summary.transform, "Total", ChaosDiceUiPalette.TextBody);
                SetTextColor(summary.transform, "RunWave", ChaosDiceUiPalette.TextSecondary);
            }
            SetTextColor(root.transform, "EmptyState", ChaosDiceUiPalette.TextDisabled);
        }


    }
}
