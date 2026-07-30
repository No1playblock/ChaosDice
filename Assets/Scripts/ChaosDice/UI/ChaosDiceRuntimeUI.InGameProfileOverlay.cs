using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
        private const float InGameProfileSelectedCheckHeight = 40f;
        private const float InGameProfileSelectedCheckYOffset = -53f;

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

            if (inGameProfileOverlayPanel == null)
            {
                var root = FindChild(canvas.transform, "Root");
                inGameProfileOverlayPanel = CreateInGameProfileOverlay(root != null ? root.transform : canvas.transform);
                SetVisible(inGameProfileOverlayPanel, false);
            }

            ApplyInGameProfileTypography();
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

            var dim = AddPixelPanel(overlay.transform, "RUN INFO DIM", 0, 0, 1080, 1920, new Color(0.01f, 0.01f, 0.02f, 0.68f), null);
            Stretch(dim.GetComponent<RectTransform>());
            var dimButton = dim.AddComponent<Button>();
            dimButton.targetGraphic = dim.GetComponent<Image>();
            SetUiCommand(dim, UiCommand.CloseInGameProfile);
            dimButton.onClick.AddListener(CloseInGameProfileOverlay);

            var sheet = AddPixelPanel(overlay.transform, "RunInfoSheet", 0, -70, 980, 1510, new Color(1f, 0.95f, 0.82f, 1f), skin != null ? skin.InGameProfileRunPanel : null);
            AddPixelImage(sheet.transform, "TitlePawLeft", skin != null ? skin.LeaderboardPawTitleIcon : null, -205, 650, 50, 50, new Color(0.76f, 0.55f, 0.26f), true);
            AddPixelText(sheet.transform, "Title", "내 런", 0, 650, 380, 92, 62, InkText(), TextAlignmentOptions.Center);
            AddPixelImage(sheet.transform, "TitlePawRight", skin != null ? skin.LeaderboardPawTitleIcon : null, 205, 650, 50, 50, new Color(0.76f, 0.55f, 0.26f), true);

            var close = AddPixelPanel(sheet.transform, "RUN INFO CLOSE", 402, 650, 104, 104, OrangeButton(), skin != null ? skin.InGameProfileCloseButton : null);
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();
            SetUiCommand(close, UiCommand.CloseInGameProfile);
            closeButton.onClick.AddListener(CloseInGameProfileOverlay);

            AddInGameProfileTabButton(sheet.transform, "RUN INFO AUGMENT", "증강", -302);
            AddInGameProfileTabButton(sheet.transform, "RUN INFO COMMANDER", "커맨더", 0);
            AddInGameProfileTabButton(sheet.transform, "RUN INFO HANDS", "족보 기록", 302);

            var augment = CreatePanel("AugmentContent", sheet.transform, new Color(0f, 0f, 0f, 0f));
            Place(augment.GetComponent<RectTransform>(), 0, -72, 900, 1080);
            BuildInGameAugmentContent(augment.transform);

            var commander = CreatePanel("CommanderContent", sheet.transform, new Color(0f, 0f, 0f, 0f));
            Place(commander.GetComponent<RectTransform>(), 0, -72, 900, 1080);
            BuildInGameCommanderContent(commander.transform);

            var hands = CreatePanel("HandRecordContent", sheet.transform, new Color(0f, 0f, 0f, 0f));
            Place(hands.GetComponent<RectTransform>(), 0, -72, 900, 1080);
            BuildInGameHandRecordContent(hands.transform);

            return overlay;
        }

        private void AddInGameProfileTabButton(Transform parent, string name, string label, float x)
        {
            var tab = AddPixelPanel(parent, name, x, 530, 292, 124, new Color(0.24f, 0.14f, 0.06f, 1f), skin != null ? skin.InGameProfileTabInactive : null);
            var button = tab.AddComponent<Button>();
            button.targetGraphic = tab.GetComponent<Image>();
            SetUiCommand(tab, UiCommand.ProfileTab, name == "RUN INFO COMMANDER" ? 1 : name == "RUN INFO HANDS" ? 2 : 0);
            if (name == "RUN INFO AUGMENT") button.onClick.AddListener(() => SetInGameProfileTab(0));
            else if (name == "RUN INFO COMMANDER") button.onClick.AddListener(() => SetInGameProfileTab(1));
            else button.onClick.AddListener(() => SetInGameProfileTab(2));
            AddPixelText(tab.transform, "Label", label, 0, 3, 240, 62, 39, CreamText(), TextAlignmentOptions.Center);
            AddPixelImage(parent, GetInGameProfileSelectedCheckName(name), skin != null ? skin.InGameProfileSelectedTabCheck : null,
                x, 530f + InGameProfileSelectedCheckYOffset, InGameProfileTabWidth, InGameProfileSelectedCheckHeight, Color.white, false);
        }

        private void BuildInGameAugmentContent(Transform parent)
        {
            AddPixelText(parent, "SectionTitle", "내 증강", -190, 444, 500, 64, 40, InkText(), TextAlignmentOptions.Left);
            var badge = AddPixelPanel(parent, "AugmentCountBadge", 330, 444, 178, 62, new Color(0.23f, 0.12f, 0.04f, 0.98f), skin != null ? skin.InGameHudScorePanel : null);
            AddPixelText(badge.transform, "Value", "0/4", 0, 0, 150, 48, 32, new Color(1f, 0.87f, 0.34f), TextAlignmentOptions.Center);
            for (var i = 0; i < 4; i++)
            {
                var slot = AddPixelPanel(parent, "AugmentSlot" + i, 0, 300 - i * 225, 850, 196, new Color(1f, 0.94f, 0.80f, 1f), skin != null ? skin.InGameProfilePassivePanel : null);
                AddPixelImage(slot.transform, "Icon", skin != null ? skin.RuleTierIconSilver : null, -350, 0, 132, 132, Color.white, true);
                AddPixelText(slot.transform, "Plus", "+", -350, 0, 120, 120, 64, new Color(0.78f, 0.52f, 0.16f), TextAlignmentOptions.Center);
                AddPixelText(slot.transform, "Name", "W1에 획득", -145, 48, 430, 56, 36, InkText(), TextAlignmentOptions.Left);
                AddPixelText(slot.transform, "Meta", "미획득", 258, 49, 230, 48, 25, new Color(0.58f, 0.35f, 0.12f), TextAlignmentOptions.Center);
                AddPixelText(slot.transform, "Description", string.Empty, -40, -36, 610, 74, 27, InkText(), TextAlignmentOptions.Left);
            }
            AddPixelText(parent, "Footer", "읽기 전용 - 증강은 드래프트에서 획득", 0, -545, 700, 48, 26, new Color(0.53f, 0.35f, 0.16f), TextAlignmentOptions.Center);
        }

        private void BuildInGameCommanderContent(Transform parent)
        {
            AddPixelImage(parent, "CommanderFullBody", null, -225, 235, 420, 545, Color.white, true);
            AddPixelText(parent, "CommanderName", "대박", 225, 320, 360, 82, 58, InkText(), TextAlignmentOptions.Center);
            AddPixelText(parent, "CommanderStyle", "큰 베팅 한 방", 225, 235, 380, 60, 34, InkText(), TextAlignmentOptions.Center);

            var passive = AddPixelPanel(parent, "PassiveBlock", 0, -80, 850, 218, new Color(1f, 0.94f, 0.80f, 1f), skin != null ? skin.InGameProfilePassivePanel : null);
            AddPixelImage(passive.transform, "Icon", skin != null ? skin.LeaderboardPawTitleIcon : null, -344, 0, 126, 126, new Color(0.95f, 0.63f, 0.08f), true);
            AddPixelText(passive.transform, "Title", "패시브", -62, 48, 530, 58, 38, InkText(), TextAlignmentOptions.Left);
            AddPixelText(passive.transform, "Description", string.Empty, -45, -37, 600, 86, 27, InkText(), TextAlignmentOptions.Left);
            AddPixelText(passive.transform, "Rank", "강화 0/" + (MetaConstants.MAX_RANK * 3), 312, 48, 180, 48, 26, new Color(0.64f, 0.34f, 0.08f), TextAlignmentOptions.Center);

            var ultimate = AddPixelPanel(parent, "UltimateBlock", 0, -365, 850, 302, new Color(1f, 0.94f, 0.80f, 1f), skin != null ? skin.InGameProfilePassivePanel : null);
            AddPixelImage(ultimate.transform, "IconBorder", skin != null ? skin.InGameProfileUltimateIconBorder : null, -340, 42, 150, 150, Color.white, true);
            AddPixelImage(ultimate.transform, "Icon", skin != null ? skin.RuleTierIconPlatinum : null, -340, 42, 112, 112, Color.white, true);
            AddPixelText(ultimate.transform, "Title", "궁극기", -60, 92, 540, 58, 38, InkText(), TextAlignmentOptions.Left);
            AddPixelText(ultimate.transform, "Description", string.Empty, -44, 29, 605, 66, 27, InkText(), TextAlignmentOptions.Left);
            AddPixelText(ultimate.transform, "ChargeHint", "도박 12회로 충전", 178, 92, 320, 46, 24, new Color(0.48f, 0.29f, 0.10f), TextAlignmentOptions.Center);
            AddPixelImage(ultimate.transform, "ProgressEmpty", skin != null ? skin.InGameProfileUltimateProgressEmpty : null, 5, -82, 520, 58, Color.white, false);
            var fill = AddPixelImage(ultimate.transform, "ProgressFull", skin != null ? skin.InGameProfileUltimateProgressFull : null, 5, -82, 520, 58, Color.white, false);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            AddPixelText(ultimate.transform, "ProgressText", "0/12", 5, -82, 260, 50, 29, InkText(), TextAlignmentOptions.Center);
            var ready = AddPixelPanel(ultimate.transform, "ReadyState", 330, -82, 170, 70, Color.white, skin != null ? skin.InGameProfileReadyInactiveButton : null);
            AddPixelText(ready.transform, "Text", "READY 아님", 0, 0, 145, 50, 23, new Color(0.46f, 0.36f, 0.24f), TextAlignmentOptions.Center);
            AddPixelText(parent, "Footer", "읽기 전용 - 인게임에서 발동", 0, -555, 650, 48, 26, new Color(0.53f, 0.35f, 0.16f), TextAlignmentOptions.Center);
        }

        private void BuildInGameHandRecordContent(Transform parent)
        {
            AddPixelText(parent, "SectionTitle", "이번 런 분포", 0, 438, 660, 64, 41, InkText(), TextAlignmentOptions.Center);
            for (var i = 0; i < RunHandLog.RankCount; i++)
            {
                var row = CreatePanel("HandRow" + i, parent, new Color(0f, 0f, 0f, 0f));
                Place(row.GetComponent<RectTransform>(), 0, 330 - i * HandRecordRowSpacing, 820, 78);
                AddPixelImage(row.transform, "Icon", HandRecordIcon(i), -350, 0, 62, 62, Color.white, true);
                AddPixelText(row.transform, "Name", HandRankDisplayName(i), -250, 0, 190, 54, 31, InkText(), TextAlignmentOptions.Left);
                AddPixelPanel(row.transform, "BarBack", HandRecordBarCenterX, 0, HandRecordBarMaxWidth, HandRecordBarHeight, new Color(0.78f, 0.64f, 0.42f, 0.34f), skin != null ? skin.InGameProfileUltimateProgressEmpty : null);
                var fill = AddPixelPanel(row.transform, "BarFill", HandRecordBarLeftX, 0, HandRecordBarMinWidth, HandRecordBarHeight, HandBarColor(i), skin != null ? skin.InGameProfileHandRecordBarFill : null);
                var fillImage = fill.GetComponent<Image>();
                fillImage.type = Image.Type.Sliced;
                fillImage.fillCenter = true;
                fillImage.color = HandBarColor(i);
                fillImage.raycastTarget = false;
                fill.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
                fill.SetActive(false);
                AddPixelText(row.transform, "Count", "0회", 350, 0, 100, 50, 30, InkText(), TextAlignmentOptions.Right);

                if (i < RunHandLog.RankCount - 1)
                {
                    var dividerY = 330f - (i + 0.5f) * HandRecordRowSpacing;
                    var divider = AddPixelPanel(parent, "HandRowDivider" + i, 0, dividerY,
                        HandRecordRowDividerWidth, HandRecordRowDividerHeight,
                        new Color(0.83f, 0.61f, 0.30f, 0.32f), null);
                    divider.GetComponent<Image>().raycastTarget = false;
                }
            }

            var summary = AddPixelPanel(parent, "LifetimeSummary", 0, -465, 850, 132, new Color(1f, 0.94f, 0.80f, 1f), skin != null ? skin.InGameProfilePassivePanel : null);
            AddPixelText(summary.transform, "Yacht", "야추 통산 0회", -270, 28, 270, 48, 27, InkText(), TextAlignmentOptions.Center);
            AddPixelText(summary.transform, "Highest", "최고 배당 0", 0, 28, 290, 48, 27, InkText(), TextAlignmentOptions.Center);
            AddPixelText(summary.transform, "Total", "총 도박 0회", 275, 28, 250, 48, 27, InkText(), TextAlignmentOptions.Center);
            AddPixelText(summary.transform, "RunWave", "현재 런 - 웨이브 1", 0, -35, 430, 42, 24, new Color(0.58f, 0.39f, 0.18f), TextAlignmentOptions.Center);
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
            inGameProfileOverlayPanel.transform.SetAsLastSibling();
        }

        private void CloseInGameProfileOverlay()
        {
            SetVisible(inGameProfileOverlayPanel, false);
        }

        private void SetInGameProfileTab(int tab)
        {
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
            ApplySprite(buttonRoot.GetComponent<Image>(), selected ? (skin != null ? skin.InGameProfileTabSelected : null) : (skin != null ? skin.InGameProfileTabInactive : null), Color.white);
            SetVisible(EnsureInGameProfileSelectedCheck(buttonRoot, name), selected);
            var label = FindFirstLabel(FindChild(buttonRoot.transform, "Label"));
            if (label != null) label.color = selected ? InkText() : DisabledText();
        }

        private static string GetInGameProfileSelectedCheckName(string tabName)
        {
            return tabName + " SelectedCheck";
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
                selectedCheck = FindChild(buttonRoot.transform, "SelectedCheck");
                if (selectedCheck != null)
                {
                    selectedCheck.name = checkName;
                    selectedCheck.transform.SetParent(sheet, false);
                }
            }

            if (selectedCheck == null)
            {
                return null;
            }

            var tabRect = buttonRoot.GetComponent<RectTransform>();
            var checkRect = selectedCheck.GetComponent<RectTransform>();
            if (tabRect != null && checkRect != null)
            {
                checkRect.anchorMin = new Vector2(0.5f, 0.5f);
                checkRect.anchorMax = new Vector2(0.5f, 0.5f);
                checkRect.pivot = new Vector2(0.5f, 0.5f);
                checkRect.anchoredPosition = tabRect.anchoredPosition + new Vector2(0f, InGameProfileSelectedCheckYOffset);
                checkRect.sizeDelta = new Vector2(InGameProfileTabWidth, InGameProfileSelectedCheckHeight);
            }

            var image = selectedCheck.GetComponent<Image>();
            ApplySprite(image, skin != null ? skin.InGameProfileSelectedTabCheck : null, Color.white);
            if (image != null)
            {
                image.raycastTarget = false;
            }

            // Content panels are earlier siblings; the check must be later so it
            // renders above the selected content edge.
            selectedCheck.transform.SetAsLastSibling();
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
                if (image != null) image.color = new Color(0.01f, 0.01f, 0.02f, manager.State == GameState.WaveCombat ? 0.48f : 0.68f);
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
            var count = rules != null ? Mathf.Min(rules.Count, WaveSystem.RuleDraftWaves.Count) : 0;
            SetChildLabelText(root.transform, "AugmentCountBadge", count + "/" + WaveSystem.RuleDraftWaves.Count);
            for (var i = 0; i < WaveSystem.RuleDraftWaves.Count; i++)
            {
                var slot = FindChild(root.transform, "AugmentSlot" + i);
                if (slot == null) continue;
                var filled = i < count;
                var rule = filled ? rules[i] : null;
                SetVisible(FindChild(slot.transform, "Plus"), !filled);
                var icon = FindChild(slot.transform, "Icon");
                SetVisible(icon, filled);
                if (filled)
                {
                    SetChildImageSprite(slot.transform, "Icon", RuleTierIconSprite(GetRuleTierName(rule.Tier)));
                    SetChildLabelText(slot.transform, "Name", rule.RuleName);
                SetChildLabelText(slot.transform, "Meta", GetRuleTierName(rule.Tier) + " - " + GetRuleSynergyTagDisplayName(rule.SynergyTag));
                    SetChildLabelText(slot.transform, "Description", rule.Description);
                }
                else
                {
                    var wave = WaveSystem.RuleDraftWaves[i];
                    SetChildLabelText(slot.transform, "Name", "W" + wave + "에 획득");
                    SetChildLabelText(slot.transform, "Meta", i == count ? "다음 슬롯" : "미획득");
                    var wavesLeft = Mathf.Max(0, wave - manager.CurrentWave);
                    SetChildLabelText(slot.transform, "Description", i == count && wavesLeft > 0 ? wavesLeft + "웨이브 후" : string.Empty);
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
                SetChildLabelText(passive.transform, "Title", "패시브 - " + GetCommanderAbilityNameV2(commander, false));
                SetChildLabelText(passive.transform, "Description", GetCommanderAbilityDescriptionV2(commander, false));
                SetChildLabelText(passive.transform, "Rank", "강화 " + GetCommanderTrackRankV2(commander, false) + "/" + (MetaConstants.MAX_RANK * 3));
            }
            if (ultimate != null)
            {
                SetChildLabelText(ultimate.transform, "Title", "궁극기 - " + GetCommanderAbilityNameV2(commander, true));
                SetChildLabelText(ultimate.transform, "Description", GetCommanderAbilityDescriptionV2(commander, true));
                var charge = manager.CommanderAbility != null ? manager.CommanderAbility.UltimateCharge : 0;
                var max = manager.CommanderAbility != null ? manager.CommanderAbility.UltimateChargeNeeded : CommanderAbilitySystem.UltimateChargeMax;
                var progress = FindChild(ultimate.transform, "ProgressFull");
                var fill = progress != null ? progress.GetComponent<Image>() : null;
                if (fill != null) fill.fillAmount = max > 0 ? Mathf.Clamp01((float)charge / max) : 0f;
                SetChildLabelText(ultimate.transform, "ProgressText", charge + "/" + max);
                var ready = FindChild(ultimate.transform, "ReadyState");
                if (ready != null)
                {
                    var isReady = charge >= max;
                    ApplySprite(ready.GetComponent<Image>(), isReady ? (skin != null ? skin.InGameProfileReadyButton : null) : (skin != null ? skin.InGameProfileReadyInactiveButton : null), Color.white);
                    SetChildLabelText(ready.transform, "Text", isReady ? "READY" : "READY 아님");
                }
            }
        }

        private void RefreshInGameHandRecords()
        {
            var root = FindChild(inGameProfileOverlayPanel.transform, "HandRecordContent");
            if (root == null || manager.PlayRecord == null) return;
            var counts = manager.PlayRecord.GetRunHandCounts();
            var maxCount = 1;
            for (var i = 0; i < counts.Count; i++) maxCount = Mathf.Max(maxCount, counts[i]);
            for (var i = 0; i < RunHandLog.RankCount; i++)
            {
                var row = FindChild(root.transform, "HandRow" + i);
                if (row == null) continue;
                var value = i < counts.Count ? counts[i] : 0;
                SetChildLabelText(row.transform, "Count", value + "회");
                var bar = FindChild(row.transform, "BarFill");
                var image = bar != null ? bar.GetComponent<Image>() : null;
                if (image != null)
                {
                    var barSprite = skin != null ? skin.InGameProfileHandRecordBarFill : null;
                    if (barSprite != null)
                    {
                        image.sprite = barSprite;
                    }

                    image.type = Image.Type.Sliced;
                    image.fillCenter = true;
                    image.color = HandBarColor(i);
                    image.raycastTarget = false;

                    var hasValue = value > 0;
                    bar.SetActive(hasValue);
                    if (hasValue)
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
            if (summary != null)
            {
                SetChildLabelText(summary.transform, "Yacht", "야추 통산 " + record.YachtCount.ToString("N0") + "회");
                SetChildLabelText(summary.transform, "Highest", "최고 배당 " + record.HighestPayout.ToString("N0") + " (" + HandRankDisplayName((int)record.HighestPayoutHand) + ")");
                SetChildLabelText(summary.transform, "Total", "총 도박 " + record.TotalGambles.ToString("N0") + "회");
                SetChildLabelText(summary.transform, "RunWave", "현재 런 - 웨이브 " + manager.CurrentWave);
            }
        }

        private Sprite HandRecordIcon(int index)
        {
            if (skin == null) return null;
            if (index == (int)HandRank.Yacht) return skin.RuleTierIconGold;
            if (index >= (int)HandRank.FullHouse) return skin.RuleTierIconPlatinum;
            if (index == (int)HandRank.None) return skin.PauseRestartIcon;
            return skin.DiceWhite != null && skin.DiceWhite.Length > 0 ? skin.DiceWhite[Mathf.Clamp(index - 1, 0, skin.DiceWhite.Length - 1)] : skin.IconDiceStart;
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

        private static Color HandBarColor(int index)
        {
            var colors = new[]
            {
                new Color(0.42f, 0.42f, 0.42f), new Color(0.30f, 0.66f, 0.20f),
                new Color(0.18f, 0.46f, 0.82f), new Color(0.92f, 0.46f, 0.02f),
                new Color(0.20f, 0.56f, 0.16f), new Color(0.22f, 0.48f, 0.82f),
                new Color(0.55f, 0.24f, 0.82f), new Color(0.94f, 0.66f, 0.12f)
            };
            return colors[Mathf.Clamp(index, 0, colors.Length - 1)];
        }
    }
}
