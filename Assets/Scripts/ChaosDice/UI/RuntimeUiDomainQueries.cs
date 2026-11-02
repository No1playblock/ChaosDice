using BigInteger = System.Numerics.BigInteger;
using UnityEngine;

namespace ChaosDice
{
    internal static class RuntimeUiDomainQueries
    {
        internal const string CommanderUpgradeBranchId = "passive";
        internal const string CommanderUpgradeAbilityBranchId = "ultimate";

        // 구 목업 강화 화면은 랭크별 비용 곡선 대신 대표 비용 한 종류만 표시한다.
        // 실제 강화 경로는 RankCost(n)을 쓰며, 이 값은 목업 표시용 RankCost(1)이다.
        internal static readonly int CommanderUpgradeSilverBellCost = MetaConstants.RankCost(1);
        internal static readonly int CommanderUpgradeAbilitySilverBellCost = MetaConstants.RankCost(1);

        // 실제 값의 단일 소유자는 MetaConstants다.
        internal static readonly int CommanderUpgradeResetSilverBellCost = MetaConstants.SHARD_RESET_COST;
        internal const int CommanderUpgradeMaxRank = MetaConstants.MAX_RANK;

        internal static BigInteger GetAvailableGold(GameLoopManager manager)
        {
            return manager != null && manager.Economy != null
                ? BigInteger.Max(0, manager.Economy.Gold)
                : 100;
        }

        internal static int GetMetaSilverBellCount(GameLoopManager manager)
        {
            if (manager == null)
            {
                return 2341;
            }

            var meta = manager.GetComponent<MetaProgressionManager>();
            return meta != null ? meta.SilverBell : 2341;
        }
    }
}
