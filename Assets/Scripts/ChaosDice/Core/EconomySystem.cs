using BigInteger = System.Numerics.BigInteger;
using System;
using UnityEngine;

namespace ChaosDice
{
    public sealed partial class EconomySystem : MonoBehaviour
    {
        private const int DefaultStartingGold = 150;
        private const int DefaultBaseTowerRollCost = 20;
        private const float DefaultTowerRollCostGrowth = 1f;
        private const int DraftBaseCost = 14;
        private const int DraftDrawGrowth = 10;

        [SerializeField] private int baseStartingGold = DefaultStartingGold;
        [SerializeField] private int baseTowerRollCost = DefaultBaseTowerRollCost;
        [SerializeField] private float towerRollCostGrowth = DefaultTowerRollCostGrowth;
        [SerializeField] private RuleDraftSystem rules;

        public static event Action Changed;

        public long Gold { get; private set; }
        public int StartingGold => Mathf.Max(0, baseStartingGold);
        public BigInteger TowerRollCost => GetTowerRollCost(1);

        public void Configure(RuleDraftSystem ruleSystem)
        {
            rules = ruleSystem;
            rules?.UpdateCurrentGold(Gold);
        }

        public void ResetRun()
        {
            Gold = StartingGold;
            NotifyBalanceChanged();
        }

        public BigInteger GetTowerRollCost(BigInteger waveNumber)
        {
            waveNumber = BigInteger.Max(1, waveNumber);
            var cost = baseTowerRollCost + GoldMath.FloorProduct(waveNumber - 1, Mathf.Max(0f, towerRollCostGrowth));
            return BigInteger.Max(1, cost);
        }

        /// <summary>
        /// Returns the shared card-draft cost. Draw numbers are one-based across
        /// the entire run; waveNumber is retained for existing callers.
        /// </summary>
        public BigInteger GetDraftCost(BigInteger waveNumber, BigInteger drawNumber)
        {
            drawNumber = BigInteger.Max(1, drawNumber);
            return DraftBaseCost + DraftDrawGrowth * (drawNumber - 1);
        }

        public BigInteger MaxAffordableRolls(BigInteger waveNumber)
        {
            var cost = GetTowerRollCost(waveNumber);
            return cost > 0 ? BigInteger.Max(0, Gold / cost) : int.MaxValue;
        }

        public bool TrySpendGold(BigInteger amount)
        {
            if (!GoldMath.TryDebit(Gold, amount, out var remaining))
            {
                return false;
            }

            Gold = remaining;
            NotifyBalanceChanged();
            if (amount > 0)
            {
                rules?.FireTrigger(RuleTrigger.OnGoldSpent, new RuleTriggerArgs(amount: amount, gold: Gold));
            }
            return true;
        }

        public void AddGold(BigInteger amount)
        {
            Gold = GoldMath.Credit(Gold, amount);
            NotifyBalanceChanged();
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
        }
    }

}
