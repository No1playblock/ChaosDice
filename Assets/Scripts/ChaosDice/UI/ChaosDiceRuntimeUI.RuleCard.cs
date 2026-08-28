using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private GameObject CreateRuleSizedPanel(Transform parent)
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
    }
}
