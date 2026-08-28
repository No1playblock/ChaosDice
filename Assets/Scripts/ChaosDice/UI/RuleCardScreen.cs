using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;
using StringComparison = System.StringComparison;

namespace ChaosDice
{
    internal sealed class RuleCardScreen
    {
        private readonly System.Func<ChaosDiceUiSkin> skinAccessor;
        private readonly System.Func<GameLoopManager> managerAccessor;
        private readonly System.Func<Canvas> canvasAccessor;
        private readonly System.Func<GameObject> rulePanelAccessor;
        private readonly System.Func<TextMeshProUGUI> ruleTextAccessor;
        private readonly System.Action<TextMeshProUGUI> ruleTextSetter;
        private readonly System.Func<string, Sprite> augmentFamilySprite;
        private readonly System.Func<Transform, string, System.Action, Color, UiCommand, int, Button> makeButton;
        private readonly System.Action<Image, Sprite, Color> applyAspectSprite;
        private readonly System.Action<string, string> setButtonLabel;
        private readonly System.Action<Image, Sprite, Color> applySlicedSprite;

        internal RuleCardScreen(
            System.Func<ChaosDiceUiSkin> skinAccessor,
            System.Func<GameLoopManager> managerAccessor,
            System.Func<Canvas> canvasAccessor,
            System.Func<GameObject> rulePanelAccessor,
            System.Func<TextMeshProUGUI> ruleTextAccessor,
            System.Action<TextMeshProUGUI> ruleTextSetter,
            System.Func<string, Sprite> augmentFamilySprite,
            System.Func<Transform, string, System.Action, Color, UiCommand, int, Button> makeButton,
            System.Action<Image, Sprite, Color> applyAspectSprite,
            System.Action<string, string> setButtonLabel,
            System.Action<Image, Sprite, Color> applySlicedSprite)
        {
            this.skinAccessor = skinAccessor ?? throw new System.ArgumentNullException(nameof(skinAccessor));
            this.managerAccessor = managerAccessor ?? throw new System.ArgumentNullException(nameof(managerAccessor));
            this.canvasAccessor = canvasAccessor ?? throw new System.ArgumentNullException(nameof(canvasAccessor));
            this.rulePanelAccessor = rulePanelAccessor ?? throw new System.ArgumentNullException(nameof(rulePanelAccessor));
            this.ruleTextAccessor = ruleTextAccessor ?? throw new System.ArgumentNullException(nameof(ruleTextAccessor));
            this.ruleTextSetter = ruleTextSetter ?? throw new System.ArgumentNullException(nameof(ruleTextSetter));
            this.augmentFamilySprite = augmentFamilySprite ?? throw new System.ArgumentNullException(nameof(augmentFamilySprite));
            this.makeButton = makeButton ?? throw new System.ArgumentNullException(nameof(makeButton));
            this.applyAspectSprite = applyAspectSprite ?? throw new System.ArgumentNullException(nameof(applyAspectSprite));
            this.setButtonLabel = setButtonLabel ?? throw new System.ArgumentNullException(nameof(setButtonLabel));
            this.applySlicedSprite = applySlicedSprite ?? throw new System.ArgumentNullException(nameof(applySlicedSprite));
        }

        private ChaosDiceUiSkin skin => skinAccessor();
        private GameLoopManager manager => managerAccessor();
        private Canvas canvas => canvasAccessor();
        private GameObject rulePanel => rulePanelAccessor();
        private TextMeshProUGUI ruleText
        {
            get => ruleTextAccessor();
            set => ruleTextSetter(value);
        }

        private Sprite AugmentFamilySprite(string iconId) => augmentFamilySprite(iconId);
        private Button MakeButton(Transform parent, string label, System.Action action, Color color,
            UiCommand command = UiCommand.None, int param = 0) =>
            makeButton(parent, label, action, color, command, param);
        private void ApplyAspectSprite(Image image, Sprite sprite, Color fallbackColor) =>
            applyAspectSprite(image, sprite, fallbackColor);
        private void SetButtonLabel(string buttonName, string label) => setButtonLabel(buttonName, label);
        private void ApplySlicedSprite(Image image, Sprite sprite, Color fallbackColor) =>
            applySlicedSprite(image, sprite, fallbackColor);
        internal GameObject CreateRuleSizedPanel(Transform parent)
        {
            var panel = CreatePanel("RuleDraft", parent, new Color(0f, 0f, 0f, 0.72f));
            Stretch(panel.GetComponent<RectTransform>());
            AddPixelImage(panel.transform, "RuleTitleImage", skin != null ? skin.RuleTitleAugmentSelect : null, 0, 365, 560, 118, Color.white, true);
            ruleText = AddPixelText(panel.transform, "RuleSubtitle", "\uC774\uBC88 \uBE4C\uB4DC\uB97C \uC815\uD560 \uC99D\uAC15\uC744 \uD558\uB098 \uC120\uD0DD\uD558\uC138\uC694", 0, 282, 720, 58, 31, CreamText(), TextAlignmentOptions.Center);
            AddPixelImage(panel.transform, "RulePawLeft", skin != null ? skin.LeaderboardPawTitleIcon : null, -268.6f, 282, 42, 42, Color.white, true);
            AddPixelImage(panel.transform, "RulePawRight", skin != null ? skin.LeaderboardPawTitleIcon : null, 268.6f, 282, 42, 42, Color.white, true);

            AddRuleCard(panel.transform, 0, "\uD751\uBB18 \uC7A5\uD310 \uAC15\uD654", "Gold", "\uD751\uBB18\uC758 \uC7A5\uD310 \uD06C\uAE30\uAC00\n20% \uC99D\uAC00\uD558\uACE0,\n\uC9C0\uC18D \uC2DC\uAC04\uC774 1\uCD08 \uC99D\uAC00\uD569\uB2C8\uB2E4.", -350, -95);
            AddRuleCard(panel.transform, 1, "\uB9AC\uB864 \uBCF4\uC874", "Silver", "\uB9AC\uB864 \uC2DC \uBCF4\uC720 \uC8FC\uC0AC\uC704 \uC911\n1\uAC1C\uB97C \uC720\uC9C0\uD569\uB2C8\uB2E4.", 0, -95);
            AddRuleCard(panel.transform, 2, "\uC7AD\uD31F \uD655\uB960 UP", "Platinum", "\uC57C\uCD94 \uB3C4\uBC15\uC5D0\uC11C\n\uC7AD\uD31F\uC774 \uB098\uC62C \uD655\uB960\uC774\n15% \uC99D\uAC00\uD569\uB2C8\uB2E4.", 350, -95);
            return panel;
        }

        private void AddRuleCard(Transform parent, int index, string title, string tier, string description, float x, float y)
        {
            var card = AddPixelPanel(parent, GetRuleCardName(index), x, y, 330, 592, Color.white, RuleCardSprite(tier));
            card.AddComponent<Button>();
            SetUiCommand(card, UiCommand.RuleChoice, index);
            AddPixelImage(card.transform, "TierBadge", RuleTierIconSprite(tier), 0, 282, 85.76f, 85.76f, Color.white, true);
            AddPixelText(card.transform, "Title", title, -4, 11, 286, 82, 37, RuleTitleColor(tier), TextAlignmentOptions.Center);
            // The legacy name is scene-baked; runtime refresh fills this with the augment family icon.
            AddPixelImage(card.transform, "TierIcon", null, 0, 152, 157.19f, 157.19f, Color.white, true);
            AddPixelText(card.transform, "Description", description, 0, -118, 278, 176, 25, RuleDescriptionColor(tier), TextAlignmentOptions.Center);
            AddRuleBranchContainer(card.transform, tier);
            MakeRuleRefreshButton(parent, GetRuleRefreshButtonName(index), tier, RuleRefreshX(tier, x), -455);
        }

        private void AddRuleBranchContainer(Transform card, string tier)
        {
            var branch = new GameObject("Branch", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            branch.transform.SetParent(card, false);
            var branchRect = branch.GetComponent<RectTransform>();
            branchRect.anchorMin = new Vector2(0.5f, 0.5f);
            branchRect.anchorMax = new Vector2(0.5f, 0.5f);
            branchRect.pivot = new Vector2(0.5f, 0.5f);
            branchRect.anchoredPosition = new Vector2(1.49f, -32.40f);
            branchRect.sizeDelta = new Vector2(296.99f, 35.21f);

            var layout = branch.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 8f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            AddRuleBranchPanel(branch.transform, "BranchPanel", tier, GetDefaultRuleBranchName(tier));
        }

        private void AddRuleBranchPanel(Transform branchRoot, string panelName, string tier, string branchName)
        {
            var branchPanel = AddPixelPanel(branchRoot, panelName, 0, 0, 100f, 35.21f, RuleBranchPanelColor(tier), null);
            var branchText = AddPixelText(branchPanel.transform, "BranchText", branchName, 0, 0, 100f, 35.21f, 18f, Color.white, TextAlignmentOptions.Center);
            branchText.raycastTarget = false;
        }

        private void MakeRuleRefreshButton(Transform parent, string commandName, string tier, float x, float y)
        {
            var buttonObject = AddPixelPanel(parent, commandName, x, y, 185.09f, 95.63f, Color.white, RuleRefreshSprite(tier));
            AddPixelImage(buttonObject.transform, "Icon", skin != null ? skin.RuleRefreshIcon : null, 0f, 0f, 56f, 56f, Color.white, true);
            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            SetUiCommand(buttonObject, UiCommand.RuleRefresh, commandName == "RuleRefresh_1" ? 1 : commandName == "RuleRefresh_2" ? 2 : 0);
            SetRuleRefreshButtonState(buttonObject, true);
        }

        private static float RuleRefreshX(string tier, float cardX)
        {
            return tier == "Gold" ? cardX + 16f : cardX;
        }

        private Sprite RuleCardSprite(string tier)
        {
            if (skin == null)
            {
                return null;
            }

            return tier == "Platinum" ? skin.RuleCardPlatinum : tier == "Silver" ? skin.RuleCardSilver : skin.RuleCardGold;
        }

        private Sprite RuleRefreshSprite(string tier)
        {
            if (skin == null)
            {
                return null;
            }

            return tier == "Platinum" ? skin.RuleRefreshPlatinum : tier == "Silver" ? skin.RuleRefreshSilver : skin.RuleRefreshGold;
        }

        private Sprite RuleBadgeSprite(string tier)
        {
            if (skin == null)
            {
                return null;
            }

            return tier == "Platinum" ? skin.RuleBadgePlatinum : tier == "Silver" ? skin.RuleBadgeSilver : skin.RuleBadgeGold;
        }

        private Sprite RuleTierIconSprite(string tier)
        {
            if (skin == null)
            {
                return null;
            }

            return tier == "Platinum" ? skin.RuleTierIconPlatinum : tier == "Silver" ? skin.RuleTierIconSilver : skin.RuleTierIconGold;
        }

        private static Color RuleTint(string tier)
        {
            return tier == "Platinum" ? new Color(0.98f, 0.86f, 1f, 1f) : tier == "Silver" ? new Color(0.96f, 0.92f, 0.84f, 1f) : new Color(1f, 0.88f, 0.50f, 1f);
        }

        private static Color RuleRefreshTint(string tier)
        {
            return tier == "Platinum" ? new Color(0.50f, 0.22f, 0.78f, 1f) : tier == "Silver" ? new Color(0.38f, 0.39f, 0.40f, 1f) : new Color(0.76f, 0.49f, 0.08f, 1f);
        }

        private static Color RuleRefreshDisabledColor()
        {
            return new Color(0.562f, 0.562f, 0.562f, 1f);
        }

        private static Color RuleBranchPanelColor(string tier)
        {
            if (tier == "Platinum")
            {
                return new Color(0.43f, 0.24f, 0.68f, 0.92f);
            }

            if (tier == "Silver")
            {
                return new Color(0.33f, 0.33f, 0.34f, 0.92f);
            }

            return new Color(0.72f, 0.43f, 0.08f, 0.92f);
        }

        private static string GetDefaultRuleBranchName(string tierName)
        {
            return "갈래";
        }

        private static Color RulePillColor(string tier)
        {
            return tier == "Gold" ? new Color(1f, 1f, 1f, 0.94f) : Color.white;
        }

        private static Color RuleTitleColor(string tier)
        {
            return tier == "Platinum" ? new Color(0.16f, 0.12f, 0.48f, 1f) : InkText();
        }

        private static Color RuleDescriptionColor(string tier)
        {
            return tier == "Platinum" ? new Color(0.10f, 0.09f, 0.20f, 1f) : InkText();
        }

        private GameObject CreateRulePanel(Transform parent)
        {
            var panel = CreatePanel("RuleDraft", parent, new Color(0.07f, 0.08f, 0.12f, 0.96f));
            Stretch(panel.GetComponent<RectTransform>(), 72f, 72f, 72f, 72f);
            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(44, 44, 64, 64);
            layout.spacing = 24;

            AddLabel(panel.transform, "RULE DRAFT", 50, TextAlignmentOptions.Center);
            ruleText = AddLabel(panel.transform, string.Empty, 28, TextAlignmentOptions.Center);
            MakeButton(panel.transform, GetRuleCardName(0), () => GameLoopRequestBus.RequestRuleChoice(0), new Color(0.95f, 0.66f, 0.20f), UiCommand.RuleChoice, 0);
            MakeButton(panel.transform, GetRuleRefreshButtonName(0), () => RefreshRuleChoice(0), new Color(0.72f, 0.50f, 0.16f), UiCommand.RuleRefresh, 0);
            MakeButton(panel.transform, GetRuleCardName(1), () => GameLoopRequestBus.RequestRuleChoice(1), new Color(0.30f, 0.66f, 0.96f), UiCommand.RuleChoice, 1);
            MakeButton(panel.transform, GetRuleRefreshButtonName(1), () => RefreshRuleChoice(1), new Color(0.46f, 0.48f, 0.52f), UiCommand.RuleRefresh, 1);
            MakeButton(panel.transform, GetRuleCardName(2), () => GameLoopRequestBus.RequestRuleChoice(2), new Color(0.35f, 0.82f, 0.56f), UiCommand.RuleChoice, 2);
            MakeButton(panel.transform, GetRuleRefreshButtonName(2), () => RefreshRuleChoice(2), new Color(0.45f, 0.22f, 0.70f), UiCommand.RuleRefresh, 2);
            return panel;
        }

        internal void RefreshRule()
        {
            if (ruleText != null)
            {
                ruleText.text = "\uC774\uBC88 \uBE4C\uB4DC\uB97C \uC815\uD560 \uC99D\uAC15\uC744 \uD558\uB098 \uC120\uD0DD\uD558\uC138\uC694";
            }

            if (manager == null || manager.Rules == null || manager.State != GameState.PrepPhase || !manager.Rules.IsPanelOpen)
            {
                return;
            }

            RefreshRuleCard(0, manager.Rules.GetDraftChoice(0));
            RefreshRuleCard(1, manager.Rules.GetDraftChoice(1));
            RefreshRuleCard(2, manager.Rules.GetDraftChoice(2));
        }

        private void RefreshRuleCard(int index, RuleDefinition rule)
        {
            if (rulePanel == null || rule == null)
            {
                return;
            }

            var card = FindRuleCard(index);
            if (card == null)
            {
                SetButtonLabel(GetRuleCardName(index), $"{rule.RuleName}\n{GetRuleTierName(rule.Tier)}\n{rule.Description}");
                return;
            }

            var title = FindFirstLabel(FindChild(card.transform, "Title")) ?? FindLabel(card, 0);
            var tierName = GetRuleTierName(rule.Tier);
            RefreshRuleCardSprites(index, card, tierName, rule);
            if (title != null)
            {
                title.text = rule.RuleName;
                title.color = RuleTitleColor(tierName);
            }

            var description = FindFirstLabel(FindChild(card.transform, "Description")) ?? FindLabel(card, 1);
            if (description != null)
            {
                description.text = rule.Description;
                description.color = RuleDescriptionColor(tierName);
            }

            RefreshRuleCardBranches(card, rule, tierName);
        }

        private void RefreshRuleCardBranches(GameObject card, RuleDefinition rule, string tierName)
                {
                    if (card == null || rule == null)
                    {
                        return;
                    }

                    var branch = FindChild(card.transform, "Branch");
                    if (branch == null)
                    {
                        return;
                    }

                    var values = GetRuleBranchNames(rule);
                    var branchRoot = branch.transform;
                    var panelIndex = 0;
                    for (var i = 0; i < branchRoot.childCount; i++)
                    {
                        var panel = branchRoot.GetChild(i).gameObject;
                        if (!panel.name.StartsWith("BranchPanel", StringComparison.Ordinal))
                        {
                            continue;
                        }

                        var visible = panelIndex < values.Length;
                        panel.SetActive(visible);
                        if (visible)
                        {
                            var label = FindFirstLabel(panel);
                            if (label != null)
                            {
                                label.text = values[panelIndex];
                            }
                        }

                        panelIndex++;
                    }
                }

        private void ConfigureRuleBranchLayout(GameObject branch)
        {
            var layout = branch.GetComponent<HorizontalLayoutGroup>();
            if (layout == null)
            {
                layout = branch.AddComponent<HorizontalLayoutGroup>();
            }

            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 8f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        private static void ClearRuleBranchPanels(Transform branchRoot)
        {
            for (var i = branchRoot.childCount - 1; i >= 0; i--)
            {
                var child = branchRoot.GetChild(i);
                if (Application.isPlaying)
                {
                    Object.Destroy(child.gameObject);
                }
                else
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        private static string[] GetRuleBranchNames(RuleDefinition rule)
        {
            if (rule == null)
            {
                return new[] { GetDefaultRuleBranchName(tierName: null), GetDefaultRuleBranchName(tierName: null) };
            }

            return new[]
            {
                GetRuleDomainDisplayName(rule.Domain),
                GetRuleSynergyTagDisplayName(rule.SynergyTag)
            };
        }

        private static string GetRuleDomainDisplayName(RuleDomain domain)
        {
            switch (domain)
            {
                case RuleDomain.Tower:
                    return "타워";
                case RuleDomain.Yacht:
                    return "야추";
                case RuleDomain.Gold:
                    return "골드";
                case RuleDomain.Defense:
                    return "방어";
                default:
                    return domain.ToString();
            }
        }

        internal static string GetRuleSynergyTagDisplayName(SynergyTag tag)
        {
            switch (tag)
            {
                case SynergyTag.Rapid:
                    return "속사";
                case SynergyTag.Pierce:
                    return "관통";
                case SynergyTag.Area:
                    return "광역";
                case SynergyTag.Board:
                    return "보드";
                case SynergyTag.Dice:
                    return "주사위";
                case SynergyTag.Hand:
                    return "족보";
                case SynergyTag.Payout:
                    return "정산";
                case SynergyTag.Economy:
                    return "경제";
                case SynergyTag.Risk:
                    return "위험";
                case SynergyTag.Base:
                    return "기지";
                default:
                    return tag.ToString();
            }
        }

        internal void RefreshRuleCardSprites(int index, GameObject card, string tierName, RuleDefinition rule)
        {
            if (skin == null || card == null)
            {
                return;
            }

            ApplySlicedSprite(card.GetComponent<Image>(), RuleCardSprite(tierName), Color.white);
            var tierBadge = FindChild(card.transform, "TierBadge");
            if (tierBadge != null)
            {
                ApplyAspectSprite(tierBadge.GetComponent<Image>(), RuleTierIconSprite(tierName), Color.white);
            }

            // TierIcon is the GDD augment-family medal slot. Its legacy scene-baked name must remain.
            var tierIcon = FindChild(card.transform, "TierIcon");
            if (tierIcon != null)
            {
                ApplyAspectSprite(tierIcon.GetComponent<Image>(),
                    AugmentFamilySprite(rule != null ? rule.IconId : null), Color.white);
            }

            var tierPill = FindChild(card.transform, "TierPill");
            if (tierPill != null)
            {
                ApplySprite(tierPill.GetComponent<Image>(), RuleBadgeSprite(tierName), RulePillColor(tierName));
            }

            var refresh = FindRuleRefreshButton(index);
            if (refresh != null)
            {
                var refreshUsed = manager != null && manager.Rules != null && manager.Rules.IsRefreshUsed(index);
                ApplySprite(refresh.GetComponent<Image>(), RuleRefreshSprite(tierName), Color.white);
                SetRuleRefreshButtonState(refresh, !refreshUsed);
            }
        }

        internal void RefreshRuleChoice(int index)
        {
            if (manager != null)
            {
                GameLoopRequestBus.RequestRuleRefresh(index);
            }
        }

        private GameObject FindRuleRefreshButton(int index)
        {
            var refreshName = GetRuleRefreshButtonName(index);
            var refresh = FindChild(rulePanel != null ? rulePanel.transform : null, refreshName);
            return refresh != null ? refresh : FindChild(canvas != null ? canvas.transform : null, refreshName);
        }

        internal GameObject FindRuleCard(int index)
        {
            var cardName = GetRuleCardName(index);
            var card = FindChild(rulePanel != null ? rulePanel.transform : null, cardName);
            return card != null ? card : FindChild(canvas != null ? canvas.transform : null, cardName);
        }

        internal static void SetRuleRefreshButtonState(GameObject refresh, bool interactable)
        {
            if (refresh == null)
            {
                return;
            }

            var image = refresh.GetComponent<Image>();
            if (image != null)
            {
                image.color = interactable ? Color.white : RuleRefreshDisabledColor();
            }

            var button = refresh.GetComponent<Button>();
            if (button != null)
            {
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1f, 1f, 1f, 0.94f);
                colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
                colors.selectedColor = Color.white;
                colors.disabledColor = RuleRefreshDisabledColor();
                button.colors = colors;
                button.interactable = interactable;
            }
        }

        internal static string GetRuleRefreshButtonName(int index)
        {
            switch (index)
            {
                case 0:
                    return "RuleRefresh_0";
                case 1:
                    return "RuleRefresh_1";
                case 2:
                    return "RuleRefresh_2";
                default:
                    return string.Empty;
            }
        }

        internal static string GetRuleCardName(int index)
        {
            switch (index)
            {
                case 0:
                    return "RuleCard_0";
                case 1:
                    return "RuleCard_1";
                case 2:
                    return "RuleCard_2";
                default:
                    return string.Empty;
            }
        }

        internal static string GetRuleTierName(RuleTier tier)
        {
            switch (tier)
            {
                case RuleTier.Platinum:
                    return "Platinum";
                case RuleTier.Gold:
                    return "Gold";
                default:
                    return "Silver";
            }
        }
    }
}
