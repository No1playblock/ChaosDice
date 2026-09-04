using System;
using UnityEngine;

namespace ChaosDice
{
    public sealed class EconomySystem : MonoBehaviour
    {
        private const int DefaultStartingGold = 100;
        private const int DefaultBaseTowerRollCost = 20;
        private const float DefaultTowerRollCostGrowth = 1f;

        [SerializeField] private int baseStartingGold = DefaultStartingGold;
        [SerializeField] private int baseTowerRollCost = DefaultBaseTowerRollCost;
        [SerializeField] private float towerRollCostGrowth = DefaultTowerRollCostGrowth;
        [SerializeField] private RuleDraftSystem rules;

        public static event Action Changed;

        public int Gold { get; private set; }
        public int StartingGold => Mathf.Max(0, baseStartingGold);
        public int TowerRollCost => GetTowerRollCost(1);

        public void Configure(RuleDraftSystem ruleSystem)
        {
            rules = ruleSystem;
            rules?.UpdateCurrentGold(Gold);
        }

        public void ResetRun()
        {
            Gold = StartingGold;
            Changed?.Invoke();
            rules?.UpdateCurrentGold(Gold);
        }

        public int GetTowerRollCost(int waveNumber)
        {
            waveNumber = Mathf.Max(1, waveNumber);
            var cost = baseTowerRollCost + Mathf.FloorToInt(Mathf.Max(0f, towerRollCostGrowth) * (waveNumber - 1));
            return Mathf.Max(1, cost);
        }

        public int MaxAffordableRolls(int waveNumber)
        {
            var cost = GetTowerRollCost(waveNumber);
            return cost > 0 ? Mathf.Max(0, Gold / cost) : int.MaxValue;
        }

        public bool TrySpendGold(int amount)
        {
            amount = Mathf.Max(0, amount);
            if (Gold < amount)
            {
                return false;
            }

            Gold -= amount;
            Changed?.Invoke();
            rules?.UpdateCurrentGold(Gold);
            if (amount > 0)
            {
                rules?.FireTrigger(RuleTrigger.OnGoldSpent, new RuleTriggerArgs(amount: amount, gold: Gold));
            }
            return true;
        }

        public void AddGold(int amount)
        {
            Gold = Mathf.Max(0, Gold + amount);
            Changed?.Invoke();
            rules?.UpdateCurrentGold(Gold);
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
        }
    }

}
