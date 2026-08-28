using UnityEngine;

namespace ChaosDice
{
    internal static class CommanderQueries
    {
        private static readonly string[] CommanderUpgradeV2PassiveBranchIds =
        {
            "passive_a", "passive_b", "passive_c"
        };

        private static readonly string[] CommanderUpgradeV2UltimateBranchIds =
        {
            "ultimate_a", "ultimate_b", "ultimate_c"
        };

        internal static readonly int CommanderUpgradeV2BranchCount = CommanderUpgradeV2PassiveBranchIds.Length;
        internal static readonly int CommanderUpgradeV2MasteryBranchCount = CommanderUpgradeV2PassiveBranchIds.Length + CommanderUpgradeV2UltimateBranchIds.Length;

        internal static int GetCommanderBranchRank(
            GameLoopManager manager,
            CommanderProfile commander,
            string branchId)
        {
            if (commander == null || manager == null)
            {
                return 0;
            }

            var meta = manager.GetComponent<MetaProgressionManager>();
            return meta != null ? meta.GetCommanderBranchRank(commander.Id, branchId) : 0;
        }

        internal static CommanderProfile[] GetCommanderProfiles(GameLoopManager manager)
        {
            if (!Application.isPlaying)
            {
                return ChaosDiceDefaults.CreateCommanders();
            }

            BalanceDatabaseBootstrap.EnsureLoaded();
            if (manager != null && manager.IsBootReady)
            {
                return manager.Commanders;
            }

            return CommanderDatabaseCsv.LoadOrDefault(ChaosDiceDefaults.CreateCommanders());
        }

        internal static int GetCommanderTrackRankV2(
            GameLoopManager manager,
            CommanderProfile commander,
            bool ultimate)
        {
            var total = 0;
            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                total += GetCommanderBranchRank(manager, commander, CommanderBranchIdV2(ultimate, i));
            }

            return total;
        }

        internal static int GetCommanderMasteryRankV2(GameLoopManager manager, CommanderProfile commander)
        {
            return GetCommanderTrackRankV2(manager, commander, false)
                   + GetCommanderTrackRankV2(manager, commander, true);
        }

        internal static string GetCommanderAbilityNameV2(CommanderProfile commander, bool ultimate)
        {
            if (commander == null)
            {
                return string.Empty;
            }

            return ultimate ? commander.UltimateName : commander.PassiveName;
        }

        internal static string GetCommanderAbilityDescriptionV2(CommanderProfile commander, bool ultimate)
        {
            if (commander == null)
            {
                return string.Empty;
            }

            return ultimate ? commander.UltimateDescription : commander.PassiveDescription;
        }

        internal static string CommanderBranchIdV2(bool ultimate, int index)
        {
            var ids = ultimate ? CommanderUpgradeV2UltimateBranchIds : CommanderUpgradeV2PassiveBranchIds;
            return ids[Mathf.Clamp(index, 0, ids.Length - 1)];
        }

        internal static string GetCommanderStyle(CommanderProfile commander)
        {
            if (commander != null && !string.IsNullOrEmpty(commander.GamblingStyleLabel))
            {
                return commander.GamblingStyleLabel;
            }

            switch (commander.Archetype)
            {
                case CommanderArchetype.ExtraRoll:
                    return "\uB9AC\uB864 \uBCF4\uC874";
                case CommanderArchetype.Jackpot:
                    return "\uC7AD\uD31F \uD655\uB960";
                case CommanderArchetype.Downside:
                    return "\uC704\uD5D8 \uC911\uAC1C";
                case CommanderArchetype.DiceCraft:
                    return "\uB0A9\uC8FC\uC0AC\uC704";
                case CommanderArchetype.Combo:
                    return "\uC5F0\uC1C4 \uCF64\uBCF4";
                default:
                    return "\uD55C\uBC29 \uBCA0\uD305";
            }
        }
    }
}
