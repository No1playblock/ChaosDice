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
        public float PayoutMultiplier;
        public float KillRewardMultiplier;
        public float ClearRewardMultiplier;
        public float TowerRollCostMultiplier;
        public float BaseMaxHpMultiplier;
        public float BaseRepairPercent;
        public float LeakDamageMultiplier;
        public float PierceDamageMultiplier;
        public float DensityDamagePerTargetAdd;
        public float SpreadDamageRatio;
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
                PayoutMultiplier = 1f,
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
        public int Counter;
        public float Value;
        public float ActiveValue;
        public float ExpiresAt;
        public bool Flag;
        public float DamageMultiplier;
        public float DamageTakenMultiplier;
        public float AttackSpeedMultiplier;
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
        public float TickDamage;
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
        private readonly Dictionary<int, RuleRuntimeEntry> entries = new Dictionary<int, RuleRuntimeEntry>(72);
        private readonly Dictionary<RuleRuntimeKey, RuleRuntimeEntry> entityEntries = new Dictionary<RuleRuntimeKey, RuleRuntimeEntry>(96);
        private readonly List<RuleRuntimeKey> removalKeys = new List<RuleRuntimeKey>(32);
        private readonly List<int> entryKeys = new List<int>(72);
        private readonly List<RuleDotState> dots = new List<RuleDotState>(32);
        private readonly List<RuleDotState> pendingDots = new List<RuleDotState>(8);
        private bool advancingDots;
        private bool towerRolledThisWave;

        public int Count => entries.Count + entityEntries.Count + dots.Count;
        public int CurrentGold { get; private set; }
        public int WavesWithoutTowerRoll { get; private set; }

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

        public void UpdateGold(int gold)
        {
            CurrentGold = gold;
        }

        public void NotifyTowerRolled()
        {
            WavesWithoutTowerRoll = 0;
            towerRolledThisWave = true;
        }

        public void BeginWave()
        {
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

                current.TickDamage = Mathf.Max(current.TickDamage, dot.TickDamage);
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
        }
    }

    public sealed class RuleAttackFrame
    {
        public float DamageMultiplier { get; set; } = 1f;
        public float EmberDamageRatio { get; set; }
        public float EmberDuration { get; set; }
        public int EmberRuleId { get; set; }
        public bool PandemicRequested { get; set; }
        public int GoldReward { get; set; }

        public void Reset()
        {
            DamageMultiplier = 1f;
            EmberDamageRatio = 0f;
            EmberDuration = 0f;
            EmberRuleId = 0;
            PandemicRequested = false;
            GoldReward = 0;
        }
    }

    public sealed class RuleTowerRollFrame
    {
        public int BaseLevel { get; private set; }
        public int ResultLevel { get; private set; }

        public void Reset(int baseLevel)
        {
            BaseLevel = Mathf.Max(1, baseLevel);
            ResultLevel = BaseLevel;
        }

        public void PromoteAtLeast(int level)
        {
            if (level > ResultLevel)
            {
                ResultLevel = level;
            }
        }
    }

    public sealed class RuleMergeFrame
    {
        public bool PreserveMaterial { get; set; }

        public void Reset()
        {
            PreserveMaterial = false;
        }
    }

    public sealed class RuleEconomyFrame
    {
        public int GoldReward { get; set; }

        public void Reset()
        {
            GoldReward = 0;
        }
    }

    public sealed class RulePayoutFrame
    {
        public float RandomRoll { get; private set; }
        public float PayoutMultiplier { get; set; } = 1f;
        public float PayoutBonus { get; set; }
        public int GoldReward { get; set; }
        public int BossBounty { get; private set; }

        public void Reset(float randomRoll, int bossBounty = 0)
        {
            RandomRoll = Mathf.Clamp01(randomRoll);
            PayoutMultiplier = 1f;
            PayoutBonus = 0f;
            GoldReward = 0;
            BossBounty = bossBounty;
        }
    }

    public sealed class RuleDiceRollFrame
    {
        public int HandTier { get; set; }
        public int Stake { get; private set; }
        public int TowerRollCost { get; private set; }
        public int BossBounty { get; private set; }
        public float EmberDuration { get; private set; }
        public int GoldReward { get; set; }
        public int FreeTowerCount { get; set; }

        public void Reset(int handTier, int stake, int towerRollCost, int bossBounty, float emberDuration)
        {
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
        public float SpawnProgress { get; private set; }
        public int FreeTowerCount { get; set; }

        public void Reset(WaveSystem wave, float spawnProgress)
        {
            Wave = wave;
            SpawnProgress = spawnProgress;
            FreeTowerCount = 0;
        }
    }

    public readonly struct RuleContext
    {
        public RuleContext(RuleDefinition rule, RuleRuntimeState runtimeState)
        {
            Rule = rule;
            RuntimeState = runtimeState;
        }

        public RuleDefinition Rule { get; }
        public RuleRuntimeState RuntimeState { get; }

        public void EmitTel(Vector2 worldPosition, float magnitude)
        {
            if (Rule == null || Rule.TelKind == TelKind.None)
            {
                return;
            }

            var signal = new RuleTelSignal(Rule.RuleId, Rule.TelKind, worldPosition, magnitude);
            RuleEffectDispatcher.PublishTel(signal);
        }

        public void EmitConfiguredTel(Vector2 worldPosition, float magnitude)
        {
            if (Rule == null || !Rule.HasBoardMarker || Rule.VisualMarker == RuleVisualMarker.None)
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
                    kind = TelKind.Empower;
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
            float enemyHpRatio = 0f,
            int handTier = 0,
            int waveIndex = 0,
            bool isBossWave = false,
            int gold = 0,
            float baseHpRatio = 0f,
            float stakeRatio = 0f,
            bool isCrit = false,
            int hitIndex = 0,
            int hitCount = 0,
            int amount = 0,
            int[] dice = null,
            float time = 0f,
            float normalizedDistance = 0f,
            bool targetHasDot = false,
            bool isNativePierce = false,
            bool isDot = false,
            int dotChainDepth = 0,
            RuleAttackFrame attackFrame = null,
            RulePayoutFrame payoutFrame = null,
            RuleTowerRollFrame towerRollFrame = null,
            RuleMergeFrame mergeFrame = null,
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
            AttackFrame = attackFrame;
            PayoutFrame = payoutFrame;
            TowerRollFrame = towerRollFrame;
            MergeFrame = mergeFrame;
            EconomyFrame = economyFrame;
            DiceRollFrame = diceRollFrame;
        }

        public int SourceId { get; }
        public int TargetId { get; }
        public Vector2 WorldPosition { get; }
        public float EnemyHpRatio { get; }
        public int HandTier { get; }
        public int WaveIndex { get; }
        public bool IsBossWave { get; }
        public int Gold { get; }
        public float BaseHpRatio { get; }
        public float StakeRatio { get; }
        public bool IsCrit { get; }
        public int HitIndex { get; }
        public int HitCount { get; }
        public int Amount { get; }
        public int[] Dice { get; }
        public float Time { get; }
        public float NormalizedDistance { get; }
        public bool TargetHasDot { get; }
        public bool IsNativePierce { get; }
        public bool IsDot { get; }
        public int DotChainDepth { get; }
        public RuleAttackFrame AttackFrame { get; }
        public RulePayoutFrame PayoutFrame { get; }
        public RuleTowerRollFrame TowerRollFrame { get; }
        public RuleMergeFrame MergeFrame { get; }
        public RuleEconomyFrame EconomyFrame { get; }
        public RuleDiceRollFrame DiceRollFrame { get; }

        public RuleTriggerArgs WithHandTier(int handTier)
        {
            return new RuleTriggerArgs(
                SourceId, TargetId, WorldPosition, EnemyHpRatio, handTier, WaveIndex, IsBossWave,
                Gold, BaseHpRatio, StakeRatio, IsCrit, HitIndex, HitCount, Amount, Dice, Time,
                NormalizedDistance, TargetHasDot, IsNativePierce, IsDot, DotChainDepth, AttackFrame,
                PayoutFrame, TowerRollFrame, MergeFrame, EconomyFrame, DiceRollFrame);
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
                modifierBindings.Add(binding);
                if (behavior is IRuleDicePreprocessor) dicePreprocessorBindings.Add(binding);
                if (behavior is IRulePayoutSettlementBehavior) payoutSettlementBindings.Add(binding);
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
                var context = new RuleContext(binding.Rule, runtimeState);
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

                binding.Behavior.OnTrigger(new RuleContext(binding.Rule, runtimeState), resolvedArgs);
            }
        }

        public void FirePayoutSettlement(in RuleTriggerArgs args)
        {
            for (var i = 0; i < payoutSettlementBindings.Count; i++)
            {
                var binding = payoutSettlementBindings[i];
                if (EvaluateCondition(binding.Rule, args))
                {
                    binding.Behavior.OnTrigger(new RuleContext(binding.Rule, runtimeState), args);
                }
            }
        }

        public void FireWaveStart(RuleWaveFrame frame)
        {
            for (var i = 0; i < waveStartBindings.Count; i++)
            {
                var binding = waveStartBindings[i];
                ((IRuleWaveStartBehavior)binding.Behavior).OnWaveStart(new RuleContext(binding.Rule, runtimeState), frame);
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
            return true;
        }

        public void Reset()
        {
            runtimeState.Reset();
            modifierBindings.Clear();
            dicePreprocessorBindings.Clear();
            payoutSettlementBindings.Clear();
            waveStartBindings.Clear();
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
                new PierceRampBehavior(),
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
                new NotImplementedBehavior("ThriftyMerchant"),
                new LuckyHandBehavior(),
                new MergeMasteryBehavior(),
                new MassProduceBehavior(),
                new CloneCatBehavior(),
                new GoldenHandBehavior(),
                new BoardTranscendBehavior(),
                new EmberDieBehavior(),
                new GoldPipBehavior(),
                new DiceBlessBehavior(),
                new BurstDieBehavior(),
                new NotImplementedBehavior("ColdSnap"),
                new DiceStormBehavior(),
                new BonanzaBehavior(),
                new JackpotDieBehavior(),
                new SixLoverBehavior(),
                new HandGradeBehavior(),
                new TripleScaleBehavior(),
                new StraightRewardBehavior(),
                new YachtManiaBehavior(),
                new PerfectHandBehavior(),
                new NotImplementedBehavior("BetCap"),
                new NotImplementedBehavior("WinStreak"),
                new NotImplementedBehavior("Interest"),
                new NotImplementedBehavior("DoubleDown"),
                new NotImplementedBehavior("JackpotRush"),
                new NotImplementedBehavior("Jackpot"),
                new NotImplementedBehavior("JackpotHunt"),
                new NotImplementedBehavior("MegaJackpot"),
                new KillStreakBehavior(),
                new FireSaleBehavior(),
                new MidasTouchBehavior(),
                new AssetHolderBehavior(),
                new GoldShieldBehavior(),
                new SpenderBehavior(),
                new RichGuardBehavior(),
                new AlchemyBehavior(),
                new NotImplementedBehavior("HighRoller"),
                new NotImplementedBehavior("Martingale"),
                new NotImplementedBehavior("AllInReward"),
                new NotImplementedBehavior("Brink"),
                new RouletteBehavior(),
                new NotImplementedBehavior("SpikeField"),
                new NotImplementedBehavior("FlawlessSeal"),
                new NotImplementedBehavior("TauntWall"),
                new NotImplementedBehavior("LastRoar"),
                new NotImplementedBehavior("UndyingCore")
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

    public sealed class LuckyHandBehavior : RuleBehaviorBase
    {
        public override string Key => "LuckyHand";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.TowerRollFrame == null || UnityEngine.Random.value >= context.Rule.EffectValue)
            {
                return;
            }

            args.TowerRollFrame.PromoteAtLeast(2);
            context.EmitConfiguredTel(args.WorldPosition, args.TowerRollFrame.ResultLevel);
        }
    }

    public sealed class MergeMasteryBehavior : RuleBehaviorBase
    {
        public override string Key => "MergeMastery";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.MergeFrame == null || args.TargetId == 0 || rule.EffectValue <= 0f || rule.MaxStacks <= 0)
            {
                return;
            }

            var stack = context.RuntimeState.AddStack(RuleRuntimeScope.Tower, rule.RuleId, args.TargetId, 1, rule.MaxStacks);
            var entry = context.RuntimeState.Get(RuleRuntimeScope.Tower, rule.RuleId, args.TargetId);
            entry.DamageMultiplier = Mathf.Pow(rule.EffectValue, stack);
            context.RuntimeState.Set(RuleRuntimeScope.Tower, rule.RuleId, args.TargetId, entry);
            context.EmitConfiguredTel(args.WorldPosition, stack);
        }
    }

    public sealed class MassProduceBehavior : RuleBehaviorBase
    {
        public override string Key => "MassProduce";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null)
            {
                return;
            }

            mods.TowerRollCostMultiplier *= 1f - rule.EffectValue * context.RuntimeState.Get(rule.RuleId).StackCount;
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.TowerRollFrame == null)
            {
                return;
            }

            var entry = context.RuntimeState.Get(rule.RuleId);
            entry.StackCount++;
            entry.ResetFlags |= RuleRuntimeReset.OnWaveEnd;
            context.RuntimeState.Set(rule.RuleId, entry);
            context.EmitConfiguredTel(args.WorldPosition, entry.StackCount);
        }
    }

    public sealed class CloneCatBehavior : RuleBehaviorBase
    {
        public override string Key => "CloneCat";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.MergeFrame == null || UnityEngine.Random.value >= context.Rule.EffectValue)
            {
                return;
            }

            args.MergeFrame.PreserveMaterial = true;
            context.EmitConfiguredTel(args.WorldPosition, context.Rule.EffectValue);
        }
    }

    public sealed class GoldenHandBehavior : RuleBehaviorBase
    {
        public override string Key => "GoldenHand";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.TowerRollFrame == null || UnityEngine.Random.value >= context.Rule.EffectValue)
            {
                return;
            }

            args.TowerRollFrame.PromoteAtLeast(args.TowerRollFrame.BaseLevel + Math.Sign(args.TowerRollFrame.BaseLevel));
            context.EmitConfiguredTel(args.WorldPosition, args.TowerRollFrame.ResultLevel);
        }
    }

    public sealed class BoardTranscendBehavior : RuleBehaviorBase
    {
        public override string Key => "BoardTranscend";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule != null && rule.EffectValue > 0f)
            {
                mods.TowerDamageMultiplier *= Mathf.Pow(rule.EffectValue, context.RuntimeState.Get(rule.RuleId).StackCount);
            }
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.MergeFrame == null)
            {
                return;
            }

            var entry = context.RuntimeState.Get(rule.RuleId);
            entry.StackCount++;
            context.RuntimeState.Set(rule.RuleId, entry);
            context.EmitConfiguredTel(args.WorldPosition, entry.StackCount);
        }
    }

    public sealed class KillStreakBehavior : RuleBehaviorBase
    {
        public override string Key => "KillStreak";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule != null)
            {
                mods.KillRewardMultiplier *= 1f + rule.EffectValue * context.RuntimeState.Get(rule.RuleId).StackCount;
            }
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectParam <= 0f)
            {
                return;
            }

            var entry = context.RuntimeState.Get(rule.RuleId);
            if (entry.ExpiresAt > 0f && args.Time > entry.ExpiresAt)
            {
                entry.StackCount = 0;
            }

            entry.StackCount++;
            entry.ExpiresAt = args.Time + rule.EffectParam;
            context.RuntimeState.Set(rule.RuleId, entry);
            context.EmitConfiguredTel(args.WorldPosition, entry.StackCount);
        }
    }

    public sealed class FireSaleBehavior : RuleBehaviorBase
    {
        public override string Key => "FireSale";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || context.RuntimeState.WavesWithoutTowerRoll <= 0)
            {
                return;
            }

            var discount = Mathf.Min(rule.EffectValue, rule.EffectParam * context.RuntimeState.WavesWithoutTowerRoll);
            mods.TowerRollCostMultiplier *= 1f - discount;
        }
    }

    public sealed class MidasTouchBehavior : RuleBehaviorBase
    {
        public override string Key => "MidasTouch";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.AttackFrame == null || rule.EffectParam <= 0f || UnityEngine.Random.value >= rule.EffectValue)
            {
                return;
            }

            var reward = Mathf.FloorToInt(args.WaveIndex / rule.EffectParam) + Math.Sign(rule.EffectParam);
            args.AttackFrame.GoldReward += reward;
            context.EmitConfiguredTel(args.WorldPosition, reward);
        }
    }

    public sealed class AssetHolderBehavior : RuleBehaviorBase
    {
        public override string Key => "AssetHolder";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.EconomyFrame == null || args.Gold <= 0)
            {
                return;
            }

            var reward = Mathf.FloorToInt(args.Gold * context.Rule.EffectValue);
            args.EconomyFrame.GoldReward += reward;
            context.EmitConfiguredTel(args.WorldPosition, reward);
        }
    }

    public sealed class GoldShieldBehavior : RuleBehaviorBase
    {
        public override string Key => "GoldShield";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectParam <= 0f)
            {
                return;
            }

            var groups = Mathf.FloorToInt(context.RuntimeState.CurrentGold / rule.EffectParam);
            mods.LeakDamageMultiplier *= 1f - groups * rule.EffectValue;
        }
    }

    public sealed class SpenderBehavior : RuleBehaviorBase
    {
        public override string Key => "Spender";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var entry = context.Rule != null ? context.RuntimeState.Get(context.Rule.RuleId) : default;
            mods.TowerDamageMultiplier *= 1f + entry.ActiveValue;
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectParam <= 0f || args.Amount <= 0)
            {
                return;
            }

            var entry = context.RuntimeState.Get(rule.RuleId);
            entry.Value += args.Amount * rule.EffectValue / rule.EffectParam;
            entry.ResetFlags |= RuleRuntimeReset.PromoteOnWaveStart | RuleRuntimeReset.ClearActiveOnWaveEnd;
            context.RuntimeState.Set(rule.RuleId, entry);
            context.EmitConfiguredTel(args.WorldPosition, entry.Value);
        }
    }

    public sealed class RichGuardBehavior : RuleBehaviorBase
    {
        public override string Key => "RichGuard";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectParam <= 0f)
            {
                return;
            }

            var groups = Mathf.FloorToInt(context.RuntimeState.CurrentGold / rule.EffectParam);
            mods.TowerDamageMultiplier *= 1f + groups * rule.EffectValue;
        }
    }

    public sealed class AlchemyBehavior : RuleBehaviorBase
    {
        public override string Key => "Alchemy";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            if (context.Rule != null)
            {
                mods.TowerDamageMultiplier *= 1f + context.RuntimeState.Get(context.Rule.RuleId).Value;
            }
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectParam <= 0f || args.Amount >= 0)
            {
                return;
            }

            var entry = context.RuntimeState.Get(rule.RuleId);
            entry.Value += -args.Amount * rule.EffectValue / rule.EffectParam;
            context.RuntimeState.Set(rule.RuleId, entry);
            context.EmitConfiguredTel(args.WorldPosition, entry.Value);
        }
    }

    public sealed class RouletteBehavior : RuleBehaviorBase
    {
        public override string Key => "Roulette";

        public static float CalculateLossProbability(float jackpotProbability, float jackpotMultiplier)
        {
            var p = Mathf.Clamp01(jackpotProbability);
            var multiplier = Mathf.Max(0f, jackpotMultiplier);
            return Mathf.Min(1f - p, p * Mathf.Max(0f, multiplier - 1f));
        }

        public static float CalculateExpectedMultiplier(float jackpotProbability, float jackpotMultiplier)
        {
            var p = Mathf.Clamp01(jackpotProbability);
            var multiplier = Mathf.Max(0f, jackpotMultiplier);
            var q = CalculateLossProbability(p, multiplier);
            return p * multiplier + (1f - p - q);
        }

        public static float ResolveMultiplier(float jackpotProbability, float jackpotMultiplier, float randomRoll)
        {
            var p = Mathf.Clamp01(jackpotProbability);
            var multiplier = Mathf.Max(0f, jackpotMultiplier);
            var q = CalculateLossProbability(p, multiplier);
            var roll = Mathf.Clamp01(randomRoll);
            if (roll < p)
            {
                return multiplier;
            }

            return roll < p + q ? 0f : 1f;
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.PayoutFrame == null)
            {
                return;
            }

            var outcome = ResolveMultiplier(rule.EffectParam, rule.EffectValue, args.PayoutFrame.RandomRoll);
            args.PayoutFrame.PayoutMultiplier *= outcome;
            context.EmitConfiguredTel(args.WorldPosition, outcome);
        }
    }

    internal static class DiceRuleMath
    {
        public static int Sum(int[] dice)
        {
            var sum = 0;
            if (dice == null) return sum;
            for (var i = 0; i < dice.Length; i++) sum += dice[i];
            return sum;
        }

        public static int BestGroup(int[] dice)
        {
            var best = 0;
            if (dice == null) return best;
            for (var i = 0; i < dice.Length; i++)
            {
                var count = 0;
                for (var j = 0; j < dice.Length; j++)
                {
                    if (dice[j] == dice[i]) count++;
                }
                if (count > best) best = count;
            }
            return best;
        }

        public static RuleRuntimeEntry Reserve(RuleContext context, float value)
        {
            var entry = context.RuntimeState.Get(context.Rule.RuleId);
            entry.Value += value;
            entry.ResetFlags |= RuleRuntimeReset.PromoteOnWaveStart | RuleRuntimeReset.ClearActiveOnWaveEnd;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
            return entry;
        }
    }

    public sealed class EmberDieBehavior : RuleBehaviorBase, IRuleWaveStartBehavior
    {
        public override string Key => "EmberDie";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.DiceRollFrame == null) return;
            var count = args.CountDiceFace(Mathf.RoundToInt(context.Rule.EffectParam));
            if (count <= 0) return;
            var entry = DiceRuleMath.Reserve(context, context.Rule.EffectValue * count);
            entry.Counter += count;
            entry.ExpiresAt = args.DiceRollFrame.EmberDuration;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var entry = context.RuntimeState.Get(context.Rule.RuleId);
            if (entry.ActiveValue <= 0f) return;
            if (entry.ActiveValue > mods.EmberDamageRatio) mods.EmberDamageRatio = entry.ActiveValue;
            if (entry.ExpiresAt > mods.EmberDuration) mods.EmberDuration = entry.ExpiresAt;
            mods.EmberRuleId = context.Rule.RuleId;
        }

        public void OnWaveStart(RuleContext context, RuleWaveFrame frame)
        {
            var entry = context.RuntimeState.Get(context.Rule.RuleId);
            if (entry.ActiveValue <= 0f) return;
            context.EmitTel(Vector2.zero, entry.Counter);
            entry.Counter = 0;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }
    }

    public sealed class GoldPipBehavior : RuleBehaviorBase
    {
        public override string Key => "GoldPip";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.DiceRollFrame == null) return;
            var count = args.CountDiceFace(Mathf.RoundToInt(context.Rule.EffectParam));
            if (count <= 0) return;
            var reward = Mathf.RoundToInt(context.Rule.EffectValue * count);
            args.DiceRollFrame.GoldReward += reward;
            context.EmitTel(Vector2.zero, reward);
        }
    }

    public sealed class DiceBlessBehavior : RuleBehaviorBase, IRuleWaveStartBehavior
    {
        public override string Key => "DiceBless";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.Dice == null) return;
            var sum = DiceRuleMath.Sum(args.Dice);
            var entry = DiceRuleMath.Reserve(context, context.Rule.EffectValue * sum);
            entry.Counter += sum;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var value = context.RuntimeState.Get(context.Rule.RuleId).ActiveValue;
            if (value != 0f) mods.TowerDamageMultiplier *= 1f + value;
        }

        public void OnWaveStart(RuleContext context, RuleWaveFrame frame)
        {
            var entry = context.RuntimeState.Get(context.Rule.RuleId);
            if (entry.ActiveValue == 0f) return;
            context.EmitTel(Vector2.zero, entry.Counter);
            entry.Counter = 0;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }
    }

    public sealed class BurstDieBehavior : RuleBehaviorBase, IRuleWaveStartBehavior
    {
        public override string Key => "BurstDie";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null) return;
            var count = args.CountDiceFace(Mathf.RoundToInt(context.Rule.EffectParam));
            if (count < 2) return;
            var entry = DiceRuleMath.Reserve(context, context.Rule.EffectValue * count);
            entry.StackCount += count;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }

        public void OnWaveStart(RuleContext context, RuleWaveFrame frame)
        {
            var entry = context.RuntimeState.Get(context.Rule.RuleId);
            if (entry.ActiveValue == 0f || frame.Wave == null) return;
            frame.Wave.DamageAllEnemiesByMaxHpRatio(entry.ActiveValue);
            context.EmitTel(Vector2.zero, entry.StackCount);
            entry.ActiveValue = 0f;
            entry.StackCount = 0;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }
    }

    public sealed class DiceStormBehavior : RuleBehaviorBase, IRuleWaveProgressBehavior
    {
        public override string Key => "DiceStorm";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null) return;
            var entry = DiceRuleMath.Reserve(context, context.Rule.EffectValue);
            entry.ExpiresAt = context.Rule.EffectParam;
            entry.Flag = false;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }

        public void OnWaveProgress(RuleContext context, RuleWaveFrame frame)
        {
            var entry = context.RuntimeState.Get(context.Rule.RuleId);
            if (entry.ActiveValue == 0f || entry.Flag || frame.Wave == null || frame.SpawnProgress < entry.ExpiresAt) return;
            frame.Wave.DamageAllEnemiesByMaxHpRatio(entry.ActiveValue);
            context.EmitTel(Vector2.zero, 1f);
            entry.Flag = true;
            entry.ActiveValue = 0f;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }
    }

    public sealed class BonanzaBehavior : RuleBehaviorBase
    {
        public override string Key => "Bonanza";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.DiceRollFrame == null || args.Dice == null) return;
            var sum = DiceRuleMath.Sum(args.Dice);
            var reward = Mathf.RoundToInt(sum * args.DiceRollFrame.Stake * context.Rule.EffectValue);
            args.DiceRollFrame.GoldReward += reward;
            context.EmitTel(Vector2.zero, sum);
        }
    }

    public sealed class JackpotDieBehavior : RuleBehaviorBase, IRuleWaveStartBehavior
    {
        public override string Key => "JackpotDie";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.Dice == null) return;
            var count = Mathf.RoundToInt((DiceRuleMath.BestGroup(args.Dice) - 2) * context.Rule.EffectValue);
            if (count <= 0) return;
            DiceRuleMath.Reserve(context, count);
        }

        public void OnWaveStart(RuleContext context, RuleWaveFrame frame)
        {
            var entry = context.RuntimeState.Get(context.Rule.RuleId);
            if (entry.ActiveValue == 0f) return;
            var count = Mathf.RoundToInt(entry.ActiveValue);
            frame.FreeTowerCount += count;
            context.EmitTel(Vector2.zero, count);
            entry.ActiveValue = 0f;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }
    }

    public sealed class HandGradeBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "HandGrade";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.PayoutFrame == null) return;
            var reward = Mathf.RoundToInt(args.HandTier * args.Amount * context.Rule.EffectValue);
            args.PayoutFrame.GoldReward += reward;
            context.EmitTel(Vector2.zero, args.HandTier);
        }
    }

    public sealed class SixLoverBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "SixLover";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.PayoutFrame == null) return;
            var count = args.CountDiceFace(Mathf.RoundToInt(context.Rule.EffectParam));
            if (count <= 0) return;
            args.PayoutFrame.PayoutBonus += context.Rule.EffectValue * count;
            context.EmitTel(Vector2.zero, count);
        }
    }

    public sealed class StraightRewardBehavior : RuleBehaviorBase
    {
        public override string Key => "StraightReward";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.DiceRollFrame == null) return;
            var reward = Mathf.RoundToInt(args.DiceRollFrame.TowerRollCost * context.Rule.EffectValue);
            args.DiceRollFrame.GoldReward += reward;
            args.DiceRollFrame.FreeTowerCount += Mathf.RoundToInt(context.Rule.EffectParam);
            context.EmitTel(Vector2.zero, reward);
        }
    }

    public sealed class TripleScaleBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "TripleScale";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.PayoutFrame == null) return;
            args.PayoutFrame.PayoutBonus += context.Rule.EffectValue * (args.HandTier - 2);
            context.EmitTel(Vector2.zero, args.HandTier);
        }
    }

    public sealed class YachtManiaBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "YachtMania";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.PayoutFrame == null) return;
            args.PayoutFrame.PayoutMultiplier *= context.Rule.EffectValue;
            var reward = Mathf.RoundToInt(args.PayoutFrame.BossBounty * context.Rule.EffectParam);
            args.PayoutFrame.GoldReward += reward;
            context.EmitTel(Vector2.zero, reward);
        }
    }

    public sealed class PerfectHandBehavior : RuleBehaviorBase, IRuleDicePreprocessor
    {
        public override string Key => "PerfectHand";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.DiceRollFrame == null) return;
            var yahtzee = (int)YahtzeeRank.Yahtzee;
            if (args.DiceRollFrame.HandTier < yahtzee)
            {
                args.DiceRollFrame.HandTier += Mathf.RoundToInt(context.Rule.EffectValue);
            }
            context.EmitTel(Vector2.zero, args.DiceRollFrame.HandTier);
        }
    }

    public sealed class HeavyShotBehavior : RuleBehaviorBase
    {
        public override string Key => "HeavyShot";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (!ValidatePositiveParameters(rule, true))
            {
                return;
            }

            mods.TowerDamageMultiplier *= rule.EffectValue;
            mods.TowerAttackSpeedMultiplier *= rule.EffectParam;
        }

        private static bool ValidatePositiveParameters(RuleDefinition rule, bool requireEffectParam)
        {
            if (rule != null && rule.EffectValue > 0f && (!requireEffectParam || rule.EffectParam > 0f))
            {
                return true;
            }

            Debug.LogError("[HeavyShotBehavior] Rule parameters must be positive and come from CSV.");
            return false;
        }
    }

    public sealed class ClawStackBehavior : RuleBehaviorBase
    {
        public override string Key => "ClawStack";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.AttackFrame == null || rule.EffectValue <= 0f || rule.EffectParam <= 0f)
            {
                return;
            }

            var maxStacks = Mathf.RoundToInt(rule.EffectParam);
            var stack = context.RuntimeState.AddStack(RuleRuntimeScope.Enemy, rule.RuleId, args.TargetId, 1, maxStacks);
            var entry = context.RuntimeState.Get(RuleRuntimeScope.Enemy, rule.RuleId, args.TargetId);
            entry.DamageTakenMultiplier = 1f + rule.EffectValue * stack;
            context.RuntimeState.Set(RuleRuntimeScope.Enemy, rule.RuleId, args.TargetId, entry);
            context.EmitConfiguredTel(args.WorldPosition, stack);
        }
    }

    public sealed class HunterInstinctBehavior : RuleBehaviorBase
    {
        public override string Key => "HunterInstinct";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.SourceId == 0 || rule.EffectValue <= 0f || rule.EffectParam <= 0f)
            {
                return;
            }

            var entry = RuleRuntimeEntry.Identity();
            entry.CritChanceAdd = rule.EffectValue;
            entry.ExpiresAt = args.Time + rule.EffectParam;
            context.RuntimeState.Set(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, entry);
            context.EmitConfiguredTel(args.WorldPosition, rule.EffectValue);
        }
    }

    public sealed class ComboRampBehavior : RuleBehaviorBase
    {
        public override string Key => "ComboRamp";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.AttackFrame == null || rule.EffectValue <= 0f || rule.MaxStacks <= 0)
            {
                return;
            }

            var stack = context.RuntimeState.AddStack(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, 1, rule.MaxStacks);
            var entry = context.RuntimeState.Get(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId);
            entry.DamageMultiplier = 1f + rule.EffectValue * stack;
            entry.ResetFlags |= RuleRuntimeReset.OnIdle;
            context.RuntimeState.Set(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, entry);
            args.AttackFrame.DamageMultiplier *= entry.DamageMultiplier;
            context.EmitConfiguredTel(args.WorldPosition, stack);
        }
    }

    public sealed class FrenzyBehavior : RuleBehaviorBase
    {
        public override string Key => "Frenzy";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || !args.IsCrit || args.SourceId == 0 || rule.EffectValue <= 0f || rule.EffectParam <= 0f)
            {
                return;
            }

            var entry = context.RuntimeState.Get(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId);
            if (entry.ExpiresAt <= args.Time)
            {
                entry = RuleRuntimeEntry.Identity();
            }

            entry.AttackSpeedMultiplier *= rule.EffectValue;
            entry.ExpiresAt = args.Time + rule.EffectParam;
            context.RuntimeState.Set(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, entry);
            context.EmitConfiguredTel(args.WorldPosition, entry.AttackSpeedMultiplier);
        }
    }

    public sealed class LongScopeBehavior : RuleBehaviorBase
    {
        public override string Key => "LongScope";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue <= 0f)
            {
                return;
            }

            mods.TowerRangeMultiplier *= rule.EffectValue;
            mods.TargetFarthestEnemy = true;
        }
    }

    public sealed class CritRampBehavior : RuleBehaviorBase
    {
        public override string Key => "CritRamp";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || !args.IsCrit || rule.EffectValue <= 0f || rule.MaxStacks <= 0)
            {
                return;
            }

            var stack = context.RuntimeState.AddStack(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, 1, rule.MaxStacks);
            var entry = context.RuntimeState.Get(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId);
            entry.CritMultiplierAdd = rule.EffectValue * stack;
            entry.ResetFlags |= RuleRuntimeReset.OnNonCrit;
            context.RuntimeState.Set(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, entry);
            context.EmitConfiguredTel(args.WorldPosition, stack);
        }
    }

    public sealed class PierceRampBehavior : RuleBehaviorBase
    {
        public override string Key => "PierceRamp";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.AttackFrame == null || args.HitIndex <= 1)
            {
                return;
            }

            args.AttackFrame.DamageMultiplier *= 1f + context.Rule.EffectValue * (args.HitIndex - 1);
            context.EmitConfiguredTel(args.WorldPosition, args.HitIndex);
        }
    }

    public sealed class SnipeBehavior : RuleBehaviorBase
    {
        public override string Key => "Snipe";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.AttackFrame == null)
            {
                return;
            }

            args.AttackFrame.DamageMultiplier *= 1f + context.Rule.EffectValue * Mathf.Clamp01(args.NormalizedDistance);
            context.EmitConfiguredTel(args.WorldPosition, args.NormalizedDistance);
        }
    }

    public sealed class PiercePlusBehavior : RuleBehaviorBase
    {
        public override string Key => "PiercePlus";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue < 0f)
            {
                return;
            }

            mods.AddsPierceTarget = true;
            mods.PierceDamageMultiplier *= 1f + rule.EffectValue;
        }
    }

    public sealed class EmberBehavior : RuleBehaviorBase
    {
        public override string Key => "Ember";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.AttackFrame == null || rule.EffectValue <= 0f || rule.EffectParam <= 0f)
            {
                return;
            }

            args.AttackFrame.EmberDamageRatio = Mathf.Max(args.AttackFrame.EmberDamageRatio, rule.EffectValue);
            args.AttackFrame.EmberDuration = Mathf.Max(args.AttackFrame.EmberDuration, rule.EffectParam);
            args.AttackFrame.EmberRuleId = rule.RuleId;
            context.EmitConfiguredTel(args.WorldPosition, rule.EffectValue);
        }
    }

    public sealed class WideRadiusBehavior : RuleBehaviorBase
    {
        public override string Key => "WideRadius";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue <= 0f || rule.EffectParam < 0f)
            {
                return;
            }

            mods.TowerAreaMultiplier *= rule.EffectValue;
            mods.DensityDamagePerTargetAdd += rule.EffectParam;
        }
    }

    public sealed class SpreadBehavior : RuleBehaviorBase
    {
        public override string Key => "Spread";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue <= 0f)
            {
                return;
            }

            mods.SpreadDamageRatio = Mathf.Max(mods.SpreadDamageRatio, rule.EffectValue);
            mods.TowerAreaMultiplier *= 1f + rule.EffectValue;
        }
    }

    public sealed class MultikillBehavior : RuleBehaviorBase
    {
        public override string Key => "Multikill";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.AttackFrame == null || args.HitCount <= 1)
            {
                return;
            }

            args.AttackFrame.DamageMultiplier *= 1f + context.Rule.EffectValue * (args.HitCount - 1);
            context.EmitConfiguredTel(args.WorldPosition, args.HitCount);
        }
    }

    public sealed class CurseBehavior : RuleBehaviorBase
    {
        public override string Key => "Curse";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            if (context.Rule != null && context.Rule.EffectValue > 0f)
            {
                mods.DotAffectedDamageMultiplier *= context.Rule.EffectValue;
            }
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.AttackFrame == null || !args.TargetHasDot)
            {
                return;
            }

            args.AttackFrame.DamageMultiplier *= context.Rule.EffectValue;
            context.EmitConfiguredTel(args.WorldPosition, context.Rule.EffectValue);
        }
    }

    public sealed class HellfireBehavior : RuleBehaviorBase
    {
        public override string Key => "Hellfire";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            if (context.Rule != null && context.Rule.EffectValue > 0f)
            {
                mods.DotMaxHpPerTickAdd += context.Rule.EffectValue;
            }
        }
    }

    public sealed class PandemicBehavior : RuleBehaviorBase
    {
        public override string Key => "Pandemic";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue <= 0f || rule.EffectParam <= 0f)
            {
                return;
            }

            mods.TowerAreaMultiplier *= rule.EffectValue;
            mods.TowerDotMultiplier *= rule.EffectParam;
            mods.PandemicEnabled = true;
            mods.PandemicMaxChain = Mathf.Max(mods.PandemicMaxChain, rule.MaxStacks);
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.AttackFrame == null || !args.IsDot || context.Rule == null || args.DotChainDepth >= context.Rule.MaxStacks)
            {
                return;
            }

            args.AttackFrame.PandemicRequested = true;
            context.EmitConfiguredTel(args.WorldPosition, args.DotChainDepth + 1);
        }
    }

    public sealed class FocusFireBehavior : RuleBehaviorBase
    {
        public override string Key => "FocusFire";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue <= 0f || rule.EffectParam <= 0f)
            {
                Debug.LogError("[FocusFireBehavior] Rule parameters must be positive and come from CSV.");
                return;
            }

            mods.TowerDamageMultiplier *= rule.EffectValue;
            mods.TowerAttackSpeedMultiplier *= rule.EffectParam;
        }
    }

    public sealed class DotAmpBehavior : RuleBehaviorBase
    {
        public override string Key => "DotAmp";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue <= 0f)
            {
                Debug.LogError("[DotAmpBehavior] EffectValue must be positive and come from CSV.");
                return;
            }

            mods.TowerDotMultiplier *= rule.EffectValue;
        }
    }
}
