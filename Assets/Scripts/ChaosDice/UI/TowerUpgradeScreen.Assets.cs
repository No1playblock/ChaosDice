using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ChaosDice.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    internal sealed partial class TowerUpgradeScreen
    {
        private readonly Image[] towerUpgradeRailPortraits = new Image[SlotLayout.Count];


        private readonly Image[] towerUpgradeChoicePairIllustrations = new Image[3];
        private readonly Image[] towerUpgradeChoiceLossIllustrations = new Image[3];
        private readonly Image[] towerUpgradeChoiceSlashes = new Image[3];
        private readonly TextMeshProUGUI[] towerUpgradeChoiceTitleTexts = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] towerUpgradeChoiceDescriptionTexts = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] towerUpgradeChoiceGainValueTexts = new TextMeshProUGUI[3];

        private readonly TextMeshProUGUI[] towerUpgradeChoiceGainValueBeforeTexts = new TextMeshProUGUI[3];
        private readonly Image[] towerUpgradeChoiceGainValueArrows = new Image[3];
        private readonly TextMeshProUGUI[] towerUpgradeChoiceGainValueAfterTexts = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] towerUpgradeChoiceLossValueBeforeTexts = new TextMeshProUGUI[3];
        private readonly Image[] towerUpgradeChoiceLossValueArrows = new Image[3];
        private readonly TextMeshProUGUI[] towerUpgradeChoiceLossValueAfterTexts = new TextMeshProUGUI[3];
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

                    Place(sheet.GetComponent<RectTransform>(), 0f, UpgradeSheetCenterY, 1080f, 1232f);
                    ApplyTowerUpgradeSprite(sheet.gameObject, skin.TowerUpgradeBottomSheet, true, 1.25f);

                    var quoting = FindChild(sheet, "Quoting");
                    if (quoting != null)
                    {
                        Place(quoting.GetComponent<RectTransform>(), 0f, 0f, 1080f, 1232f);
                        ApplyTowerUpgradeSprite(FindChild(quoting.transform, "DragHandle"), skin.TowerUpgradeHandle, false);
                        ApplyTowerUpgradeSprite(FindChild(quoting.transform, "TierBadge"), skin.TowerUpgradeGradeChip, true, 3f);
                        ApplyTowerUpgradeSprite(FindChild(quoting.transform, "PathChip"), skin.TowerUpgradePathChipDisabled, true, 3f);
                        ApplyTowerUpgradeSprite(FindChild(quoting.transform, "PriceBox"), skin.TowerUpgradePriceBox, true, 1.8f);
                        ApplyTowerUpgradeSprite(FindChild(quoting.transform, "BranchChip"), skin.TowerUpgradeBranchPreviewChip, true, 3f);
                        ApplyTowerUpgradeSprite(FindChild(quoting.transform, "BranchIcon"), skin.TowerUpgradeBranchIcon, false);
                        ApplyTowerUpgradeSprite(FindChild(quoting.transform, "UPGRADE_PAY"), skin.TowerUpgradeUpgradeButton, true, 1.67f);
                        ApplyTowerUpgradeSprite(FindChild(quoting.transform, "PortraitImage"), skin.TowerUpgradePortraitSniper, false);

                        var priceValue = FindChild(quoting.transform, "PriceValue");
                        ApplyTowerUpgradeSprite(FindChild(priceValue != null ? priceValue.transform : null, "PriceCoin"), skin.TowerUpgradeCoin, false);

                        for (var i = 0; i < QuotingAxisOrder.Length; i++)
                        {
                            var track = FindChild(quoting.transform, "AxisTrack_" + i);
                            ApplyTowerUpgradeSprite(track, skin.TowerUpgradeGaugeTrack, true, 2.67f);
                            ApplyTowerUpgradeSprite(FindChild(track != null ? track.transform : null, "Fill"), skin.TowerUpgradeGaugeFill, true, 2.87f);
                        }

                        for (var i = 0; i < SlotLayout.Count; i++)
                        {
                            var cell = FindChild(quoting.transform, "RailCell_" + i);
                            towerUpgradeRailCells[i] = cell;
                            towerUpgradeRailPortraits[i] = FindChild(cell != null ? cell.transform : null, "Portrait")?.GetComponent<Image>();
                            towerUpgradeRailSlotLabels[i] = FindFirstLabel(FindChild(cell != null ? cell.transform : null, "Tier"));
                            towerUpgradeRailPriceLabels[i] = FindFirstLabel(FindChild(cell != null ? cell.transform : null, "Price"));
                            towerUpgradeRailCoins[i] = FindChild(cell != null ? cell.transform : null, "PriceCoin")?.GetComponent<Image>();
                            ApplyTowerUpgradeSprite(cell, skin.TowerUpgradeRailNormal, true, 2.25f);
                            ApplyTowerUpgradeSprite(FindChild(cell != null ? cell.transform : null, "PriceCoin"), skin.TowerUpgradeCoin, false);
                            SetRaycastsDisabled(cell != null ? cell.transform : null);
                        }
                    }

                    var branch = FindChild(sheet, "BranchSelecting");
                    if (branch != null) Place(branch.GetComponent<RectTransform>(), 0f, 0f, 1080f, 1232f);
                    var choice = FindChild(sheet, "Presenting");
                    if (choice != null) Place(choice.GetComponent<RectTransform>(), 0f, 0f, 1080f, 1232f);
                    ConfigureTowerUpgradeBranchAssets(branch);
                    ConfigureTowerUpgradeChoiceAssets(choice);
                }

        private void ConfigureTowerUpgradeBranchAssets(GameObject root)
                {
                    if (root == null || skin == null) return;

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

                        ApplyTowerUpgradeSprite(card, skin.TowerUpgradeBranchCard, true, 1.8f);
                        var legacy = FindChild(card.transform, "Text");
                        if (legacy != null) legacy.SetActive(false);

                        towerUpgradeBranchTagTexts[i] = ApplyOrCreateTowerUpgradeText(
                            card.transform, "BranchTag", i == 0 ? "A - 확실성" : "B - 폭발력",
                            0f, 316f, 434f, 52f, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
                        towerUpgradeBranchTitleTexts[i] = ApplyOrCreateTowerUpgradeText(
                            card.transform, "BranchTitle", string.Empty,
                            0f, 256f, 434f, 44f, 36, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
                        towerUpgradeBranchIllustrations[i] = ApplyOrCreateTowerUpgradeImage(
                            card.transform, "BranchIllustration", null, 0f, 91f, 434f, 238f, true);
                        if (towerUpgradeBranchIllustrations[i] != null) towerUpgradeBranchIllustrations[i].raycastTarget = false;

                        towerUpgradeBranchEffectTexts[i] = ApplyOrCreateTowerUpgradeText(
                            card.transform, "BranchEffect", string.Empty,
                            0f, -100f, 434f, 96f, 36, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
                        var divider = ApplyOrCreateTowerUpgradePanel(
                            card.transform, "Divider", 0f, -170f, 434f, 4f, null, false);
                        if (divider != null)
                        {
                            divider.GetComponent<Image>().color = ChaosDiceUiPalette.BgWallSlot;
                            divider.GetComponent<Image>().raycastTarget = false;
                        }

                        var eye = ApplyOrCreateTowerUpgradeImage(
                            card.transform, "EyeIcon", skin.TowerUpgradeEyeIcon, -197f, -214f, 40f, 40f, true);
                        if (eye != null) eye.raycastTarget = false;
                        towerUpgradeBranchVisibleTexts[i] = ApplyOrCreateTowerUpgradeText(
                            card.transform, "VisibleChange", "보이는 변화",
                            20f, -214f, 374f, 44f, 28, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);
                    }

                    var warningBanner = ApplyOrCreateTowerUpgradePanel(
                        root.transform, "WarningBanner", 0f, -426f, 1000f, 80f,
                        skin.TowerUpgradeLockBanner, true, 2.10f);
                    if (warningBanner != null)
                    {
                        warningBanner.GetComponent<Image>().raycastTarget = false;
                        var warning = FindChild(root.transform, "Warning");
                        if (warning != null)
                        {
                            warning.transform.SetParent(warningBanner.transform, false);
                            var warningText = FindFirstLabel(warning);
                            if (warningText != null) warningText.text = "고르지 않은 쪽은 이 판이 끝날 때까지 잠깁니다";
                        }
                        var warningIcon = ApplyOrCreateTowerUpgradeImage(
                            warningBanner.transform, "WarningIcon", skin.TowerUpgradeWarningIcon, -450f, 0f, 44f, 40f, true);
                        if (warningIcon != null) warningIcon.raycastTarget = false;
                        var lockIcon = ApplyOrCreateTowerUpgradeImage(
                            warningBanner.transform, "LockIcon", skin.TowerUpgradeLockIcon, 450f, 0f, 36f, 46f, true);
                        if (lockIcon != null) lockIcon.raycastTarget = false;
                    }

                    SetRaycastsDisabled(root.transform);
                }

        private void ConfigureTowerUpgradeChoiceAssets(GameObject root)
                {
                    if (root == null || skin == null) return;

                    var legacySection = FindChild(root.transform, "SectionTitle");
                    if (legacySection != null) legacySection.SetActive(false);
                    AddTowerUpgradeStateHeader(
                        root.transform,
                        out towerUpgradeChoicePortrait,
                        out towerUpgradeChoiceHeaderTitle,
                        out towerUpgradeChoiceHeaderStatus,
                        "한 장을 고르세요");

                    for (var i = 0; i < towerUpgradeCards.Length; i++)
                    {
                        var card = FindChild(root.transform, "ChoiceCard_" + i);
                        if (card == null) continue;

                        ApplyTowerUpgradeSprite(card, skin.TowerUpgradeChoiceCard, true, 1.8f);
                        foreach (var legacyName in new[] { "AxisIconFallback", "RankBadge", "Text", "InfoPanel", "GainValue", "LossValue" })
                        {
                            var legacy = FindChild(card.transform, legacyName);
                            if (legacy != null) legacy.SetActive(false);
                        }

                        var header = ApplyOrCreateTowerUpgradePanel(
                            card.transform, "CardHeader", 0f, 374f, 316f, 88f,
                            skin.TowerUpgradeChoiceHeader, true, 1.28f);
                        if (header != null)
                        {
                            header.transform.SetAsFirstSibling();
                            header.GetComponent<Image>().raycastTarget = false;
                            towerUpgradeChoiceTitleTexts[i] = ApplyOrCreateTowerUpgradeText(
                                header.transform, "Title", string.Empty,
                                0f, 0f, 264f, 52f, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
                        }

                        var illustrationsGroup = FindChild(card.transform, "IllustrationsGroup");
                        var illustrationsParent = illustrationsGroup != null ? illustrationsGroup.transform : card.transform;
                        towerUpgradeChoiceIllustrations[i] = ApplyOrCreateTowerUpgradeImage(
                            illustrationsParent, "GainIllustration_Pure", null, 0f, 110f, 240f, 240f, true);
                        towerUpgradeChoicePairIllustrations[i] = ApplyOrCreateTowerUpgradeImage(
                            illustrationsParent, "GainIllustration_Pair", null, -77f, 110f, 108f, 108f, true);
                        towerUpgradeChoiceLossIllustrations[i] = ApplyOrCreateTowerUpgradeImage(
                            illustrationsParent, "LossIllustration", null, 77f, 110f, 108f, 108f, true);
                        if (towerUpgradeChoiceIllustrations[i] != null) towerUpgradeChoiceIllustrations[i].raycastTarget = false;
                        if (towerUpgradeChoicePairIllustrations[i] != null) towerUpgradeChoicePairIllustrations[i].raycastTarget = false;
                        if (towerUpgradeChoiceLossIllustrations[i] != null) towerUpgradeChoiceLossIllustrations[i].raycastTarget = false;

                        var badge = ApplyOrCreateTowerUpgradeImage(
                            card.transform, "RankBadgeArt", skin.TowerUpgradeRankBadge, 66f, 293f, 132f, 48f, true);
                        if (badge != null)
                        {
                            badge.raycastTarget = false;
                            towerUpgradeChoiceRankTexts[i] = ApplyOrCreateTowerUpgradeText(
                                badge.transform, "Text", string.Empty,
                                0f, 0f, 116f, 40f, 28, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
                        }

                        towerUpgradeChoiceDescriptionTexts[i] = ApplyOrCreateTowerUpgradeText(
                            card.transform, "Description", string.Empty,
                            0f, -162f, 264f, 96f, 36, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

                        var divider = ApplyOrCreateTowerUpgradePanel(
                            card.transform, "Divider", 0f, -242f, 264f, 4f, null, false);
                        if (divider != null)
                        {
                            divider.GetComponent<Image>().color = ChaosDiceUiPalette.BgWallSlot;
                            divider.GetComponent<Image>().raycastTarget = false;
                        }

                        var gainRow = FindChild(card.transform, "GainRow");
                        var gainParent = gainRow != null ? gainRow.transform : card.transform;
                        var gainY = gainRow != null ? 0f : -302f;
                        towerUpgradeChoiceGainValueIcons[i] = ApplyOrCreateTowerUpgradeImage(
                            gainParent, "GainValueIcon", null, -116f, gainY, 32f, 32f, true);
                        towerUpgradeChoiceGainValueBeforeTexts[i] = ApplyOrCreateTowerUpgradeText(
                            gainParent, "GainValueBefore", string.Empty, -42f, gainY, 96f, 40f, 36,
                            ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
                        towerUpgradeChoiceGainValueArrows[i] = ApplyOrCreateTowerUpgradeImage(
                            gainParent, "GainValueArrow", skin != null ? skin.TowerUpgradeGainValueArrow : null,
                            19f, gainY, 26f, 26f, true);
                        towerUpgradeChoiceGainValueAfterTexts[i] = ApplyOrCreateTowerUpgradeText(
                            gainParent, "GainValueAfter", string.Empty, 84f, gainY, 96f, 40f, 36,
                            ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);

                        var lossRow = FindChild(card.transform, "LossRow");
                        var lossParent = lossRow != null ? lossRow.transform : card.transform;
                        var lossY = lossRow != null ? 0f : -358f;
                        towerUpgradeChoiceLossValueIcons[i] = ApplyOrCreateTowerUpgradeImage(
                            lossParent, "LossValueIcon", null, -116f, lossY, 32f, 32f, true);
                        towerUpgradeChoiceLossValueBeforeTexts[i] = ApplyOrCreateTowerUpgradeText(
                            lossParent, "LossValueBefore", string.Empty, -42f, lossY, 96f, 40f, 36,
                            ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);
                        towerUpgradeChoiceLossValueArrows[i] = ApplyOrCreateTowerUpgradeImage(
                            lossParent, "LossValueArrow", skin != null ? skin.TowerUpgradeLossValueArrow : null,
                            19f, lossY, 26f, 26f, true);
                        towerUpgradeChoiceLossValueAfterTexts[i] = ApplyOrCreateTowerUpgradeText(
                            lossParent, "LossValueAfter", string.Empty, 84f, lossY, 96f, 40f, 36,
                            ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);
                    }

                    towerUpgradeChoicePaidCaption = FindFirstLabel(FindChild(root.transform, "PaidCaption"));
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

                    var handle = ApplyOrCreateTowerUpgradeImage(
                        root, "StateDragHandle", skin.TowerUpgradeHandle, 0f, 580f, 160f, 20f, true);
                    if (handle != null) handle.raycastTarget = false;

                    portrait = ApplyOrCreateTowerUpgradeImage(
                        root, "StatePortrait", null, -415f, 499f, 170f, 170f, true);
                    if (portrait != null) portrait.raycastTarget = false;

                    title = ApplyOrCreateTowerUpgradeText(
                        root, "StateHeaderTitle", titleText,
                        40f, 515f, 620f, 60f, 56, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
                    status = ApplyOrCreateTowerUpgradeText(
                        root, "StateHeaderStatus", string.Empty,
                        -120f, 451f, 300f, 44f, 36, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);

                    var badge = ApplyOrCreateTowerUpgradePanel(
                        root, "StateTierBadge", 119f, 451f, 148f, 58f, null, false);
                    if (badge != null)
                    {
                        var badgeImage = badge.GetComponent<Image>();
                        badgeImage.sprite = null;
                        badgeImage.color = Color.clear;
                        badgeImage.raycastTarget = false;
                        ApplyOrCreateTowerUpgradeText(
                            badge.transform, "Text", string.Empty,
                            0f, 0f, 148f, 48f, 36, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
                    }
                }

        private void RefreshTowerUpgradeAssetHeader(TowerInstance tower, TowerDefinition definition)
                {
                    if (tower == null || definition == null)
                    {
                        return;
                    }

                    var portraitSprite = GetTowerUpgradePortrait(tower.Faction);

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
                    if (towerUpgradeBranchHeaderStatus != null) towerUpgradeBranchHeaderStatus.text = $"슬롯 {tower.Slot + 1} - {tower.Tier + 1}등급 도달";
                    if (towerUpgradeChoiceHeaderTitle != null) towerUpgradeChoiceHeaderTitle.text = "한 장을 고르세요";
                    if (towerUpgradeChoiceHeaderStatus != null) towerUpgradeChoiceHeaderStatus.text = $"갈래 {branchCount}/2 - {tower.Tier + 1}번째 강화";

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
            if (payImage != null)
            {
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
                if (towerUpgradeRailCells[i] != null)
                {
                    towerUpgradeRailCells[i].transform.localScale = selected ? Vector3.one * 1.06f : Vector3.one;
                }

                var cellImage = towerUpgradeRailCells[i] != null ? towerUpgradeRailCells[i].GetComponent<Image>() : null;
                var cellSprite = selected ? skin.TowerUpgradeRailSelected : skin.TowerUpgradeRailNormal;
                if (cellImage != null && cellSprite != null)
                {
                    cellImage.sprite = cellSprite;
                }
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
                        if (towerUpgradeBranchTagTexts[i] != null)
                        {
                            var letter = show ? BranchOffsetLetters[option.BranchId % 6].ToUpperInvariant() : string.Empty;
                            towerUpgradeBranchTagTexts[i].text = show ? letter + " - " + BranchNames[id] : string.Empty;
                        }
                        if (towerUpgradeBranchEffectTexts[i] != null)
                        {
                            towerUpgradeBranchEffectTexts[i].text = show
                                ? $"공격 거동이 바뀌고\n출력 목표가 <b>{UpgradeTuning.BranchPowerRatio:0.00}배</b>가 됩니다"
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
                        var sprite = show ? AbilityIconSprite(TowerBranchIconKey(option.BranchId)) : null;
                        image.sprite = sprite;
                        image.color = Color.white;
                        image.gameObject.SetActive(show && sprite != null);
                    }

                }

        private void RefreshTowerUpgradeAssetChoices(TowerInstance tower, TowerDefinition definition, TowerUpgradeSystem upgrades)
                {
                    if (tower == null || definition == null || upgrades == null)
                    {
                        Debug.LogError("TowerUpgradeOverlay Presenting 카드 갱신 실패: 데이터가 없습니다.");
                        return;
                    }

                    var lossHex = ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.TextSecondary);
                    for (var i = 0; i < towerUpgradeChoiceIllustrations.Length; i++)
                    {
                        var option = upgrades.Options[i];
                        var show = option != null;
                        if (!show)
                        {
                            SetTowerUpgradeChoiceVisible(i, false);
                            continue;
                        }

                        var hasLoss = option.HasLoss;
                        var gainSprite = TowerUpgradeChoiceIllustration(option.GainAxis, tower.Faction);
                        var lossSprite = hasLoss ? TowerUpgradeChoiceIllustration(option.LossAxis, tower.Faction) : null;
                        SetTowerUpgradeChoiceIllustration(towerUpgradeChoiceIllustrations[i], gainSprite, !hasLoss);
                        SetTowerUpgradeChoiceIllustration(towerUpgradeChoicePairIllustrations[i], gainSprite, hasLoss);
                        SetTowerUpgradeChoiceIllustration(towerUpgradeChoiceLossIllustrations[i], lossSprite, hasLoss);

                        if (towerUpgradeChoiceTitleTexts[i] != null)
                            towerUpgradeChoiceTitleTexts[i].text = TowerUpgradeCardTitle(option.GainAxis, tower.Faction);
                        if (towerUpgradeChoiceDescriptionTexts[i] != null)
                        {
                            towerUpgradeChoiceDescriptionTexts[i].text = hasLoss
                                ? $"{AxisName(option.GainAxis, tower.Faction)} <b>+92%</b>\n<color=#{lossHex}>{AxisName(option.LossAxis, tower.Faction)} <b>-15%</b></color>"
                                : $"{AxisName(option.GainAxis, tower.Faction)} <b>+69%</b>";
                        }

                        var gainBefore = AxisValue(tower, definition, tower.Upgrade, option.GainAxis);
                        var preview = CopyUpgradeState(tower.Upgrade);
                        preview.AddGain(option.GainAxis, option.GainAmount);
                        if (hasLoss) preview.AddCut(option.LossAxis);
                        var gainAfter = AxisValue(tower, definition, preview, option.GainAxis);

                        if (towerUpgradeChoiceGainValueBeforeTexts[i] != null)
                            towerUpgradeChoiceGainValueBeforeTexts[i].text = FormatTowerUpgradeCardAxisValue(option.GainAxis, tower.Faction, gainBefore);
                        if (towerUpgradeChoiceGainValueAfterTexts[i] != null)
                            towerUpgradeChoiceGainValueAfterTexts[i].text = FormatTowerUpgradeCardAxisValue(option.GainAxis, tower.Faction, gainAfter);
                        if (towerUpgradeChoiceGainValueIcons[i] != null)
                        {
                            towerUpgradeChoiceGainValueIcons[i].sprite = TowerUpgradeAxisIcon(option.GainAxis, tower.Faction);
                            towerUpgradeChoiceGainValueIcons[i].gameObject.SetActive(towerUpgradeChoiceGainValueIcons[i].sprite != null);
                        }

                        if (hasLoss)
                        {
                            var lossBefore = AxisValue(tower, definition, tower.Upgrade, option.LossAxis);
                            var lossAfter = AxisValue(tower, definition, preview, option.LossAxis);
                            if (towerUpgradeChoiceLossValueBeforeTexts[i] != null)
                                towerUpgradeChoiceLossValueBeforeTexts[i].text = FormatTowerUpgradeCardAxisValue(option.LossAxis, tower.Faction, lossBefore);
                            if (towerUpgradeChoiceLossValueAfterTexts[i] != null)
                                towerUpgradeChoiceLossValueAfterTexts[i].text = FormatTowerUpgradeCardAxisValue(option.LossAxis, tower.Faction, lossAfter);
                        }
                        if (towerUpgradeChoiceLossValueIcons[i] != null)
                        {
                            towerUpgradeChoiceLossValueIcons[i].sprite = hasLoss ? TowerUpgradeAxisIcon(option.LossAxis, tower.Faction) : null;
                            towerUpgradeChoiceLossValueIcons[i].gameObject.SetActive(hasLoss && towerUpgradeChoiceLossValueIcons[i].sprite != null);
                        }

                        SetTowerUpgradeChoiceVisible(i, true);

                        SetTowerUpgradeLossRowVisible(i, hasLoss);
                        if (towerUpgradeChoiceSlashes[i] != null)
                            towerUpgradeChoiceSlashes[i].gameObject.SetActive(hasLoss);

                        var picks = AxisChoiceRank(tower.Upgrade, option.GainAxis);
                        SetTowerUpgradeChoiceRank(i, picks);
                    }
                }

        private Sprite TowerUpgradeChoiceIllustration(AxisKind axis, TowerFaction faction)
                {
                    if (skin == null) return null;
                    switch (axis)
                    {
                        case AxisKind.D: return skin.TowerUpgradeAttackIllustration;
                        case AxisKind.S: return skin.TowerUpgradeSpeedIllustration;
                        case AxisKind.R: return skin.TowerUpgradeRangeIllustration;
                        case AxisKind.M:
                            if (faction == TowerFaction.Alley) return skin.TowerUpgradeCriticalIllustration;
                            if (faction == TowerFaction.Sniper) return skin.TowerUpgradePenetrationIllustration;
                            return skin.TowerUpgradeDurationIllustration;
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

        private static void ApplyTowerUpgradeSprite(GameObject target, Sprite sprite, bool sliced, float ppuMultiplier = 1f)
        {
            if (target == null || sprite == null) return;
            var image = target.GetComponent<Image>();
            if (image == null) return;
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = sliced ? Mathf.Max(0.01f, ppuMultiplier) : 1f;
            image.color = Color.white;
            image.preserveAspect = !sliced;
            var outline = target.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
        }

        private GameObject ApplyOrCreateTowerUpgradePanel(
                    Transform parent,
                    string name,
                    float x,
                    float y,
                    float width,
                    float height,
                    Sprite sprite,
                    bool sliced,
                    float ppuMultiplier = 1f)
                {
                    var existing = FindChild(parent, name);
                    if (existing != null) return existing;

                    var result = AddPixelPanel(parent, name, x, y, width, height, Color.white, sprite);
                    ApplyTowerUpgradeSprite(result, sprite, sliced, ppuMultiplier);
                    return result;
                }

        private Image ApplyOrCreateTowerUpgradeImage(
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
                    if (existing != null) return existing.GetComponent<Image>();

                    var image = AddPixelImage(parent, name, sprite, x, y, width, height, Color.white, preserveAspect);
                    if (image != null) image.raycastTarget = false;
                    return image;
                }

        private TextMeshProUGUI ApplyOrCreateTowerUpgradeText(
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
                    if (existing != null)
                    {
                        // Scene owns existing authored values. Runtime data writes happen in Refresh* methods.
                        return FindFirstLabel(existing);
                    }

                    var label = AddPixelText(parent, name, value, x, y, width, height, fontSize, color, alignment);
                    if (label != null) label.raycastTarget = false;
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
                    if (label == null) return;

                    label.text = tierText;
                }

        private void SetTowerUpgradeChoiceVisible(int index, bool visible)
                {
                    if (index < 0 || index >= towerUpgradeChoiceIllustrations.Length) return;
                    if (towerUpgradeChoiceTitleTexts[index] != null) towerUpgradeChoiceTitleTexts[index].gameObject.SetActive(visible);
                    if (towerUpgradeChoiceDescriptionTexts[index] != null) towerUpgradeChoiceDescriptionTexts[index].gameObject.SetActive(visible);
                    if (towerUpgradeChoiceGainValueBeforeTexts[index] != null) towerUpgradeChoiceGainValueBeforeTexts[index].gameObject.SetActive(visible);
                    if (towerUpgradeChoiceGainValueArrows[index] != null)
                        towerUpgradeChoiceGainValueArrows[index].gameObject.SetActive(visible && towerUpgradeChoiceGainValueArrows[index].sprite != null);
                    if (towerUpgradeChoiceGainValueAfterTexts[index] != null) towerUpgradeChoiceGainValueAfterTexts[index].gameObject.SetActive(visible);
                    if (!visible) SetTowerUpgradeChoiceRank(index, 0);
                    if (!visible)
                    {
                        if (towerUpgradeChoiceIllustrations[index] != null) towerUpgradeChoiceIllustrations[index].gameObject.SetActive(false);
                        if (towerUpgradeChoicePairIllustrations[index] != null) towerUpgradeChoicePairIllustrations[index].gameObject.SetActive(false);
                        if (towerUpgradeChoiceLossIllustrations[index] != null) towerUpgradeChoiceLossIllustrations[index].gameObject.SetActive(false);
                        if (towerUpgradeChoiceGainValueIcons[index] != null) towerUpgradeChoiceGainValueIcons[index].gameObject.SetActive(false);
                        if (towerUpgradeChoiceLossValueIcons[index] != null) towerUpgradeChoiceLossValueIcons[index].gameObject.SetActive(false);

                        SetTowerUpgradeLossRowVisible(index, false);
                        if (towerUpgradeChoiceSlashes[index] != null)
                            towerUpgradeChoiceSlashes[index].gameObject.SetActive(false);
                    }
                }

        private void SetTowerUpgradeChoiceRank(int index, int picks)
                {
                    if (index < 0 || index >= towerUpgradeCards.Length) return;

                    var card = towerUpgradeCards[index];
                    var badgeRoot = FindChild(card != null ? card.transform : null, "RankBadgeArt");
                    var textRoot = FindChild(badgeRoot != null ? badgeRoot.transform : null, "Text");
                    var rankText = towerUpgradeChoiceRankTexts[index] ?? FindFirstLabel(textRoot);
                    towerUpgradeChoiceRankTexts[index] = rankText;

                    var visible = picks > 0 && rankText != null;
                    if (badgeRoot != null) badgeRoot.SetActive(visible);
                    if (textRoot != null) textRoot.SetActive(visible);
                    if (rankText == null) return;

                    rankText.gameObject.SetActive(visible);
                    if (visible) rankText.text = $"누적 {picks}회";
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
                            if (faction == TowerFaction.Sniper) return "관통 수";
                            return "지속 의식";
                        default: return "개체 강화";
                    }
                }

        private Sprite TowerUpgradeAxisIcon(AxisKind axis, TowerFaction faction)
                {
                    var illustration = TowerUpgradeChoiceIllustration(axis, faction);
                    if (illustration != null) return illustration;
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
                        case AxisKind.D: return state.DPicks;
                        case AxisKind.S: return state.SPicks;
                        case AxisKind.R: return state.RPicks;
                        case AxisKind.M: return state.MPicks;
                        default: return 0;
                    }
                }









        private void CacheTowerUpgradeBranchPresentingAssetReferences()
                {
                    if (towerUpgradeBranchRoot != null)
                    {
                        towerUpgradeBranchPortrait = FindChild(towerUpgradeBranchRoot.transform, "StatePortrait")?.GetComponent<Image>();
                        towerUpgradeBranchHeaderTitle = FindFirstLabel(FindChild(towerUpgradeBranchRoot.transform, "StateHeaderTitle"));
                        towerUpgradeBranchHeaderStatus = FindFirstLabel(FindChild(towerUpgradeBranchRoot.transform, "StateHeaderStatus"));
                        for (var i = 0; i < towerUpgradeBranchCards.Length; i++)
                        {
                            var card = towerUpgradeBranchCards[i] ?? FindChild(towerUpgradeBranchRoot.transform, "BranchCard_" + i);
                            towerUpgradeBranchCards[i] = card;
                            towerUpgradeBranchTagTexts[i] = FindFirstLabel(FindChild(card != null ? card.transform : null, "BranchTag"));
                            towerUpgradeBranchTitleTexts[i] = FindFirstLabel(FindChild(card != null ? card.transform : null, "BranchTitle"));
                            towerUpgradeBranchIllustrations[i] = FindChild(card != null ? card.transform : null, "BranchIllustration")?.GetComponent<Image>();
                            towerUpgradeBranchEffectTexts[i] = FindFirstLabel(FindChild(card != null ? card.transform : null, "BranchEffect"));
                            towerUpgradeBranchVisibleTexts[i] = FindFirstLabel(FindChild(card != null ? card.transform : null, "VisibleChange"));
                        }
                    }

                    if (towerUpgradeChoiceRoot == null) return;
                    towerUpgradeChoicePortrait = FindChild(towerUpgradeChoiceRoot.transform, "StatePortrait")?.GetComponent<Image>();
                    towerUpgradeChoiceHeaderTitle = FindFirstLabel(FindChild(towerUpgradeChoiceRoot.transform, "StateHeaderTitle"));
                    towerUpgradeChoiceHeaderStatus = FindFirstLabel(FindChild(towerUpgradeChoiceRoot.transform, "StateHeaderStatus"));
                    towerUpgradeChoicePaidCaption = FindFirstLabel(FindChild(towerUpgradeChoiceRoot.transform, "PaidCaption"));
                    for (var i = 0; i < towerUpgradeCards.Length; i++)
                    {
                        var card = towerUpgradeCards[i] ?? FindChild(towerUpgradeChoiceRoot.transform, "ChoiceCard_" + i);
                        towerUpgradeCards[i] = card;
                        var header = FindChild(card != null ? card.transform : null, "CardHeader");
                        towerUpgradeChoiceTitleTexts[i] = FindFirstLabel(FindChild(header != null ? header.transform : null, "Title"));
                        towerUpgradeChoiceIllustrations[i] = FindChild(card != null ? card.transform : null, "GainIllustration_Pure")?.GetComponent<Image>();
                        towerUpgradeChoicePairIllustrations[i] = FindChild(card != null ? card.transform : null, "GainIllustration_Pair")?.GetComponent<Image>();

                        towerUpgradeChoiceLossIllustrations[i] = FindChild(card != null ? card.transform : null, "LossIllustration")?.GetComponent<Image>();
                        var illustrationsGroup = FindChild(card != null ? card.transform : null, "IllustrationsGroup");
                        towerUpgradeChoiceSlashes[i] = FindChild(illustrationsGroup != null ? illustrationsGroup.transform : null, "Slash")?.GetComponent<Image>();
                        var badge = FindChild(card != null ? card.transform : null, "RankBadgeArt");
                        towerUpgradeChoiceRankTexts[i] = FindFirstLabel(FindChild(badge != null ? badge.transform : null, "Text"));
                        towerUpgradeChoiceDescriptionTexts[i] = FindFirstLabel(FindChild(card != null ? card.transform : null, "Description"));
                        towerUpgradeChoiceGainValueIcons[i] = FindChild(card != null ? card.transform : null, "GainValueIcon")?.GetComponent<Image>();
                        towerUpgradeChoiceGainValueBeforeTexts[i] = FindFirstLabel(FindChild(card != null ? card.transform : null, "GainValueBefore"));
                        towerUpgradeChoiceGainValueArrows[i] = FindChild(card != null ? card.transform : null, "GainValueArrow")?.GetComponent<Image>();
                        towerUpgradeChoiceGainValueAfterTexts[i] = FindFirstLabel(FindChild(card != null ? card.transform : null, "GainValueAfter"));
                        towerUpgradeChoiceLossValueIcons[i] = FindChild(card != null ? card.transform : null, "LossValueIcon")?.GetComponent<Image>();
                        towerUpgradeChoiceLossValueBeforeTexts[i] = FindFirstLabel(FindChild(card != null ? card.transform : null, "LossValueBefore"));
                        towerUpgradeChoiceLossValueArrows[i] = FindChild(card != null ? card.transform : null, "LossValueArrow")?.GetComponent<Image>();
                        towerUpgradeChoiceLossValueAfterTexts[i] = FindFirstLabel(FindChild(card != null ? card.transform : null, "LossValueAfter"));
                    }
                }

        private static void SetTowerUpgradeChoiceIllustration(Image image, Sprite sprite, bool visible)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.color = Color.white;
            image.gameObject.SetActive(visible && sprite != null);
        }

        private void SetTowerUpgradeLossRowVisible(int index, bool visible)
        {
            if (towerUpgradeChoiceLossValueIcons[index] != null)
                towerUpgradeChoiceLossValueIcons[index].gameObject.SetActive(visible && towerUpgradeChoiceLossValueIcons[index].sprite != null);
            if (towerUpgradeChoiceLossValueBeforeTexts[index] != null)
                towerUpgradeChoiceLossValueBeforeTexts[index].gameObject.SetActive(visible);
            if (towerUpgradeChoiceLossValueArrows[index] != null)
                towerUpgradeChoiceLossValueArrows[index].gameObject.SetActive(visible && towerUpgradeChoiceLossValueArrows[index].sprite != null);
            if (towerUpgradeChoiceLossValueAfterTexts[index] != null)
                towerUpgradeChoiceLossValueAfterTexts[index].gameObject.SetActive(visible);
        }
}
}
