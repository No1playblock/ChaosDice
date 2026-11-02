using System.Collections.Generic;

namespace ChaosDice
{
    // Display order preserves the two chosen branches, then legal extra branches by ID.
    internal static class TowerBranchPresentation
    {
        private static readonly string[] Factions = { "alley", "sniper", "witch" };
        private static readonly string[] Letters = { "a", "c", "d", "b", "e", "f" };
        internal static string Letter(int id) => id < 0 || id >= UpgradeTuning.BranchCount ? null : Letters[id % 6];

        internal static string IconKey(int id) => id < 0 || id >= UpgradeTuning.BranchCount
            ? null : "twr_branch_" + Factions[id / 6] + "_" + Letters[id % 6];

        internal static void Fill(TowerInstance tower, List<int> result)
        {
            result.Clear();
            if (tower?.Upgrade == null) return;
            Add(tower.Upgrade.Branch1, result);
            Add(tower.Upgrade.Branch2, result);
            for (var id = 0; id < UpgradeTuning.BranchCount; id++)
                if (tower.Upgrade.HasBranch(id)) Add(id, result);
        }

        private static void Add(int id, List<int> result)
        {
            if (id >= 0 && id < UpgradeTuning.BranchCount && !result.Contains(id)) result.Add(id);
        }
    }
}
