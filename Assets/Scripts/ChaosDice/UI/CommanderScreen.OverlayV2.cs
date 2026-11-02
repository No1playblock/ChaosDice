using ChaosDice.UI;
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
        private readonly System.Func<ChaosDiceUiSkin> skinAccessor;
        private readonly System.Func<GameLoopManager> managerAccessor;
        private readonly System.Func<GameObject> commanderPanelAccessor;
        private readonly System.Func<ChuruScreen> churuScreenAccessor;
        private readonly System.Func<int> socialRequestCountAccessor;
        private readonly System.Action<string> activeLobbyScreenSetter;
        private readonly System.Action bindButtonActions;
        private readonly System.Action refreshLobbySilverBellAmountLabels;
        private readonly System.Func<Transform, bool> tryCloneMainLobbyTopResourceBar;
        private readonly System.Action<GameState> applyMockupScreenRuntimeVisibility;
        private readonly System.Action<Transform, string, float> addSizedBottomNav;
        private readonly System.Func<string, Sprite> abilityIconSprite;
        private readonly System.Action<bool> markLobbyVisualV2Dirty;

        internal CommanderScreen(
            System.Func<ChaosDiceUiSkin> skinAccessor,
            System.Func<GameLoopManager> managerAccessor,
            System.Func<GameObject> commanderPanelAccessor,
            System.Func<ChuruScreen> churuScreenAccessor,
            System.Func<int> socialRequestCountAccessor,
            System.Action<string> activeLobbyScreenSetter,
            string lobbyScreenCommanderUpgrade,
            string lobbySelectedPointerName,
            System.Action bindButtonActions,
            System.Action refreshLobbySilverBellAmountLabels,
            System.Func<Transform, bool> tryCloneMainLobbyTopResourceBar,
            System.Action<GameState> applyMockupScreenRuntimeVisibility,
            System.Action<Transform, string, float> addSizedBottomNav,
            System.Func<string, Sprite> abilityIconSprite,
            System.Action<bool> markLobbyVisualV2Dirty)
        {
            this.skinAccessor = skinAccessor ?? throw new System.ArgumentNullException(nameof(skinAccessor));
            this.managerAccessor = managerAccessor ?? throw new System.ArgumentNullException(nameof(managerAccessor));
            this.commanderPanelAccessor = commanderPanelAccessor ?? throw new System.ArgumentNullException(nameof(commanderPanelAccessor));
            this.churuScreenAccessor = churuScreenAccessor ?? throw new System.ArgumentNullException(nameof(churuScreenAccessor));
            this.socialRequestCountAccessor = socialRequestCountAccessor ?? throw new System.ArgumentNullException(nameof(socialRequestCountAccessor));
            this.activeLobbyScreenSetter = activeLobbyScreenSetter ?? throw new System.ArgumentNullException(nameof(activeLobbyScreenSetter));
            LobbyScreenCommanderUpgrade = lobbyScreenCommanderUpgrade ?? throw new System.ArgumentNullException(nameof(lobbyScreenCommanderUpgrade));
            LobbySelectedPointerName = lobbySelectedPointerName ?? throw new System.ArgumentNullException(nameof(lobbySelectedPointerName));
            this.bindButtonActions = bindButtonActions ?? throw new System.ArgumentNullException(nameof(bindButtonActions));
            this.refreshLobbySilverBellAmountLabels = refreshLobbySilverBellAmountLabels ?? throw new System.ArgumentNullException(nameof(refreshLobbySilverBellAmountLabels));
            this.tryCloneMainLobbyTopResourceBar = tryCloneMainLobbyTopResourceBar ?? throw new System.ArgumentNullException(nameof(tryCloneMainLobbyTopResourceBar));
            this.applyMockupScreenRuntimeVisibility = applyMockupScreenRuntimeVisibility ?? throw new System.ArgumentNullException(nameof(applyMockupScreenRuntimeVisibility));
            this.addSizedBottomNav = addSizedBottomNav ?? throw new System.ArgumentNullException(nameof(addSizedBottomNav));
            this.abilityIconSprite = abilityIconSprite ?? throw new System.ArgumentNullException(nameof(abilityIconSprite));
            this.markLobbyVisualV2Dirty = markLobbyVisualV2Dirty ?? throw new System.ArgumentNullException(nameof(markLobbyVisualV2Dirty));
        }

        private ChaosDiceUiSkin skin => skinAccessor();
        private GameLoopManager manager => managerAccessor();
        private GameObject commanderPanel => commanderPanelAccessor();
        private ChuruScreen churuScreen => churuScreenAccessor();
        private int socialRequestCount => socialRequestCountAccessor();
        private string activeLobbyScreen { set => activeLobbyScreenSetter(value); }
        private readonly string LobbyScreenCommanderUpgrade;
        private readonly string LobbySelectedPointerName;

        private void BindButtonActions() => bindButtonActions();
        private void RefreshLobbySilverBellAmountLabels() => refreshLobbySilverBellAmountLabels();
        private bool TryCloneMainLobbyTopResourceBar(Transform commanderUpgradeRoot) =>
            tryCloneMainLobbyTopResourceBar(commanderUpgradeRoot);
        private void ApplyMockupScreenRuntimeVisibility(GameState state) =>
            applyMockupScreenRuntimeVisibility(state);
        private void AddSizedBottomNav(Transform parent, string selected, float bottom) =>
            addSizedBottomNav(parent, selected, bottom);
        private Sprite AbilityIconSprite(string key) => abilityIconSprite(key);
        private void MarkLobbyVisualV2Dirty(bool changed) => markLobbyVisualV2Dirty(changed);

        private CommanderProfile[] GetCommanderProfiles() => CommanderQueries.GetCommanderProfiles(manager);
        private int GetCommanderBranchRank(CommanderProfile commander, string branchId) =>
            CommanderQueries.GetCommanderBranchRank(manager, commander, branchId);
        private int GetCommanderTrackRankV2(CommanderProfile commander, bool ultimate) =>
            CommanderQueries.GetCommanderTrackRankV2(manager, commander, ultimate);
        private int GetCommanderMasteryRankV2(CommanderProfile commander) =>
            CommanderQueries.GetCommanderMasteryRankV2(manager, commander);

        internal GameObject CommanderUpgradePanel
        {
            get => commanderUpgradePanel;
            set => commanderUpgradePanel = value;
        }

        internal GameObject CommanderDetailUpgradeOverlayPanel
        {
            get => commanderDetailUpgradeOverlayPanel;
            set => commanderDetailUpgradeOverlayPanel = value;
        }

        // #19 v6 (2026-07-23): 값은 MetaConstants가 단일 소유한다 — 여기서 재정의하지 말 것.
        private const int CommanderUpgradeV2BranchMaxRank = MetaConstants.MAX_RANK;
        private static readonly int CommanderUpgradeV2TrackMaxRank = MetaConstants.MAX_RANK * CommanderUpgradeV2BranchCount;
        private static readonly int CommanderUpgradeV2MasteryMaxRank = MetaConstants.MAX_RANK * CommanderUpgradeV2MasteryBranchCount;
        private const int CommanderUpgradeV2ResetCost = MetaConstants.SHARD_RESET_COST;
        private bool commanderDetailUltimateTab;







        private void RefreshCommanderDetailUpgradeOverlayPartsV2(Transform modal, CommanderProfile commander)
        {
            if (modal == null || commander == null)
            {
                return;
            }

            var passiveRank = GetCommanderTrackRankV2(commander, false);
            var ultimateRank = GetCommanderTrackRankV2(commander, true);
            SetChildImageSprite(modal, "CommanderFullBody", CommanderUpgradeFullBody(commander));
            SetChildLabelText(modal, "CommanderName", commander.DisplayName);
            SetChildLabelText(modal, "StyleTagline", GetCommanderStyle(commander));
            SetInfoPillValue(modal, "MasteryInfo", (passiveRank + ultimateRank) + "/" + CommanderUpgradeV2MasteryMaxRank);

            var tabs = FindChild(modal, "TrackTabs");
            if (tabs != null)
            {
                SetChildLabelText(tabs.transform, "PassiveTabProgress", "강화 " + passiveRank + "/" + CommanderUpgradeV2TrackMaxRank);
                SetChildLabelText(tabs.transform, "UltimateTabProgress", "강화 " + ultimateRank + "/" + CommanderUpgradeV2TrackMaxRank);
                var passiveTab = FindChild(tabs.transform, "PASSIVE TAB");
                var ultimateTab = FindChild(tabs.transform, "ULTIMATE TAB");
                ApplyCommanderDetailTabVisualV2(passiveTab, !commanderDetailUltimateTab);
                ApplyCommanderDetailTabVisualV2(ultimateTab, commanderDetailUltimateTab);
                UseSharedCommanderDetailTabSpriteV2(passiveTab, ultimateTab);
                SetVisible(FindChild(passiveTab != null ? passiveTab.transform : null, "UpgradeBadge"), HasAffordableBranchV2(commander, false));
                SetVisible(FindChild(ultimateTab != null ? ultimateTab.transform : null, "UpgradeBadge"), HasAffordableBranchV2(commander, true));
            }

            SetChildLabelText(modal, "TrackTitle", GetCommanderAbilityNameV2(commander, commanderDetailUltimateTab));
            SetChildLabelText(modal, "TrackDescription", GetCommanderAbilityDescriptionV2(commander, commanderDetailUltimateTab));

            var branches = GetCommanderBranchesV2(commander, commanderDetailUltimateTab);
            for (var i = 0; i < branches.Length; i++)
            {
                RefreshCommanderUpgradeV2BranchCard(modal, commander, i, branches[i]);
            }

            var reset = FindChild(modal, "TRACK RESET");
            if (reset != null)
            {
                SetChildLabelText(reset.transform, "Text", (commanderDetailUltimateTab ? "궁극" : "패시브") + " 리셋");
                SetChildImageSprite(reset.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null);
                SetChildLabelText(reset.transform, "Cost", CommanderUpgradeV2ResetCost.ToString());
                var button = reset.GetComponent<Button>();
                if (button != null)
                {
                    var trackRank = commanderDetailUltimateTab ? ultimateRank : passiveRank;
                    button.interactable = trackRank > 0 && GetMetaSilverBellCount(manager) >= CommanderUpgradeV2ResetCost;
                }
            }
        }

        private bool HasAffordableBranchV2(CommanderProfile commander, bool ultimate)
        {
            if (commander == null)
            {
                return false;
            }

            var bells = GetMetaSilverBellCount(manager);
            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                var rank = GetCommanderBranchRank(commander, CommanderBranchIdV2(ultimate, i));
                if (rank < CommanderUpgradeV2BranchMaxRank && bells >= MetaConstants.RankCost(rank + 1))
                {
                    return true;
                }
            }

            return false;
        }


        // 메타 강화 3축 — A 효과강화 / B 효율·회전 / C 고유 (커맨더-어빌리티-데이터.md §R8)
        private static string MetaBranchIconKey(int index)
        {
            switch (index)
            {
                case 0: return "meta_amplify";
                case 1: return "meta_cycle";
                case 2: return "meta_unique";
                default: return null;
            }
        }

        private void RefreshCommanderUpgradeV2BranchCard(Transform modal, CommanderProfile commander, int index, CommanderBranchDisplay data)
        {
            var letter = ((char)('A' + index)).ToString();
            var card = FindChild(modal, "BranchCard" + letter);
            if (card == null)
            {
                return;
            }

            var meta = manager != null ? manager.GetComponent<MetaProgressionManager>() : null;
            if (manager == null || meta == null)
            {
                Debug.LogError("Cannot refresh commander branch preview without a MetaProgressionManager.");
                return;
            }

            if (commander == null || data == null || string.IsNullOrWhiteSpace(data.Description)
                || data.Values == null || data.Values.Length < CommanderUpgradeV2BranchMaxRank)
            {
                Debug.LogError("Cannot refresh commander branch preview because its profile or display data is incomplete.");
                return;
            }

            var rank = GetCommanderBranchRank(commander, CommanderBranchIdV2(commanderDetailUltimateTab, index));
            var bells = meta.SilverBell;
            var firstValue = data.Values[0];
            SetChildLabelText(card.transform, "Title", data.Name);
            SetChildImageSprite(card.transform, "Icon", AbilityIconSprite(MetaBranchIconKey(index)));
            var current = data.Values[Mathf.Clamp(rank - 1, 0, CommanderUpgradeV2BranchMaxRank - 1)];
            SetChildLabelText(card.transform, "Description", data.Description.Replace("{v}", current));
            SetLabelColor(card.transform, "Description", ChaosDiceUiPalette.TextBody);
            SetCommanderUpgradeV2RankPips(card.transform, rank);

            var next = FindChild(card.transform, "NextValue");
            if (next != null)
            {
                var preview = rank >= CommanderUpgradeV2BranchMaxRank
                    ? "최대 강화"
                    : rank == 0
                        ? "미해금 · 해금 시 " + firstValue
                        : "다음: " + data.Values[rank];
                SetChildLabelText(next.transform, "Text", preview);
            }

            var upgrade = FindChild(card.transform, "UPGRADE");
            if (upgrade != null)
            {
                var cost = MetaConstants.RankCost(rank + 1);   // 현재 랭크 -> 다음 랭크 비용 (#19 F2)
                var costText = rank >= CommanderUpgradeV2BranchMaxRank ? string.Empty : cost.ToString();
                if (rank < CommanderUpgradeV2BranchMaxRank && bells < cost)
                {
                    costText += " · " + (cost - bells) + " 부족";
                }

                SetChildLabelText(upgrade.transform, "Action", rank >= CommanderUpgradeV2BranchMaxRank ? "MAX" : rank == 0 ? "해금" : "강화");
                SetChildLabelText(upgrade.transform, "Cost", costText);
                SetChildImageSprite(upgrade.transform, "SilverBellIcon", rank >= CommanderUpgradeV2BranchMaxRank ? null : (skin != null ? skin.IconPermanentBell : null));
                var button = upgrade.GetComponent<Button>();
                if (button != null)
                {
                    button.interactable = rank < CommanderUpgradeV2BranchMaxRank && bells >= cost;
                }
            }
        }

        private void SetLabelColor(Transform root, string childName, Color color)
        {
            var child = FindChild(root, childName);
            var label = FindFirstLabel(child);
            if (label != null)
            {
                label.color = color;
            }
        }

        internal void SetCommanderDetailTrack(bool ultimate)
        {
            commanderDetailUltimateTab = ultimate;
            RefreshCommanderDetailUpgradeOverlay();
        }

        internal void UpgradeCommanderDetailBranchV2(int branchIndex)
        {
            var profiles = GetCommanderProfiles();
            if (manager == null || profiles == null || profiles.Length == 0)
            {
                return;
            }

            var commander = profiles[Mathf.Clamp(commanderDetailUpgradeIndex, 0, profiles.Length - 1)];
            var branchId = CommanderBranchIdV2(commanderDetailUltimateTab, branchIndex);
            var rank = GetCommanderBranchRank(commander, branchId);
            var cost = MetaConstants.RankCost(rank + 1);   // 현재 랭크 -> 다음 랭크 비용 (#19 F2)
            if (GameLoopRequestBus.RequestCommanderBranchUpgrade(commanderDetailUpgradeIndex, branchId, cost, CommanderUpgradeV2BranchMaxRank))
            {
                RefreshCommanderUpgradeV2BranchPipsImmediately(branchIndex, rank + 1);
                EnsureCommanderUpgradeRoster();
                BindButtonActions();
                RefreshCommanderDetailUpgradeOverlay();
                RefreshLobbySilverBellAmountLabels();
                var modal = FindChild(commanderDetailUpgradeOverlayPanel != null
                    ? commanderDetailUpgradeOverlayPanel.transform : null, "DetailUpgradeModal");
                var changedRow = FindChild(modal != null ? modal.transform : null,
                    "BranchCard" + (char)('A' + Mathf.Clamp(branchIndex, 0, 2)));
                changedRow?.GetComponent<BranchUpgradeResultFeedback>()?.Play();
            }
        }

        internal void OpenCommanderTrackResetConfirmation()
        {
            if (commanderDetailUpgradeOverlayPanel == null)
            {
                return;
            }

            var confirmation = FindChild(commanderDetailUpgradeOverlayPanel.transform, "TrackResetConfirmation");
            if (confirmation != null)
            {
                SetVisible(confirmation, true);
            }
        }

        internal void CloseCommanderTrackResetConfirmation()
        {
            if (commanderDetailUpgradeOverlayPanel == null)
            {
                return;
            }

            var confirmation = FindChild(commanderDetailUpgradeOverlayPanel.transform, "TrackResetConfirmation");
            if (confirmation != null)
            {
                SetVisible(confirmation, false);
            }
        }

        internal void ResetCommanderDetailTrackV2()
        {
            var profiles = GetCommanderProfiles();
            if (manager == null || profiles == null || profiles.Length == 0)
            {
                return;
            }

            var commander = profiles[Mathf.Clamp(commanderDetailUpgradeIndex, 0, profiles.Length - 1)];
            var meta = manager.GetComponent<MetaProgressionManager>();
            if (commander == null || meta == null || !meta.TrySpendSilverBell(CommanderUpgradeV2ResetCost))
            {
                return;
            }

            var refund = 0;
            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                var branchId = CommanderBranchIdV2(commanderDetailUltimateTab, i);
                var rank = meta.GetCommanderBranchRank(commander.Id, branchId);
                if (rank > 0)
                {
                    refund += MetaConstants.CumulativeCost(rank);   // 랭크 0->rank 누적 투자액 (#19 F2)
                    meta.SetCommanderBranchRank(commander.Id, branchId, 0);
                }
            }

            if (refund > 0)
            {
                meta.AddSilverBell(refund);
            }

            var confirmation = FindChild(commanderDetailUpgradeOverlayPanel.transform, "TrackResetConfirmation");
            if (confirmation != null)
            {
                SetVisible(confirmation, false);
            }

            EnsureCommanderUpgradeRoster();
            BindButtonActions();
            RefreshCommanderDetailUpgradeOverlay();
            RefreshLobbySilverBellAmountLabels();
        }

        private static string RankPipsV2(int rank)
        {
            var sb = new System.Text.StringBuilder();
            for (var level = 1; level <= CommanderUpgradeV2BranchMaxRank; level++)
            {
                if (level > 1) sb.Append(' ');
                sb.Append(level <= rank ? "[X]" : "[ ]");
            }

            return sb.ToString();
        }

        private void SetCommanderUpgradeV2RankPips(Transform card, int rank)
        {
            var pips = FindChild(card, "Pips");
            if (pips == null)
            {
                return;
            }

            rank = Mathf.Clamp(rank, 0, CommanderUpgradeV2BranchMaxRank);
            var foundImagePip = false;
            for (var level = 1; level <= CommanderUpgradeV2BranchMaxRank; level++)
            {
                var pip = FindChild(pips.transform, "Level" + level);
                var image = pip != null ? pip.GetComponent<Image>() : null;
                if (image == null)
                {
                    continue;
                }

                foundImagePip = true;
                var isUnlocked = level <= rank;
                var desiredSprite = skin == null
                    ? null
                    : isUnlocked ? skin.CommanderOverlayV2BranchPipOn : skin.CommanderOverlayV2BranchPipOff;
                var desiredColor = isUnlocked ? CommanderDetailSelectedTabColorV2 : Color.white;
                if (image.sprite != desiredSprite) image.sprite = desiredSprite;
                if (image.color != desiredColor) image.color = desiredColor;
                if (image.preserveAspect) image.preserveAspect = false;
                var desiredEnabled = desiredSprite != null;
                if (image.enabled != desiredEnabled) image.enabled = desiredEnabled;
            }

            if (!foundImagePip)
            {
                SetChildLabelText(card, "Pips", RankPipsV2(rank));
            }
        }

        private void RefreshCommanderUpgradeV2BranchPipsImmediately(int branchIndex, int rank)
        {
            var modal = FindChild(commanderDetailUpgradeOverlayPanel != null ? commanderDetailUpgradeOverlayPanel.transform : null, "DetailUpgradeModal");
            var branch = FindChild(modal != null ? modal.transform : null, "BranchCard" + (char)('A' + Mathf.Clamp(branchIndex, 0, 2)));
            if (branch != null)
            {
                SetCommanderUpgradeV2RankPips(branch.transform, rank);
            }
        }

        private CommanderBranchDisplay[] GetCommanderBranchesV2(CommanderProfile commander, bool ultimate)
        {
            if (commander == null)
            {
                return new CommanderBranchDisplay[0];
            }

            return ultimate
                ? commander.UltimateBranches ?? new CommanderBranchDisplay[0]
                : commander.PassiveBranches ?? new CommanderBranchDisplay[0];
        }
    }
}
