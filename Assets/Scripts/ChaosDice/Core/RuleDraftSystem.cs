using BigInteger = System.Numerics.BigInteger;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public sealed partial class RuleDraftSystem : MonoBehaviour
    {
        private const float ShareSilver = 0.40f;
        private const float ShareGold = 0.35f;
        private const float SharePlatinum = 0.25f;
        private const int CardCount = 3;
        // 복리(50) 이자 상한. 2026-07-20 /balance-check: 200 -> 65.
        // 근거: 200이면 라운드(5준비단계)당 최대 +1,000골드 = 후반 라운드 수입(W16-20 약 2,175)의 46%를
        // 증강 하나가 추가 공급. 관문 도달목표(#28) MVP 제외로 순수 소멸 싱크가 0종이 되면서
        // 이 상한이 인플레이션의 유일한 방벽이 됐다. 65 = 라운드당 +325 = 후반 수입의 약 15%.
        // 리포트: design/balance/balance-check-경제-전체-2026-07-20.md (C3)
        private const int InterestCap = 65;

        private readonly List<RuleDefinition> activeRules = new List<RuleDefinition>();
        private RuleEffectDispatcher ruleDispatcher = new RuleEffectDispatcher();
        private RulePayoutFrame payoutFrame = new RulePayoutFrame();
        private RuleDiceRollFrame diceRollFrame = new RuleDiceRollFrame();
        private RuleWaveFrame waveFrame = new RuleWaveFrame();
        private RuleEffectDispatcher Dispatcher
        {
            get
            {
                if (ruleDispatcher == null)
                {
                    ruleDispatcher = new RuleEffectDispatcher();
                    ruleDispatcher.Reindex(activeRules);
                }
                return ruleDispatcher;
            }
        }
        private readonly RuleDefinition[] currentChoices = new RuleDefinition[CardCount];
        private readonly bool[] refreshUsed = new bool[CardCount];
        private RuleDefinition[] allRules;
        private RuleTier currentDraftTier;
        private bool panelOpen;
        private readonly Dictionary<int, bool> activationStates = new Dictionary<int, bool>();

        public static event Action Changed;
        public static event Action<RuleTier> DraftOpened;
        public static event Action<RuleDefinition> RuleSelected;
        public static event Action<RuleDefinition, bool> RuleActivationChanged;

        public IReadOnlyList<RuleDefinition> ActiveRules => activeRules;
        public bool IsPanelOpen => panelOpen;
        internal BigInteger CurrentGold => Dispatcher.RuntimeState.CurrentGold;
        public float TowerDamageMultiplier { get; private set; } = 1f;
        public float TowerAttackIntervalMultiplier { get; private set; } = 1f;
        public float TowerRangeMultiplier { get; private set; } = 1f;
        public float TowerAreaMultiplier { get; private set; } = 1f;
        public float TowerDotMultiplier { get; private set; } = 1f;
        public float TowerBonusDamagePerHit { get; private set; }
        public float TowerCurrentHpDamageRate { get; private set; }
        public float TowerCritChanceAdd { get; private set; }
        public float TowerCritMultiplierAdd { get; private set; }
        public float TowerDoubleAttackChance { get; private set; }
        public float ExecuteHpRatio { get; private set; }
        public float PierceDamageMultiplier { get; private set; } = 1f;
        public float DensityDamagePerTargetAdd { get; private set; }
        public float SpreadDamageRatio { get; private set; }
        public float SellRefundRateAdd { get; private set; }
        public float DotMaxHpPerTickAdd { get; private set; }
        public float DotAffectedDamageMultiplier { get; private set; } = 1f;
        public float EmberDamageRatio { get; private set; }
        public float EmberDuration { get; private set; }
        public int EmberRuleId { get; private set; }
        public bool TargetFarthestEnemy { get; private set; }
        public bool AddsPierceTarget { get; private set; }
        public bool PandemicEnabled { get; private set; }
        public int PandemicMaxChain { get; private set; }
        public float KillRewardMultiplier { get; private set; } = 1f;
        public float ClearRewardMultiplier { get; private set; } = 1f;
        public float TowerRollCostMultiplier { get; private set; } = 1f;
        public int PrepRerollBonus { get; private set; }
        public float PayoutBonusFlat { get; private set; }
        [NonSerialized] private float[] payoutBonusByRank = new float[8];

        public float[] PayoutBonusByRank
        {
            get
            {
                if (payoutBonusByRank == null) payoutBonusByRank = new float[8];
                return payoutBonusByRank;
            }
        }
        public float BetRefundOnLoss { get; private set; }
        public float BaseMaxHpMultiplier { get; private set; } = 1f;
        public float BaseRepairPercentOnWaveClear { get; private set; }
        public float LeakDamageMultiplier { get; private set; } = 1f;
        public string LastRuleName { get; private set; } = "No rule";
        public RuleRuntimeState RuntimeState => Dispatcher.RuntimeState;

        private RuleDefinition[] AllRules
        {
            get
            {
                if (allRules == null || allRules.Length == 0)
                {
                    allRules = RuleDatabaseCsv.LoadOrDefault(CreateDefaultRules());
                }

                return allRules;
            }
        }

        public static string RuleCsvProjectPath => RuleDatabaseCsv.ProjectPath;

        public RuleDefinition GetRuleById(int ruleId)
        {
            var rules = AllRules;
            for (var i = 0; i < rules.Length; i++)
            {
                if (rules[i] != null && rules[i].RuleId == ruleId)
                {
                    return rules[i];
                }
            }

            return null;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool DebugGrantRuleById(int ruleId)
        {
            var rule = GetRuleById(ruleId);
            if (rule == null || HasRule(ruleId)) return false;
            activeRules.Add(rule);
            Dispatcher.Reindex(activeRules);
            LastRuleName = rule.RuleName;
            RecalculateModifiers();
            CompleteRuleSelection(rule);
            Changed?.Invoke();
            return true;
        }

        public bool DebugRevokeRuleById(int ruleId)
        {
            for (var i = 0; i < activeRules.Count; i++)
            {
                if (activeRules[i] == null || activeRules[i].RuleId != ruleId) continue;
                activeRules.RemoveAt(i);
                Dispatcher.Reindex(activeRules);
                RecalculateModifiers();
                Changed?.Invoke();
                return true;
            }

            return false;
        }

        public void DebugClearRules()
        {
            activeRules.Clear();
            Dispatcher.Reindex(activeRules);
            RecalculateModifiers();
            Changed?.Invoke();
        }
#endif

        public string[] GetDraftChoices()
        {
            EnsureDraftOpen();
            var names = new string[CardCount];
            for (var i = 0; i < names.Length; i++)
            {
                names[i] = currentChoices[i] != null ? currentChoices[i].RuleName : "-";
            }

            return names;
        }

        public RuleDefinition GetDraftChoice(int index)
        {
            EnsureDraftOpen();
            return index >= 0 && index < currentChoices.Length ? currentChoices[index] : null;
        }

        public bool IsRefreshUsed(int index)
        {
            return index >= 0 && index < refreshUsed.Length && refreshUsed[index];
        }

        public void OpenDraft(BigInteger milestoneIndex)
        {
            panelOpen = true;
            for (var i = 0; i < currentChoices.Length; i++)
            {
                currentChoices[i] = null;
                refreshUsed[i] = false;
            }

            currentDraftTier = DrawDraftTier();
            for (var i = 0; i < currentChoices.Length; i++)
            {
                currentChoices[i] = DrawSameTierRule(i, currentDraftTier);
            }

            DraftOpened?.Invoke(currentDraftTier);
            GameCueBus.Emit(CueKind.DraftOpen, Vector2.zero);
            Changed?.Invoke();
        }

        public bool RefreshChoice(int index)
        {
            EnsureDraftOpen();
            if (index < 0 || index >= currentChoices.Length || refreshUsed[index] || currentChoices[index] == null)
            {
                return false;
            }

            var currentRuleId = currentChoices[index].RuleId;
            var replacement = DrawSameTierRule(index, currentDraftTier, currentRuleId);
            if (replacement == null)
            {
                return false;
            }

            currentChoices[index] = replacement;
            refreshUsed[index] = true;
            Changed?.Invoke();
            return true;
        }

        public bool ApplyChoice(int index)
        {
            EnsureDraftOpen();
            if (index < 0 || index >= currentChoices.Length || currentChoices[index] == null)
            {
                return false;
            }

            var rule = currentChoices[index];
            activeRules.Add(rule);
            Dispatcher.Reindex(activeRules);
            LastRuleName = rule.RuleName;
            panelOpen = false;
            currentDraftTier = RuleTier.Silver;
            for (var i = 0; i < currentChoices.Length; i++)
            {
                currentChoices[i] = null;
                refreshUsed[i] = false;
            }

            RecalculateModifiers();
            CompleteRuleSelection(rule);
            Changed?.Invoke();
            return true;
        }

        private void CompleteRuleSelection(RuleDefinition rule)
        {
            RuleSelected?.Invoke(rule);
            GameCueBus.Emit(CueKind.RuleSelect, Vector2.zero, variant: (int)rule.Tier);
        }

        public BigInteger GetTowerRollCost(BigInteger baseCost)
        {
            return BigInteger.Max(1, GoldMath.CeilingProduct(BigInteger.Max(1, baseCost), TowerRollCostMultiplier));
        }

        public void FireTrigger(RuleTrigger trigger, in RuleTriggerArgs args)
        {
            Dispatcher.FireTrigger(trigger, args);
            if (trigger != RuleTrigger.OnTowerAttack)
            {
                RecalculateModifiers();
            }
        }

        public void FireAttackHitBefore(in RuleTriggerArgs args)
        {
            Dispatcher.FireAttackHitBefore(args);
        }

        public void FireAttackHitAfter(in RuleTriggerArgs args)
        {
            Dispatcher.FireAttackHitAfter(args);
        }

        public void UpdateCurrentGold(BigInteger gold)
        {
            Dispatcher.RuntimeState.UpdateGold(gold);
            Preparation.UpdateGold(gold);
            RecalculateModifiers();
        }

        public void NotifyTowerRolled()
        {
            Dispatcher.RuntimeState.NotifyTowerRolled();
            RecalculateModifiers();
        }

        public void NotifyTowerSold(Vector2 worldPosition)
        {
            Dispatcher.NotifyTowerSold(worldPosition);
            RecalculateModifiers();
        }

        public void UpdateCurrentTowerRollCost(BigInteger cost)
        {
            Dispatcher.RuntimeState.UpdateTowerRollCost(cost);
        }

        public BigInteger CurrentTowerRollCost => Dispatcher.RuntimeState.CurrentTowerRollCost;

        public bool GoldShieldAvailable { get; private set; }

        public void BeginWaveRuntime(BigInteger investment = default, BigInteger gold = default)
        {
            Dispatcher.RuntimeState.BeginWave();
            GoldShieldAvailable = HasRule(58) && Preparation.QualifiesShield(BigInteger.Max(0,gold),investment);
            RecalculateModifiers();
        }

        public bool TryBlockBaseDamage(int damage, Vector2 position)
        {
            if (damage <= 0 || !GoldShieldAvailable) return false;
            GoldShieldAvailable = false;
            RuleCombatVisuals.Publish(new RuleCombatVisualSignal(58, position, 0, 0, 0, RuleCombatVisuals.NextAttack()));
            return true;
        }

        public int ApplyNextWaveOpening(WaveSystem wave)
        {
            if (waveFrame == null) waveFrame = new RuleWaveFrame();
            waveFrame.Reset(wave, 0f);
            Dispatcher.FireWaveStart(waveFrame);
            RecalculateModifiers();
            return waveFrame.FreeTowerCount;
        }

        public void ApplyWaveSpawnProgress(WaveSystem wave, ExactHpRatio progress)
        {
            if (waveFrame == null) waveFrame = new RuleWaveFrame();
            waveFrame.Reset(wave, progress);
            Dispatcher.FireWaveProgress(waveFrame);
            RecalculateModifiers();
        }

        internal void TickWaveEffects(WaveSystem wave, float deltaTime) => Dispatcher.FireWaveTick(wave, deltaTime);

        internal void EmitAppliedEffect(int ruleId, Vector2 position, float magnitude)
        {
            if (!HasRule(ruleId)) return;
            new RuleContext(GetRuleById(ruleId), Dispatcher.RuntimeState).EmitTel(position, magnitude);
        }

        public void EndWaveRuntime()
        {
            GoldShieldAvailable = false;
            Dispatcher.RuntimeState.EndWave();
            Preparation.EndCombat();
            RecalculateModifiers();
        }

        public void ContributeTowerRuntimeMods(int towerId, float now, ref RuleMods mods)
        {
            Dispatcher.RuntimeState.ContributeTowerMods(towerId, now, ref mods);
        }

        public void ResetTowerRuntime(int towerId, RuleRuntimeReset resetFlag)
        {
            Dispatcher.RuntimeState.ResetTowerEntries(towerId, resetFlag);
        }

        public void RemoveTowerRuntime(int towerId)
        {
            Dispatcher.RuntimeState.RemoveTower(towerId);
        }

        public bool HasRuleDot(int enemyId)
        {
            return Dispatcher.RuntimeState.HasDot(enemyId);
        }

        public void ApplyOrRefreshRuleDot(in RuleDotState dot)
        {
            Dispatcher.RuntimeState.ApplyOrRefreshDot(dot);
        }

        public void AdvanceRuleDots(float deltaTime, IRuleDotProcessor processor)
        {
            Dispatcher.RuntimeState.AdvanceDots(deltaTime, processor);
        }

        public void RemoveEnemyRuntime(int enemyId)
        {
            Dispatcher.RuntimeState.RemoveEnemy(enemyId);
        }

        public void RemoveEnemyRuleEntries(int enemyId)
        {
            Dispatcher.RuntimeState.RemoveEnemyEntries(enemyId);
        }

        public void RegisterLeakDamage(int damage)
        {
            Dispatcher.RuntimeState.RegisterLeakDamage(damage);
        }

        public void MarkEnemyNearBase(int enemyId, Vector2 worldPosition)
        {
            Dispatcher.MarkEnemyNearBase(enemyId, worldPosition);
        }

        public bool TryPreventBaseLethal(int incomingDamage, Vector2 worldPosition)
        {
            return Dispatcher.TryPreventBaseLethal(incomingDamage, worldPosition);
        }

        public bool TrySuppressUpgradeLoss(in UpgradeLossQuery query)
        {
            return Dispatcher.TrySuppressUpgradeLoss(in query);
        }

        public BigInteger GetKillReward(BigInteger baseReward, BigInteger currentGold)
        {
            var multiplier = KillRewardMultiplier;
            return BigInteger.Max(0, GoldMath.RoundProduct(baseReward, multiplier));
        }

        public BigInteger GetClearReward(BigInteger baseReward)
        {
            return BigInteger.Max(0, GoldMath.RoundProduct(baseReward, ClearRewardMultiplier));
        }

        public BigInteger GetWaveClearInterest(BigInteger currentGold)
        {
            var interestRate = SumEffect(RuleEffect.InterestRate, RuleTrigger.OnWaveClear);
            if (interestRate <= 0f)
            {
                return 0;
            }

            return BigInteger.Min(InterestCap, BigInteger.Max(0, GoldMath.RoundProduct(currentGold, interestRate)));
        }

        public int GetLeakDamage(int baseDamage)
        {
            return Mathf.RoundToInt(baseDamage * LeakDamageMultiplier);
        }

        public void ApplyGambleSettlement(GambleResult result)
        {
            ApplyGambleSettlementInternal(result, true);
        }

        public void ApplyConfirmedDiceRoll(GambleResult result, BigInteger waveIndex, BigInteger towerRollCost, BigInteger bossBounty)
        {
            if (result == null) return;
            if (diceRollFrame == null) diceRollFrame = new RuleDiceRollFrame();
            var ember = HasRule(30) ? GetRuleById(15) : null;
            diceRollFrame.Reset(
                (int)result.Rank,
                result.Stake,
                towerRollCost,
                bossBounty,
                ember != null ? ember.EffectParam : 0f);
            var args = new RuleTriggerArgs(
                handTier: (int)result.Rank,
                waveIndex: waveIndex,
                amount: result.Stake,
                dice: result.Dice,
                diceRollFrame: diceRollFrame);
            Dispatcher.FireDiceRoll(args);
            result.Rank = (YahtzeeRank)diceRollFrame.HandTier;
            result.Pattern = YahtzeeGambleSystem.GetPatternName(result.Rank);
            result.Multiplier = YahtzeeGambleSystem.GetMultiplier(result.Rank);
            result.Payout = GoldMath.RoundProduct(result.Stake, result.Multiplier);
            result.FeedbackBaseReturn = result.ReturnAmount;
            result.HasFeedbackBaseReturn = true;
            result.RuleGoldReward += diceRollFrame.GoldReward;
            result.AugmentFactors = System.Array.AsReadOnly(diceRollFrame.FactorSnapshot());
            result.RuleFreeTowerCount += diceRollFrame.FreeTowerCount;
            result.RuleBossBounty = bossBounty;
            result.RuleWaveIndex = waveIndex;
            RecalculateModifiers();
        }

        public void PreviewGambleSettlement(GambleResult result)
        {
            ApplyGambleSettlementInternal(result, false);
        }

        private void ApplyGambleSettlementInternal(GambleResult result, bool commitState)
        {
            if (result == null)
            {
                return;
            }
            if (payoutFrame == null) payoutFrame = new RulePayoutFrame();
            var baseProfit = result.Profit;
            var bankrollBeforeStake = result.BalanceBeforeStake > 0
                ? result.BalanceBeforeStake
                : Dispatcher.RuntimeState.CurrentGold + (commitState ? result.Stake : BigInteger.Zero);
            var stakeRatio = bankrollBeforeStake > 0 ? GoldMath.Ratio(result.Stake, bankrollBeforeStake) : 0f;

            var rankIndex = Mathf.Clamp((int)result.Rank, 0, PayoutBonusByRank.Length - 1);
            var bonus = PayoutBonusFlat + PayoutBonusByRank[rankIndex];

            payoutFrame.Reset(!commitState, result.RuleBossBounty);
            if (commitState)
            {
                result.IncomeTrace = new GambleIncomeTrace(result, result.AugmentFactors);
                foreach (var step in incomeStaticSteps)
                    result.IncomeTrace.Observe(step.Rule.RuleId, step.Rule.RuleName,
                        Mathf.Max(0f, 1f + (step.Flat + step.Rank[rankIndex])), result.RuleGoldReward, step.Refund);
                payoutFrame.IncomeTrace = result.IncomeTrace;
                payoutFrame.IncomeStaticBonus = bonus;
                payoutFrame.IncomeRefundRate = BetRefundOnLoss;
                payoutFrame.IncomeDiceGold = result.RuleGoldReward;
            }
            Dispatcher.FirePayoutSettlement(
                new RuleTriggerArgs(
                    handTier: rankIndex,
                    waveIndex: result.RuleWaveIndex,
                    isBossWave: ChaosDiceDefaults.IsBossWave(result.RuleWaveIndex),
                    gold: bankrollBeforeStake,
                    stakeRatio: stakeRatio,
                    amount: baseProfit,
                    dice: result.Dice,
                    commitState: commitState,
                    payoutFrame: payoutFrame));
            bonus += payoutFrame.PayoutBonusSum;
            result.RuleGoldReward += payoutFrame.GoldReward;

            var roulette = FindActiveRule(67);
            if (commitState && roulette != null)
            {
                Dispatcher.FireRule(
                    roulette,
                    new RuleTriggerArgs(
                        handTier: rankIndex,
                        amount: result.Payout,
                        payoutFrame: payoutFrame));
            }

            var payoutMultiplier = Mathf.Max(0f, 1f + bonus)
                * payoutFrame.SpikeMultiplier
                * payoutFrame.BustMultiplier;

            if (commitState) result.AugmentFactors = AugmentSettlementFactors.Combine(result.AugmentFactors, payoutFrame.FactorSnapshot());
            result.RulePayoutFactor = payoutMultiplier;
            result.QuotedMultiplier = (result.QuotedMultiplier ?? result.Multiplier) * payoutMultiplier;
            if (bonus != 0f || payoutFrame.SpikeMultiplier != 1f || payoutFrame.BustMultiplier != 1f || roulette != null)
            {
                result.Payout = GoldMath.RoundProduct(result.Payout, payoutMultiplier);
                result.Multiplier = result.Stake > 0 ? GoldMath.Ratio(result.Payout, result.Stake) : 0f;
            }

            if (BetRefundOnLoss > 0f && result.Payout < result.Stake)
            {
                result.Refund = BigInteger.Max(result.Refund, GoldMath.RoundProduct((result.Stake - result.Payout), BetRefundOnLoss));
            }

            if (commitState) result.IncomeTrace.EndRules();
            Dispatcher.FirePayoutResolved(
                new RuleTriggerArgs(
                    handTier: rankIndex,
                    waveIndex: result.RuleWaveIndex,
                    gold: bankrollBeforeStake,
                    stakeRatio: stakeRatio,
                    amount: result.Profit,
                    commitState: commitState));
            if (commitState) SetScriptedActivation(49, Dispatcher.RuntimeState.Get(49).StackCount > 0);
        }

        public void ResetRun()
        {
            cliffPassiveActive = false;
            GoldShieldAvailable = false;
            activeRules.Clear();
            Dispatcher.Reset();
            allRules = null;
            panelOpen = false;
            currentDraftTier = RuleTier.Silver;
            activationStates.Clear();
            for (var i = 0; i < currentChoices.Length; i++)
            {
                currentChoices[i] = null;
                refreshUsed[i] = false;
            }

            LastRuleName = "No rule";
            RecalculateModifiers();
            Changed?.Invoke();
        }

        public bool HasActiveBoardMarker(RuleVisualMarker marker)
        {
            for (var i = 0; i < activeRules.Count; i++)
            {
                var rule = activeRules[i];
                if (rule != null && rule.HasBoardMarker && rule.VisualMarker == marker)
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasAnyActiveBoardMarker
        {
            get
            {
                for (var i = 0; i < activeRules.Count; i++)
                {
                    if (activeRules[i] != null && activeRules[i].HasBoardMarker)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public void RefreshActivationFeedback(BigInteger gold, int baseHp, int maxBaseHp, bool announceInitial)
        {
            for (var i = 0; i < activeRules.Count; i++)
            {
                var rule = activeRules[i];
                if (rule == null || !IsConditionalToastRule(rule))
                {
                    continue;
                }

                bool previous;
                if (!activationStates.TryGetValue(rule.RuleId, out previous))
                {
                    var initialActive = EvaluateCondition(rule, gold, baseHp, maxBaseHp, false);
                    activationStates[rule.RuleId] = initialActive;
                    if (announceInitial && initialActive)
                    {
                        RuleActivationChanged?.Invoke(rule, true);
                    }

                    continue;
                }

                var active = EvaluateCondition(rule, gold, baseHp, maxBaseHp, previous);
                if (previous != active)
                {
                    activationStates[rule.RuleId] = active;
                    RuleActivationChanged?.Invoke(rule, active);
                }
            }
        }

        private void EnsureDraftOpen()
        {
            if (!panelOpen)
            {
                OpenDraft(activeRules.Count + 1);
            }
        }

        private RuleTier DrawDraftTier()
        {
            var silverWeight = BuildEligiblePool(0, RuleTier.Silver).Count >= CardCount ? ShareSilver : 0f;
            var goldWeight = BuildEligiblePool(0, RuleTier.Gold).Count >= CardCount ? ShareGold : 0f;
            var platinumWeight = BuildEligiblePool(0, RuleTier.Platinum).Count >= CardCount ? SharePlatinum : 0f;
            var total = silverWeight + goldWeight + platinumWeight;
            if (total <= 0f)
            {
                silverWeight = BuildEligiblePool(0, RuleTier.Silver).Count > 0 ? ShareSilver : 0f;
                goldWeight = BuildEligiblePool(0, RuleTier.Gold).Count > 0 ? ShareGold : 0f;
                platinumWeight = BuildEligiblePool(0, RuleTier.Platinum).Count > 0 ? SharePlatinum : 0f;
                total = silverWeight + goldWeight + platinumWeight;
            }

            if (total <= 0f)
            {
                return RuleTier.Silver;
            }

            var roll = UnityEngine.Random.value * total;
            if (roll < silverWeight)
            {
                return RuleTier.Silver;
            }

            roll -= silverWeight;
            return roll < goldWeight ? RuleTier.Gold : RuleTier.Platinum;
        }

        private RuleDefinition DrawSameTierRule(int slotIndex, RuleTier tier, int excludedRuleId = -1)
        {
            var pool = BuildEligiblePool(slotIndex, tier, excludedRuleId);
            return pool.Count > 0 ? pool[UnityEngine.Random.Range(0, pool.Count)] : null;
        }

        private List<RuleDefinition> BuildEligiblePool(int slotIndex, RuleTier? requiredTier, int excludedRuleId = -1)
        {
            var pool = new List<RuleDefinition>();
            var rules = AllRules;
            for (var i = 0; i < rules.Length; i++)
            {
                var rule = rules[i];
                if (rule == null
                    || rule.RuleId == excludedRuleId
                    || IsActive(rule.RuleId)
                    || requiredTier.HasValue && rule.Tier != requiredTier.Value)
                {
                    continue;
                }

                var alreadyDrawn = false;
                for (var card = 0; card < currentChoices.Length; card++)
                {
                    if (card != slotIndex && currentChoices[card] != null && currentChoices[card].RuleId == rule.RuleId)
                    {
                        alreadyDrawn = true;
                        break;
                    }
                }

                if (!alreadyDrawn)
                {
                    pool.Add(rule);
                }
            }

            return pool;
        }

        private bool IsActive(int ruleId)
        {
            if (activeRules == null)
            {
                return false;
            }

            for (var i = 0; i < activeRules.Count; i++)
            {
                if (activeRules[i].RuleId == ruleId)
                {
                    return true;
                }
            }

            return false;
        }

        internal bool HasRule(int ruleId)
        {
            return IsActive(ruleId);
        }

        private RuleDefinition FindActiveRule(int ruleId)
        {
            if (activeRules == null)
            {
                return null;
            }

            for (var i = 0; i < activeRules.Count; i++)
            {
                if (activeRules[i] != null && activeRules[i].RuleId == ruleId)
                {
                    return activeRules[i];
                }
            }

            return null;
        }

        private void SetScriptedActivation(int ruleId, bool active)
        {
            RuleDefinition rule = null;
            for (var i = 0; i < activeRules.Count; i++)
            {
                if (activeRules[i] != null && activeRules[i].RuleId == ruleId)
                {
                    rule = activeRules[i];
                    break;
                }
            }

            if (rule == null)
            {
                return;
            }

            bool previous;
            if (activationStates.TryGetValue(ruleId, out previous) && previous == active)
            {
                return;
            }

            activationStates[ruleId] = active;
            RuleActivationChanged?.Invoke(rule, active);
        }

        private static bool IsConditionalToastRule(RuleDefinition rule)
        {
            return rule != null
                && (rule.Condition == RuleCondition.GoldAtLeast
                    || rule.Condition == RuleCondition.GoldBelow
                    || rule.Condition == RuleCondition.BaseHpBelow
                    || rule.Condition == RuleCondition.BaseHpAbove);
        }

        private static bool EvaluateCondition(RuleDefinition rule, BigInteger gold, int baseHp, int maxBaseHp, bool wasActive)
        {
            if (rule == null)
            {
                return false;
            }

            var hpRatio = maxBaseHp > 0 ? baseHp / (float)maxBaseHp : 0f;
            var goldThreshold = Mathf.RoundToInt(rule.ConditionParam);
            var goldBand = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(rule.ConditionParam) * 0.02f));
            const float hpBand = 0.02f;
            switch (rule.Condition)
            {
                case RuleCondition.GoldAtLeast:
                    return wasActive ? gold > goldThreshold - goldBand : gold >= goldThreshold;
                case RuleCondition.GoldBelow:
                    return wasActive ? gold < goldThreshold + goldBand : gold <= goldThreshold;
                case RuleCondition.BaseHpBelow:
                    return wasActive ? hpRatio < Mathf.Clamp01(rule.ConditionParam + hpBand) : hpRatio <= Mathf.Clamp01(rule.ConditionParam);
                case RuleCondition.BaseHpAbove:
                    return wasActive ? hpRatio > Mathf.Clamp01(rule.ConditionParam - hpBand) : hpRatio >= Mathf.Clamp01(rule.ConditionParam);
                default:
                    return false;
            }
        }

        private float SumEffect(RuleEffect effect, RuleTrigger trigger)
        {
            var value = 0f;
            for (var i = 0; i < activeRules.Count; i++)
            {
                var rule = activeRules[i];
                if (rule.Effect == effect && rule.Trigger == trigger)
                {
                    value += rule.EffectValue;
                }
            }

            return value;
        }

        private sealed class IncomeStaticStep
        {
            internal RuleDefinition Rule; internal float Flat, Refund;
            internal float[] Rank;
        }
        private readonly List<IncomeStaticStep> incomeStaticSteps = new List<IncomeStaticStep>();
        private void RecalculateModifiers()
        {
            incomeStaticSteps.Clear();
            TowerDamageMultiplier = 1f;
            TowerAttackIntervalMultiplier = 1f;
            TowerRangeMultiplier = 1f;
            TowerAreaMultiplier = 1f;
            TowerDotMultiplier = 1f;
            TowerBonusDamagePerHit = 0f;
            TowerCurrentHpDamageRate = 0f;
            TowerCritChanceAdd = 0f;
            TowerCritMultiplierAdd = 0f;
            TowerDoubleAttackChance = 0f;
            ExecuteHpRatio = 0f;
            PierceDamageMultiplier = 1f;
            DensityDamagePerTargetAdd = 0f;
            SpreadDamageRatio = 0f;
            DotMaxHpPerTickAdd = 0f;
            DotAffectedDamageMultiplier = 1f;
            SellRefundRateAdd = 0f;
            EmberDamageRatio = 0f;
            EmberDuration = 0f;
            EmberRuleId = 0;
            TargetFarthestEnemy = false;
            AddsPierceTarget = false;
            PandemicEnabled = false;
            PandemicMaxChain = 0;
            KillRewardMultiplier = 1f;
            ClearRewardMultiplier = 1f;
            TowerRollCostMultiplier = 1f;
            PrepRerollBonus = 0;
            PayoutBonusFlat = 0f;
            BetRefundOnLoss = 0f;
            BaseMaxHpMultiplier = 1f;
            BaseRepairPercentOnWaveClear = 0f;
            LeakDamageMultiplier = 1f;
            for (var i = 0; i < PayoutBonusByRank.Length; i++)
            {
                PayoutBonusByRank[i] = 0f;
            }

            for (var i = 0; i < activeRules.Count; i++)
            {
                var previousFlat = PayoutBonusFlat; var previousRefund = BetRefundOnLoss;
                var previousRanks = (float[])PayoutBonusByRank.Clone();
                ApplyRuleToModifiers(activeRules[i]);
                if (previousFlat != PayoutBonusFlat || previousRefund != BetRefundOnLoss ||
                    !System.Linq.Enumerable.SequenceEqual(previousRanks, PayoutBonusByRank))
                    incomeStaticSteps.Add(new IncomeStaticStep { Rule = activeRules[i], Flat = PayoutBonusFlat,
                        Refund = BetRefundOnLoss, Rank = (float[])PayoutBonusByRank.Clone() });
            }

            var scriptedMods = RuleMods.Identity();
            Dispatcher.ContributeMods(ref scriptedMods);
            TowerDamageMultiplier *= scriptedMods.TowerDamageMultiplier;
            TowerAttackIntervalMultiplier /= Mathf.Max(float.Epsilon, scriptedMods.TowerAttackSpeedMultiplier);
            TowerRangeMultiplier *= scriptedMods.TowerRangeMultiplier;
            TowerAreaMultiplier *= scriptedMods.TowerAreaMultiplier;
            TowerDotMultiplier *= scriptedMods.TowerDotMultiplier;
            PierceDamageMultiplier *= scriptedMods.PierceDamageMultiplier;
            DensityDamagePerTargetAdd += scriptedMods.DensityDamagePerTargetAdd;
            SpreadDamageRatio = Mathf.Max(SpreadDamageRatio, scriptedMods.SpreadDamageRatio);
            DotMaxHpPerTickAdd += scriptedMods.DotMaxHpPerTickAdd;
            DotAffectedDamageMultiplier *= scriptedMods.DotAffectedDamageMultiplier;
            SellRefundRateAdd += scriptedMods.SellRefundRateAdd;
            EmberDamageRatio = scriptedMods.EmberDamageRatio;
            EmberDuration = scriptedMods.EmberDuration;
            EmberRuleId = scriptedMods.EmberRuleId;
            TargetFarthestEnemy |= scriptedMods.TargetFarthestEnemy;
            AddsPierceTarget |= scriptedMods.AddsPierceTarget;
            PandemicEnabled |= scriptedMods.PandemicEnabled;
            PandemicMaxChain = Mathf.Max(PandemicMaxChain, scriptedMods.PandemicMaxChain);
            KillRewardMultiplier *= scriptedMods.KillRewardMultiplier;
            ClearRewardMultiplier *= scriptedMods.ClearRewardMultiplier;
            TowerRollCostMultiplier *= scriptedMods.TowerRollCostMultiplier;
            PrepRerollBonus += scriptedMods.PrepRerollBonus;
            BaseMaxHpMultiplier *= scriptedMods.BaseMaxHpMultiplier;
            BaseRepairPercentOnWaveClear += scriptedMods.BaseRepairPercent;
            LeakDamageMultiplier *= scriptedMods.LeakDamageMultiplier;
        }

        private void ApplyRuleToModifiers(RuleDefinition rule)
        {
            if (rule == null || !string.IsNullOrEmpty(rule.BehaviorKey))
            {
                return;
            }

            // #63 is a data-only passive. Its HP condition gates actual damage, not only toast visibility.
            // Evaluate just this passive condition; never evaluate attack/proc bindings during a modifier lookup.
            if (rule.RuleId == 63 && rule.Condition == RuleCondition.BaseHpBelow)
            {
                // Existing E12 authority: enter <=.50, retain below .52, release at .52.
                cliffPassiveActive = currentBaseMaxHp > 0 && EvaluateCondition(rule,CurrentGold,currentBaseHp,currentBaseMaxHp,cliffPassiveActive);
                if (!cliffPassiveActive) return;
            }

            switch (rule.Effect)
            {
                case RuleEffect.TowerDamageMod:
                    TowerDamageMultiplier *= rule.EffectValue;
                    break;
                case RuleEffect.TowerAttackSpeedMod:
                    TowerAttackIntervalMultiplier /= Mathf.Max(float.Epsilon, rule.EffectValue);
                    break;
                case RuleEffect.TowerRangeMod:
                    TowerRangeMultiplier *= rule.EffectValue;
                    break;
                case RuleEffect.TowerAreaMod:
                    TowerAreaMultiplier *= rule.EffectValue;
                    break;
                case RuleEffect.TowerCritChanceMod:
                    TowerCritChanceAdd += rule.EffectValue;
                    break;
                case RuleEffect.TowerCritMultMod:
                    TowerCritMultiplierAdd += rule.EffectValue;
                    break;
                case RuleEffect.BonusDamagePerHit:
                    TowerBonusDamagePerHit += rule.EffectValue;
                    break;
                case RuleEffect.TowerPctCurrentHp:
                    TowerCurrentHpDamageRate += rule.EffectValue;
                    break;
                case RuleEffect.DoubleAttackChance:
                    TowerDoubleAttackChance += rule.EffectValue;
                    break;
                case RuleEffect.Execute:
                    ExecuteHpRatio = Mathf.Max(ExecuteHpRatio, rule.ConditionParam > 0f ? rule.ConditionParam : 0.12f);
                    break;
                case RuleEffect.RollCostMod:
                    TowerRollCostMultiplier *= rule.EffectValue;
                    break;
                case RuleEffect.ExtraRerollPrep:
                    PrepRerollBonus += Mathf.RoundToInt(rule.EffectValue);
                    break;
                case RuleEffect.HandTierBonus:
                    var minRank = rule.Condition == RuleCondition.HandTierAtLeast ? Mathf.Clamp(Mathf.RoundToInt(rule.ConditionParam), 0, PayoutBonusByRank.Length - 1) : 0;
                    var maxRank = rule.Condition == RuleCondition.HandTierIs ? Mathf.Clamp(Mathf.RoundToInt(rule.ConditionParam), 0, PayoutBonusByRank.Length - 1) : PayoutBonusByRank.Length - 1;
                    if (rule.Condition == RuleCondition.HandTierIs)
                    {
                        minRank = maxRank;
                    }

                    for (var i = minRank; i <= maxRank; i++)
                    {
                        PayoutBonusByRank[i] += rule.EffectValue;
                    }

                    break;
                case RuleEffect.PayoutMultModTier:
                    var rank = Mathf.Clamp(Mathf.RoundToInt(rule.EffectParam), 1, 7);
                    PayoutBonusByRank[rank] += rule.EffectValue - 1f;
                    break;
                case RuleEffect.PayoutMultMod:
                    PayoutBonusFlat += rule.EffectValue - 1f;
                    break;
                case RuleEffect.KillRewardMod:
                    KillRewardMultiplier *= rule.EffectValue;
                    break;
                case RuleEffect.ClearBonusMod:
                    ClearRewardMultiplier *= rule.EffectValue;
                    break;
                case RuleEffect.BetRefundOnLoss:
                    BetRefundOnLoss = Mathf.Max(BetRefundOnLoss, rule.EffectValue);
                    break;
                case RuleEffect.BaseMaxHpMod:
                    BaseMaxHpMultiplier *= rule.EffectValue;
                    break;
                case RuleEffect.BaseRepairPct:
                    BaseRepairPercentOnWaveClear += rule.EffectValue;
                    break;
                case RuleEffect.LeakDamageReduceMod:
                    LeakDamageMultiplier *= rule.EffectValue;
                    break;
            }

        }

        public static RuleVisualMarker InferVisualMarker(int ruleId, RuleEffect effect, RuleCondition condition, string behaviorKey)
        {
            switch (ruleId)
            {
                case 15:
                case 17:
                case 21:
                case 22:
                    return RuleVisualMarker.DotAura;
                case 20:
                    return RuleVisualMarker.Curse;
                case 16:
                case 18:
                    return RuleVisualMarker.AreaRing;
                case 49:
                case 58:
                case 60:
                case 63:
                case 66:
                    return RuleVisualMarker.ConditionalToast;
            }

            if (effect == RuleEffect.TowerAreaMod || string.Equals(behaviorKey, "Spread", StringComparison.OrdinalIgnoreCase))
            {
                return RuleVisualMarker.AreaRing;
            }

            if (condition == RuleCondition.GoldAtLeast
                || condition == RuleCondition.GoldBelow
                || condition == RuleCondition.BaseHpBelow
                || condition == RuleCondition.BaseHpAbove)
            {
                return RuleVisualMarker.ConditionalToast;
            }

            return RuleVisualMarker.None;
        }

        public static bool IsBoardMarkerVisual(RuleVisualMarker marker)
        {
            return marker == RuleVisualMarker.DotAura
                || marker == RuleVisualMarker.Curse
                || marker == RuleVisualMarker.AreaRing;
        }

        private static RuleDefinition R(int id, string name, RuleTier tier, RuleDomain domain, SynergyTag tag, RuleTrigger trigger, RuleCondition condition, float conditionParam, RuleEffect effect, float value, float param, RuleValueKind valueKind, int maxStacks, string behavior, string description, string iconId, RuleVisualMarker visualMarker, bool hasBoardMarker, TelKind telKind)
        {
            return new RuleDefinition
            {
                RuleId = id,
                RuleName = name,
                IconId = iconId,
                Tier = tier,
                Domain = domain,
                SynergyTag = tag,
                Trigger = trigger,
                Condition = condition,
                ConditionParam = conditionParam,
                Effect = effect,
                EffectValue = value,
                EffectParam = param,
                ValueKind = valueKind,
                MaxStacks = maxStacks,
                BehaviorKey = behavior,
                Description = RuleDefinition.NormalizeDescriptionForDisplay(description),
                TelKind = telKind,
                VisualMarker = visualMarker,
                HasBoardMarker = hasBoardMarker
            };
        }

        internal static RuleDefinition[] CreateDefaultRules()
        {
            return new[]
            {
                // <auto-generated-rule-data>
                R(1, "송곳발톱", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Rapid, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.08f, 5f, RuleValueKind.Flat, 5, "ClawStack", "같은 적을 때릴수록 그 적이 받는 피해가 커진다.", "claw", RuleVisualMarker.None, false, TelKind.None),
                R(2, "사냥본능", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Rapid, RuleTrigger.OnEnemyKilled, RuleCondition.None, 0f, RuleEffect.Scripted, 0.30f, 3f, RuleValueKind.Flat, 0, "HunterInstinct", "적을 처치하면 잠깐 그 타워의 치명타 확률이 확 오른다.", "aim", RuleVisualMarker.None, false, TelKind.None),
                R(3, "연타", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Rapid, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.02f, 15f, RuleValueKind.Multiplier, 15, "ComboRamp", "연속으로 때릴수록 피해가 2%씩 최대 30%까지 쌓이고, 멈추면 초기화된다.", "claw", RuleVisualMarker.None, false, TelKind.None),
                R(4, "약점포착", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Rapid, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.TowerPctCurrentHp, 0.025f, 0f, RuleValueKind.Flat, 0, "", "타워의 공격이 적의 현재 체력 2.5%만큼 추가 피해를 준다.", "aim", RuleVisualMarker.None, false, TelKind.None),
                R(5, "쌍격", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Rapid, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.DoubleAttackChance, 0.25f, 0f, RuleValueKind.Flat, 0, "", "타워가 25% 확률로 한 번 더 때린다.", "claw", RuleVisualMarker.None, false, TelKind.None),
                R(6, "처형타", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Rapid, RuleTrigger.OnTowerAttack, RuleCondition.EnemyHpBelow, 0.12f, RuleEffect.Execute, 1.0f, 0f, RuleValueKind.Flat, 0, "", "체력이 12% 아래로 떨어진 적은 타워에 맞는 즉시 처치된다.", "pierce", RuleVisualMarker.None, false, TelKind.None),
                R(7, "광란", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Rapid, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 1.30f, 1.0f, RuleValueKind.Multiplier, 0, "Frenzy", "치명타가 터진 타워는 1초 동안 공격 속도가 30% 빨라지고, 효과는 겹쳐 쌓인다.", "aim", RuleVisualMarker.None, false, TelKind.None),
                R(8, "망원조준", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Pierce, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 1.15f, 0f, RuleValueKind.Multiplier, 0, "LongScope", "타워의 사거리가 늘어 적을 더 일찍 잡는다.", "aim", RuleVisualMarker.None, false, TelKind.None),
                R(9, "강타", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Pierce, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 1.20f, 0.90f, RuleValueKind.Multiplier, 0, "HeavyShot", "모든 타워의 피해가 20% 오르는 대신 공격 속도가 10% 느려진다.", "pierce", RuleVisualMarker.None, false, TelKind.None),
                R(10, "정밀한 한 수", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Pierce, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.2f, 0f, RuleValueKind.Flat, 5, "CritRamp", "치명타를 낼수록 다음 치명타가 더 세진다.", "aim", RuleVisualMarker.None, false, TelKind.None),
                R(11, "과관통", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Pierce, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.50f, 0f, RuleValueKind.Flat, 0, "Overpenetrate", "적을 처치하고 남은 피해의 절반이 다음 적에게 이어진다.", "pierce", RuleVisualMarker.None, false, TelKind.None),
                R(12, "거리 통찰", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Pierce, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.40f, 0f, RuleValueKind.Flat, 0, "Snipe", "사거리가 넓은 타워일수록 더 아프게 때린다.", "aim", RuleVisualMarker.None, false, TelKind.None),
                R(13, "추가 관통", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Pierce, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.50f, 0f, RuleValueKind.Flat, 0, "PiercePlus", "모든 공격이 적 하나를 더 꿰뚫는다. 원래 관통하던 타워는 피해가 50% 늘어난다.", "pierce", RuleVisualMarker.None, false, TelKind.None),
                R(14, "일점집중", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Pierce, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 1.80f, 0.70f, RuleValueKind.Multiplier, 0, "FocusFire", "모든 타워의 피해가 80% 오르는 대신 공격 속도가 30% 느려진다.", "pierce", RuleVisualMarker.None, false, TelKind.None),
                R(15, "불씨", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 3.0f, RuleValueKind.Multiplier, 0, "Ember", "타워에 맞은 적은 3초 동안 불타며 피해의 5%씩 지속 피해를 입는다.", "dot", RuleVisualMarker.DotAura, true, TelKind.None),
                R(16, "넓은반경", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 1.20f, 0.02f, RuleValueKind.Multiplier, 0, "WideRadius", "장판이 넓어지고 적이 몰릴수록 더 아프게 터진다.", "splash", RuleVisualMarker.AreaRing, true, TelKind.None),
                R(17, "맹독", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 1.40f, 0f, RuleValueKind.Multiplier, 0, "DotAmp", "모든 지속 피해가 40% 더 아프게 들어간다.", "dot", RuleVisualMarker.DotAura, true, TelKind.None),
                R(18, "확산", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 0f, RuleValueKind.Flat, 0, "Spread", "단일 타워도 맞은 적 주변에 5%의 피해를 흘리고, 광역 타워는 반경이 넓어진다.", "splash", RuleVisualMarker.AreaRing, true, TelKind.None),
                R(19, "다수성", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 0f, RuleValueKind.Flat, 0, "Multikill", "한 번의 공격이 여러 적을 때리면 맞은 적 하나당 그 공격의 피해가 5%씩 커진다.", "splash", RuleVisualMarker.None, false, TelKind.None),
                R(20, "저주", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 1.20f, 0f, RuleValueKind.Multiplier, 0, "Curse", "지속 피해에 걸린 적은 모든 공격을 20% 더 아프게 받는다.", "mark", RuleVisualMarker.Curse, true, TelKind.None),
                R(21, "지옥불", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.012f, 0f, RuleValueKind.Flat, 0, "Hellfire", "모든 지속 피해에 적 최대 체력의 1.2%가 초당 추가로 얹힌다.", "dot", RuleVisualMarker.DotAura, true, TelKind.None),
                R(22, "대역병", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.OnEnemyKilled, RuleCondition.None, 0f, RuleEffect.Scripted, 1.40f, 1.30f, RuleValueKind.Multiplier, 5, "Pandemic", "지속 피해의 반경이 40%, 피해가 30% 커지고 지속 피해로 죽은 적은 병을 옮긴다.", "dot", RuleVisualMarker.DotAura, true, TelKind.None),
                R(23, "알뜰상인", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Board, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.70f, 0f, RuleValueKind.Multiplier, 0, "ThriftyMerchant", "타워 판매 시 투자한 골드의 70%를 돌려받는다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(24, "되감기", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Board, RuleTrigger.OnTowerUpgraded, RuleCondition.None, 0f, RuleEffect.Scripted, 0.25f, 0f, RuleValueKind.Flat, 0, "UpgradeRewind", "강화 카드의 깎이는 효과가 25% 확률로 적용되지 않는다.", "growth", RuleVisualMarker.None, false, TelKind.None),
                R(25, "단련", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Board, RuleTrigger.OnTowerUpgraded, RuleCondition.None, 0f, RuleEffect.Scripted, 1.06f, 20f, RuleValueKind.Multiplier, 20, "UpgradeMastery", "타워를 강화할 때마다 그 타워의 피해가 6%씩 영구히 오른다. 최대 20번 쌓인다.", "growth", RuleVisualMarker.None, false, TelKind.None),
                R(26, "동반성장", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Board, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.20f, 0f, RuleValueKind.Multiplier, 0, "MassProduce", "최다 강화 타워보다 강화 횟수가 적은 타워는 강화 비용이 20% 감소한다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(27, "한마음", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Board, RuleTrigger.OnTowerUpgraded, RuleCondition.None, 0f, RuleEffect.Scripted, 1.04f, 6f, RuleValueKind.Multiplier, 6, "OneHeart", "처음 강화하는 타워마다 모든 타워의 공격 속도가 4%씩 오른다. 최대 6번까지 쌓인다.", "growth", RuleVisualMarker.None, false, TelKind.None),
                R(28, "갈림길의 선물", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Board, RuleTrigger.OnTowerUpgraded, RuleCondition.None, 0f, RuleEffect.Scripted, 1f, 0f, RuleValueKind.Flat, 0, "TwinBranch", "갈래를 선택하면 그 타워에 일반 강화 카드 한 장을 추가로 선택해 적용한다.", "growth", RuleVisualMarker.None, false, TelKind.None),
                R(29, "보드초월", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Board, RuleTrigger.OnTowerUpgraded, RuleCondition.None, 0f, RuleEffect.Scripted, 1.013f, 0f, RuleValueKind.Multiplier, 0, "BoardTranscend", "타워를 강화할 때마다 모든 타워의 피해가 1.3%씩 영구히 오르며, 상한이 없다.", "growth", RuleVisualMarker.None, false, TelKind.None),
                R(30, "불씨주사위", RuleTier.Silver, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 6f, RuleValueKind.Flat, 0, "EmberDie", "6이 나온 수만큼 다음 웨이브 동안 타워 공격이 적을 불태운다.", "die", RuleVisualMarker.None, false, TelKind.Status),
                R(31, "연금주사위", RuleTier.Silver, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 0.02f, 1f, RuleValueKind.Multiplier, 0, "GoldPip", "최종 주사위의 1 하나마다 베팅액의 2%를 추가 골드로 받는다.", "die", RuleVisualMarker.None, false, TelKind.Gold),
                R(32, "주사위축복", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 0.02f, 0f, RuleValueKind.Flat, 0, "DiceBless", "굴린 눈이 높을수록 다음 웨이브 동안 모든 타워가 세진다.", "die", RuleVisualMarker.None, false, TelKind.Empower),
                R(33, "폭발주사위", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 0.06f, 6f, RuleValueKind.Flat, 0, "BurstDie", "6이 두 개 이상이면 다음 웨이브 시작 시 번개 폭풍이 몰아친다.", "die", RuleVisualMarker.None, false, TelKind.Burst),
                R(34, "한파", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 1f, 0f, RuleValueKind.Flat, 0, "ColdSnap", "낮은 눈이 많을수록 다음 웨이브 시작 시 적을 얼린다.", "die", RuleVisualMarker.None, false, TelKind.None),
                R(35, "주사위폭풍", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.HandTierIs, 7f, RuleEffect.Scripted, 0.50f, 0.50f, RuleValueKind.Flat, 0, "DiceStorm", "야추를 완성하면 다음 웨이브에 운석우가 쏟아진다.", "die", RuleVisualMarker.None, false, TelKind.Burst),
                R(36, "노다지", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 0.01f, 0f, RuleValueKind.Flat, 0, "Bonanza", "굴린 주사위 눈의 합에 베팅액의 1%를 곱한 골드를 받는다.", "die", RuleVisualMarker.None, false, TelKind.Gold),
                R(37, "잭팟주사위", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.HandTierAtLeast, 3f, RuleEffect.Scripted, 0.30f, 0.50f, RuleValueKind.Multiplier, 0, "JackpotDie", "같은 눈 3개 이상이면 다음 유료 일반 강화 카드의 이득이 커진다.", "die", RuleVisualMarker.None, false, TelKind.Empower),
                R(38, "페어수집", RuleTier.Silver, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.HandTierAtLeast, 1f, RuleEffect.Scripted, 0.02f, 0f, RuleValueKind.Flat, 0, "HandGrade", "맞힌 족보의 등급이 높을수록 보너스 골드를 받는다.", "hand", RuleVisualMarker.None, false, TelKind.Gold),
                R(39, "식스러버", RuleTier.Silver, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 6f, RuleValueKind.Flat, 0, "SixLover", "족보에 들어간 6 하나당 배당이 5%p 오른다.", "hand", RuleVisualMarker.None, false, TelKind.Payout),
                R(40, "풀하우스왕", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.HandTierIs, 4f, RuleEffect.PayoutMultModTier, 1.60f, 4f, RuleValueKind.Multiplier, 0, "", "풀하우스를 맞히면 배당이 +60% 터진다.", "hand", RuleVisualMarker.None, false, TelKind.None),
                R(41, "스트레이트 투자", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnDiceRoll, RuleCondition.HandTierIs, 6f, RuleEffect.Scripted, 0.30f, 0f, RuleValueKind.Multiplier, 0, "StraightReward", "스트레이트를 맞히면 다음 유료 강화 지불액의 30%를 돌려받는다.", "hand", RuleVisualMarker.None, false, TelKind.Empower),
                R(42, "트리플특화", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.HandTierAtLeast, 3f, RuleEffect.Scripted, 0.07f, 0f, RuleValueKind.Flat, 0, "TripleScale", "트리플 이상은 족보가 높을수록 배당이 크게 뛴다.", "hand", RuleVisualMarker.None, false, TelKind.Payout),
                R(43, "포카인드", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.HandTierIs, 5f, RuleEffect.PayoutMultModTier, 1.70f, 5f, RuleValueKind.Multiplier, 0, "", "포카인드를 맞히면 배당이 +70% 오른다.", "hand", RuleVisualMarker.None, false, TelKind.None),
                R(44, "야추광", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.HandTierIs, 7f, RuleEffect.Scripted, 3.00f, 1f, RuleValueKind.Multiplier, 0, "YachtMania", "야추를 맞히면 배당이 +200% 오르고 보스급 골드가 쏟아진다.", "hand", RuleVisualMarker.None, false, TelKind.Payout),
                R(45, "일확천금", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 0.55f, 0f, RuleValueKind.Flat, 0, "JackpotOrBust", "트리플 이하는 한 푼도 못 받는 대신 포카인드 이상이면 배당이 55% 오른다.", "hand", RuleVisualMarker.None, false, TelKind.Payout),
                R(46, "큰손", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 2.00f, 0.10f, RuleValueKind.Multiplier, 0, "Jackpot", "배당을 받을 때 낮은 확률로 두 배가 된다.", "jackpot", RuleVisualMarker.None, false, TelKind.Payout),
                R(47, "결전베팅", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.OnPayout, RuleCondition.WaveIsBoss, 0f, RuleEffect.Scripted, 1.50f, 0f, RuleValueKind.Multiplier, 0, "BossBet", "보스가 오는 웨이브의 도박은 배당이 +50% 오른다.", "jackpot", RuleVisualMarker.None, false, TelKind.Payout),
                R(48, "잭팟사냥", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.OnPayout, RuleCondition.HandTierAtLeast, 5f, RuleEffect.Scripted, 1.35f, 0f, RuleValueKind.Multiplier, 0, "JackpotHunt", "포카인드 이상을 맞히면 배당이 +35% 치솟는다.", "jackpot", RuleVisualMarker.None, false, TelKind.Payout),
                R(49, "판박이", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 1.00f, 0f, RuleValueKind.Flat, 5, "HandEcho", "같은 족보를 연달아 맞히면 배당이 두 배가 된다.", "hand", RuleVisualMarker.ConditionalToast, false, TelKind.None),
                R(50, "복리", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.OnWaveClear, RuleCondition.None, 0f, RuleEffect.InterestRate, 0.05f, 0f, RuleValueKind.Flat, 0, "Interest", "웨이브를 클리어할 때마다 갖고 있는 골드의 5%를 이자로 받는다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(51, "개시잭팟", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 1.50f, 5f, RuleValueKind.Multiplier, 0, "OpeningJackpot", "다섯 웨이브마다 첫 도박은 배당이 +50% 오른다.", "jackpot", RuleVisualMarker.None, false, TelKind.Payout),
                R(52, "돈벼락", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 15.0f, 0.015f, RuleValueKind.Multiplier, 0, "MegaJackpot", "배당을 받을 때 아주 드물게 어마어마한 잭팟이 터진다.", "jackpot", RuleVisualMarker.None, false, TelKind.Payout),
                R(53, "잭팟러시", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 0.50f, 0f, RuleValueKind.Flat, 0, "JackpotRush", "가진 골드 중 크게 걸수록 배당이 더 크게 부풀어 오른다.", "jackpot", RuleVisualMarker.None, false, TelKind.None),
                R(54, "연쇄사냥", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnEnemyKilled, RuleCondition.None, 0f, RuleEffect.Scripted, 0.10f, 2.0f, RuleValueKind.Multiplier, 5, "KillStreak", "적을 연속 처치할수록 받는 골드가 최대 50%까지 커진다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(55, "폭탄세일", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.30f, 0f, RuleValueKind.Multiplier, 0, "FireSale", "강화 없이 웨이브를 넘기면 다음 유료 강화 한 번이 30% 할인된다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(56, "미다스", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 5f, RuleValueKind.Multiplier, 0, "MidasTouch", "타워가 적을 때릴 때 낮은 확률로 골드가 떨어진다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(57, "자산가", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnWaveClear, RuleCondition.None, 0f, RuleEffect.Scripted, 0.02f, 0f, RuleValueKind.Multiplier, 0, "AssetHolder", "웨이브를 클리어하면 현재 보드에 투자한 골드의 2%를 받는다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(58, "황금방패", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.Passive, RuleCondition.None, 0f, RuleEffect.Scripted, 0.25f, 1f, RuleValueKind.Multiplier, 0, "GoldShield", "보드 투자액의 25% 이상을 남기고 전투를 시작하면 첫 기지 피해를 막는다.", "bastion", RuleVisualMarker.ConditionalToast, false, TelKind.None),
                R(59, "소비왕", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnGoldSpent, RuleCondition.None, 0f, RuleEffect.Scripted, 0.50f, 0f, RuleValueKind.Multiplier, 0, "Spender", "준비 중 타워에 투자한 자금 비중에 따라 다음 웨이브 피해가 증가한다.", "growth", RuleVisualMarker.None, false, TelKind.None),
                R(60, "부자몸조심", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.Passive, RuleCondition.None, 0f, RuleEffect.Scripted, 0.40f, 0f, RuleValueKind.Multiplier, 0, "RichGuard", "보드 투자액에 비해 보유 골드가 많을수록 모든 타워의 피해가 증가한다.", "coin", RuleVisualMarker.ConditionalToast, false, TelKind.None),
                R(61, "연금술", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 0.60f, 0f, RuleValueKind.Multiplier, 0, "Alchemy", "도박으로 잃은 원금 비율에 따라 다음 웨이브의 모든 타워가 강해진다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(62, "모험심", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnPayout, RuleCondition.StakeRatioAtLeast, 0.50f, RuleEffect.Scripted, 1.20f, 0.50f, RuleValueKind.Multiplier, 0, "HighRoller", "가진 골드의 절반 이상을 걸면 배당이 20% 오른다.", "risk", RuleVisualMarker.None, false, TelKind.None),
                R(63, "벼랑끝", RuleTier.Gold, RuleDomain.Defense, SynergyTag.Risk, RuleTrigger.Passive, RuleCondition.BaseHpBelow, 0.50f, RuleEffect.TowerDamageMod, 1.30f, 0f, RuleValueKind.Multiplier, 0, "", "베이스 체력이 절반 아래로 떨어지면 모든 타워의 피해가 30% 오른다.", "bastion", RuleVisualMarker.ConditionalToast, false, TelKind.None),
                R(64, "배수진", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 0.20f, 3f, RuleValueKind.Flat, 3, "Martingale", "도박에서 연달아 질수록 다음 배당이 크게 뛴다.", "risk", RuleVisualMarker.None, false, TelKind.Payout),
                R(65, "올인보상", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnPayout, RuleCondition.StakeRatioAtLeast, 1.0f, RuleEffect.Scripted, 2.00f, 0f, RuleValueKind.Multiplier, 0, "AllInReward", "가진 골드를 전부 걸면 배당이 +100% 오른다.", "risk", RuleVisualMarker.None, false, TelKind.None),
                R(66, "파산직전", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnEnemyKilled, RuleCondition.None, 0f, RuleEffect.Scripted, 3.00f, 0.50f, RuleValueKind.Multiplier, 0, "Brink", "도박으로 원금 절반 이상을 잃어 강화할 수 없으면 처치 골드로 재기한다.", "risk", RuleVisualMarker.ConditionalToast, false, TelKind.Gold),
                R(67, "러시안룰렛", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 5.00f, 0.10f, RuleValueKind.Multiplier, 0, "Roulette", "정산할 때 낮은 확률로 배당이 폭발하거나, 그보다 조금 높은 확률로 꽝이 된다.", "risk", RuleVisualMarker.None, false, TelKind.None),
                R(68, "가시밭", RuleTier.Silver, RuleDomain.Defense, SynergyTag.Base, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.50f, 0f, RuleValueKind.Multiplier, 0, "SpikeField", "베이스 앞 가시밭이 지나는 적마다 피해를 주고 느리게 만든다.", "bastion", RuleVisualMarker.None, false, TelKind.None),
                R(69, "무결의증표", RuleTier.Silver, RuleDomain.Defense, SynergyTag.Base, RuleTrigger.OnWaveClear, RuleCondition.None, 0f, RuleEffect.Scripted, 2.00f, 0f, RuleValueKind.Multiplier, 0, "FlawlessSeal", "베이스가 덜 다치고 클리어할수록 더 많은 골드를 받는다.", "coin", RuleVisualMarker.None, false, TelKind.Gold),
                R(70, "도발장벽", RuleTier.Gold, RuleDomain.Defense, SynergyTag.Base, RuleTrigger.Passive, RuleCondition.None, 0f, RuleEffect.Scripted, 1.50f, 0f, RuleValueKind.Multiplier, 0, "TauntWall", "베이스에 다가온 적은 표식이 찍혀 모든 타워에게 더 크게 맞는다.", "mark", RuleVisualMarker.None, false, TelKind.Status),
                R(71, "최후의포효", RuleTier.Gold, RuleDomain.Defense, SynergyTag.Base, RuleTrigger.Passive, RuleCondition.BaseHpBelow, 0.30f, RuleEffect.Scripted, 1f, 0f, RuleValueKind.Flat, 0, "LastRoar", "베이스가 위태로워지면 충격파로 모든 적을 밀어내고 기절시킨다.", "bastion", RuleVisualMarker.None, false, TelKind.None),
                R(72, "불사의핵", RuleTier.Platinum, RuleDomain.Defense, SynergyTag.Base, RuleTrigger.OnWaveClear, RuleCondition.None, 0f, RuleEffect.Scripted, 1.03f, 0.10f, RuleValueKind.Multiplier, 0, "UndyingCore", "베이스가 버틸수록 회복하고 모든 타워가 영구히 강해진다.", "bastion", RuleVisualMarker.None, false, TelKind.Guard),
                // </auto-generated-rule-data>
            };
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
            DraftOpened = null;
            RuleSelected = null;
            RuleActivationChanged = null;
        }
    }
}
