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
    }

    public sealed class BaseHPSystem : MonoBehaviour
    {
        [SerializeField] private int maxHp = 100;
        [SerializeField] private int startingHp = 80;

        private int runtimeMaxHp;

        public static event Action Changed;
        public static event Action Destroyed;

        public int MaxHp => runtimeMaxHp > 0 ? runtimeMaxHp : maxHp;
        public int Hp { get; private set; }

        public void ResetRun()
        {
            runtimeMaxHp = maxHp;
            Hp = Mathf.Clamp(startingHp, 1, MaxHp);
            Changed?.Invoke();
        }

        public void ApplyMaxHpMultiplier(float multiplier)
        {
            var previousMax = MaxHp;
            runtimeMaxHp = Mathf.Max(1, Mathf.RoundToInt(maxHp * Mathf.Max(0.1f, multiplier)));
            if (runtimeMaxHp > previousMax)
            {
                Hp += runtimeMaxHp - previousMax;
            }

            Hp = Mathf.Clamp(Hp, 0, runtimeMaxHp);
            Changed?.Invoke();
        }

        public void Damage(int amount)
        {
            if (Hp <= 0)
            {
                return;
            }

            Hp = Mathf.Max(0, Hp - Mathf.Max(1, amount));
            Changed?.Invoke();
            if (Hp == 0)
            {
                Destroyed?.Invoke();
                GameCueBus.Emit(CueKind.BaseDestroyed, transform.position);
            }
        }

        public void Repair(int amount)
        {
            Hp = Mathf.Min(MaxHp, Hp + Mathf.Max(0, amount));
            Changed?.Invoke();
        }
    }

    public sealed class ScoreSystem : MonoBehaviour
    {
        public static event Action Changed;

        public int HighScore => SaveManager.LoadHighScore();
        public int WavesSurvived { get; private set; }
        public int Kills { get; private set; }
        public int DamageDealt { get; private set; }

        public void ResetRun()
        {
            WavesSurvived = 0;
            Kills = 0;
            DamageDealt = 0;
            Changed?.Invoke();
        }

        public void RegisterWaveClear(int waveNumber)
        {
            WavesSurvived = Mathf.Max(WavesSurvived, waveNumber);
            Changed?.Invoke();
        }

        public void RegisterKill()
        {
            Kills++;
            Changed?.Invoke();
        }

        public void RegisterDamage(float amount)
        {
            DamageDealt += Mathf.Max(0, Mathf.RoundToInt(amount));
            Changed?.Invoke();
        }
    }

    public sealed class MetaProgressionManager : MonoBehaviour
    {
        public static event Action Changed;

        public int MetaGold => SaveManager.LoadMetaGold();
        public int Gems => SaveManager.LoadGems();
        public int SilverBell => SaveManager.LoadSilverBell();

        public int SelectedCommanderIndex
        {
            get => SaveManager.LoadLastCommander();
            private set
            {
                SaveManager.SaveLastCommander(value);
                Changed?.Invoke();
            }
        }

        public void SelectCommander(int index)
        {
            SelectedCommanderIndex = index;
        }

        public int GetCommanderBranchRank(string commanderId, string branchId)
        {
            return SaveManager.LoadCommanderRank(commanderId, branchId);
        }

        public void SetCommanderBranchRank(string commanderId, string branchId, int rank)
        {
            SaveManager.SaveCommanderRank(commanderId, branchId, rank);
            Changed?.Invoke();
        }

        public int GetCommanderBranchChoice(string commanderId, string branchId)
        {
            return SaveManager.LoadCommanderBranch(commanderId, branchId);
        }

        public void SetCommanderBranchChoice(string commanderId, string branchId, int branch)
        {
            SaveManager.SaveCommanderBranch(commanderId, branchId, branch);
            Changed?.Invoke();
        }

        public bool TrySpendSilverBell(int amount)
        {
            if (!SaveManager.TrySpendSilverBell(amount))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        public void AddSilverBell(int amount)
        {
            SaveManager.AddSilverBell(amount);
            Changed?.Invoke();
        }
    }
}
