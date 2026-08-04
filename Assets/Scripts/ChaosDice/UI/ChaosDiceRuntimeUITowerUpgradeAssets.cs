using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ChaosDice.UI;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private readonly Image[] towerUpgradeRailPortraits = new Image[SlotLayout.Count];
        private readonly Image[] towerUpgradeChoiceLossIllustrations = new Image[3];
        private readonly TextMeshProUGUI[] towerUpgradeChoiceSlashTexts = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] towerUpgradeChoiceTitleTexts = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] towerUpgradeChoiceDescriptionTexts = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] towerUpgradeChoiceGainValueTexts = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] towerUpgradeChoiceLossValueTexts = new TextMeshProUGUI[3];
        private readonly Image[] towerUpgradeChoiceGainValueIcons = new Image[3];
        private readonly Image[] towerUpgradeChoiceLossValueIcons = new Image[3];
        private readonly TextMeshProUGUI[] towerUpgradeBranchTagTexts = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] towerUpgradeBranchTitleTexts = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] towerUpgradeBranchEffectTexts = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] towerUpgradeBranchVisibleTexts = new TextMeshProUGUI[2];
private void ApplyTowerUpgradeAssetSkin(Transform sheet)
        {
            if (sheet == null || skin == null)
            {
                return;
            }

            Place(sheet.GetComponent<RectTransform>(), 0f, UpgradeSheetCenterY, 1080f, 834f);
            ApplyTowerUpgradeSprite(sheet.gameObject, skin.TowerUpgradeBottomSheet, true);

            var quoting = FindChild(sheet, "Quoting");
            if (quoting != null)
            {
                Place(quoting.GetComponent<RectTransform>(), 0f, 0f, 1080f, 834f);
                ApplyTowerUpgradeSprite(FindChild(quoting.transform, "DragHandle"), skin.TowerUpgradeHandle, false);
                ApplyTowerUpgradeSprite(FindChild(quoting.transform, "UPGRADE_CLOSE"), skin.TowerUpgradeCloseIcon, false);
                var closeLabel = FindFirstLabel(FindChild(quoting.transform, "UPGRADE_CLOSE"));
                if (closeLabel != null) closeLabel.text = string.Empty;

                ApplyTowerUpgradeSprite(FindChild(quoting.transform, "TierBadge"), skin.TowerUpgradeGradeChip, true);
                ApplyTowerUpgradeSprite(FindChild(quoting.transform, "PathChip"), skin.TowerUpgradePathChipDisabled, true);
                ApplyTowerUpgradeSprite(FindChild(quoting.transform, "PriceBox"), skin.TowerUpgradePriceBox, true);
                ApplyTowerUpgradeSprite(FindChild(quoting.transform, "BranchChip"), skin.TowerUpgradeBranchPreviewChip, true);
                ApplyTowerUpgradeSprite(FindChild(quoting.transform, "UPGRADE_PAY"), skin.TowerUpgradeUpgradeButton, true);

                var priceValue = FindChild(quoting.transform, "PriceValue");
                ApplyTowerUpgradeSprite(FindChild(priceValue != null ? priceValue.transform : null, "PriceCoin"), skin.TowerUpgradeCoin, false);

                for (var i = 0; i < QuotingAxisOrder.Length; i++)
                {
                    var track = FindChild(quoting.transform, "AxisTrack_" + i);
                    ApplyTowerUpgradeSprite(track, skin.TowerUpgradeGaugeTrack, true);
                    ApplyTowerUpgradeSprite(FindChild(track != null ? track.transform : null, "Fill"), skin.TowerUpgradeGaugeFill, true);
                }

                for (var i = 0; i < SlotLayout.Count; i++)
                {
                    var cell = FindChild(quoting.transform, "RailCell_" + i);
                    towerUpgradeRailCells[i] = cell;
                    towerUpgradeRailPortraits[i] = FindChild(cell != null ? cell.transform : null, "Portrait")?.GetComponent<Image>();
                    towerUpgradeRailSlotLabels[i] = FindFirstLabel(FindChild(cell != null ? cell.transform : null, "Tier"));
                    towerUpgradeRailPriceLabels[i] = FindFirstLabel(FindChild(cell != null ? cell.transform : null, "Price"));
                    towerUpgradeRailCoins[i] = FindChild(cell != null ? cell.transform : null, "PriceCoin")?.GetComponent<Image>();
                    ApplyTowerUpgradeSprite(cell, skin.TowerUpgradeRailNormal, true);
                    ApplyTowerUpgradeSprite(FindChild(cell != null ? cell.transform : null, "PriceCoin"), skin.TowerUpgradeCoin, false);
                    SetRaycastsDisabled(cell != null ? cell.transform : null);
                }
            }

            var branch = FindChild(sheet, "BranchSelecting");
            if (branch != null) Place(branch.GetComponent<RectTransform>(), 0f, 0f, 1080f, 834f);
            var choice = FindChild(sheet, "Presenting");
            if (choice != null) Place(choice.GetComponent<RectTransform>(), 0f, 0f, 1080f, 834f);
            ConfigureTowerUpgradeBranchAssets(branch);
            ConfigureTowerUpgradeChoiceAssets(choice);
        }

private void ConfigureTowerUpgradeBranchAssets(GameObject root)
        {
            if (root == null || skin == null)
            {
                return;
            }

            AddTowerUpgradeStateHeader(
                root.transform,
                out towerUpgradeBranchPortrait,
                out towerUpgradeBranchHeaderTitle,
                out towerUpgradeBranchHeaderStatus,
                "갈래를 고르세요");

            for (var i = 0; i < towerUpgradeBranchCards.Length; i++)
            {
                var card = FindChild(root.transform, "BranchCard_" + i);
                if (card == null) continue;

                Place(card.GetComponent<RectTransform>(), i == 0 ? -257f : 257f, -30f, 486f, 466f);
                ApplyTowerUpgradeSprite(card, skin.TowerUpgradeBranchCard, true);

                var legacy = FindChild(card.transform, "Text");
                if (legacy != null) legacy.SetActive(false);

                towerUpgradeBranchTagTexts[i] = FindOrCreateTowerUpgradeText(
                    card.transform, "BranchTag", i == 0 ? "A · 확실성" : "B · 폭발력",
                    0f, 196f, 438f, 26f, 28, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
                towerUpgradeBranchTitleTexts[i] = FindOrCreateTowerUpgradeText(
                    card.transform, "BranchTitle", string.Empty,
                    0f, 156f, 438f, 52f, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

                towerUpgradeBranchIllustrations[i] = FindOrCreateTowerUpgradeImage(
                    card.transform, "BranchIllustration", null, 0f, 78f, 438f, 86f, true);
                towerUpgradeBranchIllustrations[i].raycastTarget = false;

                towerUpgradeBranchEffectTexts[i] = FindOrCreateTowerUpgradeText(
                    card.transform, "BranchEffect", string.Empty,
                    0f, -8f, 438f, 72f, 28, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
                var divider = FindOrCreateTowerUpgradePanel(
                    card.transform, "Divider", 0f, -62f, 438f, 4f, null, false);
                divider.GetComponent<Image>().color = ChaosDiceUiPalette.BgWallSlot;
                divider.GetComponent<Image>().raycastTarget = false;

                var eye = FindOrCreateTowerUpgradeImage(
                    card.transform, "EyeIcon", skin.TowerUpgradeEyeIcon, -188f, -86f, 38f, 30f, true);
                eye.raycastTarget = false;
                towerUpgradeBranchVisibleTexts[i] = FindOrCreateTowerUpgradeText(
                    card.transform, "VisibleChange", "보이는 변화",
                    12f, -86f, 350f, 32f, 28, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);

                var select = FindOrCreateTowerUpgradePanel(
                    card.transform, "SelectButtonVisual", 0f, -189f, 486f, 88f, skin.TowerUpgradeSelectButton, true);
                select.transform.SetAsLastSibling();
                select.GetComponent<Image>().raycastTarget = false;
                FindOrCreateTowerUpgradeText(
                    select.transform, "Text", "선택",
                    0f, 0f, 438f, 56f, 40, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            }

            var warningBanner = FindOrCreateTowerUpgradePanel(
                root.transform, "WarningBanner", 0f, -311f, 1000f, 68f, skin.TowerUpgradeLockBanner, true);
            warningBanner.GetComponent<Image>().raycastTarget = false;
            var warning = FindChild(root.transform, "Warning");
            if (warning != null)
            {
                warning.transform.SetParent(warningBanner.transform, false);
                Place(warning.GetComponent<RectTransform>(), 0f, 0f, 840f, 52f);
                var warningText = FindFirstLabel(warning);
                if (warningText != null)
                {
                    warningText.text = "고르지 않은 쪽은 이 판이 끝날 때까지 잠깁니다";
                    warningText.color = ChaosDiceUiPalette.Red;
                }
            }

            var warningIcon = FindOrCreateTowerUpgradeImage(
                warningBanner.transform, "WarningIcon", skin.TowerUpgradeWarningIcon, -450f, 0f, 42f, 42f, true);
            warningIcon.raycastTarget = false;
            var lockIcon = FindOrCreateTowerUpgradeImage(
                warningBanner.transform, "LockIcon", skin.TowerUpgradeLockIcon, 450f, 0f, 36f, 42f, true);
            lockIcon.raycastTarget = false;
            var paid = FindChild(root.transform, "PaidCaption");
            if (paid != null) Place(paid.GetComponent<RectTransform>(), 0f, -371f, 1000f, 24f);
            SetRaycastsDisabled(root.transform);
        }

private void ConfigureTowerUpgradeChoiceAssets(GameObject root)
        {
            if (root == null || skin == null)
            {
                return;
            }

            var legacySection = FindChild(root.transform, "SectionTitle");
            if (legacySection != null) legacySection.SetActive(false);
            AddTowerUpgradeStateHeader(
                root.transform,
                out towerUpgradeChoicePortrait,
                out towerUpgradeChoiceHeaderTitle,
                out towerUpgradeChoiceHeaderStatus,
                "한 장을 고르세요");

            var cardX = new[] { -342f, 0f, 342f };
            for (var i = 0; i < towerUpgradeCards.Length; i++)
            {
                var card = FindChild(root.transform, "ChoiceCard_" + i);
                if (card == null) continue;

                Place(card.GetComponent<RectTransform>(), cardX[i], -27f, 316f, 548f);
                ApplyTowerUpgradeSprite(card, skin.TowerUpgradeChoiceCard, true);

                var fallback = FindChild(card.transform, "AxisIconFallback");
                if (fallback != null) fallback.SetActive(false);
                var legacyRank = FindChild(card.transform, "RankBadge");
                if (legacyRank != null) legacyRank.SetActive(false);
                var legacyText = FindChild(card.transform, "Text");
                if (legacyText != null) legacyText.SetActive(false);
                var legacyInfo = FindChild(card.transform, "InfoPanel");
                if (legacyInfo != null) legacyInfo.SetActive(false);

                var header = FindOrCreateTowerUpgradePanel(
                    card.transform, "CardHeader", 0f, 246f, 316f, 56f, skin.TowerUpgradeChoiceHeader, true);
                header.transform.SetAsFirstSibling();
                header.GetComponent<Image>().raycastTarget = false;
                towerUpgradeChoiceTitleTexts[i] = FindOrCreateTowerUpgradeText(
                    header.transform, "Title", string.Empty,
                    0f, 0f, 272f, 40f, 36, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

                towerUpgradeChoiceIllustrations[i] = FindOrCreateTowerUpgradeImage(
                    card.transform, "GainIllustration", null, 0f, 86f, 240f, 240f, true);
                towerUpgradeChoiceIllustrations[i].raycastTarget = false;
                towerUpgradeChoiceLossIllustrations[i] = FindOrCreateTowerUpgradeImage(
                    card.transform, "LossIllustration", null, 70f, 86f, 108f, 108f, true);
                towerUpgradeChoiceLossIllustrations[i].raycastTarget = false;
                towerUpgradeChoiceSlashTexts[i] = FindOrCreateTowerUpgradeText(
                    card.transform, "TradeoffSlash", "/", 0f, 86f, 32f, 108f, 44,
                    ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

                var badge = FindOrCreateTowerUpgradeImage(
                    card.transform, "RankBadgeArt", skin.TowerUpgradeRankBadge, -92f, 6f, 52f, 52f, true);
                badge.raycastTarget = false;
                towerUpgradeChoiceRankTexts[i] = FindOrCreateTowerUpgradeText(
                    badge.transform, "Text", string.Empty,
                    0f, 0f, 44f, 44f, 24, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

                towerUpgradeChoiceDescriptionTexts[i] = FindOrCreateTowerUpgradeText(
                    card.transform, "Description", string.Empty,
                    0f, -80f, 272f, 68f, 26, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

                towerUpgradeChoiceGainValueIcons[i] = FindOrCreateTowerUpgradeImage(
                    card.transform, "GainValueIcon", null, -120f, -158f, 32f, 32f, true);
                towerUpgradeChoiceGainValueIcons[i].raycastTarget = false;
                towerUpgradeChoiceGainValueTexts[i] = FindOrCreateTowerUpgradeText(
                    card.transform, "GainValue", string.Empty,
                    20f, -158f, 232f, 32f, 22, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);

                towerUpgradeChoiceLossValueIcons[i] = FindOrCreateTowerUpgradeImage(
                    card.transform, "LossValueIcon", null, -120f, -190f, 32f, 32f, true);
                towerUpgradeChoiceLossValueIcons[i].raycastTarget = false;
                towerUpgradeChoiceLossValueTexts[i] = FindOrCreateTowerUpgradeText(
                    card.transform, "LossValue", string.Empty,
                    20f, -190f, 232f, 32f, 22, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);

                var oldMinus = FindChild(card.transform, "LossMinus");
                if (oldMinus != null) oldMinus.SetActive(false);
            }

            var paid = FindChild(root.transform, "PaidCaption");
            if (paid != null)
            {
                Place(paid.GetComponent<RectTransform>(), 0f, -327f, 1000f, 24f);
                var label = FindFirstLabel(paid);
                if (label != null) label.text = "결제 완료 · 리롤은 없습니다";
            }
            SetRaycastsDisabled(root.transform);
        }

private void AddTowerUpgradeStateHeader(
            Transform root,
            out Image portrait,
            out TextMeshProUGUI title,
            out TextMeshProUGUI status,
            string titleText)
        {
            var legacySection = FindChild(root, "SectionTitle");
            if (legacySection != null) legacySection.SetActive(false);

            var handle = FindOrCreateTowerUpgradeImage(root, "StateDragHandle", skin.TowerUpgradeHandle, 0f, 377f, 140f, 12f, true);
            handle.raycastTarget = false;

            portrait = FindOrCreateTowerUpgradeImage(root, "StatePortrait", null, -452f, 309f, 96f, 96f, true);
            portrait.raycastTarget = false;

            title = FindOrCreateTowerUpgradeText(
                root, "StateHeaderTitle", titleText,
                -90f, 325f, 620f, 46f, 40, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
            status = FindOrCreateTowerUpgradeText(
                root, "StateHeaderStatus", string.Empty,
                -90f, 285f, 620f, 34f, 28, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);

            var badge = FindOrCreateTowerUpgradePanel(
                root, "StateTierBadge", 412f, 309f, 176f, 48f, skin.TowerUpgradeGradeChip, true);
            badge.GetComponent<Image>().raycastTarget = false;
            FindOrCreateTowerUpgradeText(
                badge.transform, "Text", string.Empty,
                0f, 0f, 160f, 40f, 28, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
        }

private void RefreshTowerUpgradeAssetHeader(TowerInstance tower, TowerDefinition definition)
        {
            if (tower == null || definition == null)
            {
                return;
            }

            var portraitSprite = tower.Faction == TowerFaction.Sniper && skin != null && skin.TowerUpgradePortraitSniper != null
                ? skin.TowerUpgradePortraitSniper
                : manager != null && manager.ObjectPool != null
                    ? manager.ObjectPool.GetTowerIdleSprite(tower.Faction)
                    : null;

            if (towerUpgradePortrait != null)
            {
                towerUpgradePortrait.sprite = portraitSprite;
                towerUpgradePortrait.color = Color.white;
                towerUpgradePortrait.gameObject.SetActive(portraitSprite != null);
            }
            SetTowerUpgradePortrait(towerUpgradeBranchPortrait, portraitSprite);
            SetTowerUpgradePortrait(towerUpgradeChoicePortrait, portraitSprite);

            var tierText = tower.Tier <= 0 ? "기본" : tower.Tier + "등급";
            var branchCount = (tower.Upgrade.Branch1 >= 0 ? 1 : 0) + (tower.Upgrade.Branch2 >= 0 ? 1 : 0);
            if (towerUpgradeBranchHeaderTitle != null) towerUpgradeBranchHeaderTitle.text = "갈래를 고르세요";
            if (towerUpgradeBranchHeaderStatus != null) towerUpgradeBranchHeaderStatus.text = $"슬롯 {tower.Slot + 1} · {tower.Tier + 1}등급 도달";
            if (towerUpgradeChoiceHeaderTitle != null) towerUpgradeChoiceHeaderTitle.text = "한 장을 고르세요";
            if (towerUpgradeChoiceHeaderStatus != null) towerUpgradeChoiceHeaderStatus.text = $"갈래 {branchCount}/2 · {tower.Tier + 1}번째 강화";

            SetTowerUpgradeStateTier(towerUpgradeBranchRoot, tierText);
            SetTowerUpgradeStateTier(towerUpgradeChoiceRoot, tierText);
        }

        private void RefreshTowerUpgradeAssetQuote(bool canPay, int selectedSlot)
        {
            if (skin == null)
            {
                return;
            }

            var payImage = towerUpgradePayButton != null ? towerUpgradePayButton.GetComponent<Image>() : null;
            if (payImage != null && skin.TowerUpgradeUpgradeButton != null)
            {
                payImage.sprite = skin.TowerUpgradeUpgradeButton;
                payImage.type = Image.Type.Sliced;
                payImage.color = canPay ? Color.white : new Color(0.62f, 0.62f, 0.62f, 1f);
            }

            if (towerUpgradePriceCoin != null)
            {
                towerUpgradePriceCoin.sprite = skin.TowerUpgradeCoin != null ? skin.TowerUpgradeCoin : skin.InGameHudGoldIcon;
            }

            for (var i = 0; i < SlotLayout.Count; i++)
            {
                var tower = manager != null && manager.Board != null ? manager.Board.GetTowerAtSlot(i) : null;
                var affordable = tower != null && manager.Economy.Gold >= UpgradeTuning.UpgradeCost(tower.Tier + 1);
                var selected = i == selectedSlot;
                var sprite = selected
                    ? skin.TowerUpgradeRailSelected
                    : affordable ? skin.TowerUpgradeRailNormal : skin.TowerUpgradeRailDisabled;
                ApplyTowerUpgradeSprite(towerUpgradeRailCells[i], sprite, true);
                if (towerUpgradeRailCoins[i] != null)
                {
                    towerUpgradeRailCoins[i].sprite = skin.TowerUpgradeCoin != null ? skin.TowerUpgradeCoin : skin.InGameHudGoldIcon;
                    towerUpgradeRailCoins[i].color = affordable || selected ? Color.white : new Color(0.6f, 0.6f, 0.6f, 1f);
                }
            }
        }

private void RefreshTowerUpgradeAssetBranches(TowerInstance tower, TowerUpgradeSystem upgrades)
        {
            for (var i = 0; i < towerUpgradeBranchIllustrations.Length; i++)
            {
                var option = upgrades != null ? upgrades.Options[i] : null;
                var show = option != null;
                // TODO(data): 갈래 확정 후 CSV 이관.
                var id = show ? Mathf.Clamp(option.BranchId, 0, BranchNames.Length - 1) : 0;

                if (towerUpgradeBranchTitleTexts[i] != null)
                {
                    towerUpgradeBranchTitleTexts[i].text = show ? BranchNames[id] : string.Empty;
                }
                if (towerUpgradeBranchEffectTexts[i] != null)
                {
                    towerUpgradeBranchEffectTexts[i].text = show
                        ? $"공격 거동이 바뀌고\n출력 목표가 ×{UpgradeTuning.BranchPowerRatio:0.0}가 됩니다"
                        : string.Empty;
                }
                if (towerUpgradeBranchVisibleTexts[i] != null)
                {
                    towerUpgradeBranchVisibleTexts[i].text = show
                        ? tower != null && tower.Faction == TowerFaction.Sniper
                            ? "관통선과 충돌 연출이 달라집니다"
                            : "발사와 타격 연출이 달라집니다"
                        : string.Empty;
                }

                var image = towerUpgradeBranchIllustrations[i];
                if (image == null) continue;
                var sprite = tower != null && tower.Faction == TowerFaction.Sniper && skin != null
                    ? i == 0 ? skin.TowerUpgradeHighPenetrationIllustration : skin.TowerUpgradeBeamExplosionIllustration
                    : null;
                image.sprite = sprite;
                image.color = Color.white;
                image.gameObject.SetActive(show && sprite != null);
            }

            if (towerUpgradePaidCaption != null && tower != null)
            {
                towerUpgradePaidCaption.text = $"{UpgradeTuning.UpgradeCost(tower.Tier + 1):N0}골드는 이미 지불됐어요";
            }
        }

private void RefreshTowerUpgradeAssetChoices(TowerInstance tower, TowerDefinition definition, TowerUpgradeSystem upgrades)
        {
            for (var i = 0; i < towerUpgradeChoiceIllustrations.Length; i++)
            {
                var option = upgrades != null ? upgrades.Options[i] : null;
                var show = option != null;
                if (!show)
                {
                    SetTowerUpgradeChoiceVisible(i, false);
                    continue;
                }

                var hasLoss = option.HasLoss;
                var gainSprite = TowerUpgradeChoiceIllustration(option.GainAxis, tower.Faction);
                var lossSprite = hasLoss ? TowerUpgradeChoiceIllustration(option.LossAxis, tower.Faction) : null;
                var gainImage = towerUpgradeChoiceIllustrations[i];
                var lossImage = towerUpgradeChoiceLossIllustrations[i];

                if (gainImage != null)
                {
                    Place(gainImage.rectTransform, hasLoss ? -70f : 0f, 86f, hasLoss ? 108f : 240f, hasLoss ? 108f : 240f);
                    gainImage.sprite = gainSprite;
                    gainImage.color = Color.white;
                    gainImage.gameObject.SetActive(gainSprite != null);
                }
                if (lossImage != null)
                {
                    Place(lossImage.rectTransform, 70f, 86f, 108f, 108f);
                    lossImage.sprite = lossSprite;
                    lossImage.color = Color.white;
                    lossImage.gameObject.SetActive(hasLoss && lossSprite != null);
                }
                if (towerUpgradeChoiceSlashTexts[i] != null)
                {
                    towerUpgradeChoiceSlashTexts[i].gameObject.SetActive(hasLoss);
                }

                if (towerUpgradeChoiceTitleTexts[i] != null)
                {
                    towerUpgradeChoiceTitleTexts[i].text = TowerUpgradeCardTitle(option.GainAxis, tower.Faction);
                }
                if (towerUpgradeChoiceDescriptionTexts[i] != null)
                {
                    towerUpgradeChoiceDescriptionTexts[i].text = hasLoss
                        ? $"{AxisName(option.GainAxis, tower.Faction)} +149% /\n{AxisName(option.LossAxis, tower.Faction)} -15%"
                        : $"{AxisName(option.GainAxis, tower.Faction)} +120%";
                }

                var gainBefore = AxisValue(tower, definition, tower.Upgrade, option.GainAxis);
                var preview = CopyUpgradeState(tower.Upgrade);
                preview.AddGain(option.GainAxis, option.GainAmount);
                if (hasLoss) preview.AddCut(option.LossAxis);
                var gainAfter = AxisValue(tower, definition, preview, option.GainAxis);
                if (towerUpgradeChoiceGainValueTexts[i] != null)
                {
                    towerUpgradeChoiceGainValueTexts[i].text =
                        $"{FormatAxisValue(option.GainAxis, tower.Faction, gainBefore)} → {FormatAxisValue(option.GainAxis, tower.Faction, gainAfter)}";
                }
                if (towerUpgradeChoiceGainValueIcons[i] != null)
                {
                    towerUpgradeChoiceGainValueIcons[i].sprite = TowerUpgradeAxisIcon(option.GainAxis);
                    towerUpgradeChoiceGainValueIcons[i].gameObject.SetActive(towerUpgradeChoiceGainValueIcons[i].sprite != null);
                }

                if (towerUpgradeChoiceLossValueTexts[i] != null)
                {
                    towerUpgradeChoiceLossValueTexts[i].gameObject.SetActive(hasLoss);
                    if (hasLoss)
                    {
                        var lossBefore = AxisValue(tower, definition, tower.Upgrade, option.LossAxis);
                        var lossAfter = AxisValue(tower, definition, preview, option.LossAxis);
                        towerUpgradeChoiceLossValueTexts[i].text =
                            $"{FormatAxisValue(option.LossAxis, tower.Faction, lossBefore)} → {FormatAxisValue(option.LossAxis, tower.Faction, lossAfter)}";
                    }
                }
                if (towerUpgradeChoiceLossValueIcons[i] != null)
                {
                    towerUpgradeChoiceLossValueIcons[i].sprite = hasLoss ? TowerUpgradeAxisIcon(option.LossAxis) : null;
                    towerUpgradeChoiceLossValueIcons[i].gameObject.SetActive(hasLoss && towerUpgradeChoiceLossValueIcons[i].sprite != null);
                }

                if (towerUpgradeChoiceRankTexts[i] != null)
                {
                    towerUpgradeChoiceRankTexts[i].text = AxisChoiceRank(tower.Upgrade, option.GainAxis).ToString();
                    var badge = towerUpgradeChoiceRankTexts[i].transform.parent.GetComponent<RectTransform>();
                    Place(badge, hasLoss ? -104f : -92f, hasLoss ? 30f : -6f, 52f, 52f);
                }

                SetTowerUpgradeChoiceVisible(i, true);
            }
        }

private Sprite TowerUpgradeChoiceIllustration(AxisKind axis, TowerFaction faction)
        {
            if (skin == null) return null;
            switch (axis)
            {
                case AxisKind.D: return skin.TowerUpgradeAttackIllustration;
                case AxisKind.S: return skin.TowerUpgradeSpeedIllustration;
                case AxisKind.R: return TowerUpgradeAxisIcon(AxisKind.R);
                case AxisKind.M:
                    return faction == TowerFaction.Sniper && skin.TowerUpgradeRicochetIllustration != null
                        ? skin.TowerUpgradeRicochetIllustration
                        : TowerUpgradeAxisIcon(AxisKind.M);
                default: return null;
            }
        }

        private static void SetTowerUpgradePortrait(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.gameObject.SetActive(sprite != null);
        }

        private static void ApplyTowerUpgradeSprite(GameObject target, Sprite sprite, bool sliced)
        {
            if (target == null || sprite == null) return;
            var image = target.GetComponent<Image>();
            if (image == null) return;
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = !sliced;
            var outline = target.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
        }

        private GameObject FindOrCreateTowerUpgradePanel(
            Transform parent,
            string name,
            float x,
            float y,
            float width,
            float height,
            Sprite sprite,
            bool sliced)
        {
            var existing = FindChild(parent, name);
            var result = existing != null
                ? existing
                : AddPixelPanel(parent, name, x, y, width, height, Color.white, sprite);
            Place(result.GetComponent<RectTransform>(), x, y, width, height);
            ApplyTowerUpgradeSprite(result, sprite, sliced);
            return result;
        }

        private Image FindOrCreateTowerUpgradeImage(
            Transform parent,
            string name,
            Sprite sprite,
            float x,
            float y,
            float width,
            float height,
            bool preserveAspect)
        {
            var existing = FindChild(parent, name);
            var image = existing != null
                ? existing.GetComponent<Image>()
                : AddPixelImage(parent, name, sprite, x, y, width, height, Color.white, preserveAspect);
            if (image == null) return null;
            Place(image.rectTransform, x, y, width, height);
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = preserveAspect;
            return image;
        }

private TextMeshProUGUI FindOrCreateTowerUpgradeText(
            Transform parent,
            string name,
            string value,
            float x,
            float y,
            float width,
            float height,
            int fontSize,
            Color color,
            TextAlignmentOptions alignment)
        {
            var existing = FindChild(parent, name);
            var label = existing != null
                ? FindFirstLabel(existing)
                : AddPixelText(parent, name, value, x, y, width, height, fontSize, color, alignment);
            if (label == null) return null;
            Place(label.rectTransform, x, y, width, height);
            label.text = value;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

private static void SetRaycastsDisabled(Transform root)
        {
            if (root == null) return;
            var button = root.GetComponent<Button>();
            var graphics = root.GetComponents<Graphic>();
            if (button == null)
            {
                for (var i = 0; i < graphics.Length; i++) graphics[i].raycastTarget = false;
            }
            for (var i = 0; i < root.childCount; i++) SetRaycastsDisabled(root.GetChild(i));
        }

private static void SetTowerUpgradeStateTier(GameObject root, string tierText)
        {
            if (root == null) return;
            var badge = FindChild(root.transform, "StateTierBadge");
            var label = badge != null ? FindFirstLabel(badge) : null;
            if (label != null) label.text = tierText;
        }

private void SetTowerUpgradeChoiceVisible(int index, bool visible)
        {
            if (index < 0 || index >= towerUpgradeChoiceIllustrations.Length) return;
            if (towerUpgradeChoiceTitleTexts[index] != null) towerUpgradeChoiceTitleTexts[index].gameObject.SetActive(visible);
            if (towerUpgradeChoiceDescriptionTexts[index] != null) towerUpgradeChoiceDescriptionTexts[index].gameObject.SetActive(visible);
            if (towerUpgradeChoiceGainValueTexts[index] != null) towerUpgradeChoiceGainValueTexts[index].gameObject.SetActive(visible);
            if (towerUpgradeChoiceRankTexts[index] != null) towerUpgradeChoiceRankTexts[index].transform.parent.gameObject.SetActive(visible);
            if (!visible)
            {
                if (towerUpgradeChoiceIllustrations[index] != null) towerUpgradeChoiceIllustrations[index].gameObject.SetActive(false);
                if (towerUpgradeChoiceLossIllustrations[index] != null) towerUpgradeChoiceLossIllustrations[index].gameObject.SetActive(false);
                if (towerUpgradeChoiceSlashTexts[index] != null) towerUpgradeChoiceSlashTexts[index].gameObject.SetActive(false);
                if (towerUpgradeChoiceLossValueTexts[index] != null) towerUpgradeChoiceLossValueTexts[index].gameObject.SetActive(false);
                if (towerUpgradeChoiceGainValueIcons[index] != null) towerUpgradeChoiceGainValueIcons[index].gameObject.SetActive(false);
                if (towerUpgradeChoiceLossValueIcons[index] != null) towerUpgradeChoiceLossValueIcons[index].gameObject.SetActive(false);
            }
        }

private static string TowerUpgradeCardTitle(AxisKind axis, TowerFaction faction)
        {
            switch (axis)
            {
                case AxisKind.D: return "강화 탄환";
                case AxisKind.S: return "속사 개조";
                case AxisKind.R: return "사거리 확장";
                case AxisKind.M:
                    if (faction == TowerFaction.Alley) return "치명타 각인";
                    if (faction == TowerFaction.Sniper) return "반사 증폭";
                    return "지속 의식";
                default: return "개체 강화";
            }
        }

private Sprite TowerUpgradeAxisIcon(AxisKind axis)
        {
            // TODO(ux): 글리프 확정 필요.
            if (skin == null || skin.TowerUpgradeAxisIcons == null) return null;
            for (var i = 0; i < QuotingAxisOrder.Length; i++)
            {
                if (QuotingAxisOrder[i] == axis && i < skin.TowerUpgradeAxisIcons.Length) return skin.TowerUpgradeAxisIcons[i];
            }
            return null;
        }

private static int AxisChoiceRank(UpgradeState state, AxisKind axis)
        {
            if (state == null) return 0;
            switch (axis)
            {
                case AxisKind.D: return (state.DGain > 0f ? 1 : 0) + state.DCut;
                case AxisKind.S: return (state.SGain > 0f ? 1 : 0) + state.SCut;
                case AxisKind.R: return (state.RGain > 0f ? 1 : 0) + state.RCut;
                case AxisKind.M: return (state.MGain > 0f ? 1 : 0) + state.MCut;
                default: return 0;
            }
        }







    }
}
