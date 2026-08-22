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


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
            Destroyed = null;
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


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
        }
    }

    /// <summary>
    /// 메타 진행(#19) 상수. 권위 소스 = design/gdd/메타-진행-시스템.md (v6, 2026-07-23).
    /// 이 값들을 바꾸면 GDD F1/F2/F4/F5와 entities.yaml을 함께 갱신해야 한다.
    /// </summary>
    public static class MetaConstants
    {
        /// <summary>처치당 은방울 드롭 확률. 웨이브·사이클 무관 고정 (#19 F1).</summary>
        public const float SHARD_DROP_RATE = 0.25f;

        /// <summary>갈래 랭크 1 비용 (#19 F2).</summary>
        public const int RANK_COST_BASE = 100;

        /// <summary>
        /// 랭크 단계 성장률 (#19 F2). ⚠️ 1.3 미만으로 내리지 말 것 —
        /// 방울 수입이 도달 웨이브를 따라 자라므로 그 미만이면 실질 난이도가 역전된다
        /// (상위 랭크가 하위 랭크보다 쉬워짐).
        /// </summary>
        public const float RANK_COST_GROWTH = 1.5f;

        /// <summary>갈래당 최대 랭크 (#19 F2). 마스터리 최대 = 6갈래 × 5 = 30.</summary>
        public const int MAX_RANK = 5;

        /// <summary>트랙 리셋 수수료 (#19 R10). 투자분은 환급되고 이 수수료만 소실.</summary>
        public const int SHARD_RESET_COST = 500;

        /// <summary>갈래를 랭크 n으로 올리는 비용 = [100, 150, 225, 338, 506] (#19 F2).</summary>
        public static int RankCost(int n)
        {
            if (n < 1 || n > MAX_RANK) return 0;
            return Mathf.RoundToInt(RANK_COST_BASE * Mathf.Pow(RANK_COST_GROWTH, n - 1));
        }

        /// <summary>랭크 0에서 targetRank까지의 누적 비용(트랙 리셋 환급 계산용).</summary>
        public static int CumulativeCost(int targetRank)
        {
            var sum = 0;
            for (var n = 1; n <= Mathf.Clamp(targetRank, 0, MAX_RANK); n++) sum += RankCost(n);
            return sum;
        }
    }

    public sealed class MetaProgressionManager : MonoBehaviour
    {
        public static event Action Changed;

        /// <summary>
        /// 드롭 판정 난수 공급자. 유닛 테스트 결정론 전용 DI (#19 AC1~AC3).
        /// 드롭 강제 = () =&gt; 0f, 드롭 차단 = () =&gt; 1f.
        /// ⚠️ 별도의 드롭률 주입 경로를 추가하지 말 것 — 주입 경로 이원화 금지(ADR-0011).
        /// </summary>
        private Func<float> _randomProvider = () => UnityEngine.Random.value;

        private bool _hasPendingBellWrite;

        public void SetRandomProviderForTest(Func<float> provider)
        {
            _randomProvider = provider ?? (() => UnityEngine.Random.value);
        }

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

        /// <summary>
        /// 천적 처치 시 은방울 드롭 (#19 F1 v6, TR-meta-007).
        /// 고정 확률 <see cref="MetaConstants.SHARD_DROP_RATE"/>로 정확히 1개.
        /// <para>
        /// ⚠️ <paramref name="currentWave"/>는 확률에 관여하지 않는다. v6에서 사이클 모델
        /// (웨이브가 깊어질수록 드롭량 1→2→3)이 폐기됐다 — 마리수 증가와 곱해져 방울 수입이
        /// 웨이브 깊이에 이중 초선형이 됐기 때문이다. 인자는 TR 계약 유지 목적으로만 남는다.
        /// 웨이브에 따라 확률이나 드롭량이 달라지도록 고치면 회귀다(#19 AC2).
        /// </para>
        /// <para>
        /// GLM 직접 호출 전용(ADR-0011) — 다른 시스템이 CombatSystem 이벤트를 직접 구독해
        /// 드롭을 처리하지 말 것.
        /// </para>
        /// </summary>
        /// <returns>은방울이 실제로 드롭됐으면 true (연출 트리거용).</returns>
        public bool OnEnemyKilled(int currentWave)
        {
            if (_randomProvider() >= MetaConstants.SHARD_DROP_RATE)
            {
                return false;
            }

            // 디스크 flush는 FlushPendingSilverBell()에 위임한다 — 세션당 약 75회 발생하므로
            // 매번 PlayerPrefs.Save()를 때리면 프레임 히칭이 생긴다(#6 저장 트리거 노트).
            SaveManager.SaveSilverBellDeferred(SaveManager.LoadSilverBell() + 1);
            _hasPendingBellWrite = true;
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// 지연 저장된 드롭분을 디스크에 flush한다.
        /// GLM이 OnApplicationPause(true)·게임오버에서 호출 (앱 강제 종료 대비, #19 E6).
        /// </summary>
        public void FlushPendingSilverBell()
        {
            if (!_hasPendingBellWrite)
            {
                return;
            }

            SaveManager.FlushSilverBell();
            _hasPendingBellWrite = false;
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
        }
    }
}
