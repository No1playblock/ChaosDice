using BigInteger = System.Numerics.BigInteger;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public enum TelKind
    {
        None = 0,
        Strike,
        Burst,
        Status,
        Chain,
        Gold,
        Payout,
        Spawn,
        Empower,
        Guard
    }

    public readonly struct RuleTelSignal
    {
        public RuleTelSignal(int ruleId, TelKind kind, Vector2 worldPos, float magnitude)
        {
            RuleId = ruleId;
            Kind = kind;
            WorldPos = worldPos;
            Magnitude = magnitude;
        }

        public int RuleId { get; }
        public TelKind Kind { get; }
        public Vector2 WorldPos { get; }
        public float Magnitude { get; }
    }

    public struct RuleMods
    {
        public float TowerDamageMultiplier;
        public float TowerAttackSpeedMultiplier;
        public float TowerRangeMultiplier;
        public float TowerAreaMultiplier;
        public float TowerDotMultiplier;
        public float TowerCritChanceAdd;
        public float TowerCritMultiplierAdd;
        public float TowerBonusDamagePerHit;
        public float TowerCurrentHpDamageRate;
        public float TowerDoubleAttackChance;
        public float ExecuteHpRatio;
        public int PrepRerollBonus;
        public float KillRewardMultiplier;
        public float ClearRewardMultiplier;
        public float TowerRollCostMultiplier;
        public float BaseMaxHpMultiplier;
        public float BaseRepairPercent;
        public float LeakDamageMultiplier;
        public float PierceDamageMultiplier;
        public float DensityDamagePerTargetAdd;
        public float SpreadDamageRatio;
        public float SellRefundRateAdd;
        public float DotMaxHpPerTickAdd;
        public float DotAffectedDamageMultiplier;
        public float EmberDamageRatio;
        public float EmberDuration;
        public int EmberRuleId;
        public bool TargetFarthestEnemy;
        public bool AddsPierceTarget;
        public bool PandemicEnabled;
        public int PandemicMaxChain;

        public static RuleMods Identity()
        {
            return new RuleMods
            {
                TowerDamageMultiplier = 1f,
                TowerAttackSpeedMultiplier = 1f,
                TowerRangeMultiplier = 1f,
                TowerAreaMultiplier = 1f,
                TowerDotMultiplier = 1f,
                KillRewardMultiplier = 1f,
                ClearRewardMultiplier = 1f,
                TowerRollCostMultiplier = 1f,
                BaseMaxHpMultiplier = 1f,
                LeakDamageMultiplier = 1f,
                PierceDamageMultiplier = 1f,
                DotAffectedDamageMultiplier = 1f
            };
        }
    }

    [Flags]
    public enum RuleRuntimeReset
    {
        None = 0,
        OnIdle = 1,
        OnNonCrit = 2,
        OnWaveEnd = 4,
        PromoteOnWaveStart = 8,
        ClearActiveOnWaveEnd = 16
    }

    public enum RuleRuntimeScope
    {
        Tower,
        Enemy
    }

    public readonly struct RuleRuntimeKey : IEquatable<RuleRuntimeKey>
    {
        public RuleRuntimeKey(RuleRuntimeScope scope, int ruleId, int entityId)
        {
            Scope = scope;
            RuleId = ruleId;
            EntityId = entityId;
        }

        public RuleRuntimeScope Scope { get; }
        public int RuleId { get; }
        public int EntityId { get; }

        public bool Equals(RuleRuntimeKey other)
        {
            return Scope == other.Scope && RuleId == other.RuleId && EntityId == other.EntityId;
        }

        public override bool Equals(object obj)
        {
            return obj is RuleRuntimeKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = (int)Scope;
                hash = (hash * 397) ^ RuleId;
                return (hash * 397) ^ EntityId;
            }
        }
    }

    public struct RuleRuntimeEntry
    {
        public int StackCount;
        public BigInteger Counter;
        public float Value;
        public float ActiveValue;
        public float ExpiresAt;
        public bool Flag;
        public float DamageMultiplier;
        public float DamageTakenMultiplier;
        public float AttackSpeedMultiplier;
        public BigDyadic CarryDamage;
        public float CritChanceAdd;
        public float CritMultiplierAdd;
        public RuleRuntimeReset ResetFlags;

        public static RuleRuntimeEntry Identity()
        {
            return new RuleRuntimeEntry
            {
                DamageMultiplier = 1f,
                DamageTakenMultiplier = 1f,
                AttackSpeedMultiplier = 1f
            };
        }
    }

    public struct RuleDotState
    {
        public int RuleId;
        public int SourceTowerId;
        public int TargetId;
        public BigDyadic TickDamage;
        public float RemainingDuration;
        public float TickInterval;
        public float TimeUntilTick;
        public int ChainDepth;
        public Vector2 LastPosition;
    }

    public interface IRuleDotProcessor
    {
        bool ProcessRuleDotTick(in RuleDotState dot);
    }

    public sealed class RuleRuntimeState
    {
        public AugmentPreparationLedger Preparation { get; internal set; } = new AugmentPreparationLedger();
        private readonly Dictionary<int, RuleRuntimeEntry> entries = new Dictionary<int, RuleRuntimeEntry>(72);
        private readonly Dictionary<RuleRuntimeKey, RuleRuntimeEntry> entityEntries = new Dictionary<RuleRuntimeKey, RuleRuntimeEntry>(96);
        private readonly List<RuleRuntimeKey> removalKeys = new List<RuleRuntimeKey>(32);
        private readonly List<int> entryKeys = new List<int>(72);
        private readonly List<RuleDotState> dots = new List<RuleDotState>(32);
        private readonly List<RuleDotState> pendingDots = new List<RuleDotState>(8);
        private bool advancingDots;
        private bool towerRolledThisWave;

        public int Count => entries.Count + entityEntries.Count + dots.Count;
        public BigInteger CurrentGold { get; private set; }
        public BigInteger CurrentTowerRollCost { get; private set; }
        public BigInteger WavesWithoutTowerRoll { get; private set; }
        public int WaveLeakDamage { get; private set; }

        public RuleRuntimeEntry Get(int ruleId)
        {
            RuleRuntimeEntry entry;
            return entries.TryGetValue(ruleId, out entry) ? entry : default;
        }

        public void Set(int ruleId, in RuleRuntimeEntry entry)
        {
            entries[ruleId] = entry;
        }

        public int AddStack(int ruleId, int amount, int maxStacks)
        {
            var entry = Get(ruleId);
            var next = entry.StackCount + amount;
            entry.StackCount = maxStacks > 0 ? Mathf.Clamp(next, 0, maxStacks) : Mathf.Max(0, next);
            Set(ruleId, entry);
            return entry.StackCount;
        }

        public void Remove(int ruleId)
        {
            entries.Remove(ruleId);
        }

        public RuleRuntimeEntry Get(RuleRuntimeScope scope, int ruleId, int entityId)
        {
            RuleRuntimeEntry entry;
            return entityEntries.TryGetValue(new RuleRuntimeKey(scope, ruleId, entityId), out entry)
                ? entry
                : RuleRuntimeEntry.Identity();
        }

        public void Set(RuleRuntimeScope scope, int ruleId, int entityId, in RuleRuntimeEntry entry)
        {
            entityEntries[new RuleRuntimeKey(scope, ruleId, entityId)] = entry;
        }

        public int AddStack(RuleRuntimeScope scope, int ruleId, int entityId, int amount, int maxStacks)
        {
            var entry = Get(scope, ruleId, entityId);
            var next = entry.StackCount + amount;
            entry.StackCount = maxStacks > 0 ? Mathf.Clamp(next, 0, maxStacks) : Mathf.Max(0, next);
            Set(scope, ruleId, entityId, entry);
            return entry.StackCount;
        }

        public void Remove(RuleRuntimeScope scope, int ruleId, int entityId)
        {
            entityEntries.Remove(new RuleRuntimeKey(scope, ruleId, entityId));
        }

        public void RemoveTower(int towerId)
        {
            removalKeys.Clear();
            foreach (var pair in entityEntries)
            {
                if (pair.Key.Scope == RuleRuntimeScope.Tower && pair.Key.EntityId == towerId)
                {
                    removalKeys.Add(pair.Key);
                }
            }

            for (var i = 0; i < removalKeys.Count; i++)
            {
                entityEntries.Remove(removalKeys[i]);
            }
        }

        public void UpdateGold(BigInteger gold)
        {
            CurrentGold = gold;
        }

        public void UpdateTowerRollCost(BigInteger cost)
        {
            CurrentTowerRollCost = cost;
        }

        public void NotifyTowerRolled()
        {
            WavesWithoutTowerRoll = 0;
            towerRolledThisWave = true;
        }

        public void RegisterLeakDamage(int damage)
        {
            WaveLeakDamage += Mathf.Max(0, damage);
        }

        public void BeginWave()
        {
            WaveLeakDamage = 0;
            entryKeys.Clear();
            foreach (var pair in entries)
            {
                if ((pair.Value.ResetFlags & RuleRuntimeReset.PromoteOnWaveStart) != 0)
                {
                    entryKeys.Add(pair.Key);
                }
            }

            for (var i = 0; i < entryKeys.Count; i++)
            {
                var ruleId = entryKeys[i];
                var entry = entries[ruleId];
                entry.ActiveValue = entry.Value;
                entry.Value = 0f;
                entries[ruleId] = entry;
            }
        }

        public void EndWave()
        {
            WaveLeakDamage = 0;
            if (!towerRolledThisWave)
            {
                WavesWithoutTowerRoll++;
            }
            towerRolledThisWave = false;

            entryKeys.Clear();
            foreach (var pair in entries)
            {
                if ((pair.Value.ResetFlags & (RuleRuntimeReset.OnWaveEnd | RuleRuntimeReset.ClearActiveOnWaveEnd)) != 0)
                {
                    entryKeys.Add(pair.Key);
                }
            }

            for (var i = 0; i < entryKeys.Count; i++)
            {
                var ruleId = entryKeys[i];
                var entry = entries[ruleId];
                if ((entry.ResetFlags & RuleRuntimeReset.OnWaveEnd) != 0)
                {
                    entries.Remove(ruleId);
                    continue;
                }

                entry.ActiveValue = 0f;
                entries[ruleId] = entry;
            }

            removalKeys.Clear();
            foreach (var pair in entityEntries)
            {
                if ((pair.Value.ResetFlags & RuleRuntimeReset.OnWaveEnd) != 0)
                {
                    removalKeys.Add(pair.Key);
                }
            }

            for (var i = 0; i < removalKeys.Count; i++)
            {
                entityEntries.Remove(removalKeys[i]);
            }
        }

        public void ResetTowerEntries(int towerId, RuleRuntimeReset resetFlag)
        {
            removalKeys.Clear();
            foreach (var pair in entityEntries)
            {
                if (pair.Key.Scope == RuleRuntimeScope.Tower
                    && pair.Key.EntityId == towerId
                    && (pair.Value.ResetFlags & resetFlag) != 0)
                {
                    removalKeys.Add(pair.Key);
                }
            }

            for (var i = 0; i < removalKeys.Count; i++)
            {
                entityEntries.Remove(removalKeys[i]);
            }
        }

        public void ContributeTowerMods(int towerId, float now, ref RuleMods mods)
        {
            removalKeys.Clear();
            foreach (var pair in entityEntries)
            {
                if (pair.Key.Scope != RuleRuntimeScope.Tower || pair.Key.EntityId != towerId)
                {
                    continue;
                }

                var entry = pair.Value;
                if (entry.ExpiresAt > 0f && now >= entry.ExpiresAt)
                {
                    removalKeys.Add(pair.Key);
                    continue;
                }

                mods.TowerDamageMultiplier *= entry.DamageMultiplier > 0f ? entry.DamageMultiplier : 1f;
                mods.TowerAttackSpeedMultiplier *= entry.AttackSpeedMultiplier > 0f ? entry.AttackSpeedMultiplier : 1f;
                mods.TowerCritChanceAdd += entry.CritChanceAdd;
                mods.TowerCritMultiplierAdd += entry.CritMultiplierAdd;
            }

            for (var i = 0; i < removalKeys.Count; i++)
            {
                entityEntries.Remove(removalKeys[i]);
            }
        }

        public float GetEnemyDamageTakenMultiplier(int enemyId)
        {
            var multiplier = 1f;
            foreach (var pair in entityEntries)
            {
                if (pair.Key.Scope == RuleRuntimeScope.Enemy && pair.Key.EntityId == enemyId)
                {
                    multiplier *= pair.Value.DamageTakenMultiplier > 0f ? pair.Value.DamageTakenMultiplier : 1f;
                }
            }

            return multiplier;
        }

        public bool HasDot(int targetId)
        {
            for (var i = 0; i < dots.Count; i++)
            {
                if (dots[i].TargetId == targetId && dots[i].RemainingDuration > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        public float GetDotRemaining(int targetId)
        {
            var remaining = 0f;
            foreach (var dot in dots) if (dot.TargetId == targetId) remaining = Mathf.Max(remaining, dot.RemainingDuration);
            return remaining;
        }
        public float GetDotSourceRemaining(int targetId, int ruleId)
        {
            var remaining=0f;
            foreach(var dot in dots) if(dot.TargetId==targetId && dot.RuleId==ruleId)
                remaining=Mathf.Max(remaining,dot.RemainingDuration);
            return remaining;
        }

        public void ApplyOrRefreshDot(in RuleDotState dot)
        {
            var destination = advancingDots ? pendingDots : dots;
            for (var i = 0; i < destination.Count; i++)
            {
                var current = destination[i];
                if (current.RuleId != dot.RuleId || current.SourceTowerId != dot.SourceTowerId || current.TargetId != dot.TargetId)
                {
                    continue;
                }

                current.TickDamage = BigDyadic.Max(current.TickDamage, dot.TickDamage);
                current.RemainingDuration = Mathf.Max(current.RemainingDuration, dot.RemainingDuration);
                current.TickInterval = dot.TickInterval;
                current.TimeUntilTick = dot.TickInterval;
                current.ChainDepth = Mathf.Min(current.ChainDepth, dot.ChainDepth);
                current.LastPosition = dot.LastPosition;
                destination[i] = current;
                return;
            }

            destination.Add(dot);
        }

        public void AdvanceDots(float deltaTime, IRuleDotProcessor processor)
        {
            if (processor == null || deltaTime <= 0f)
            {
                return;
            }

            advancingDots = true;
            for (var i = dots.Count - 1; i >= 0; i--)
            {
                var dot = dots[i];
                dot.RemainingDuration -= deltaTime;
                dot.TimeUntilTick -= deltaTime;
                var targetAlive = true;
                while (dot.TimeUntilTick <= 0f && dot.RemainingDuration >= 0f && targetAlive)
                {
                    targetAlive = processor.ProcessRuleDotTick(dot);
                    dot.TimeUntilTick += Mathf.Max(float.Epsilon, dot.TickInterval);
                }

                if (!targetAlive || dot.RemainingDuration <= 0f)
                {
                    dots.RemoveAt(i);
                }
                else
                {
                    dots[i] = dot;
                }
            }

            advancingDots = false;
            for (var i = 0; i < pendingDots.Count; i++)
            {
                ApplyOrRefreshDot(pendingDots[i]);
            }
            pendingDots.Clear();
        }

        public void RemoveEnemy(int enemyId)
        {
            RemoveEnemyEntries(enemyId);

            for (var i = dots.Count - 1; i >= 0; i--)
            {
                if (dots[i].TargetId == enemyId)
                {
                    dots.RemoveAt(i);
                }
            }
        }

        public void RemoveEnemyEntries(int enemyId)
        {
            removalKeys.Clear();
            foreach (var pair in entityEntries)
            {
                if (pair.Key.Scope == RuleRuntimeScope.Enemy && pair.Key.EntityId == enemyId)
                {
                    removalKeys.Add(pair.Key);
                }
            }

            for (var i = 0; i < removalKeys.Count; i++)
            {
                entityEntries.Remove(removalKeys[i]);
            }

        }

        public void Reset()
        {
            Preparation = new AugmentPreparationLedger();
            entries.Clear();
            entityEntries.Clear();
            removalKeys.Clear();
            entryKeys.Clear();
            dots.Clear();
            pendingDots.Clear();
            advancingDots = false;
            towerRolledThisWave = false;
            CurrentGold = 0;
            WavesWithoutTowerRoll = 0;
            CurrentTowerRollCost = 0;
            WaveLeakDamage = 0;
        }
    }

    public sealed class RuleAttackFrame
    {
        public float DamageMultiplier { get; set; } = 1f;
        public BigDyadic BonusDamage { get; set; }
        public BigDyadic OverkillDamage { get; set; }
        public BigDyadic CarryDamageConsumed { get; set; }
        public float EmberDamageRatio { get; set; }
        public float EmberDuration { get; set; }
        public int EmberRuleId { get; set; }
        public bool PandemicRequested { get; set; }
        public BigInteger GoldReward { get; set; }

        public void Reset()
        {
            DamageMultiplier = 1f;
            BonusDamage = 0f;
            OverkillDamage = 0f;
            CarryDamageConsumed = 0;
            EmberDamageRatio = 0f;
            EmberDuration = 0f;
            EmberRuleId = 0;
            PandemicRequested = false;
            GoldReward = 0;
        }
    }

    public sealed class RuleUpgradeFrame
    {
        public float ExtraGainMult { get; set; }
        public float GlobalSpeedAdd { get; set; }
        public int ExtraTier { get; set; }
        public bool GrantSiblingBranch { get; set; }
        public bool BranchSelected { get; set; }
        public int SelectedBranchId { get; set; } = -1;

        public void Reset()
        {
            ExtraGainMult = 0f;
            GlobalSpeedAdd = 0f;
            ExtraTier = 0;
            GrantSiblingBranch = false;
            BranchSelected = false;
            SelectedBranchId = -1;
        }
    }

    public readonly struct UpgradeLossQuery
    {
        public UpgradeLossQuery(int towerId, int tier, AxisKind lossAxis)
        {
            TowerId = towerId;
            Tier = tier;
            LossAxis = lossAxis;
        }

        public int TowerId { get; }
        public int Tier { get; }
        public AxisKind LossAxis { get; }
    }

    public sealed class RuleEconomyFrame
    {
        public BigInteger GoldReward { get; set; }
        public float ClearRewardMultiplier { get; set; } = 1f;
        public float BaseRepairPercent { get; set; }

        public void Reset()
        {
            GoldReward = 0;
            ClearRewardMultiplier = 1f;
            BaseRepairPercent = 0f;
        }
    }

    public sealed class RulePayoutFrame
    {
        private readonly List<AugmentSettlementFactor> decisions = new List<AugmentSettlementFactor>();
        public void RecordFactor(int ruleId, string text)
        {
            if (previewMode) return;
            decisions.Add(new AugmentSettlementFactor(ruleId, text));
        }
        internal GambleIncomeTrace IncomeTrace;
        internal float IncomeStaticBonus, IncomeRefundRate;
        internal BigInteger IncomeDiceGold;
        internal void ObserveIncome(RuleDefinition rule)
        {
            IncomeTrace?.Observe(rule.RuleId, rule.RuleName,
                Mathf.Max(0f, 1f + (IncomeStaticBonus + PayoutBonusSum)) * SpikeMultiplier * BustMultiplier,
                IncomeDiceGold + GoldReward, IncomeRefundRate);
        }
        public AugmentSettlementFactor[] FactorSnapshot() => decisions.ToArray();

        private const int RuleIdMax = 72;
        private readonly float[] rolls = new float[RuleIdMax + 1];
        private bool previewMode;

        public float PayoutBonusSum { get; set; }
        public float SpikeMultiplier { get; set; } = 1f;
        public float BustMultiplier { get; set; } = 1f;
        public BigInteger GoldReward { get; set; }
        public BigInteger BossBounty { get; private set; }

        public void Reset(bool preview, BigInteger bossBounty = default)
        {
            decisions.Clear();
            IncomeTrace = null;
            System.Array.Fill(rolls, -1f);
            previewMode = preview;
            PayoutBonusSum = 0f;
            SpikeMultiplier = 1f;
            BustMultiplier = 1f;
            GoldReward = 0;
            BossBounty = bossBounty;
        }

        public float GetRoll(int ruleId)
        {
            if (previewMode) return 0.5f;
            if (ruleId < 0 || ruleId > RuleIdMax) return 0.5f;
            if (rolls[ruleId] < 0f) rolls[ruleId] = UnityEngine.Random.value;
            return rolls[ruleId];
        }
    }

    public sealed class RuleDiceRollFrame
    {
        internal void RecordIncome(RuleDefinition rule, BigInteger amount)
        { if (!amount.IsZero) decisions.Add(new AugmentSettlementFactor(rule.RuleId, rule.RuleName, amount)); }
        private readonly List<AugmentSettlementFactor> decisions = new List<AugmentSettlementFactor>();
        public void RecordFactor(int ruleId, string text)
        {
            decisions.Add(new AugmentSettlementFactor(ruleId, text));
        }
        public AugmentSettlementFactor[] FactorSnapshot() => decisions.ToArray();

        public int HandTier { get; set; }
        public BigInteger Stake { get; private set; }
        public BigInteger TowerRollCost { get; private set; }
        public BigInteger BossBounty { get; private set; }
        public float EmberDuration { get; private set; }
        public BigInteger GoldReward { get; set; }
        public int FreeTowerCount { get; set; }

        public void Reset(int handTier, BigInteger stake, BigInteger towerRollCost, BigInteger bossBounty, float emberDuration)
        {
            decisions.Clear();
            HandTier = handTier;
            Stake = stake;
            TowerRollCost = towerRollCost;
            BossBounty = bossBounty;
            EmberDuration = emberDuration;
            GoldReward = 0;
            FreeTowerCount = 0;
        }
    }

    public sealed class RuleWaveFrame
    {
        public WaveSystem Wave { get; private set; }
        public ExactHpRatio SpawnProgress { get; private set; }
        public int FreeTowerCount { get; set; }

        public void Reset(WaveSystem wave, ExactHpRatio spawnProgress)
        {
            Wave = wave;
            SpawnProgress = spawnProgress;
            FreeTowerCount = 0;
        }
    }

    public readonly struct RuleContext
    {
        private readonly bool emitTelemetry;

        public RuleContext(RuleDefinition rule, RuleRuntimeState runtimeState)
            : this(rule, runtimeState, true)
        {
        }

        public RuleContext(RuleDefinition rule, RuleRuntimeState runtimeState, bool emitTelemetry)
        {
            Rule = rule;
            RuntimeState = runtimeState;
            this.emitTelemetry = emitTelemetry;
        }

        public RuleDefinition Rule { get; }
        public RuleRuntimeState RuntimeState { get; }
        public RuleRuntimeState Runtime => RuntimeState;

        public void EmitTel(Vector2 worldPosition, float magnitude)
        {
            if (!emitTelemetry || Rule == null || Mathf.Approximately(magnitude, 0f))
            {
                return;
            }

            var signal = new RuleTelSignal(Rule.RuleId, Rule.TelKind != TelKind.None ? Rule.TelKind : DefaultTelKind(Rule), worldPosition, magnitude);
            RuleEffectDispatcher.PublishTel(signal);
        }

        private static TelKind DefaultTelKind(RuleDefinition rule)
        {
            if (rule.BehaviorKey == "ColdSnap" || rule.BehaviorKey == "SpikeField") return TelKind.Status;
            if (rule.BehaviorKey == "LastRoar") return TelKind.Burst;
            if (rule.Trigger == RuleTrigger.OnPayout) return TelKind.Payout;
            if (rule.Domain == RuleDomain.Gold) return TelKind.Gold;
            return TelKind.Empower;
        }

        public void EmitConfiguredTel(Vector2 worldPosition, float magnitude)
        {
            if (!emitTelemetry || Rule == null || Mathf.Approximately(magnitude, 0f))
            {
                return;
            }

            TelKind kind;
            switch (Rule.VisualMarker)
            {
                case RuleVisualMarker.AreaRing:
                    kind = TelKind.Burst;
                    break;
                case RuleVisualMarker.DotAura:
                case RuleVisualMarker.Curse:
                    kind = TelKind.Status;
                    break;
                default:
                    kind = DefaultTelKind(Rule);
                    break;
            }

            var signal = new RuleTelSignal(Rule.RuleId, kind, worldPosition, magnitude);
            RuleEffectDispatcher.PublishTel(signal);
        }
    }

    public readonly struct RuleTriggerArgs
    {
        public RuleTriggerArgs(
            int sourceId = 0,
            int targetId = 0,
            Vector2 worldPosition = default,
            ExactHpRatio enemyHpRatio = default,
            int handTier = 0,
            BigInteger waveIndex = default,
            bool isBossWave = false,
            BigInteger gold = default,
            float baseHpRatio = 0f,
            float stakeRatio = 0f,
            bool isCrit = false,
            int hitIndex = 0,
            int hitCount = 0,
            BigInteger amount = default,
            int[] dice = null,
            float time = 0f,
            float normalizedDistance = 0f,
            bool targetHasDot = false,
            bool isNativePierce = false,
            bool isDot = false,
            int dotChainDepth = 0,
            bool commitState = false,
            RuleAttackFrame attackFrame = null,
            RulePayoutFrame payoutFrame = null,
            RuleUpgradeFrame upgradeFrame = null,
            RuleEconomyFrame economyFrame = null,
            RuleDiceRollFrame diceRollFrame = null)
        {
            SourceId = sourceId;
            TargetId = targetId;
            WorldPosition = worldPosition;
            EnemyHpRatio = enemyHpRatio;
            HandTier = handTier;
            WaveIndex = waveIndex;
            IsBossWave = isBossWave;
            Gold = gold;
            BaseHpRatio = baseHpRatio;
            StakeRatio = stakeRatio;
            IsCrit = isCrit;
            HitIndex = hitIndex;
            HitCount = hitCount;
            Amount = amount;
            Dice = dice;
            Time = time;
            NormalizedDistance = normalizedDistance;
            TargetHasDot = targetHasDot;
            IsNativePierce = isNativePierce;
            IsDot = isDot;
            DotChainDepth = dotChainDepth;
            CommitState = commitState;
            AttackFrame = attackFrame;
            PayoutFrame = payoutFrame;
            UpgradeFrame = upgradeFrame;
            EconomyFrame = economyFrame;
            DiceRollFrame = diceRollFrame;
        }

        public int SourceId { get; }
        public int TargetId { get; }
        public Vector2 WorldPosition { get; }
        public ExactHpRatio EnemyHpRatio { get; }
        public int HandTier { get; }
        public BigInteger WaveIndex { get; }
        public bool IsBossWave { get; }
        public BigInteger Gold { get; }
        public float BaseHpRatio { get; }
        public float StakeRatio { get; }
        public bool IsCrit { get; }
        public int HitIndex { get; }
        public int HitCount { get; }
        public BigInteger Amount { get; }
        public int[] Dice { get; }
        public float Time { get; }
        public float NormalizedDistance { get; }
        public bool TargetHasDot { get; }
        public bool IsNativePierce { get; }
        public bool IsDot { get; }
        public int DotChainDepth { get; }
        public bool CommitState { get; }
        public RuleAttackFrame AttackFrame { get; }
        public RulePayoutFrame PayoutFrame { get; }
        public RuleUpgradeFrame UpgradeFrame { get; }
        public RuleEconomyFrame EconomyFrame { get; }
        public RuleDiceRollFrame DiceRollFrame { get; }

        public RuleTriggerArgs WithHandTier(int handTier)
        {
            return new RuleTriggerArgs(
                SourceId, TargetId, WorldPosition, EnemyHpRatio, handTier, WaveIndex, IsBossWave,
                Gold, BaseHpRatio, StakeRatio, IsCrit, HitIndex, HitCount, Amount, Dice, Time,
                NormalizedDistance, TargetHasDot, IsNativePierce, IsDot, DotChainDepth, CommitState, AttackFrame,
                PayoutFrame, UpgradeFrame, EconomyFrame, DiceRollFrame);
        }

        public int CountDiceFace(int face)
        {
            var count = 0;
            if (Dice == null)
            {
                return count;
            }

            for (var i = 0; i < Dice.Length; i++)
            {
                if (Dice[i] == face)
                {
                    count++;
                }
            }

            return count;
        }
    }

    public interface IRuleBehavior
    {
        string Key { get; }
        void ContributeMods(RuleContext context, ref RuleMods mods);
        void OnTrigger(RuleContext context, RuleTriggerArgs args);
    }

    public interface IRuleDicePreprocessor
    {
    }

    public interface IRulePayoutSettlementBehavior
    {
    }

    public interface IRulePerTowerAttackBehavior
    {
    }

    public interface IRuleAttackResolutionBehavior
    {
        void BeforeAttackHit(RuleContext context, RuleTriggerArgs args);
        void AfterAttackHit(RuleContext context, RuleTriggerArgs args);
    }

    public interface IRulePayoutResolvedBehavior
    {
        void OnPayoutResolved(RuleContext context, RuleTriggerArgs args);
    }

    public interface IRuleEnemyNearBaseBehavior
    {
        void OnEnemyNearBase(RuleContext context, int enemyId, Vector2 worldPosition);
    }


    public interface IRuleTowerSoldBehavior
    {
        void OnTowerSold(RuleContext context, Vector2 worldPosition);
    }
    public interface IRuleBaseLethalBehavior
    {
        bool TryPreventLethal(RuleContext context, int incomingDamage, Vector2 worldPosition);
    }

    public interface IRuleUpgradeSuppressBehavior
    {
        bool TrySuppressLoss(RuleContext context, in UpgradeLossQuery query);
    }

    public interface IRuleWaveStartBehavior
    {
        void OnWaveStart(RuleContext context, RuleWaveFrame frame);
    }

    public interface IRuleWaveProgressBehavior
    {
        void OnWaveProgress(RuleContext context, RuleWaveFrame frame);
    }

    public abstract class RuleBehaviorBase : IRuleBehavior
    {
        public abstract string Key { get; }

        public virtual void ContributeMods(RuleContext context, ref RuleMods mods)
        {
        }

        public virtual void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
        }
    }

    public sealed class RuleEffectDispatcher
    {
        private readonly struct RuleBinding
        {
            public RuleBinding(RuleDefinition rule, IRuleBehavior behavior)
            {
                Rule = rule;
                Behavior = behavior;
            }

            public RuleDefinition Rule { get; }
            public IRuleBehavior Behavior { get; }
        }

        private const int TriggerBucketCount = (int)RuleTrigger.OnGoldSpent + 1;
        private readonly List<RuleBinding>[] triggerBuckets = new List<RuleBinding>[TriggerBucketCount];
        private readonly List<RuleBinding> modifierBindings = new List<RuleBinding>(72);
        private readonly List<RuleBinding> dicePreprocessorBindings = new List<RuleBinding>(2);
        private readonly List<RuleBinding> payoutSettlementBindings = new List<RuleBinding>(8);
        private readonly List<RuleBinding> attackResolutionBindings = new List<RuleBinding>(2);
        private readonly List<RuleBinding> payoutResolvedBindings = new List<RuleBinding>(2);
        private readonly List<RuleBinding> enemyNearBaseBindings = new List<RuleBinding>(2);
        private readonly List<RuleBinding> baseLethalBindings = new List<RuleBinding>(2);
        private readonly List<RuleBinding> upgradeSuppressBindings = new List<RuleBinding>(2);
        private readonly List<RuleBinding> towerSoldBindings = new List<RuleBinding>(2);
        private readonly List<RuleBinding> waveStartBindings = new List<RuleBinding>(8);
        private readonly List<RuleBinding> waveProgressBindings = new List<RuleBinding>(2);
        private readonly RuleRuntimeState runtimeState = new RuleRuntimeState();

        public RuleEffectDispatcher()
        {
            for (var i = 0; i < triggerBuckets.Length; i++)
            {
                triggerBuckets[i] = new List<RuleBinding>(8);
            }
        }

        public static event Action<RuleTelSignal> OnRuleTel;

        public RuleRuntimeState RuntimeState => runtimeState;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            OnRuleTel = null;
        }

        public void Reindex(IReadOnlyList<RuleDefinition> activeRules)
        {
            for (var i = 0; i < triggerBuckets.Length; i++)
            {
                triggerBuckets[i].Clear();
            }
            modifierBindings.Clear();
            dicePreprocessorBindings.Clear();
            payoutSettlementBindings.Clear();
            attackResolutionBindings.Clear();
            payoutResolvedBindings.Clear();
            enemyNearBaseBindings.Clear();
            baseLethalBindings.Clear();
            upgradeSuppressBindings.Clear();
            towerSoldBindings.Clear();
            waveStartBindings.Clear();
            waveProgressBindings.Clear();

            if (activeRules == null)
            {
                return;
            }

            for (var i = 0; i < activeRules.Count; i++)
            {
                var rule = activeRules[i];
                if (rule == null || string.IsNullOrEmpty(rule.BehaviorKey))
                {
                    continue;
                }

                IRuleBehavior behavior;
                if (!RuleBehaviorRegistry.TryGet(rule.BehaviorKey, out behavior))
                {
                    Debug.LogError("[RuleEffectDispatcher] Unregistered BehaviorKey '" + rule.BehaviorKey + "' for RuleId " + rule.RuleId + ".");
                    continue;
                }

                var bucketIndex = (int)rule.Trigger;
                if (bucketIndex < 0 || bucketIndex >= triggerBuckets.Length)
                {
                    Debug.LogError("[RuleEffectDispatcher] Invalid trigger " + rule.Trigger + " for RuleId " + rule.RuleId + ".");
                    continue;
                }

                var binding = new RuleBinding(rule, behavior);
                triggerBuckets[bucketIndex].Add(binding);
                // Snipe is authored as Always because it depends on a tower attribute,
                // but the current modifier path has no per-tower Always evaluation.
                // Evaluate explicit per-tower behaviors when an attack frame supplies the final range.
                if (rule.Trigger == RuleTrigger.Always && behavior is IRulePerTowerAttackBehavior)
                {
                    triggerBuckets[(int)RuleTrigger.OnTowerAttack].Add(binding);
                }
                modifierBindings.Add(binding);
                if (behavior is IRuleDicePreprocessor) dicePreprocessorBindings.Add(binding);
                if (behavior is IRulePayoutSettlementBehavior) payoutSettlementBindings.Add(binding);
                if (behavior is IRuleAttackResolutionBehavior) attackResolutionBindings.Add(binding);
                if (behavior is IRulePayoutResolvedBehavior) payoutResolvedBindings.Add(binding);
                if (behavior is IRuleEnemyNearBaseBehavior) enemyNearBaseBindings.Add(binding);
                if (behavior is IRuleBaseLethalBehavior) baseLethalBindings.Add(binding);
                if (behavior is IRuleUpgradeSuppressBehavior) upgradeSuppressBindings.Add(binding);
                if (behavior is IRuleTowerSoldBehavior) towerSoldBindings.Add(binding);
                if (behavior is IRuleWaveStartBehavior) waveStartBindings.Add(binding);
                if (behavior is IRuleWaveProgressBehavior) waveProgressBindings.Add(binding);
            }
        }

        public int GetBucketCount(RuleTrigger trigger)
        {
            var index = (int)trigger;
            return index >= 0 && index < triggerBuckets.Length ? triggerBuckets[index].Count : 0;
        }

        public void ContributeMods(ref RuleMods mods)
        {
            for (var i = 0; i < modifierBindings.Count; i++)
            {
                var binding = modifierBindings[i];
                var context = new RuleContext(binding.Rule, runtimeState, false);
                binding.Behavior.ContributeMods(context, ref mods);
            }
        }

        public void FireTrigger(RuleTrigger trigger, in RuleTriggerArgs args)
        {
            var bucketIndex = (int)trigger;
            if (bucketIndex < 0 || bucketIndex >= triggerBuckets.Length)
            {
                return;
            }

            var bucket = triggerBuckets[bucketIndex];
            for (var i = 0; i < bucket.Count; i++)
            {
                var binding = bucket[i];
                if (!EvaluateCondition(binding.Rule, args))
                {
                    continue;
                }

                var context = new RuleContext(binding.Rule, runtimeState);
                binding.Behavior.OnTrigger(context, args);
            }
        }

        public void FireDiceRoll(in RuleTriggerArgs args)
        {
            for (var i = 0; i < dicePreprocessorBindings.Count; i++)
            {
                var binding = dicePreprocessorBindings[i];
                if (EvaluateCondition(binding.Rule, args))
                {
                    binding.Behavior.OnTrigger(new RuleContext(binding.Rule, runtimeState), args);
                }
            }

            var resolvedArgs = args.WithHandTier(args.DiceRollFrame != null ? args.DiceRollFrame.HandTier : args.HandTier);
            var bucket = triggerBuckets[(int)RuleTrigger.OnDiceRoll];
            for (var i = 0; i < bucket.Count; i++)
            {
                var binding = bucket[i];
                if (binding.Behavior is IRuleDicePreprocessor || !EvaluateCondition(binding.Rule, resolvedArgs))
                {
                    continue;
                }

                var beforeGold = resolvedArgs.DiceRollFrame != null ? resolvedArgs.DiceRollFrame.GoldReward : BigInteger.Zero;
                binding.Behavior.OnTrigger(new RuleContext(binding.Rule, runtimeState), resolvedArgs);
                if (resolvedArgs.DiceRollFrame != null)
                    resolvedArgs.DiceRollFrame.RecordIncome(binding.Rule, resolvedArgs.DiceRollFrame.GoldReward - beforeGold);
            }
        }

        public void FirePayoutSettlement(in RuleTriggerArgs args)
        {
            for (var i = 0; i < payoutSettlementBindings.Count; i++)
            {
                var binding = payoutSettlementBindings[i];
                if (EvaluateCondition(binding.Rule, args))
                {
                    // The gamble panel evaluates these behaviors for display previews. Keep their
                    // payout calculations, but only publish one-shot feedback for committed rolls.
                    binding.Behavior.OnTrigger(new RuleContext(binding.Rule, runtimeState, args.CommitState), args);
                    if (args.CommitState && args.PayoutFrame != null) args.PayoutFrame.ObserveIncome(binding.Rule);
                }
            }
        }

        public void FireAttackHitBefore(in RuleTriggerArgs args)
        {
            for (var i = 0; i < attackResolutionBindings.Count; i++)
            {
                var binding = attackResolutionBindings[i];
                ((IRuleAttackResolutionBehavior)binding.Behavior).BeforeAttackHit(
                    new RuleContext(binding.Rule, runtimeState), args);
            }
        }

        public void FireAttackHitAfter(in RuleTriggerArgs args)
        {
            for (var i = 0; i < attackResolutionBindings.Count; i++)
            {
                var binding = attackResolutionBindings[i];
                ((IRuleAttackResolutionBehavior)binding.Behavior).AfterAttackHit(
                    new RuleContext(binding.Rule, runtimeState), args);
            }
        }

        public void FirePayoutResolved(in RuleTriggerArgs args)
        {
            for (var i = 0; i < payoutResolvedBindings.Count; i++)
            {
                var binding = payoutResolvedBindings[i];
                ((IRulePayoutResolvedBehavior)binding.Behavior).OnPayoutResolved(
                    new RuleContext(binding.Rule, runtimeState, args.CommitState), args);
            }
        }

        public void MarkEnemyNearBase(int enemyId, Vector2 worldPosition)
        {
            for (var i = 0; i < enemyNearBaseBindings.Count; i++)
            {
                var binding = enemyNearBaseBindings[i];
                ((IRuleEnemyNearBaseBehavior)binding.Behavior).OnEnemyNearBase(new RuleContext(binding.Rule, runtimeState), enemyId, worldPosition);
            }
        }

        public void NotifyTowerSold(Vector2 worldPosition)
        {
            for (var i = 0; i < towerSoldBindings.Count; i++)
            {
                var binding = towerSoldBindings[i];
                ((IRuleTowerSoldBehavior)binding.Behavior).OnTowerSold(
                    new RuleContext(binding.Rule, runtimeState), worldPosition);
            }
        }

        public bool TryPreventBaseLethal(int incomingDamage, Vector2 worldPosition)
        {
            for (var i = 0; i < baseLethalBindings.Count; i++)
            {
                var binding = baseLethalBindings[i];
                if (((IRuleBaseLethalBehavior)binding.Behavior).TryPreventLethal(
                    new RuleContext(binding.Rule, runtimeState), incomingDamage, worldPosition))
                {
                    return true;
                }
            }

            return false;
        }

        public bool TrySuppressUpgradeLoss(in UpgradeLossQuery query)
        {
            for (var i = 0; i < upgradeSuppressBindings.Count; i++)
            {
                var binding = upgradeSuppressBindings[i];
                if (((IRuleUpgradeSuppressBehavior)binding.Behavior).TrySuppressLoss(
                    new RuleContext(binding.Rule, runtimeState), in query))
                {
                    return true;
                }
            }

            return false;
        }

        public void FireWaveStart(RuleWaveFrame frame)
        {
            for (var i = 0; i < waveStartBindings.Count; i++)
            {
                var binding = waveStartBindings[i];
                ((IRuleWaveStartBehavior)binding.Behavior).OnWaveStart(new RuleContext(binding.Rule, runtimeState), frame);
            }
        }

        public void FireWaveTick(WaveSystem wave, float deltaTime)
        {
            if (wave == null || !wave.IsRunning || wave.Status == null || deltaTime <= 0f) return;
            for (var i = 0; i < modifierBindings.Count; i++)
            {
                var binding = modifierBindings[i];
                if (binding.Behavior is IRuleWaveTickBehavior tick)
                    tick.TickWave(new RuleContext(binding.Rule, runtimeState), wave, deltaTime);
            }
        }

        public void FireWaveProgress(RuleWaveFrame frame)
        {
            for (var i = 0; i < waveProgressBindings.Count; i++)
            {
                var binding = waveProgressBindings[i];
                ((IRuleWaveProgressBehavior)binding.Behavior).OnWaveProgress(new RuleContext(binding.Rule, runtimeState), frame);
            }
        }

        public bool FireRule(RuleDefinition rule, in RuleTriggerArgs args)
        {
            if (rule == null || string.IsNullOrEmpty(rule.BehaviorKey) || !EvaluateCondition(rule, args))
            {
                return false;
            }

            IRuleBehavior behavior;
            if (!RuleBehaviorRegistry.TryGet(rule.BehaviorKey, out behavior))
            {
                Debug.LogError("[RuleEffectDispatcher] Unregistered BehaviorKey '" + rule.BehaviorKey + "' for RuleId " + rule.RuleId + ".");
                return false;
            }

            behavior.OnTrigger(new RuleContext(rule, runtimeState), args);
            if (args.PayoutFrame != null) args.PayoutFrame.ObserveIncome(rule);
            return true;
        }

        public void Reset()
        {
            runtimeState.Reset();
            modifierBindings.Clear();
            dicePreprocessorBindings.Clear();
            payoutSettlementBindings.Clear();
            attackResolutionBindings.Clear();
            payoutResolvedBindings.Clear();
            enemyNearBaseBindings.Clear();
            baseLethalBindings.Clear();
            upgradeSuppressBindings.Clear();
            waveStartBindings.Clear();
            towerSoldBindings.Clear();
            waveProgressBindings.Clear();
            for (var i = 0; i < triggerBuckets.Length; i++)
            {
                triggerBuckets[i].Clear();
            }
        }

        public static bool EvaluateCondition(RuleDefinition rule, in RuleTriggerArgs args)
        {
            if (rule == null)
            {
                return false;
            }

            switch (rule.Condition)
            {
                case RuleCondition.None:
                    return true;
                case RuleCondition.EnemyHpBelow:
                    return args.EnemyHpRatio <= rule.ConditionParam;
                case RuleCondition.HandTierAtLeast:
                    return args.HandTier >= Mathf.RoundToInt(rule.ConditionParam);
                case RuleCondition.HandTierIs:
                    return args.HandTier == Mathf.RoundToInt(rule.ConditionParam);
                case RuleCondition.DiceFaceCount:
                    return args.CountDiceFace(Mathf.RoundToInt(rule.ConditionParam)) >= Mathf.RoundToInt(rule.EffectParam);
                case RuleCondition.WaveIndexAtLeast:
                    return args.WaveIndex >= Mathf.RoundToInt(rule.ConditionParam);
                case RuleCondition.WaveIsBoss:
                    return args.IsBossWave;
                case RuleCondition.GoldAtLeast:
                    return args.Gold >= Mathf.RoundToInt(rule.ConditionParam);
                case RuleCondition.GoldBelow:
                    return args.Gold <= Mathf.RoundToInt(rule.ConditionParam);
                case RuleCondition.BaseHpBelow:
                    return args.BaseHpRatio <= rule.ConditionParam;
                case RuleCondition.BaseHpAbove:
                    return args.BaseHpRatio >= rule.ConditionParam;
                case RuleCondition.StakeRatioAtLeast:
                    return args.StakeRatio >= rule.ConditionParam;
                case RuleCondition.IsCrit:
                    return args.IsCrit;
                default:
                    return false;
            }
        }

        internal static void PublishTel(in RuleTelSignal signal)
        {
            OnRuleTel?.Invoke(signal);
        }
    }

    public static class RuleBehaviorRegistry
    {
        private static readonly Dictionary<string, IRuleBehavior> Behaviors = BuildRegistry();

        public const int GddBehaviorCount = 66;
        public static int RegisteredCount => Behaviors.Count;
        public static IEnumerable<string> RegisteredKeys => Behaviors.Keys;

        public static bool TryGet(string key, out IRuleBehavior behavior)
        {
            return Behaviors.TryGetValue(key, out behavior);
        }

        public static bool Contains(string key)
        {
            return !string.IsNullOrEmpty(key) && Behaviors.ContainsKey(key);
        }

        public static bool IsImplemented(string key)
        {
            IRuleBehavior behavior;
            return Behaviors.TryGetValue(key, out behavior) && !(behavior is NotImplementedBehavior);
        }

        private static Dictionary<string, IRuleBehavior> BuildRegistry()
        {
            var allBehaviors = new IRuleBehavior[]
            {
                new ClawStackBehavior(),
                new HunterInstinctBehavior(),
                new ComboRampBehavior(),
                new FrenzyBehavior(),
                new LongScopeBehavior(),
                new CritRampBehavior(),
                new HeavyShotBehavior(),
                new OverpenetrateBehavior(),
                new SnipeBehavior(),
                new PiercePlusBehavior(),
                new FocusFireBehavior(),
                new EmberBehavior(),
                new WideRadiusBehavior(),
                new DotAmpBehavior(),
                new SpreadBehavior(),
                new MultikillBehavior(),
                new CurseBehavior(),
                new HellfireBehavior(),
                new PandemicBehavior(),
                new ThriftyMerchantBehavior(),
                new UpgradeRewindBehavior(),
                new UpgradeMasteryBehavior(),
                new MassProduceBehavior(),
                new OneHeartBehavior(),
                new TwinBranchBehavior(),
                new BoardTranscendBehavior(),
                new EmberDieBehavior(),
                new GoldPipBehavior(),
                new DiceBlessBehavior(),
                new BurstDieBehavior(),
                new ColdSnapBehavior(),
                new DiceStormBehavior(),
                new BonanzaBehavior(),
                new JackpotDieBehavior(),
                new SixLoverBehavior(),
                new HandGradeBehavior(),
                new TripleScaleBehavior(),
                new StraightRewardBehavior(),
                new YachtManiaBehavior(),
                new JackpotOrBustBehavior(),
                new BossBetBehavior(),
                new HandEchoBehavior(),
                new InterestBehavior(),
                new OpeningJackpotBehavior(),
                new JackpotRushBehavior(),
                new JackpotBehavior(),
                new JackpotHuntBehavior(),
                new MegaJackpotBehavior(),
                new KillStreakBehavior(),
                new FireSaleBehavior(),
                new MidasTouchBehavior(),
                new AssetHolderBehavior(),
                new GoldShieldBehavior(),
                new SpenderBehavior(),
                new RichGuardBehavior(),
                new AlchemyBehavior(),
                new HighRollerBehavior(),
                new MartingaleBehavior(),
                new AllInRewardBehavior(),
                new BrinkBehavior(),
                new RouletteBehavior(),
                new SpikeFieldBehavior(),
                new FlawlessSealBehavior(),
                new TauntWallBehavior(),
                new LastRoarBehavior(),
                new UndyingCoreBehavior()
            };

            if (allBehaviors.Length != GddBehaviorCount)
            {
                throw new InvalidOperationException("Rule behavior registry must explicitly contain exactly " + GddBehaviorCount + " GDD behaviors.");
            }

            var registry = new Dictionary<string, IRuleBehavior>(GddBehaviorCount + 10, StringComparer.Ordinal);
            for (var i = 0; i < allBehaviors.Length; i++)
            {
                Add(registry, allBehaviors[i]);
            }

            Add(registry, new NotImplementedBehavior("Addict"));
            Add(registry, new NotImplementedBehavior("BaseTurret"));
            Add(registry, new NotImplementedBehavior("DiceCraft"));
            Add(registry, new NotImplementedBehavior("FateForge"));
            Add(registry, new NotImplementedBehavior("Fortress"));
            Add(registry, new NotImplementedBehavior("GoldenAge"));
            Add(registry, new NotImplementedBehavior("RerollAdvantage"));
            Add(registry, new NotImplementedBehavior("RerollMaster"));
            Add(registry, new NotImplementedBehavior("SeedCapital"));
            Add(registry, new NotImplementedBehavior("SixthDie"));
            return registry;
        }

        private static void Add(Dictionary<string, IRuleBehavior> registry, IRuleBehavior behavior)
        {
            if (behavior == null || string.IsNullOrEmpty(behavior.Key))
            {
                throw new InvalidOperationException("Rule behavior registration requires a non-empty key.");
            }

            if (registry.ContainsKey(behavior.Key))
            {
                throw new InvalidOperationException("Duplicate rule BehaviorKey registration: " + behavior.Key);
            }

            registry.Add(behavior.Key, behavior);
        }
    }

    public sealed class NotImplementedBehavior : RuleBehaviorBase
    {
        private readonly string key;

        public NotImplementedBehavior(string key)
        {
            this.key = key;
        }

        public override string Key => key;

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            Log(context);
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            Log(context);
        }

        private void Log(RuleContext context)
        {
            var ruleId = context.Rule != null ? context.Rule.RuleId : 0;
            Debug.LogWarning("[RuleEffectDispatcher] BehaviorKey '" + key + "' for RuleId " + ruleId + " is registered but not implemented in the current stage.");
        }
    }

}
