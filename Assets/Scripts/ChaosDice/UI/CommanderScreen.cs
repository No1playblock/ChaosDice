using ChaosDice.UI;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;
using static ChaosDice.CommanderQueries;
using static ChaosDice.RuntimeUiDomainQueries;

namespace ChaosDice
{
    internal sealed partial class CommanderScreen
    {
        private GameObject commanderUpgradePanel;
        private GameObject commanderDetailUpgradeOverlayPanel;
        private int commanderDetailUpgradeIndex;


        internal void ShowCommanderUpgradeScreen()
        {
            churuScreen?.HideChuruNapPopover();
            activeLobbyScreen = LobbyScreenCommanderUpgrade;
            EnsureCommanderUpgradeRoster();
            BindButtonActions();
            ApplyMockupScreenRuntimeVisibility(GameState.CommanderSelect);
        }

        internal GameObject CreateCommanderUpgradeMockup(Transform parent)
        {
            var panel = CreatePanel("CommanderUpgrade", parent, new Color(0f, 0f, 0f, 0f));
            Stretch(panel.GetComponent<RectTransform>());
            ApplySprite(panel.GetComponent<Image>(), skin != null ? skin.MainBackground : null, ChaosDiceUiPalette.BgYard);

            if (!TryCloneMainLobbyTopResourceBar(panel.transform))
            {
                var lobbyTop = AddPixelPanel(panel.transform, "TopResourceBar", 0, 0, 1008, 152, ChaosDiceUiPalette.PanelCream, skin != null ? skin.TopResourceBar : null);
                lobbyTop.GetComponent<Image>().color = ChaosDiceUiPalette.PanelCream;
                PlaceAnchored(lobbyTop.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0, -28, 1008, 152);
                var goldSlot = AddPixelPanel(lobbyTop.transform, "SilverBellResourceSlot", 0, 0, 452, 86, ChaosDiceUiPalette.PanelCream, null);
                PlaceAnchored(goldSlot.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), -260, 0, 452, 86);
                AddPixelImage(goldSlot.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null, -154, 0, 70, 72, Color.white, true);
                AddPixelText(goldSlot.transform, "LobbySilverBellAmount", "125,680", 26, 0, 205, 62, 34, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            }

            AddPixelImage(panel.transform, "CommanderUpgradeTitleArt", skin != null ? skin.CommanderUpgradeTitle : null, 0, 595, 620, 158, Color.white, true);
            AddPixelImage(panel.transform, "TitlePawLeft", skin != null ? skin.LeaderboardPawTitleIcon : null, -360, 592, 62, 62, new Color(1f, 0.86f, 0.52f, 0.98f), true);
            AddPixelImage(panel.transform, "TitlePawRight", skin != null ? skin.LeaderboardPawTitleIcon : null, 360, 592, 62, 62, new Color(1f, 0.86f, 0.52f, 0.98f), true);

            AddCommanderUpgradeScroll(panel.transform);

            AddSizedBottomNav(panel.transform, LobbyScreenCommanderUpgrade, 23);
            return panel;
        }

        private void EnsureCommanderDetailUpgradeOverlay()
        {
            if (commanderUpgradePanel == null)
            {
                return;
            }

            if (commanderDetailUpgradeOverlayPanel == null)
            {
                commanderDetailUpgradeOverlayPanel = FindChild(commanderUpgradePanel.transform, "CommanderDetailUpgradeOverlay");
            }

        }

        internal GameObject CreateCommanderDetailUpgradeOverlay(Transform parent)
        {
            var overlay = AddPixelPanel(parent, "CommanderDetailUpgradeOverlay", 0, 0, 1080, 1780, ChaosDiceUiPalette.Scrim, null);
            var overlayRect = overlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = new Vector2(0.5f, 0f);
            overlayRect.anchorMax = new Vector2(0.5f, 0f);
            overlayRect.pivot = new Vector2(0.5f, 0.5f);
            overlayRect.anchoredPosition = new Vector2(0f, 890f);
            overlayRect.sizeDelta = new Vector2(1080f, 1780f);
            var overlayImage = overlay.GetComponent<Image>();
            if (overlayImage != null)
            {
                overlayImage.raycastTarget = true;
            }

            BuildCommanderDetailUpgradeOverlay(overlay.transform, Mathf.Clamp(commanderDetailUpgradeIndex, 0, GetCommanderProfiles().Length - 1));
            return overlay;
        }

        internal void OpenCommanderDetailUpgrade(int commanderIndex)
        {
            var profiles = GetCommanderProfiles();
            if (profiles == null || profiles.Length == 0)
            {
                return;
            }

            commanderDetailUpgradeIndex = Mathf.Clamp(commanderIndex, 0, profiles.Length - 1);
            commanderDetailUltimateTab = false;
            EnsureCommanderDetailUpgradeOverlay();
            RefreshCommanderDetailUpgradeOverlay();
            SetVisible(commanderDetailUpgradeOverlayPanel, true);
        }

        private void RefreshCommanderDetailUpgradeOverlay()
        {
            if (commanderDetailUpgradeOverlayPanel == null)
            {
                return;
            }

            var profiles = GetCommanderProfiles();
            if (profiles == null || profiles.Length == 0)
            {
                return;
            }

            commanderDetailUpgradeIndex = Mathf.Clamp(commanderDetailUpgradeIndex, 0, profiles.Length - 1);
            var modal = FindChild(commanderDetailUpgradeOverlayPanel.transform, "DetailUpgradeModal");
            if (modal == null)
            {
                return;
            }

            RefreshCommanderDetailUpgradeOverlayParts(modal.transform, profiles[commanderDetailUpgradeIndex]);
        }

        private void RefreshCommanderDetailUpgradeOverlayParts(Transform modal, CommanderProfile commander)
        {
            RefreshCommanderDetailUpgradeOverlayPartsV2(modal, commander);
        }

        private void RefreshCommanderDetailSectionParts(Transform modal, string sectionName, string title, string progress, int rank, int cost, string commandName, string[] options)
        {
            var section = FindChild(modal, sectionName);
            if (section == null)
            {
                return;
            }

            SetChildLabelText(section.transform, "Title", title);
            SetChildLabelText(section.transform, "Progress", progress);
            for (var i = 0; i < 3 && i < options.Length; i++)
            {
                RefreshCommanderDetailOptionParts(section.transform, options[i], i);
            }

            var rankButton = FindChild(section.transform, commandName);
            if (rankButton != null)
            {
                SetChildImageSprite(rankButton.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null);
                SetChildLabelText(rankButton.transform, "Cost", cost.ToString());
                var button = rankButton.GetComponent<Button>();
                if (button != null)
                {
                    button.interactable = rank < CommanderUpgradeMaxRank && GetMetaSilverBellCount(manager) >= cost;
                }
            }
        }

        private void RefreshCommanderDetailOptionParts(Transform section, string data, int optionIndex)
        {
            var option = FindChild(section, "Option" + (char)('A' + optionIndex));
            if (option == null)
            {
                return;
            }

            var parts = data.Split('|');
            SetChildLabelText(option.transform, "Title", parts.Length > 0 ? parts[0] : "Upgrade");
            SetChildLabelText(option.transform, "Amount", parts.Length > 1 ? parts[1] : "+1%");
            SetChildImageSprite(option.transform, "Icon", CommanderDetailOptionIcon(parts.Length > 2 ? parts[2] : "paw"));
        }

        private void BuildCommanderDetailUpgradeOverlay(Transform parent, int commanderIndex)
        {
            BuildCommanderDetailUpgradeOverlayV2(parent, commanderIndex);
        }

        private void CloseCommanderDetailUpgradeOverlay()
        {
            SetVisible(commanderDetailUpgradeOverlayPanel, false);
        }

        private void AddCommanderDetailOption(Transform parent, string data, int optionIndex, bool selected, float x, float y)
        {
            var parts = data.Split('|');
            var title = parts.Length > 0 ? parts[0] : "\uAC15\uD654";
            var amount = parts.Length > 1 ? parts[1] : "+1%";
            var iconKey = parts.Length > 2 ? parts[2] : "paw";
            var option = AddPixelPanel(parent, "Option" + (char)('A' + optionIndex), x, y, 255, 280, selected ? new Color(1f, 0.82f, 0.26f, 0.96f) : new Color(0.88f, 0.82f, 0.73f, 0.96f), skin != null ? skin.CommanderOverlayPassiveOption : null);
            if (selected)
            {
                AddPixelImage(option.transform, "CheckedBorder", skin != null ? skin.CommanderOverlayOptionCheckedBorder : null, 0, 0, 268, 294, Color.white, false);
            }

            var badge = AddPixelPanel(option.transform, "RankBadge", -92, 102, 60, 52, new Color(0.52f, 0.50f, 0.48f, 1f), skin != null ? skin.CommanderOverlayRankLetterBadge : null);
            AddPixelText(badge.transform, "Letter", ((char)('A' + optionIndex)).ToString(), 0, 0, 44, 42, 28, Color.white, TextAlignmentOptions.Center);
            AddPixelImage(option.transform, "Icon", CommanderDetailOptionIcon(iconKey), 0, 50, 112, 112, Color.white, true);
            AddPixelText(option.transform, "Title", title, 0, -54, 210, 54, 28, InkText(), TextAlignmentOptions.Center);
            AddPixelText(option.transform, "Amount", amount, 0, -98, 170, 52, 34, InkText(), TextAlignmentOptions.Center);
            AddCommanderProgressStars(option.transform, selected ? 2 : 1, 0, -132, 30, 28, 3);
        }

        private void AddCommanderProgressStars(Transform parent, int filled, float x, float y, float spacing, float size, int total)
        {
            var startX = x - spacing * (total - 1) * 0.5f;
            for (var i = 0; i < total; i++)
            {
                var color = i < filled ? new Color(1f, 0.66f, 0.08f, 1f) : new Color(0.88f, 0.75f, 0.52f, 0.55f);
                AddPixelText(parent, "Star" + (i + 1), "*", startX + i * spacing, y, size + 10f, size + 10f, size, color, TextAlignmentOptions.Center);
            }
        }

        private Sprite CommanderDetailOptionIcon(string key)
        {
            if (skin == null)
            {
                return null;
            }

            switch (key)
            {
                case "gold":
                    return skin.IconCurrencyChip;
                case "gem":
                    return skin.RuleTierIconPlatinum;
                case "time":
                    return skin.GameOverStopwatchIcon;
                case "dice":
                    return skin.DiceWhite != null && skin.DiceWhite.Length >= 6 ? skin.DiceWhite[5] : skin.IconDiceStart;
                case "reroll":
                    return skin.PauseRestartIcon;
                case "note":
                    return skin.ProfileEditPencilButton;
                default:
                    return skin.LeaderboardPawTitleIcon;
            }
        }

        private string[] CommanderDetailPassiveOptions(CommanderProfile commander)
        {
            switch (commander != null ? commander.Archetype : CommanderArchetype.BetSize)
            {
                case CommanderArchetype.ExtraRoll:
                    return new[] { "\uAE30\uBCF8 \uB9AC\uB864|+1\uD68C|reroll", "\uBB34\uB8CC \uB9AC\uB864|+2\uD68C|dice", "\uC720\uC9C0 \uD655\uB960|+8%|paw" };
                case CommanderArchetype.Jackpot:
                    return new[] { "\uC57C\uCD94 \uBC30\uC728|+4%|dice", "\uC7AD\uD31F \uD655\uB960|+6%|gem", "\uD3EC\uCE74 \uBC30\uC728|+3%|gold" };
                case CommanderArchetype.Downside:
                    return new[] { "\uD658\uAE09 \uBE44\uC728|+3%|gold", "\uC190\uC2E4 \uBCF4\uD638|+6%|paw", "\uBCF4\uD638 \uD69F\uC218|+1\uD68C|time" };
                case CommanderArchetype.DiceCraft:
                    return new[] { "6 \uD655\uB960\u2191|24.5%|dice", "\uCDA9\uC804 \uAC00\uC18D|+1\uCE78|time", "\uBD88\uC6B4 \uC644\uD654|1\uD68C|reroll" };
                case CommanderArchetype.Combo:
                    return new[] { "\uCF64\uBCF4 \uAC15\uD654|+5%|gold", "\uCF64\uBCF4 \uCDA9\uC804|+1\uCE78|dice", "\uC0C1\uD55C \uB3CC\uD30C|+16%|gem" };
                default:
                    return new[] { "\uAE30\uBCF8 \uBCA0\uD305|+2%|dice", "\uACE8\uB4DC \uBCA0\uD305|+4%|gold", "\uBCF4\uC11D \uBCA0\uD305|+3%|gem" };
            }
        }

        private string[] CommanderDetailAbilityOptions(CommanderProfile commander)
        {
            switch (commander != null ? commander.Archetype : CommanderArchetype.BetSize)
            {
                case CommanderArchetype.ExtraRoll:
                    return new[] { "\uBCF5\uAD6C \uD655\uB960|+3%|reroll", "\uC0AC\uC778 \uD6A8\uACFC|+6%|paw", "\uC9C0\uC18D \uC2DC\uAC04|+2\uCD08|time" };
                case CommanderArchetype.Jackpot:
                    return new[] { "\uC0AC\uC778 \uB4F1\uC7A5|+3%|note", "\uC7AD\uD31F \uD6A8\uACFC|+6%|gem", "\uBCF4\uB108\uC2A4 \uC2DC\uAC04|+2\uCD08|time" };
                case CommanderArchetype.Downside:
                    return new[] { "\uAD6C\uC81C \uD655\uB960|+3%|paw", "\uC0AC\uC778 \uD6A8\uACFC|+6%|gold", "\uC9C0\uC18D \uC2DC\uAC04|+2\uCD08|time" };
                case CommanderArchetype.DiceCraft:
                    return new[] { "\uAD81\uADF9 6 \uD655\uB960\u2191|52%|dice", "\uD3ED\uBC1C \uD68C\uC804|2\uCE78|time", "6 \uC5EC\uC6B4|+3%|paw" };
                case CommanderArchetype.Combo:
                    return new[] { "\uD3ED\uC8FC \uAC15\uD654|+35%|gold", "\uD3ED\uC8FC \uD68C\uC804|2\uCE78|reroll", "\uD3ED\uC8FC \uC774\uC6D4|1\uD68C|time" };
                default:
                    return new[] { "\uC0AC\uC778 \uB4F1\uC7A5|+3%|note", "\uC0AC\uC778 \uD6A8\uACFC|+6%|paw", "\uC0AC\uC778 \uC9C0\uC18D \uC2DC\uAC04|+2\uCD08|time" };
            }
        }

        internal void UpgradeCommanderDetailBranch(string branchId, int silverBellCost)
        {
            if (manager == null)
            {
                return;
            }

            if (GameLoopRequestBus.RequestCommanderBranchUpgrade(commanderDetailUpgradeIndex, branchId, silverBellCost, CommanderUpgradeMaxRank))
            {
                EnsureCommanderUpgradeRoster();
                BindButtonActions();
                RefreshCommanderDetailUpgradeOverlay();
                RefreshLobbySilverBellAmountLabels();
            }
        }

        internal void ResetCommanderDetailUpgrade()
        {
            if (manager == null)
            {
                return;
            }

            var profiles = GetCommanderProfiles();
            if (profiles == null || profiles.Length == 0)
            {
                return;
            }

            var commander = profiles[Mathf.Clamp(commanderDetailUpgradeIndex, 0, profiles.Length - 1)];
            var meta = manager.GetComponent<MetaProgressionManager>();
            if (commander == null || meta == null)
            {
                return;
            }

            var passiveRank = meta.GetCommanderBranchRank(commander.Id, CommanderUpgradeBranchId);
            var abilityRank = meta.GetCommanderBranchRank(commander.Id, CommanderUpgradeAbilityBranchId);
            if (passiveRank <= 0 && abilityRank <= 0)
            {
                return;
            }

            if (!meta.TrySpendSilverBell(CommanderUpgradeResetSilverBellCost))
            {
                return;
            }

            meta.SetCommanderBranchRank(commander.Id, CommanderUpgradeBranchId, 0);
            meta.SetCommanderBranchRank(commander.Id, CommanderUpgradeAbilityBranchId, 0);
            EnsureCommanderUpgradeRoster();
            BindButtonActions();
            RefreshCommanderDetailUpgradeOverlay();
            RefreshLobbySilverBellAmountLabels();
        }

        private void AddCommanderUpgradeScroll(Transform parent)
        {
            var commanders = GetCommanderProfiles();
            var scrollRoot = AddPixelPanel(parent, "CommanderUpgradeScroll", 0, -120, 1000, 1010, new Color(1f, 1f, 1f, 0f), null);
            var scrollRect = scrollRoot.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.inertia = true;
            scrollRect.scrollSensitivity = 42f;

            var viewport = AddPixelPanel(scrollRoot.transform, "Viewport", 0, 0, 1000, 1010, new Color(1f, 1f, 1f, 0f), null);
            viewport.AddComponent<RectMask2D>();
            scrollRect.viewport = viewport.GetComponent<RectTransform>();

            var rowCount = Mathf.Max(1, Mathf.CeilToInt(commanders.Length / 3f));
            var contentHeight = Mathf.Max(1010f, 36f + rowCount * 540f + (rowCount - 1) * 38f + 36f);
            var content = AddPixelPanel(viewport.transform, "Content", 0, 0, 1000, contentHeight, new Color(1f, 1f, 1f, 0f), null);
            scrollRect.content = content.GetComponent<RectTransform>();
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0.5f, 1f);
            contentRect.anchorMax = new Vector2(0.5f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            scrollRect.verticalNormalizedPosition = 1f;

            var grid = content.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(310f, 540f);
            grid.spacing = new Vector2(0f, 38f);
            grid.padding = new RectOffset(0, 0, 36, 36);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            FitCommanderUpgradeGridToContent(grid, contentRect, grid.constraintCount);

            PopulateCommanderUpgradeContent(content.transform);
        }

        private static void FitCommanderUpgradeGridToContent(GridLayoutGroup grid, RectTransform contentRect, int columnCount)
        {
            if (grid == null || contentRect == null || columnCount <= 0)
            {
                return;
            }

            var contentWidth = contentRect.rect.width;
            if (contentWidth <= 0.01f)
            {
                contentWidth = Mathf.Abs(contentRect.sizeDelta.x);
            }

            var cardWidth = grid.cellSize.x;
            if (contentWidth <= 0.01f || cardWidth <= 0.01f)
            {
                return;
            }

            var remainingWidth = Mathf.Max(0f, contentWidth - (cardWidth * columnCount));
            var spacingX = Mathf.Max(0, Mathf.FloorToInt(remainingWidth / (columnCount + 1f)));
            var horizontalPadding = Mathf.Max(0f, remainingWidth - (spacingX * (columnCount - 1)));
            var leftPadding = Mathf.RoundToInt(horizontalPadding * 0.5f);
            var rightPadding = Mathf.RoundToInt(horizontalPadding - leftPadding);

            grid.spacing = new Vector2(spacingX, grid.spacing.y);
            grid.padding = new RectOffset(leftPadding, rightPadding, grid.padding.top, grid.padding.bottom);
            grid.childAlignment = TextAnchor.UpperCenter;
        }

        internal void EnsureCommanderUpgradeRoster()
        {
            if (commanderUpgradePanel == null)
            {
                return;
            }

            var existingScroll = FindChild(commanderUpgradePanel.transform, "CommanderUpgradeScroll");
            if (existingScroll == null)
            {
                RemoveLegacyCommanderUpgradeCards();
                AddCommanderUpgradeScroll(commanderUpgradePanel.transform);
                return;
            }

            var content = FindCommanderUpgradeContent(existingScroll.transform);
            if (content == null)
            {
                return;
            }

            SyncCommanderUpgradeCards(content, GetCommanderProfiles().Length);
        }

        private Transform FindCommanderUpgradeContent(Transform scrollRoot)
        {
            var content = FindChild(scrollRoot, "Content");
            return content != null ? content.transform : null;
        }

        private void PopulateCommanderUpgradeContent(Transform content)
        {
            if (content == null)
            {
                return;
            }

            ClearChildren(content);
            var commanders = GetCommanderProfiles();
            for (var i = 0; i < commanders.Length; i++)
            {
                AddCommanderRosterCard(content, commanders[i], i);
            }
        }

        private int CountCommanderUpgradeCards(Transform root)
        {
            if (root == null)
            {
                return 0;
            }

            var tags = root.GetComponentsInChildren<UiCommandTag>(true);
            var count = 0;
            for (var i = 0; i < tags.Length; i++)
            {
                if (tags[i].Command == UiCommand.CommanderCard)
                {
                    count++;
                }
            }

            return count;
        }

        private void SyncCommanderUpgradeCards(Transform content, int expected)
        {
            var actual = CountCommanderUpgradeCards(content);
            for (var i = content.childCount - 1; i >= 0 && actual > expected; i--)
            {
                var child = content.GetChild(i);
                var tag = child.GetComponent<UiCommandTag>();
                if (tag == null || tag.Command != UiCommand.CommanderCard)
                {
                    continue;
                }

                DestroyUiObject(child.gameObject);
                actual--;
            }

            var commanders = GetCommanderProfiles();
            for (var i = 0; i < content.childCount; i++)
            {
                var card = content.GetChild(i);
                var tag = card.GetComponent<UiCommandTag>();
                if (tag == null
                    || tag.Command != UiCommand.CommanderCard
                    || tag.Param < 0
                    || tag.Param >= commanders.Length)
                {
                    continue;
                }

                var commander = commanders[tag.Param];
                SetChildImageSprite(
                    card,
                    "CharacterFullBody",
                    CommanderUpgradeFullBody(commander));
                SetChildLabelText(
                    card,
                    "ProgressText",
                    GetCommanderUpgradeRank(commander) + "/" + CommanderUpgradeV2MasteryMaxRank);
            }

            if (actual >= expected)
            {
                return;
            }

            for (var i = actual; i < expected && i < commanders.Length; i++)
            {
                AddCommanderRosterCard(content, commanders[i], i);
            }
        }

        private void RemoveLegacyCommanderUpgradeCards()
        {
            for (var i = commanderUpgradePanel.transform.childCount - 1; i >= 0; i--)
            {
                var child = commanderUpgradePanel.transform.GetChild(i).gameObject;
                var tag = child.GetComponent<UiCommandTag>();
                var isLegacyCard = child.name == "DaebakCard"
                    || child.name == "RerollCard"
                    || child.name == "JackpotCard"
                    || child.name == "RefundCard"
                    || child.name == "CraftCard"
                    || child.name == "DiscountCard";
                if (isLegacyCard || tag != null && tag.Command == UiCommand.CommanderCard)
                {
                    DestroyUiObject(child);
                }
            }
        }

        private void AddCommanderRosterCard(Transform parent, CommanderProfile commander, int commanderIndex)
        {
            var masteryRank = GetCommanderUpgradeRank(commander);
            var card = AddPixelPanel(parent, CommanderUpgradeCardName(commander, commanderIndex), 0, 0, 310, 540, ChaosDiceUiPalette.PanelCream, skin != null ? skin.CommanderUpgradeCardPanel : null);
            card.GetComponent<Image>().color = ChaosDiceUiPalette.PanelCream;
            var cardButton = card.AddComponent<Button>();
            cardButton.targetGraphic = card.GetComponent<Image>();
            SetUiCommand(card, UiCommand.CommanderCard, commanderIndex);

            AddPixelImage(card.transform, "CharacterFullBody", CommanderUpgradeFullBody(commander), 0, 81, 246, 300, Color.white, true);
            AddPixelText(card.transform, "Name", commander.DisplayName, 0, -121, 230, 68, 68, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

            var tagPanel = AddPixelPanel(card.transform, "FeatureTag", 0, -176, 136, 42, Color.clear, null);
            AddPixelText(tagPanel.transform, "Text", GetCommanderStyle(commander), 0, 0, 120, 34, 22, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);

            AddPixelText(card.transform, "ProgressText", masteryRank + "/" + CommanderUpgradeV2MasteryMaxRank, 5, -225.3f, 146, 48, 34, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
        }

        private Sprite CommanderUpgradeFullBody(CommanderProfile commander)
        {
            if (skin == null || commander == null)
            {
                return null;
            }

            return skin.GetCommanderFullBodySprite(commander);
        }

        private int GetCommanderUpgradeRank(CommanderProfile commander)
        {
            if (commander == null || manager == null)
            {
                return 0;
            }

            var meta = manager.GetComponent<MetaProgressionManager>();
            return meta != null ? GetCommanderMasteryRankV2(commander) : 0;
        }

        private bool CanUpgradeCommander(CommanderProfile commander)
        {
            if (commander == null || manager == null)
            {
                return false;
            }

            var meta = manager.GetComponent<MetaProgressionManager>();
            if (meta == null)
            {
                return false;
            }

            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                var passiveRank = meta.GetCommanderBranchRank(commander.Id, CommanderBranchIdV2(false, i));
                var ultimateRank = meta.GetCommanderBranchRank(commander.Id, CommanderBranchIdV2(true, i));
                if (CanAffordCommanderBranchV2(meta, passiveRank) || CanAffordCommanderBranchV2(meta, ultimateRank))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool CanAffordCommanderBranchV2(MetaProgressionManager meta, int rank)
        {
            return rank < CommanderUpgradeV2BranchMaxRank && meta.SilverBell >= MetaConstants.RankCost(rank + 1);
        }

        private int GetCommanderInvestedBranchCountV2(CommanderProfile commander)
        {
            var count = 0;
            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                if (GetCommanderBranchRank(commander, CommanderBranchIdV2(false, i)) > 0) count++;
                if (GetCommanderBranchRank(commander, CommanderBranchIdV2(true, i)) > 0) count++;
            }

            return count;
        }

        private static string CommanderUpgradeCardName(CommanderProfile commander, int index)
        {
            var id = commander != null && !string.IsNullOrEmpty(commander.Id) ? commander.Id : "commander_" + index;
            return "CommanderCard_" + id;
        }

        private void AddIconBox(Transform parent, Vector2 min, Vector2 max)
        {
            var box = CreatePanel("PortraitBox", parent, new Color(0.18f, 0.13f, 0.25f, 1f));
            Anchor(box.GetComponent<RectTransform>(), min, max);
            AddIcon(box.transform, "PortraitIcon", skin != null ? skin.IconCommanderUpgrade : null, 90);
        }
    }
}
