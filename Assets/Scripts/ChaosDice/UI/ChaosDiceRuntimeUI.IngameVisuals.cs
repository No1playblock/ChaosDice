using System;
using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private static readonly YahtzeeRank[] OverlayPayoutRankOrder =
        {
            YahtzeeRank.Yahtzee,
            YahtzeeRank.FourOfAKind,
            YahtzeeRank.Straight,
            YahtzeeRank.FullHouse,
            YahtzeeRank.Triple,
            YahtzeeRank.TwoPair,
            YahtzeeRank.OnePair,
            YahtzeeRank.None
        };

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

        private readonly GameObject[] overlayHoldLabels = new GameObject[5];
        private readonly GameObject[] overlayPayoutOutlineMarkers = new GameObject[8];
        private readonly Outline[] overlayPayoutOutlines = new Outline[8];
        private Image diceRankMedal;
        private RectTransform ultimateButtonRect;
        private Outline ultimateReadyOutline;
        private bool ultimateReadyForVisuals;
        private RectTransform inGameProfileReadyRect;

        private void RetrofitIngameVisuals()
        {
            RetrofitDiceOverlayVisuals();
            RetrofitRunInfoVisuals();
            RetrofitUltimateRingVisuals();
        }

        /// <summary>씬 베이크본과 런타임 생성본에 동일한 도박 오버레이 비주얼을 멱등 적용한다.</summary>
        private void RetrofitDiceOverlayVisuals()
        {
            if (diceOverlayPanel == null)
            {
                return;
            }

            var root = diceOverlayPanel.transform;
            SetImageFallback(root, "DiceOverlaySheet", ChaosDiceUiPalette.PanelCream);
            SetImageFallback(root, "BettingTitlePanel", ChaosDiceUiPalette.PanelCream);
            SetImageFallback(root, "DiceStakeAmountPanel", ChaosDiceUiPalette.PanelSunken);
            SetImageFallback(root, "RollTitlePanel", ChaosDiceUiPalette.PanelCream);
            SetImageFallback(root, "MultiplierSection", ChaosDiceUiPalette.PanelCream);
            SetImageFallback(root, "ExpectedPayoutSection", ChaosDiceUiPalette.PanelSunken);
            SetImageColor(root, "SectionDivider", ChaosDiceUiPalette.Ink);
            SetRectHeight(root, "SectionDivider", 4f);

            foreach (var layoutName in new[]
                     {
                         "Header", "BettingSection", "DiceRollSection", "DiceOverlayDiceRow",
                         "RankSummary", "ActionButtons"
                     })
            {
                SetInvisibleGraphic(FindChild(root, layoutName));
            }

            var close = FindChild(root, "DICE_CLOSE");
            if (close != null)
            {
                SetInvisibleGraphic(close);
                EnsureText(close.transform, "Glyph", "×", 0f, 0f, 70f, 70f, 48f,
                    ChaosDiceUiPalette.Ink, TextAlignmentOptions.Center);
                SetButtonTransitionNone(close);
            }

            for (var i = 0; i < overlayPresetImages.Length; i++)
            {
                var preset = FindChild(root, "DICE_PRESET_" + i);
                if (preset == null)
                {
                    continue;
                }

                var image = preset.GetComponent<Image>();
                if (image != null)
                {
                    image.color = ChaosDiceUiPalette.PanelSunken;
                    overlayPresetImages[i] = image;
                }

                SetFirstLabelColor(preset, ChaosDiceUiPalette.TextBody);
                var outline = GetOrAddComponent<Outline>(preset);
                ConfigureOutline(outline, ChaosDiceUiPalette.HighlightSelect, 8f);
                outline.enabled = false;
                SetButtonTransitionNone(preset);
            }

            var rankSummary = FindChild(root, "RankSummary");
            if (rankSummary != null)
            {
                var medalObject = FindChild(rankSummary.transform, "DiceRankMedal");
                if (medalObject == null)
                {
                    medalObject = new GameObject("DiceRankMedal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    medalObject.transform.SetParent(rankSummary.transform, false);
                    Place(medalObject.GetComponent<RectTransform>(), 0f, 52f, 118f, 118f);
                    medalObject.transform.SetAsFirstSibling();
                }

                diceRankMedal = medalObject.GetComponent<Image>();
                if (diceRankMedal != null)
                {
                    if (diceRankMedal.sprite == null && skin != null)
                    {
                        diceRankMedal.sprite = skin.RuleTierIconGold;
                    }

                    diceRankMedal.color = ChaosDiceUiPalette.RankNone;
                    diceRankMedal.preserveAspect = true;
                    diceRankMedal.raycastTarget = false;
                }
            }

            SetTextColor(root, "DiceRankLabel", ChaosDiceUiPalette.TextBody);
            SetTextColor(root, "DiceHoldHint", ChaosDiceUiPalette.TextSecondary);

            for (var i = 0; i < overlayDiceImages.Length; i++)
            {
                var dieButton = FindChild(root, "DICE_" + i);
                var dieButtonImage = dieButton != null ? dieButton.GetComponent<Image>() : null;
                if (dieButtonImage != null)
                {
                    dieButtonImage.color = ChaosDiceUiPalette.DiceFace;
                }

                var faceObject = FindChild(root, "DICE_FACE_" + i);
                var face = faceObject != null ? faceObject.GetComponent<Image>() : null;
                if (face != null)
                {
                    face.color = face.sprite != null ? Color.white : ChaosDiceUiPalette.DiceFace;
                    overlayDiceImages[i] = face;
                }

                var holdObject = FindChild(root, "DICE_HOLD_" + i);
                var hold = holdObject != null ? holdObject.GetComponent<Image>() : null;
                if (hold != null)
                {
                    hold.color = ChaosDiceUiPalette.HighlightSelect;
                    overlayDiceBorders[i] = hold;
                }

                if (dieButton != null)
                {
                    var label = FindChild(dieButton.transform, "DICE_HOLD_LABEL_" + i);
                    if (label == null)
                    {
                        label = AddPixelPanel(dieButton.transform, "DICE_HOLD_LABEL_" + i,
                            0f, -43f, 76f, 34f, ChaosDiceUiPalette.HighlightSelect, null);
                        AddPixelText(label.transform, "Text", "고정", 0f, 0f, 64f, 28f, 18f,
                            ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
                    }

                    overlayHoldLabels[i] = label;
                    label.SetActive(overlayRollStarted && overlayHeldDice[i]);
                }
            }

            var sliderBackground = FindChild(root, "Background");
            SetImageFallback(sliderBackground, ChaosDiceUiPalette.BgWallSlot);
            var sliderFill = FindChild(root, "DiceStakeSliderFill");
            SetImageFallback(sliderFill, ChaosDiceUiPalette.HighlightSelect);
            var sliderHandle = FindChild(root, "Handle");
            SetImageFallback(sliderHandle, ChaosDiceUiPalette.PanelCream);

            ConfigureOverlayActionButton(root, "DICE_ROLL", ChaosDiceUiPalette.BtnBuild, ChaosDiceUiPalette.TextOnDark);
            ConfigureOverlayActionButton(root, "DICE_CONFIRM", ChaosDiceUiPalette.BtnPositive, ChaosDiceUiPalette.TextBody);

            for (var i = 0; i < overlayPayoutRows.Length; i++)
            {
                var row = FindChild(root, "DICE_PAYOUT_ROW_" + i);
                if (row == null)
                {
                    continue;
                }

                var rowImage = row.GetComponent<Image>();
                if (rowImage != null)
                {
                    rowImage.color = rowImage.sprite != null ? Color.white : ChaosDiceUiPalette.PanelCream;
                    overlayPayoutRows[i] = rowImage;
                }

                var text = FindFirstLabel(row);
                if (text != null)
                {
                    text.color = i == OverlayPayoutRankOrder.Length - 1
                        ? ChaosDiceUiPalette.Red
                        : ChaosDiceUiPalette.TextBody;
                    overlayPayoutTexts[i] = text;
                }

                var outline = GetOrAddComponent<Outline>(row);
                ConfigureOutline(outline, ChaosDiceUiPalette.HighlightSelect, 6f);
                outline.enabled = false;
                overlayPayoutOutlines[i] = outline;

                var marker = FindChild(row.transform, "Outline");
                if (marker == null)
                {
                    marker = new GameObject("Outline", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    marker.transform.SetParent(row.transform, false);
                    Stretch(marker.GetComponent<RectTransform>());
                }

                var markerImage = marker.GetComponent<Image>();
                markerImage.color = ChaosDiceUiPalette.HighlightSelect;
                markerImage.raycastTarget = false;
                markerImage.enabled = false;
                marker.SetActive(false);
                overlayPayoutOutlineMarkers[i] = marker;
            }

            var images = diceOverlayPanel.GetComponentsInChildren<Image>(true);
            var dimImage = diceOverlayPanel.GetComponent<Image>();
            for (var i = 0; i < images.Length; i++)
            {
                if (images[i] == dimImage)
                {
                    continue;
                }

                var color = images[i].color;
                color.a = 1f;
                images[i].color = color;
            }

            RefreshDiceStakePresets(overlaySelectedPreset);
        }

        /// <summary>씬 베이크본과 런타임 생성본에 동일한 런 정보 비주얼을 멱등 적용한다.</summary>
        private void RetrofitRunInfoVisuals()
        {
            if (inGameProfileOverlayPanel == null)
            {
                return;
            }

            ApplyRunInfoLayoutV2();
            var root = inGameProfileOverlayPanel.transform;
            SetImageFallback(root, "RunInfoSheet", ChaosDiceUiPalette.PanelCream);
            SetImageColor(root, "GrabHandle", ChaosDiceUiPalette.BtnSecondary);
            SetImageColor(root, "ContentDivider", ChaosDiceUiPalette.PanelSunken);

            var close = FindChild(root, "RUN INFO CLOSE");
            if (close != null)
            {
                SetInvisibleGraphic(close);
                EnsureText(close.transform, "Glyph", "×", 0f, 0f, 72f, 72f, 48f,
                    ChaosDiceUiPalette.Ink, TextAlignmentOptions.Center);
                SetButtonTransitionNone(close);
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
                SetFirstLabelColor(tab, ChaosDiceUiPalette.TextBody);
                SetButtonTransitionNone(tab);
                SetImageColor(root, GetInGameProfileSelectedCheckName(tabNames[i]), ChaosDiceUiPalette.Ink);
                SetTextColor(root, GetInGameProfileSelectedPointerName(tabNames[i]), ChaosDiceUiPalette.Ink);
            }

            RetrofitAugmentVisuals(root);
            RetrofitCommanderVisuals(root);
            RetrofitHandRecordVisuals(root);
        }

        private void RetrofitAugmentVisuals(Transform overlayRoot)
        {
            var root = FindChild(overlayRoot, "AugmentContent");
            if (root == null) return;

            SetImageColor(root.transform, "AugmentCountBadge", ChaosDiceUiPalette.BtnBuild);
            SetTextColor(root.transform, "AugmentCountBadge", ChaosDiceUiPalette.TextOnDark);
            SetTextColor(root.transform, "Footer", ChaosDiceUiPalette.TextSecondary);

            for (var i = 0; i < WaveSystem.RuleDraftWaves.Count; i++)
            {
                var slot = FindChild(root.transform, "AugmentSlot" + i);
                if (slot == null) continue;
                SetImageFallback(slot, ChaosDiceUiPalette.PanelSunken);
                SetTextColor(slot.transform, "Plus", ChaosDiceUiPalette.TextDisabled);
                EnsureDashedSlotOutline(slot.transform, ChaosDiceUiPalette.TextDisabled);
                EnsureAugmentChip(slot.transform, "RarityChip", 176f, 52f, 112f,
                    ChaosDiceUiPalette.RaritySilver, "실버");
                EnsureAugmentChip(slot.transform, "BranchChip", 316f, 52f, 132f,
                    ChaosDiceUiPalette.BtnBuild, "광역");
                EnsureAugmentChip(slot.transform, "NextWaveChip", 280f, -52f, 190f,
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
                var styleImage = GetOrAddComponent<Image>(style);
                styleImage.color = ChaosDiceUiPalette.BtnPrimaryCta;
                styleImage.raycastTarget = false;
                SetFirstLabelColor(style, ChaosDiceUiPalette.TextBody);
            }

            var passive = FindChild(root.transform, "PassiveBlock");
            if (passive != null)
            {
                SetImageFallback(passive, ChaosDiceUiPalette.PanelSunken);
                var icon = FindChild(passive.transform, "Icon");
                var disc = FindChild(passive.transform, "IconDisc");
                if (disc == null)
                {
                    disc = AddPixelPanel(passive.transform, "IconDisc", -344f, 0f, 136f, 136f,
                        ChaosDiceUiPalette.PanelBrownDeep, null);
                    if (icon != null) disc.transform.SetSiblingIndex(icon.transform.GetSiblingIndex());
                }
                SetImageColor(passive.transform, "IconDisc", ChaosDiceUiPalette.PanelBrownDeep);
                SetImageColor(passive.transform, "Icon", ChaosDiceUiPalette.CreamLight);
                SetTextColor(passive.transform, "Description", ChaosDiceUiPalette.TextSecondary);
                SetTextColor(passive.transform, "Rank", ChaosDiceUiPalette.TextSecondary);
            }

            var ultimate = FindChild(root.transform, "UltimateBlock");
            if (ultimate != null)
            {
                SetImageFallback(ultimate, ChaosDiceUiPalette.PanelSunken);
                SetTextColor(ultimate.transform, "Description", ChaosDiceUiPalette.TextSecondary);
                var chargeHint = FindChild(ultimate.transform, "ChargeHint");
                if (chargeHint != null)
                {
                    var image = GetOrAddComponent<Image>(chargeHint);
                    image.color = ChaosDiceUiPalette.BtnBuild;
                    image.raycastTarget = false;
                    SetFirstLabelColor(chargeHint, ChaosDiceUiPalette.TextOnDark);
                }

                SetImageColor(ultimate.transform, "ProgressEmpty", ChaosDiceUiPalette.BgWallSlot);
                for (var i = 0; i < CommanderAbilitySystem.UltimateChargeMax; i++)
                {
                    SetImageColor(ultimate.transform, "UltSegment_" + i, ChaosDiceUiPalette.UltGaugeFill);
                }

                var ready = FindChild(ultimate.transform, "ReadyState");
                if (ready != null)
                {
                    SetImageColor(ready, ChaosDiceUiPalette.UltReady);
                    SetTextColor(ready.transform, "Text", ChaosDiceUiPalette.TextBody);
                    inGameProfileReadyRect = ready.GetComponent<RectTransform>();
                    var outline = GetOrAddComponent<Outline>(ready);
                    ConfigureOutline(outline, ChaosDiceUiPalette.UltReady, 8f);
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

            SetImageColor(root.transform, "RunTotalChip", ChaosDiceUiPalette.BtnBuild);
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
                SetImageFallback(row.transform, "BarBack", ChaosDiceUiPalette.BgWallSlot);
                SetImageColor(row.transform, "BarFill", HandBarColor(rank));
                if (position < HandRecordDisplayOrder.Length - 1)
                {
                    SetImageColor(root.transform, "HandRowDivider" + position, ChaosDiceUiPalette.PanelSunken);
                    SetRectHeight(root.transform, "HandRowDivider" + position, HandRecordRowDividerHeight);
                }
            }

            var summary = FindChild(root.transform, "LifetimeSummary");
            if (summary != null)
            {
                foreach (var cardName in new[] { "LifetimeCardYacht", "LifetimeCardHighest", "LifetimeCardTotal" })
                {
                    var card = FindChild(summary.transform, cardName);
                    SetImageFallback(card, ChaosDiceUiPalette.PanelSunken);
                    SetImageColor(card != null ? card.transform : null, "Header", ChaosDiceUiPalette.PanelBrownDeep);
                    SetTextColor(card != null ? card.transform : null, "Icon", ChaosDiceUiPalette.TextOnDark);
                }
                SetTextColor(summary.transform, "Yacht", ChaosDiceUiPalette.TextBody);
                SetTextColor(summary.transform, "Highest", ChaosDiceUiPalette.TextBody);
                SetTextColor(summary.transform, "Total", ChaosDiceUiPalette.TextBody);
                SetTextColor(summary.transform, "RunWave", ChaosDiceUiPalette.TextSecondary);
            }
            SetTextColor(root.transform, "EmptyState", ChaosDiceUiPalette.TextDisabled);
        }

        private void RetrofitUltimateRingVisuals()
        {
            var actionBar = FindChild(runPanel != null ? runPanel.transform : null, "Buttons");
            var ultimate = FindChild(actionBar != null ? actionBar.transform : null, "ULTIMATE");
            if (ultimate == null)
            {
                return;
            }

            var glow = FindChild(ultimate.transform, "UltimateReadyGlow");
            if (glow != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(glow);
                }
                else
                {
                    DestroyImmediate(glow);
                }
            }

            ultimateReadyGlow = null;
            ultimateButtonRect = ultimate.GetComponent<RectTransform>();
            var backgroundObject = FindChild(ultimate.transform, "UltimateRingBackground");
            ultimateRingBackground = backgroundObject != null ? backgroundObject.GetComponent<Image>() : null;
            if (ultimateRingBackground != null)
            {
                ultimateRingBackground.color = ChaosDiceUiPalette.BgWallSlot;
                ultimateReadyOutline = GetOrAddComponent<Outline>(backgroundObject);
                ConfigureOutline(ultimateReadyOutline, ChaosDiceUiPalette.UltReady, 8f);
                ultimateReadyOutline.enabled = false;
            }

            var fillObject = FindChild(ultimate.transform, "UltimateRingFill");
            ultimateRingFill = fillObject != null ? fillObject.GetComponent<Image>() : null;
            if (ultimateRingFill != null)
            {
                ultimateRingFill.color = ChaosDiceUiPalette.UltGaugeFill;
            }

            var badge = FindChild(ultimate.transform, "UltimateChargeBadge");
            if (badge != null)
            {
                SetImageColor(badge, ChaosDiceUiPalette.PanelCream);
                SetFirstLabelColor(badge, ChaosDiceUiPalette.TextBody);
            }

            SetTextColor(ultimate.transform, "UltimateChargeText", ChaosDiceUiPalette.TextBody);
        }

        private void RefreshDiceStakePresets(int selected)
        {
            overlaySelectedPreset = selected >= 0 && selected < overlayPresetImages.Length ? selected : -1;
            for (var i = 0; i < overlayPresetImages.Length; i++)
            {
                var image = overlayPresetImages[i];
                if (image == null)
                {
                    continue;
                }

                var isSelected = i == overlaySelectedPreset;
                image.color = isSelected
                    ? ChaosDiceUiPalette.HighlightSelect
                    : ChaosDiceUiPalette.PanelSunken;
                var outline = image.GetComponent<Outline>();
                if (outline != null)
                {
                    outline.enabled = isSelected;
                }

                SetFirstLabelColor(image.gameObject, ChaosDiceUiPalette.TextBody);
            }
        }

        private void RefreshOverlayActionButtonVisuals(bool canRoll, bool canConfirm)
        {
            var root = diceOverlayPanel != null ? diceOverlayPanel.transform : null;
            ConfigureOverlayActionButton(root, "DICE_ROLL",
                canRoll ? ChaosDiceUiPalette.BtnBuild : ChaosDiceUiPalette.BtnDisabled,
                canRoll ? ChaosDiceUiPalette.TextOnDark : ChaosDiceUiPalette.TextDisabled);
            ConfigureOverlayActionButton(root, "DICE_CONFIRM",
                canConfirm ? ChaosDiceUiPalette.BtnPositive : ChaosDiceUiPalette.BtnDisabled,
                canConfirm ? ChaosDiceUiPalette.TextBody : ChaosDiceUiPalette.TextDisabled);
        }

        private void RefreshUltimateRingVisuals(bool ready)
        {
            ultimateReadyForVisuals = ready;
            if (ultimateRingFill != null)
            {
                ultimateRingFill.color = ready
                    ? ChaosDiceUiPalette.UltReady
                    : ChaosDiceUiPalette.UltGaugeFill;
            }

            if (ultimateRingBackground != null)
            {
                ultimateRingBackground.color = ChaosDiceUiPalette.BgWallSlot;
            }

            if (ultimateReadyOutline != null)
            {
                ultimateReadyOutline.enabled = ready;
            }

            if (!ready && ultimateButtonRect != null)
            {
                ultimateButtonRect.localScale = Vector3.one;
            }
        }

        private void UpdateUltimateReadyPulse()
        {
            if (ultimateButtonRect != null && ultimateReadyForVisuals)
            {
                var scale = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.035f;
                ultimateButtonRect.localScale = new Vector3(scale, scale, 1f);
            }

            if (inGameProfileReadyRect != null)
            {
                if (inGameProfileReadyRect.gameObject.activeInHierarchy)
                {
                    var scale = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.035f;
                    inGameProfileReadyRect.localScale = new Vector3(scale, scale, 1f);
                }
                else
                {
                    inGameProfileReadyRect.localScale = Vector3.one;
                }
            }
        }

        private static Color RankColor(YahtzeeRank rank)
        {
            switch (rank)
            {
                case YahtzeeRank.Yahtzee:
                    return ChaosDiceUiPalette.RankYahtzee;
                case YahtzeeRank.FourOfAKind:
                case YahtzeeRank.Straight:
                case YahtzeeRank.FullHouse:
                    return ChaosDiceUiPalette.RankMid;
                case YahtzeeRank.Triple:
                case YahtzeeRank.TwoPair:
                case YahtzeeRank.OnePair:
                    return ChaosDiceUiPalette.RankLow;
                default:
                    return ChaosDiceUiPalette.RankNone;
            }
        }

        private static Color HandBarColor(HandRank rank)
        {
            switch (rank)
            {
                case HandRank.Yacht:
                    return ChaosDiceUiPalette.RankYahtzee;
                case HandRank.FourKind:
                case HandRank.Straight:
                case HandRank.FullHouse:
                    return ChaosDiceUiPalette.RankMid;
                case HandRank.Triple:
                case HandRank.TwoPair:
                case HandRank.OnePair:
                    return ChaosDiceUiPalette.RankLow;
                default:
                    return ChaosDiceUiPalette.RankNone;
            }
        }

        private static string PayoutTrendSymbol(float multiplier)
        {
            // TODO(color): 손익 심볼 전용 스프라이트가 확정되면 텍스트 글리프를 교체한다.
            if (multiplier >= 1f) return "▲";
            if (Mathf.Approximately(multiplier, 0.9f)) return "─";
            if (multiplier > 0f) return "▼";
            return "✕";
        }

        private static void ConfigureOutline(Outline outline, Color color, float thickness)
        {
            if (outline == null)
            {
                return;
            }

            outline.effectColor = color;
            outline.effectDistance = new Vector2(thickness, -thickness);
            outline.useGraphicAlpha = false;
        }

        private void EnsureDashedSlotOutline(Transform slot, Color color)
        {
            var width = slot.GetComponent<RectTransform>() != null
                ? slot.GetComponent<RectTransform>().rect.width - 36f
                : 810f;
            var top = EnsureText(slot, "DashedOutlineTop", "- - - - - - - - - - - - - - - -",
                0f, 83f, width, 24f, 18f, color, TextAlignmentOptions.Center);
            var bottom = EnsureText(slot, "DashedOutlineBottom", "- - - - - - - - - - - - - - - -",
                0f, -83f, width, 24f, 18f, color, TextAlignmentOptions.Center);
            var left = EnsureText(slot, "DashedOutlineLeft", "|\n|\n|",
                -410f, 0f, 24f, 130f, 18f, color, TextAlignmentOptions.Center);
            var right = EnsureText(slot, "DashedOutlineRight", "|\n|\n|",
                410f, 0f, 24f, 130f, 18f, color, TextAlignmentOptions.Center);
            top.raycastTarget = bottom.raycastTarget = left.raycastTarget = right.raycastTarget = false;
        }

        private void EnsureAugmentChip(
            Transform slot,
            string name,
            float x,
            float y,
            float width,
            Color color,
            string label)
        {
            var height = name == "NextWaveChip" ? 48f : 44f;
            var chip = FindChild(slot, name);
            if (chip == null)
            {
                chip = AddPixelPanel(slot, name, x, y, width, height, color,
                    skin != null ? skin.InGameProfilePassivePanel : null);
                AddPixelText(chip.transform, "Text", label, 0f, 0f, width - 12f, height - 8f, 20f,
                    name == "RarityChip" ? ChaosDiceUiPalette.TextBody : ChaosDiceUiPalette.TextOnDark,
                    TextAlignmentOptions.Center);
                chip.SetActive(false);
            }
            else
            {
                Place(chip.GetComponent<RectTransform>(), x, y, width, height);
                PlaceNamed(chip.transform, "Text", 0f, 0f, width - 12f, height - 8f);
            }

            var image = chip.GetComponent<Image>();
            if (image != null)
            {
                if (skin != null && skin.InGameProfilePassivePanel != null)
                    image.sprite = skin.InGameProfilePassivePanel;
                image.color = color;
            }
        }

        private void EnsureSummaryHeader(Transform summary, string name, string icon, float x)
        {
            var header = FindChild(summary, name);
            if (header == null)
            {
                header = AddPixelPanel(summary, name, x, 48f, 250f, 42f,
                    ChaosDiceUiPalette.PanelBrownDeep, null);
                // TODO(color): 통산 카드 전용 픽토 에셋이 확정되면 텍스트 아이콘을 교체한다.
                AddPixelText(header.transform, "Icon", icon, 0f, 0f, 220f, 34f, 22f,
                    ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
            }
        }

        private TextMeshProUGUI EnsureText(
            Transform parent,
            string name,
            string text,
            float x,
            float y,
            float width,
            float height,
            float size,
            Color color,
            TextAlignmentOptions alignment)
        {
            var existing = FindChild(parent, name);
            var label = FindFirstLabel(existing);
            if (label == null)
            {
                label = AddPixelText(parent, name, text, x, y, width, height, size, color, alignment);
            }
            else
            {
                label.text = text;
                label.color = color;
            }

            return label;
        }

        private static T GetOrAddComponent<T>(GameObject target) where T : Component
        {
            if (target == null)
            {
                return null;
            }

            var component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        private static void SetButtonTransitionNone(GameObject target)
        {
            var button = target != null ? target.GetComponent<Button>() : null;
            if (button != null)
            {
                button.transition = Selectable.Transition.None;
            }
        }

        private static void SetInvisibleGraphic(GameObject target)
        {
            var image = target != null ? target.GetComponent<Image>() : null;
            if (image == null)
            {
                return;
            }

            image.color = ChaosDiceUiPalette.Ink;
            image.canvasRenderer.SetAlpha(0f);
        }

        private static void SetImageFallback(Transform root, string name, Color fallback)
        {
            SetImageFallback(FindChild(root, name), fallback);
        }

        private static void SetImageFallback(GameObject target, Color fallback)
        {
            var image = target != null ? target.GetComponent<Image>() : null;
            if (image != null)
            {
                image.color = image.sprite != null ? Color.white : fallback;
            }
        }

        private static void SetImageColor(Transform root, string name, Color color)
        {
            SetImageColor(FindChild(root, name), color);
        }

        private static void SetImageColor(GameObject target, Color color)
        {
            var image = target != null ? target.GetComponent<Image>() : null;
            if (image != null)
            {
                image.color = color;
            }
        }

        private static void SetTextColor(Transform root, string name, Color color)
        {
            var target = FindChild(root, name);
            SetFirstLabelColor(target, color);
        }

        private static void SetFirstLabelColor(GameObject target, Color color)
        {
            var label = FindFirstLabel(target);
            if (label != null)
            {
                label.color = color;
            }
        }

        private static void SetRectHeight(Transform root, string name, float height)
        {
            var target = FindChild(root, name);
            var rect = target != null ? target.GetComponent<RectTransform>() : null;
            if (rect != null)
            {
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            }
        }

        private static void ConfigureOverlayActionButton(
            Transform root,
            string name,
            Color background,
            Color text)
        {
            var button = FindChild(root, name);
            if (button == null)
            {
                return;
            }

            var image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = background;
            }

            SetFirstLabelColor(button, text);
            SetButtonTransitionNone(button);
        }
    }
}
