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


        private readonly Image[] towerUpgradeChoiceBackgrounds = new Image[3];
        private readonly Sprite[] towerUpgradeChoiceDefaultBackgrounds = new Sprite[3];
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

                    var tierText = tower.Tier <= 0 ? "\uAE30\uBCF8" : "\uD2F0\uC5B4 " + tower.Tier;
                    var branchCount = (tower.Upgrade.Branch1 >= 0 ? 1 : 0) + (tower.Upgrade.Branch2 >= 0 ? 1 : 0);
                    if (towerUpgradeBranchHeaderTitle != null) towerUpgradeBranchHeaderTitle.text = "\uAC15\uD654 \uBD84\uAE30\uB97C \uC120\uD0DD\uD558\uC138\uC694";
                    if (towerUpgradeBranchHeaderStatus != null) towerUpgradeBranchHeaderStatus.text = $"\uC2AC\uB86F {tower.Slot + 1} - \uD2F0\uC5B4 {tower.Tier + 1} \uB2EC\uC131";
                    if (towerUpgradeChoiceHeaderTitle != null) towerUpgradeChoiceHeaderTitle.text = "\uCE74\uB4DC 1\uC7A5 \uC120\uD0DD";
                    if (towerUpgradeChoiceHeaderStatus != null) towerUpgradeChoiceHeaderStatus.text = $"\uBD84\uAE30 {branchCount}/2 - \uAC15\uD654 \uB2E8\uACC4 {tower.Tier + 1}";

                    SetTowerUpgradeStateTier(towerUpgradeBranchRoot, tierText);
                    SetTowerUpgradeStateTier(towerUpgradeChoiceRoot, tierText);
                }

        private void RefreshTowerUpgradeAssetQuote(int selectedSlot)
        {
            if (skin == null)
            {
                return;
            }

            for (var i = 0; i < SlotLayout.Count; i++)
            {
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
            }
        }

        private void RefreshTowerUpgradeAssetBranches(TowerInstance tower, TowerUpgradeSystem upgrades)
        {
            for (var i = 0; i < towerUpgradeBranchIllustrations.Length; i++)
            {
                var option = upgrades != null ? upgrades.Options[i] : null;
                var show = option != null;
                // TODO(data): move branch copy to balance data after branch lock.
                var id = show ? Mathf.Clamp(option.BranchId, 0, BranchNames.Length - 1) : 0;

                if (towerUpgradeBranchTitleTexts[i] != null)
                {
                    towerUpgradeBranchTitleTexts[i].text = show ? BranchNames[id] : string.Empty;
                }
                if (towerUpgradeBranchTagTexts[i] != null)
                {
                    var letter = show ? TowerBranchPresentation.Letter(option.BranchId).ToUpperInvariant() : string.Empty;
                    towerUpgradeBranchTagTexts[i].text = show ? letter + " - " + BranchNames[id] : string.Empty;
                }
                if (towerUpgradeBranchEffectTexts[i] != null)
                {
                    towerUpgradeBranchEffectTexts[i].text = show ? BranchEffects[id] : string.Empty;
                }
                if (towerUpgradeBranchVisibleTexts[i] != null)
                {
                    towerUpgradeBranchVisibleTexts[i].text = show ? BranchVisuals[id] : string.Empty;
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
                        Debug.LogError("TowerUpgradeOverlay Presenting refresh failed: data is missing.");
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
                        var portrait = GetTowerUpgradePortrait(tower.Faction);
                        SetTowerUpgradeChoiceIllustration(towerUpgradeChoiceIllustrations[i], portrait, portrait != null);

                        if (towerUpgradeChoiceTitleTexts[i] != null)
                            towerUpgradeChoiceTitleTexts[i].text = TowerUpgradeCardTitle(option.GainAxis, tower.Faction);
                        if (towerUpgradeChoiceDescriptionTexts[i] != null)
                        {
                            towerUpgradeChoiceDescriptionTexts[i].text = hasLoss
                                ? $"{AxisName(option.GainAxis, definition)} <b>+92%</b>\n<color=#{lossHex}>{AxisName(option.LossAxis, definition)} <b>-15%</b></color>"
                                : $"{AxisName(option.GainAxis, definition)} <b>+69%</b>";
                        }

                        var gainBefore = AxisValue(tower, definition, tower.Upgrade, option.GainAxis);
                        var preview = CopyUpgradeState(tower.Upgrade);
                        preview.ApplyCardGain(option, tower.Faction);
                        if (hasLoss) preview.AddCut(option.LossAxis);
                        var gainAfter = AxisValue(tower, definition, preview, option.GainAxis);

                        if (towerUpgradeChoiceGainValueBeforeTexts[i] != null)
                            towerUpgradeChoiceGainValueBeforeTexts[i].text = FormatTowerUpgradeCardAxisValue(option.GainAxis, definition, gainBefore);
                        if (towerUpgradeChoiceGainValueAfterTexts[i] != null)
                            towerUpgradeChoiceGainValueAfterTexts[i].text = FormatTowerUpgradeCardAxisValue(option.GainAxis, definition, gainAfter);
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
                                towerUpgradeChoiceLossValueBeforeTexts[i].text = FormatTowerUpgradeCardAxisValue(option.LossAxis, definition, lossBefore);
                            if (towerUpgradeChoiceLossValueAfterTexts[i] != null)
                                towerUpgradeChoiceLossValueAfterTexts[i].text = FormatTowerUpgradeCardAxisValue(option.LossAxis, definition, lossAfter);
                        }
                        if (towerUpgradeChoiceLossValueIcons[i] != null)
                        {
                            towerUpgradeChoiceLossValueIcons[i].sprite = hasLoss ? TowerUpgradeAxisIcon(option.LossAxis, tower.Faction) : null;
                            towerUpgradeChoiceLossValueIcons[i].gameObject.SetActive(hasLoss && towerUpgradeChoiceLossValueIcons[i].sprite != null);
                        }

                        SetTowerUpgradeChoiceVisible(i, true);

                        SetTowerUpgradeLossRowVisible(i, hasLoss);

                        var picks = AxisChoiceRank(tower.Upgrade, option.GainAxis);
                        SetTowerUpgradeChoiceRank(i, picks);
                    }
                }

        private void RefreshTowerUpgradeAssetDraftChoices(TowerUpgradeSystem upgrades)
        {
            if (upgrades == null) return;
            var gainHex = ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.UpgradeGainText);
            var lossHex = ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.UpgradeLossText);

            for (var i = 0; i < towerUpgradeChoiceIllustrations.Length; i++)
            {
                var option = upgrades.Options[i];
                if (option == null)
                {
                    SetTowerUpgradeChoiceVisible(i, false);
                    continue;
                }

                SetTowerUpgradeChoiceVisible(i, true);
                var cardBackground = towerUpgradeChoiceBackgrounds[i];
                if (cardBackground != null)
                {
                    var cardBackgroundSprite = option.IsSummon
                        ? towerUpgradeChoiceDefaultBackgrounds[i]
                        : skin != null && skin.TowerUpgradeChoiceUpgradeBackground != null
                            ? skin.TowerUpgradeChoiceUpgradeBackground
                            : towerUpgradeChoiceDefaultBackgrounds[i];
                    if (cardBackgroundSprite != null) cardBackground.sprite = cardBackgroundSprite;
                }
                var board = manager != null ? manager.Board : null;
                var targetTower = !option.IsSummon && board != null && option.TargetSlot >= 0
                    ? board.GetTowerAtSlot(option.TargetSlot)
                    : null;
                var targetDefinition = targetTower != null && board != null
                    ? board.GetDefinition(targetTower)
                    : null;
                var targetStillMatches = option.IsSummon
                    ? board != null && option.TargetSlot >= 0 && board.GetTowerAtSlot(option.TargetSlot) == null
                    : targetTower != null
                      && (option.TargetTowerId <= 0 || targetTower.Id == option.TargetTowerId)
                      && targetDefinition != null;

                if (towerUpgradeChoiceTitleTexts[i] != null)
                {
                    if (option.IsSummon)
                    {
                        var summonDefinition = board != null ? board.GetDefinition(option.SummonFaction) : null;
                        var summonName = FactionName(option.SummonFaction, summonDefinition);
                        towerUpgradeChoiceTitleTexts[i].text =
                            $"\uC18C\uD658 - \uC2AC\uB86F {Mathf.Max(0, option.TargetSlot) + 1}";
                        if (towerUpgradeChoiceDescriptionTexts[i] != null)
                        {
                            towerUpgradeChoiceDescriptionTexts[i].text =
                                $"{summonName}\n\uBE48 \uC2AC\uB86F\uC5D0 \uC18C\uD658";
                        }
                    }
                    else if (!targetStillMatches)
                    {
                        towerUpgradeChoiceTitleTexts[i].text =
                            $"\uAC15\uD654 - \uC2AC\uB86F {Mathf.Max(0, option.TargetSlot) + 1}";
                        if (towerUpgradeChoiceDescriptionTexts[i] != null)
                        {
                            towerUpgradeChoiceDescriptionTexts[i].text =
                                "\uB300\uC0C1 \uD3EC\uD0D1\uC774 \uBC14\uB00C\uC5B4 \uC120\uD0DD\uD560 \uC218 \uC5C6\uC2B5\uB2C8\uB2E4";
                        }
                    }
                    else
                    {
                        towerUpgradeChoiceTitleTexts[i].text =
                            $"\uAC15\uD654 - \uC2AC\uB86F {targetTower.Slot + 1}";
                        if (towerUpgradeChoiceDescriptionTexts[i] != null)
                        {
                            if (option.Kind == UpgradeCardKind.Branch)
                            {
                                var branchId = Mathf.Clamp(option.BranchId, 0, BranchNames.Length - 1);
                                towerUpgradeChoiceDescriptionTexts[i].text =
                                    $"{BranchNames[branchId]}\n{BranchEffects[branchId]}";
                            }
                            else
                            {
                                var gainEffect = $"{AxisName(option.GainAxis, targetDefinition)} \uAC15\uD654";
                                var effect = option.HasLoss
                                    ? $"<color=#{gainHex}>{gainEffect}</color>\n<color=#{lossHex}>{AxisName(option.LossAxis, targetDefinition)} \uAC10\uC18C</color>"
                                    : $"<color=#{gainHex}>{gainEffect}</color>";
                                towerUpgradeChoiceDescriptionTexts[i].text = effect;
                            }
                        }
                    }
                }

                var towerSprite = option.IsSummon
                    ? GetTowerUpgradePortrait(option.SummonFaction)
                    : targetTower != null ? GetTowerUpgradePortrait(targetTower.Faction) : null;
                var showTowerPortrait = towerSprite != null;
                SetTowerUpgradeChoiceIllustration(
                    towerUpgradeChoiceIllustrations[i],
                    showTowerPortrait ? towerSprite : null,
                    showTowerPortrait);

                if (towerUpgradeChoiceGainValueBeforeTexts[i] != null)
                    towerUpgradeChoiceGainValueBeforeTexts[i].color = ChaosDiceUiPalette.TextSecondary;
                if (towerUpgradeChoiceGainValueAfterTexts[i] != null)
                    towerUpgradeChoiceGainValueAfterTexts[i].color = ChaosDiceUiPalette.UpgradeGainText;
                SetTowerUpgradeChoiceValueArrowSecondary(towerUpgradeChoiceGainValueArrows[i]);
                if (towerUpgradeChoiceLossValueBeforeTexts[i] != null)
                    towerUpgradeChoiceLossValueBeforeTexts[i].color = ChaosDiceUiPalette.TextSecondary;
                if (towerUpgradeChoiceLossValueAfterTexts[i] != null)
                    towerUpgradeChoiceLossValueAfterTexts[i].color = ChaosDiceUiPalette.UpgradeLossText;
                SetTowerUpgradeChoiceValueArrowSecondary(towerUpgradeChoiceLossValueArrows[i]);

                if (towerUpgradeChoiceGainValueBeforeTexts[i] != null)
                    towerUpgradeChoiceGainValueBeforeTexts[i].gameObject.SetActive(false);
                if (towerUpgradeChoiceGainValueAfterTexts[i] != null)
                    towerUpgradeChoiceGainValueAfterTexts[i].gameObject.SetActive(false);
                if (towerUpgradeChoiceGainValueArrows[i] != null)
                    towerUpgradeChoiceGainValueArrows[i].gameObject.SetActive(false);
                if (towerUpgradeChoiceGainValueIcons[i] != null)
                    towerUpgradeChoiceGainValueIcons[i].gameObject.SetActive(false);
                if (towerUpgradeChoiceLossValueBeforeTexts[i] != null)
                    towerUpgradeChoiceLossValueBeforeTexts[i].gameObject.SetActive(false);
                if (towerUpgradeChoiceLossValueAfterTexts[i] != null)
                    towerUpgradeChoiceLossValueAfterTexts[i].gameObject.SetActive(false);
                if (towerUpgradeChoiceLossValueArrows[i] != null)
                    towerUpgradeChoiceLossValueArrows[i].gameObject.SetActive(false);
                SetTowerUpgradeLossRowVisible(i, false);
                SetTowerUpgradeChoiceRank(i, 0);

                if (!option.IsSummon
                    && option.Kind != UpgradeCardKind.Branch
                    && targetStillMatches)
                {
                    var preview = CopyUpgradeState(targetTower.Upgrade);
                    preview.ApplyCardGain(option, targetTower.Faction);
                    if (option.HasLoss)
                    {
                        // The normal preview is deterministic and mirrors the base
                        // upgrade calculation. Runtime loss-suppression rules remain
                        // an apply-time random outcome and are not rolled by the UI.
                        preview.AddCut(option.LossAxis);
                    }

                    var gainBefore = AxisValue(targetTower, targetDefinition, targetTower.Upgrade, option.GainAxis);
                    var gainAfter = AxisValue(targetTower, targetDefinition, preview, option.GainAxis);
                    if (towerUpgradeChoiceGainValueBeforeTexts[i] != null)
                    {
                        towerUpgradeChoiceGainValueBeforeTexts[i].text =
                            FormatTowerUpgradeCardAxisValue(option.GainAxis, targetDefinition, gainBefore);
                        towerUpgradeChoiceGainValueBeforeTexts[i].gameObject.SetActive(true);
                    }
                    if (towerUpgradeChoiceGainValueAfterTexts[i] != null)
                    {
                        towerUpgradeChoiceGainValueAfterTexts[i].text =
                            FormatTowerUpgradeCardAxisValue(option.GainAxis, targetDefinition, gainAfter);
                        towerUpgradeChoiceGainValueAfterTexts[i].gameObject.SetActive(true);
                    }
                    if (towerUpgradeChoiceGainValueArrows[i] != null)
                        towerUpgradeChoiceGainValueArrows[i].gameObject.SetActive(towerUpgradeChoiceGainValueArrows[i].sprite != null);
                    if (towerUpgradeChoiceGainValueIcons[i] != null)
                    {
                        towerUpgradeChoiceGainValueIcons[i].sprite = TowerUpgradeAxisIcon(option.GainAxis, targetTower.Faction);
                        towerUpgradeChoiceGainValueIcons[i].gameObject.SetActive(towerUpgradeChoiceGainValueIcons[i].sprite != null);
                    }

                    if (option.HasLoss)
                    {
                        var lossBefore = AxisValue(targetTower, targetDefinition, targetTower.Upgrade, option.LossAxis);
                        var lossAfter = AxisValue(targetTower, targetDefinition, preview, option.LossAxis);
                        if (towerUpgradeChoiceLossValueBeforeTexts[i] != null)
                            towerUpgradeChoiceLossValueBeforeTexts[i].text =
                                FormatTowerUpgradeCardAxisValue(option.LossAxis, targetDefinition, lossBefore);
                        if (towerUpgradeChoiceLossValueAfterTexts[i] != null)
                            towerUpgradeChoiceLossValueAfterTexts[i].text =
                                FormatTowerUpgradeCardAxisValue(option.LossAxis, targetDefinition, lossAfter);
                        if (towerUpgradeChoiceLossValueIcons[i] != null)
                        {
                            towerUpgradeChoiceLossValueIcons[i].sprite = TowerUpgradeAxisIcon(option.LossAxis, targetTower.Faction);
                            towerUpgradeChoiceLossValueIcons[i].gameObject.SetActive(towerUpgradeChoiceLossValueIcons[i].sprite != null);
                        }
                        SetTowerUpgradeLossRowVisible(i, true);
                    }
                }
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
                        if (towerUpgradeChoiceGainValueIcons[index] != null) towerUpgradeChoiceGainValueIcons[index].gameObject.SetActive(false);
                        if (towerUpgradeChoiceLossValueIcons[index] != null) towerUpgradeChoiceLossValueIcons[index].gameObject.SetActive(false);

                        SetTowerUpgradeLossRowVisible(index, false);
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
                    if (visible) rankText.text = $"\uC911\uCCA9 {picks}";
                }

        private static string TowerUpgradeCardTitle(AxisKind axis, TowerFaction faction)
                {
                    switch (axis)
                    {
                        case AxisKind.D: return "\uACF5\uACA9\uB825 \uAC15\uD654";
                        case AxisKind.S: return "\uC5F0\uC0AC \uC18D\uB3C4";
                        case AxisKind.R: return "\uC0AC\uAC70\uB9AC \uC99D\uAC00";
                        case AxisKind.M:
                            if (faction == TowerFaction.Alley) return "\uCE58\uBA85\uD0C0 \uAC01\uC778";
                            if (faction == TowerFaction.Sniper) return "\uAD00\uD1B5 \uB300\uC0C1 \uC99D\uAC00";
                            return "\uC7A5\uD310 \uC9C0\uC18D\uC2DC\uAC04 \uC99D\uAC00";
                        default: return "\uD3EC\uD0D1 \uAC15\uD654";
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
                        var background = card != null ? card.GetComponent<Image>() : null;
                        if (towerUpgradeChoiceBackgrounds[i] != background)
                        {
                            towerUpgradeChoiceBackgrounds[i] = background;
                            // Keep the authored summon background when references are recached
                            // while this same card is displaying the upgrade background.
                            towerUpgradeChoiceDefaultBackgrounds[i] = background != null ? background.sprite : null;
                        }
                        var header = FindChild(card != null ? card.transform : null, "CardHeader");
                        towerUpgradeChoiceTitleTexts[i] = FindFirstLabel(FindChild(header != null ? header.transform : null, "Title"));
                        towerUpgradeChoiceIllustrations[i] = FindChild(card != null ? card.transform : null, "GainIllustration_Pure")?.GetComponent<Image>();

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

        private void SetTowerUpgradeChoiceValueArrowSecondary(Image image)
        {
            if (image == null) return;
            if (skin == null || skin.TowerUpgradeLossValueArrow == null)
            {
                Debug.LogError("TowerUpgrade choice secondary value arrow sprite is missing.");
                return;
            }

            // This sprite already contains #554A39 pixels. A second brown tint
            // multiplies those pixels and makes the displayed arrow too dark.
            image.sprite = skin.TowerUpgradeLossValueArrow;
            image.color = Color.white;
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
