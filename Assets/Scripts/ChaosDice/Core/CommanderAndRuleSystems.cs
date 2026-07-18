using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public sealed class CommanderAbilitySystem : MonoBehaviour
    {
        public const int UltimateChargeMax = 12;
        private const float ChargePerGamble = 1f;
        private const float BetSizePassiveCoeff = 0.0005f;
        private const float BetSizePassiveCap = 0.5f;
        private const float BetSizeUltimateMultiplier = 3f;
        private const int OttugiUltimateRerolls = 5;
        private const int LuckyUltimateRankSteps = 1;
        private const float LuckyPassiveBonus = 0.3f;
        private const float NojangPassiveRefundRate = 0.2f;
        private const float NojangUltimateRefundRate = 1f;
        private const int JanggoUltimateDice = 3;
        private const int JanggoPassiveDice = 1;
        private const int JanggoSetDieCap = 4;
        private const float BeongaeComboStep = 0.04f;
        private const float BeongaeComboCap = 0.12f;
        private const float BeongaeOverdriveBonus = 0.30f;

        private static readonly string[] BranchIds =
        {
            "passive_a", "passive_b", "passive_c",
            "ultimate_a", "ultimate_b", "ultimate_c"
        };

        private CommanderProfile commander;
        private readonly Dictionary<string, int> branchRanks = new Dictionary<string, int>();
        private int pendingPayoutMultiplierUses;
        private float pendingPayoutMultiplier = BetSizeUltimateMultiplier;
        private int pendingRankLadderSteps;
        private int pendingRankLadderUses;
        private bool pendingLossGuard;
        private int pendingFreeRerolls;
        private int pendingDiceCraftDice;
        private float ultimateCharge;
        private int comboStreak;
        private int lossStreak;
        private bool overdriveActive;
        private float overdriveBonus = BeongaeOverdriveBonus;
        private bool ultimatePendingResolution;
        private GameState currentGameState = GameState.CommanderSelect;

        public static event Action Changed;

        public int UltimateCharge => Mathf.FloorToInt(ultimateCharge + 0.0001f);
        public float UltimateChargeValue => ultimateCharge;
        public int UltimateChargeNeeded => UltimateChargeMax;
        public bool IsUltimateReady => ultimateCharge >= UltimateChargeMax;
        public CommanderProfile Commander => commander;
        public int ComboStreak => comboStreak;
        public bool IsOverdriveActive => overdriveActive;
        public bool HasPendingSettlementEffect => pendingPayoutMultiplierUses > 0 || pendingRankLadderUses > 0 || pendingLossGuard || pendingFreeRerolls > 0 || pendingDiceCraftDice > 0 || overdriveActive;

        public void Configure(CommanderProfile profile, MetaProgressionManager meta = null)
        {
            commander = profile;
            ultimateCharge = 0f;
            branchRanks.Clear();
            for (var i = 0; i < BranchIds.Length; i++)
            {
                branchRanks[BranchIds[i]] = profile != null && meta != null
                    ? Mathf.Clamp(meta.GetCommanderBranchRank(profile.Id, BranchIds[i]), 0, 3)
                    : 0;
            }

            comboStreak = 0;
            lossStreak = 0;
            ClearPendingEffects();
            Changed?.Invoke();
        }

        private void OnEnable()
        {
            YahtzeeGambleSystem.OnGambleResolved += HandleGambleResolved;
            GameLoopManager.OnStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            YahtzeeGambleSystem.OnGambleResolved -= HandleGambleResolved;
            GameLoopManager.OnStateChanged -= HandleGameStateChanged;
        }

        public void AddWaveCharge()
        {
            AddGambleCharge();
        }

        public void AddGambleCharge()
        {
            AddCharge(ChargePerGamble);
        }

        public bool ActivateUltimate(EconomySystem economy, YahtzeeGambleSystem gamble)
        {
            if (!CanActivateUltimate(gamble))
            {
                return false;
            }

            var chargeRefund = 0f;

            switch (commander.Archetype)
            {
                case CommanderArchetype.BetSize:
                    pendingPayoutMultiplierUses++;
                    pendingPayoutMultiplier = GetRankedValue("ultimate_a", BetSizeUltimateMultiplier, 3.3f, 3.6f, 4f);
                    chargeRefund = UltimateChargeMax * GetRankedValue("ultimate_b", 0f, 0.15f, 0.25f, 0.35f);
                    break;
                case CommanderArchetype.ExtraRoll:
                    pendingFreeRerolls += Mathf.RoundToInt(GetRankedValue("ultimate_a", OttugiUltimateRerolls, 6f, 7f, 8f));
                    break;
                case CommanderArchetype.Jackpot:
                    pendingRankLadderSteps = Mathf.RoundToInt(GetRankedValue("ultimate_a", LuckyUltimateRankSteps, 2f, 2f, 3f));
                    pendingRankLadderUses += Mathf.RoundToInt(GetRankedValue("ultimate_b", 1f, 2f, 3f, 4f));
                    break;
                case CommanderArchetype.Downside:
                    pendingLossGuard = true;
                    break;
                case CommanderArchetype.DiceCraft:
                    pendingDiceCraftDice += JanggoUltimateDice;
                    pendingFreeRerolls += Mathf.RoundToInt(GetRankedValue("ultimate_a", 0f, 0f, 1f, 2f));
                    break;
                case CommanderArchetype.Combo:
                    overdriveActive = true;
                    overdriveBonus = GetRankedValue("ultimate_a", BeongaeOverdriveBonus, 0.35f, 0.40f, 0.50f);
                    chargeRefund = GetRankedValue("ultimate_b", 0f, 2f, 3f, 4f);
                    break;
            }

            ultimatePendingResolution = true;
            ultimateCharge = Mathf.Clamp(chargeRefund, 0f, UltimateChargeMax);
            Changed?.Invoke();
            return true;
        }

        public bool CanActivateUltimate(YahtzeeGambleSystem gamble)
        {
            return commander != null
                && IsUltimateReady
                && CanActivateForGamble(gamble)
                && (commander.Archetype != CommanderArchetype.Combo || currentGameState == GameState.PrepPhase);
        }

        public int GetPendingFreeRerolls()
        {
            if (commander == null)
            {
                return 0;
            }

            return Mathf.Max(0, pendingFreeRerolls);
        }

        public int ConsumeFreeRerollsForGamble()
        {
            var count = GetPendingFreeRerolls();
            if (count <= 0)
            {
                return 0;
            }

            pendingFreeRerolls = 0;
            Changed?.Invoke();
            return count;
        }

        public int GetDiceCraftBudgetForGamble()
        {
            if (commander == null || commander.Archetype != CommanderArchetype.DiceCraft)
            {
                return 0;
            }

            var passiveDice = GetBranchRank("passive_a") > 0 ? 2 : JanggoPassiveDice;
            return Mathf.Min(JanggoSetDieCap, passiveDice + pendingDiceCraftDice);
        }

        public int ConsumeDiceCraftBudgetForGamble()
        {
            var budget = GetDiceCraftBudgetForGamble();
            if (budget <= 0)
            {
                return 0;
            }

            pendingDiceCraftDice = 0;
            Changed?.Invoke();
            return budget;
        }

        public int GetRecoveryAttemptCount()
        {
            if (commander == null || commander.Archetype != CommanderArchetype.ExtraRoll)
            {
                return 0;
            }

            return Mathf.RoundToInt(GetRankedValue("passive_b", 1f, 2f, 3f, 4f));
        }

        public YahtzeeRank GetRecoveryTriggerRank()
        {
            if (commander == null || commander.Archetype != CommanderArchetype.ExtraRoll)
            {
                return YahtzeeRank.None;
            }

            return (YahtzeeRank)Mathf.RoundToInt(GetRankedValue("passive_c", (float)YahtzeeRank.None, (float)YahtzeeRank.None, (float)YahtzeeRank.OnePair, (float)YahtzeeRank.TwoPair));
        }

        public int GetRecoveryLowFaceThreshold()
        {
            if (commander == null || commander.Archetype != CommanderArchetype.ExtraRoll)
            {
                return 0;
            }

            return Mathf.RoundToInt(GetRankedValue("passive_a", 0f, 1f, 2f, 3f));
        }

        public void ApplyPreSettlementModifiers(GambleResult result)
        {
            if (commander == null || result == null || commander.Archetype != CommanderArchetype.Jackpot || pendingRankLadderUses <= 0)
            {
                return;
            }

            result.Rank = PromoteRank(result.Rank, pendingRankLadderSteps);
            result.Pattern = YahtzeeGambleSystem.GetPatternName(result.Rank);
            result.Multiplier = YahtzeeGambleSystem.GetMultiplier(result.Rank);
            result.Payout = Mathf.RoundToInt(result.Stake * result.Multiplier);
            pendingRankLadderUses--;
            if (pendingRankLadderUses <= 0)
            {
                pendingRankLadderSteps = 0;
            }

            Changed?.Invoke();
        }

        public void ApplySettlementModifiers(GambleResult result)
        {
            if (commander == null || result == null)
            {
                return;
            }

            var changed = ApplyPassive(result);
            switch (commander.Archetype)
            {
                case CommanderArchetype.BetSize when pendingPayoutMultiplierUses > 0:
                    result.Payout = Mathf.RoundToInt(result.Payout * pendingPayoutMultiplier);
                    pendingPayoutMultiplierUses--;
                    changed = true;
                    break;
                case CommanderArchetype.Downside when pendingLossGuard:
                    var wasLoss = result.Payout < result.Stake;
                    ApplyRefund(result, NojangUltimateRefundRate);
                    pendingLossGuard = false;
                    if (wasLoss)
                    {
                        AddCharge(UltimateChargeMax * GetRankedValue("ultimate_b", 0f, 0.50f, 0.65f, 0.80f), false);
                    }
                    else
                    {
                        var profitFloorRate = GetRankedValue("ultimate_a", 0f, 0.10f, 0.20f, 0.30f);
                        if (profitFloorRate > 0f)
                        {
                            result.Payout = Mathf.Max(result.Payout, result.Stake + Mathf.RoundToInt(result.Stake * profitFloorRate));
                        }
                    }
                    changed = true;
                    break;
            }

            UpdateDisplayedMultiplier(result);
            if (changed) Changed?.Invoke();
        }

        public GambleResult PreviewSettlement(int stake, YahtzeeRank rank, RuleDraftSystem rules, IReadOnlyList<int> diceValues = null)
        {
            stake = Mathf.Max(1, stake);
            var previewRank = commander != null
                && commander.Archetype == CommanderArchetype.Jackpot
                && pendingRankLadderUses > 0
                    ? PromoteRank(rank, pendingRankLadderSteps)
                    : rank;
            var result = new GambleResult
            {
                Rank = previewRank,
                Stake = stake,
                Pattern = YahtzeeGambleSystem.GetPatternName(previewRank),
                Multiplier = YahtzeeGambleSystem.GetMultiplier(previewRank),
                Payout = YahtzeeGambleSystem.CalculatePayout(stake, previewRank),
                Dice = CopyDice(diceValues)
            };

            rules?.PreviewGambleSettlement(result);
            if (commander == null)
            {
                UpdateDisplayedMultiplier(result);
                return result;
            }

            ApplyPassive(result);
            if (commander.Archetype == CommanderArchetype.BetSize && pendingPayoutMultiplierUses > 0)
            {
                result.Payout = Mathf.RoundToInt(result.Payout * pendingPayoutMultiplier);
            }
            else if (commander.Archetype == CommanderArchetype.Downside && pendingLossGuard)
            {
                var wasLoss = result.Payout < result.Stake;
                ApplyRefund(result, NojangUltimateRefundRate);
                if (!wasLoss)
                {
                    var profitFloorRate = GetRankedValue("ultimate_a", 0f, 0.10f, 0.20f, 0.30f);
                    result.Payout = Mathf.Max(result.Payout, result.Stake + Mathf.RoundToInt(result.Stake * profitFloorRate));
                }
            }

            UpdateDisplayedMultiplier(result);
            return result;
        }

        private void HandleGambleResolved(YahtzeeRank rank, int stake, int payout, bool isLive)
        {
            if (ultimatePendingResolution && commander != null && commander.Archetype != CommanderArchetype.Combo)
            {
                ultimatePendingResolution = false;
            }

            var bonusCharge = 0f;
            if (commander != null)
            {
                switch (commander.Archetype)
                {
                    case CommanderArchetype.BetSize:
                        bonusCharge = Mathf.Floor(stake / 100f) * GetRankedValue("passive_b", 0f, 0.10f, 0.15f, 0.20f);
                        break;
                    case CommanderArchetype.Jackpot when rank == YahtzeeRank.FourOfAKind || rank == YahtzeeRank.Yahtzee:
                        bonusCharge = GetRankedValue("passive_b", 0f, 2f, 3f, 4f);
                        if (rank == YahtzeeRank.Yahtzee) bonusCharge *= 1.5f;
                        break;
                    case CommanderArchetype.Downside:
                        if (payout < stake)
                        {
                            bonusCharge = Mathf.Floor((stake - payout) / 100f) * GetRankedValue("passive_b", 0f, 0.10f, 0.15f, 0.20f);
                            lossStreak++;
                        }
                        else
                        {
                            lossStreak = 0;
                        }
                        break;
                    case CommanderArchetype.Combo:
                        var comboChargeRank = GetBranchRank("passive_b");
                        var threshold = comboChargeRank >= 3 ? 1 : 2;
                        if (comboChargeRank > 0 && comboStreak >= threshold)
                        {
                            bonusCharge = GetRankedValue("passive_b", 0f, 1f, 2f, 2f);
                        }
                        comboStreak++;
                        break;
                }
            }

            AddCharge(ChargePerGamble + bonusCharge);
        }

        private bool ApplyPassive(GambleResult result)
        {
            switch (commander.Archetype)
            {
                case CommanderArchetype.BetSize when result.Payout > 0:
                    var coeff = GetRankedValue("passive_a", BetSizePassiveCoeff, 0.00065f, 0.0008f, 0.001f);
                    AddPayoutMultiplier(result, Mathf.Min(BetSizePassiveCap, coeff * Mathf.Max(0, result.Stake)));
                    return true;
                case CommanderArchetype.Jackpot when result.Rank == YahtzeeRank.Yahtzee || result.Rank == YahtzeeRank.FourOfAKind:
                    AddPayoutMultiplier(result, GetRankedValue("passive_a", LuckyPassiveBonus, 0.4f, 0.5f, 0.6f));
                    if (result.Rank == YahtzeeRank.Yahtzee)
                    {
                        result.Payout += Mathf.RoundToInt(result.Stake * GetRankedValue("passive_c", 0f, 0.3f, 0.5f, 0.7f));
                    }
                    return true;
                case CommanderArchetype.Downside:
                    var refundRate = GetRankedValue("passive_a", NojangPassiveRefundRate, 0.27f, 0.33f, 0.40f);
                    var streakBonus = lossStreak * GetRankedValue("passive_c", 0f, 0.03f, 0.05f, 0.07f);
                    ApplyRefund(result, Mathf.Min(0.55f, refundRate + streakBonus));
                    return result.Payout < result.Stake;
                case CommanderArchetype.Combo when result.Payout > 0:
                    var step = GetRankedValue("passive_a", BeongaeComboStep, 0.05f, 0.06f, 0.08f);
                    var cap = GetRankedValue("passive_c", BeongaeComboCap, 0.16f, 0.20f, 0.24f);
                    var bonus = overdriveActive ? overdriveBonus : Mathf.Min(cap, step * comboStreak);
                    result.Payout = Mathf.RoundToInt(result.Payout * (1f + bonus));
                    return bonus > 0f;
                default:
                    return false;
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            currentGameState = state;
            if (state == GameState.GameOver && ultimatePendingResolution)
            {
                ultimateCharge = UltimateChargeMax;
                ultimatePendingResolution = false;
                ClearPendingEffects();
                Changed?.Invoke();
                return;
            }

            if (state != GameState.WaveCombat)
            {
                return;
            }

            if (commander != null && commander.Archetype == CommanderArchetype.Combo)
            {
                ultimatePendingResolution = false;
            }

            if (comboStreak != 0 || overdriveActive)
            {
                comboStreak = 0;
                overdriveActive = false;
                overdriveBonus = BeongaeOverdriveBonus;
                Changed?.Invoke();
            }
        }

        private void AddCharge(float amount, bool notify = true)
        {
            if (commander == null || amount <= 0f)
            {
                return;
            }

            ultimateCharge = Mathf.Min(UltimateChargeMax, ultimateCharge + amount);
            if (notify) Changed?.Invoke();
        }

        private int GetBranchRank(string branchId)
        {
            return branchRanks.TryGetValue(branchId, out var rank) ? Mathf.Clamp(rank, 0, 3) : 0;
        }

        private float GetRankedValue(string branchId, float baseValue, float rank1, float rank2, float rank3)
        {
            switch (GetBranchRank(branchId))
            {
                case 1: return rank1;
                case 2: return rank2;
                case 3: return rank3;
                default: return baseValue;
            }
        }

        private static bool CanActivateForGamble(YahtzeeGambleSystem gamble)
        {
            return gamble == null || (gamble.State != GambleState.Rolling && gamble.State != GambleState.Resolving && gamble.State != GambleState.Payout);
        }

        private static void AddPayoutMultiplier(GambleResult result, float bonus)
        {
            if (bonus <= 0f) return;
            result.Payout += Mathf.RoundToInt(result.Stake * bonus);
        }

        private static void UpdateDisplayedMultiplier(GambleResult result)
        {
            result.Payout = Mathf.Max(0, result.Payout);
            result.Multiplier = result.Stake > 0 ? result.Payout / (float)result.Stake : 0f;
        }

        private static int[] CopyDice(IReadOnlyList<int> diceValues)
        {
            if (diceValues == null)
            {
                return null;
            }

            var copy = new int[diceValues.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = diceValues[i];
            }

            return copy;
        }

        private static YahtzeeRank PromoteRank(YahtzeeRank rank, int steps)
        {
            var promoted = Mathf.Clamp((int)rank + Mathf.Max(0, steps), (int)YahtzeeRank.None, (int)YahtzeeRank.Yahtzee);
            return (YahtzeeRank)promoted;
        }

        private static void ApplyRefund(GambleResult result, float refundRate)
        {
            var loss = result.Stake - result.Payout;
            if (loss <= 0)
            {
                return;
            }

            result.Refund = Mathf.Max(result.Refund, Mathf.RoundToInt(loss * Mathf.Clamp01(refundRate)));
        }

        private void ClearPendingEffects()
        {
            pendingPayoutMultiplierUses = 0;
            pendingPayoutMultiplier = BetSizeUltimateMultiplier;
            pendingRankLadderSteps = 0;
            pendingRankLadderUses = 0;
            pendingLossGuard = false;
            pendingFreeRerolls = 0;
            pendingDiceCraftDice = 0;
            overdriveActive = false;
            overdriveBonus = BeongaeOverdriveBonus;
            ultimatePendingResolution = false;
        }
    }

    public enum RuleTier { Silver, Gold, Platinum }
    public enum RuleDomain { Tower, Yacht, Gold, Defense }
    public enum SynergyTag { Alley, Sniper, Witch, Merge, Dice, Hand, Payout, Economy, Risk, Base }
    public enum RuleTrigger { Always, Passive, OnTowerAttack, OnEnemyKilled, OnTowerRoll, OnMerge, OnWaveStart, OnWaveClear, OnDiceRoll, OnReroll, OnPayout, OnBet, OnBaseHit }
    public enum RuleCondition { None, EnemyHpBelow, HandTierAtLeast, HandTierIs, DiceFaceCount, WaveIndexAtLeast, WaveIsBoss, GoldAtLeast, GoldBelow, BaseHpBelow, BaseHpAbove, StakeRatioAtLeast }
    public enum RuleEffect { Scripted, TowerDamageMod, TowerAttackSpeedMod, TowerRangeMod, TowerAreaMod, TowerCritChanceMod, TowerCritMultMod, BonusDamagePerHit, TowerPctCurrentHp, DoubleAttackChance, Execute, SellRefundMod, RollCostMod, ExtraRerollPrep, FaceWeightMod, HandTierBonus, PayoutMultModTier, PayoutMultMod, KillRewardMod, ClearBonusMod, BetRefundOnLoss, InterestRate, BaseMaxHpMod, BaseRepairPct, LeakDamageReduceMod }
    public enum RuleValueKind { Multiplier, Flat }
    public enum RuleVisualMarker { None, DotAura, Curse, AreaRing, ConditionalToast }

    [Serializable]
    public sealed class RuleDefinition
    {
        public int RuleId;
        public string RuleName;
        public RuleTier Tier;
        public RuleDomain Domain;
        public SynergyTag SynergyTag;
        public RuleTrigger Trigger;
        public RuleCondition Condition;
        public float ConditionParam;
        public RuleEffect Effect;
        public float EffectValue;
        public float EffectParam;
        public RuleValueKind ValueKind;
        public int MaxStacks;
        public string BehaviorKey;
        public string Description;
        public bool HasBoardMarker;
        public RuleVisualMarker VisualMarker;

        public bool IsScripted => !string.IsNullOrEmpty(BehaviorKey) || Effect == RuleEffect.Scripted;
    }

    public sealed class RuleDraftSystem : MonoBehaviour
    {
        private const float ShareSilver = 0.40f;
        private const float ShareGold = 0.35f;
        private const float SharePlatinum = 0.25f;
        private const int CardCount = 3;
        private const int InterestCap = 200;

        private readonly List<RuleDefinition> activeRules = new List<RuleDefinition>();
        private readonly RuleDefinition[] currentChoices = new RuleDefinition[CardCount];
        private readonly bool[] refreshUsed = new bool[CardCount];
        private RuleDefinition[] allRules;
        private RuleTier currentDraftTier;
        private int gambleCount;
        private int winStreak;
        private bool panelOpen;
        private readonly Dictionary<int, bool> activationStates = new Dictionary<int, bool>();

        public static event Action Changed;
        public static event Action<RuleTier> DraftOpened;
        public static event Action<RuleDefinition> RuleSelected;
        public static event Action<RuleDefinition, bool> RuleActivationChanged;

        public IReadOnlyList<RuleDefinition> ActiveRules => activeRules;
        public bool IsPanelOpen => panelOpen;
        public float TowerDamageMultiplier { get; private set; } = 1f;
        public float TowerAttackIntervalMultiplier { get; private set; } = 1f;
        public float TowerRangeMultiplier { get; private set; } = 1f;
        public float TowerAreaMultiplier { get; private set; } = 1f;
        public float TowerBonusDamagePerHit { get; private set; }
        public float TowerCurrentHpDamageRate { get; private set; }
        public float TowerCritChanceAdd { get; private set; }
        public float TowerCritMultiplierAdd { get; private set; }
        public float TowerDoubleAttackChance { get; private set; }
        public float ExecuteHpRatio { get; private set; }
        public float KillRewardMultiplier { get; private set; } = 1f;
        public float ClearRewardMultiplier { get; private set; } = 1f;
        public float TowerRollCostMultiplier { get; private set; } = 1f;
        public int PrepRerollBonus { get; private set; }
        public float PayoutMultiplier { get; private set; } = 1f;
        public float PayoutBonusFlat { get; private set; }
        public float[] PayoutMultiplierByRank { get; } = new float[8];
        public float[] PayoutBonusByRank { get; } = new float[8];
        public float BetRefundOnLoss { get; private set; }
        public float BaseMaxHpMultiplier { get; private set; } = 1f;
        public float BaseRepairPercentOnWaveClear { get; private set; }
        public float LeakDamageMultiplier { get; private set; } = 1f;
        public string LastRuleName { get; private set; } = "No rule";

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

        public void OpenDraft(int milestoneIndex)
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
            Changed?.Invoke();
        }

        public bool RefreshChoice(int index)
        {
            EnsureDraftOpen();
            if (index < 0 || index >= currentChoices.Length || refreshUsed[index] || currentChoices[index] == null)
            {
                return false;
            }

            var replacement = DrawSameTierRule(index, currentDraftTier);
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
            LastRuleName = rule.RuleName;
            panelOpen = false;
            currentDraftTier = RuleTier.Silver;
            for (var i = 0; i < currentChoices.Length; i++)
            {
                currentChoices[i] = null;
                refreshUsed[i] = false;
            }

            RecalculateModifiers();
            RuleSelected?.Invoke(rule);
            Changed?.Invoke();
            return true;
        }

        public int GetTowerRollCost(int baseCost)
        {
            return Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(1, baseCost) * TowerRollCostMultiplier));
        }

        public int GetKillReward(int baseReward, int currentGold)
        {
            var multiplier = KillRewardMultiplier;
            if (HasRule(66) && currentGold <= 100)
            {
                multiplier *= 3f;
            }

            return Mathf.Max(0, Mathf.RoundToInt(baseReward * multiplier));
        }

        public int GetClearReward(int baseReward)
        {
            return Mathf.Max(0, Mathf.RoundToInt(baseReward * ClearRewardMultiplier));
        }

        public int GetWaveClearInterest(int currentGold)
        {
            var interestRate = SumEffect(RuleEffect.InterestRate, RuleTrigger.OnWaveClear);
            if (interestRate <= 0f)
            {
                return 0;
            }

            return Mathf.Min(InterestCap, Mathf.Max(0, Mathf.RoundToInt(currentGold * interestRate)));
        }

        public int GetLeakDamage(int baseDamage)
        {
            return Mathf.Max(1, Mathf.RoundToInt(baseDamage * LeakDamageMultiplier));
        }

        public void ApplyGambleSettlement(GambleResult result)
        {
            ApplyGambleSettlementInternal(result, true);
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

            var settlementCount = gambleCount + 1;
            if (commitState)
            {
                gambleCount = settlementCount;
            }

            var rankIndex = Mathf.Clamp((int)result.Rank, 0, PayoutMultiplierByRank.Length - 1);
            var multiplier = PayoutMultiplier * PayoutMultiplierByRank[rankIndex];
            var bonus = PayoutBonusFlat + PayoutBonusByRank[rankIndex];

            if (HasRule(39) && result.Dice != null)
            {
                for (var i = 0; i < result.Dice.Length; i++)
                {
                    if (result.Dice[i] == 6)
                    {
                        bonus += 0.05f;
                    }
                }
            }

            if (HasRule(44) && result.Rank == YahtzeeRank.Yahtzee)
            {
                multiplier *= 3f;
            }

            if (HasRule(49))
            {
                var settlementWinStreak = winStreak;
                if (result.Profit > 0)
                {
                    settlementWinStreak = Mathf.Min(5, settlementWinStreak + 1);
                    bonus += 0.10f * settlementWinStreak;
                }
                else
                {
                    settlementWinStreak = 0;
                }

                if (commitState)
                {
                    winStreak = settlementWinStreak;
                    SetScriptedActivation(49, winStreak > 0);
                }
            }

            if (HasRule(67))
            {
                multiplier += 0.02f * settlementCount;
            }

            if (multiplier > 0f || bonus > 0f)
            {
                var payoutMultiplier = Mathf.Max(0f, multiplier + bonus);
                result.Payout = Mathf.RoundToInt(result.Payout * payoutMultiplier);
                result.Multiplier = result.Stake > 0 ? result.Payout / (float)result.Stake : 0f;
            }

            if (BetRefundOnLoss > 0f && result.Payout < result.Stake)
            {
                result.Refund = Mathf.Max(result.Refund, Mathf.RoundToInt((result.Stake - result.Payout) * BetRefundOnLoss));
            }
        }

        public void ResetRun()
        {
            activeRules.Clear();
            allRules = null;
            panelOpen = false;
            currentDraftTier = RuleTier.Silver;
            gambleCount = 0;
            winStreak = 0;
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

        public void RefreshActivationFeedback(int gold, int baseHp, int maxBaseHp, bool announceInitial)
        {
            for (var i = 0; i < activeRules.Count; i++)
            {
                var rule = activeRules[i];
                if (rule == null || !IsConditionalToastRule(rule))
                {
                    continue;
                }

                var active = EvaluateCondition(rule, gold, baseHp, maxBaseHp);
                bool previous;
                if (!activationStates.TryGetValue(rule.RuleId, out previous))
                {
                    activationStates[rule.RuleId] = active;
                    if (announceInitial && active)
                    {
                        RuleActivationChanged?.Invoke(rule, true);
                    }

                    continue;
                }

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

        private RuleDefinition DrawSameTierRule(int slotIndex, RuleTier tier)
        {
            var pool = BuildEligiblePool(slotIndex, tier);
            return pool.Count > 0 ? pool[UnityEngine.Random.Range(0, pool.Count)] : null;
        }

        private List<RuleDefinition> BuildEligiblePool(int slotIndex, RuleTier? requiredTier)
        {
            var pool = new List<RuleDefinition>();
            var rules = AllRules;
            for (var i = 0; i < rules.Length; i++)
            {
                var rule = rules[i];
                if (rule == null || IsActive(rule.RuleId) || requiredTier.HasValue && rule.Tier != requiredTier.Value)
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
            for (var i = 0; i < activeRules.Count; i++)
            {
                if (activeRules[i].RuleId == ruleId)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasRule(int ruleId)
        {
            return IsActive(ruleId);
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
                && (rule.VisualMarker == RuleVisualMarker.ConditionalToast
                    || rule.Condition == RuleCondition.GoldAtLeast
                    || rule.Condition == RuleCondition.GoldBelow
                    || rule.Condition == RuleCondition.BaseHpBelow
                    || rule.Condition == RuleCondition.BaseHpAbove
                    || rule.RuleId == 49);
        }

        private static bool EvaluateCondition(RuleDefinition rule, int gold, int baseHp, int maxBaseHp)
        {
            if (rule == null)
            {
                return false;
            }

            var hpRatio = maxBaseHp > 0 ? baseHp / (float)maxBaseHp : 0f;
            switch (rule.Condition)
            {
                case RuleCondition.GoldAtLeast:
                    return gold >= Mathf.RoundToInt(rule.ConditionParam);
                case RuleCondition.GoldBelow:
                    return gold <= Mathf.RoundToInt(rule.ConditionParam);
                case RuleCondition.BaseHpBelow:
                    return hpRatio <= Mathf.Clamp01(rule.ConditionParam);
                case RuleCondition.BaseHpAbove:
                    return hpRatio >= Mathf.Clamp01(rule.ConditionParam);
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

        private void RecalculateModifiers()
        {
            TowerDamageMultiplier = 1f;
            TowerAttackIntervalMultiplier = 1f;
            TowerRangeMultiplier = 1f;
            TowerAreaMultiplier = 1f;
            TowerBonusDamagePerHit = 0f;
            TowerCurrentHpDamageRate = 0f;
            TowerCritChanceAdd = 0f;
            TowerCritMultiplierAdd = 0f;
            TowerDoubleAttackChance = 0f;
            ExecuteHpRatio = 0f;
            KillRewardMultiplier = 1f;
            ClearRewardMultiplier = 1f;
            TowerRollCostMultiplier = 1f;
            PrepRerollBonus = 0;
            PayoutMultiplier = 1f;
            PayoutBonusFlat = 0f;
            BetRefundOnLoss = 0f;
            BaseMaxHpMultiplier = 1f;
            BaseRepairPercentOnWaveClear = 0f;
            LeakDamageMultiplier = 1f;
            for (var i = 0; i < PayoutMultiplierByRank.Length; i++)
            {
                PayoutMultiplierByRank[i] = 1f;
                PayoutBonusByRank[i] = 0f;
            }

            for (var i = 0; i < activeRules.Count; i++)
            {
                ApplyRuleToModifiers(activeRules[i]);
            }
        }

        private void ApplyRuleToModifiers(RuleDefinition rule)
        {
            switch (rule.Effect)
            {
                case RuleEffect.TowerDamageMod:
                    TowerDamageMultiplier *= rule.EffectValue;
                    break;
                case RuleEffect.TowerAttackSpeedMod:
                    TowerAttackIntervalMultiplier *= rule.EffectValue;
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
                    PayoutMultiplierByRank[rank] *= rule.EffectValue;
                    break;
                case RuleEffect.PayoutMultMod:
                    PayoutMultiplier *= rule.EffectValue;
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

            ApplyScriptedApproximation(rule);
        }

        private void ApplyScriptedApproximation(RuleDefinition rule)
        {
            switch (rule.BehaviorKey)
            {
                case "HeavyShot":
                    TowerDamageMultiplier *= 1.20f;
                    TowerAttackIntervalMultiplier *= 1.10f;
                    break;
                case "FocusFire":
                    TowerDamageMultiplier *= 1.80f;
                    TowerAttackIntervalMultiplier *= 1.40f;
                    break;
                case "DotAmp":
                    TowerDamageMultiplier *= 1.10f;
                    break;
                case "RerollMaster":
                    PrepRerollBonus += 1;
                    break;
                case "GoldenAge":
                    KillRewardMultiplier *= 1.60f;
                    ClearRewardMultiplier *= 1.50f;
                    break;
                case "Fortress":
                    BaseMaxHpMultiplier *= 1.50f;
                    BaseRepairPercentOnWaveClear += 0.10f;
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

        private static RuleDefinition R(int id, string name, RuleTier tier, RuleDomain domain, SynergyTag tag, RuleTrigger trigger, RuleCondition condition, float conditionParam, RuleEffect effect, float value, float param, RuleValueKind valueKind, int maxStacks, string behavior, string description)
        {
            var marker = InferVisualMarker(id, effect, condition, behavior);
            return new RuleDefinition
            {
                RuleId = id,
                RuleName = name,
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
                Description = description,
                VisualMarker = marker,
                HasBoardMarker = IsBoardMarkerVisual(marker)
            };
        }

        private static RuleDefinition[] CreateDefaultRules()
        {
            return new[]
            {
                R(1, "송곳발톱", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Alley, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.BonusDamagePerHit, 6f, 0f, RuleValueKind.Flat, 0, "", "공격할 때마다\n추가 피해 +6"),
                R(2, "사냥본능", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Alley, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.TowerCritChanceMod, 0.10f, 0f, RuleValueKind.Flat, 0, "", "모든 타워의\n치명타 확률 +10%"),
                R(3, "연타", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Alley, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.02f, 15f, RuleValueKind.Multiplier, 15, "ComboRamp", "연속 공격할수록\n피해가 누적 증가\n최대 15스택"),
                R(4, "약점포착", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Alley, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.TowerPctCurrentHp, 0.025f, 0f, RuleValueKind.Flat, 0, "", "공격 시 적 현재 HP의\n2.5%를 추가 피해로 가함"),
                R(5, "쌍격", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Alley, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.DoubleAttackChance, 0.25f, 0f, RuleValueKind.Flat, 0, "", "공격 시 25% 확률로\n추가 공격 1회 발생"),
                R(6, "처형타", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Alley, RuleTrigger.OnTowerAttack, RuleCondition.EnemyHpBelow, 0.12f, RuleEffect.Execute, 1f, 0f, RuleValueKind.Flat, 0, "", "HP 12% 이하 적을\n공격하면 즉시 처형"),
                R(7, "광란", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Alley, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 1.30f, 1f, RuleValueKind.Multiplier, 0, "Frenzy", "치명타 발생 후\n잠시 공격 속도 상승"),
                R(8, "망원조준", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Sniper, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.TowerRangeMod, 1.15f, 0f, RuleValueKind.Multiplier, 0, "", "모든 타워의\n사거리 +15%"),
                R(9, "강타", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Sniper, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 1.20f, 0.90f, RuleValueKind.Multiplier, 0, "HeavyShot", "피해량 +20%\n대신 공격 속도 감소"),
                R(10, "정밀사격", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Sniper, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.TowerCritMultMod, 0.5f, 0f, RuleValueKind.Flat, 0, "", "모든 타워의\n치명타 배율 +0.5"),
                R(11, "관통의지", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Sniper, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.12f, 0f, RuleValueKind.Flat, 0, "PierceRamp", "관통 공격 적중 시\n관통 피해 +12%"),
                R(12, "저격안", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Sniper, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.40f, 0f, RuleValueKind.Flat, 0, "Snipe", "멀리 있는 적에게\n피해 +40%"),
                R(13, "관통탄", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Sniper, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.50f, 0f, RuleValueKind.Flat, 0, "PiercePlus", "관통 공격 강화\n관통 피해 +50%"),
                R(14, "일점집중", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Sniper, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 1.80f, 0.60f, RuleValueKind.Multiplier, 0, "FocusFire", "피해량 +80%\n대신 공격이 느려짐"),
                R(15, "불씨", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Witch, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 3f, RuleValueKind.Multiplier, 0, "Ember", "공격 시 3초 동안\n도트 피해를 부여"),
                R(16, "넓은반경", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Witch, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.TowerAreaMod, 1.20f, 0f, RuleValueKind.Multiplier, 0, "", "광역 공격의\n효과 반경 +20%"),
                R(17, "맹독", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Witch, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 1.40f, 0f, RuleValueKind.Multiplier, 0, "DotAmp", "도트 피해 강화\n지속 피해 위력 증가"),
                R(18, "확산", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Witch, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 0f, RuleValueKind.Flat, 0, "Spread", "단일 공격 타워도\n주변 적에게 확산 피해"),
                R(19, "다수성", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Witch, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 0f, RuleValueKind.Flat, 0, "Multikill", "여러 적을 맞힐수록\n추가 피해 +5%"),
                R(20, "저주", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Witch, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 1.20f, 0f, RuleValueKind.Multiplier, 0, "Curse", "도트에 걸린 적이\n받는 피해 +20%"),
                R(21, "지옥불", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Witch, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.012f, 0f, RuleValueKind.Flat, 0, "Hellfire", "도트 피해가 적 최대 HP의\n1.2%를 추가로 태움"),
                R(22, "대역병", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Witch, RuleTrigger.OnEnemyKilled, RuleCondition.None, 0f, RuleEffect.Scripted, 1.40f, 1.30f, RuleValueKind.Multiplier, 0, "Pandemic", "도트 적 처치 시\n주변으로 도트 전염"),
                R(23, "알뜰상인", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Merge, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.SellRefundMod, 0.50f, 0f, RuleValueKind.Flat, 0, "", "타워 판매 시\n환급률 +50%"),
                R(24, "행운의손", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Merge, RuleTrigger.OnTowerRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 0.10f, 0f, RuleValueKind.Flat, 0, "LuckyHand", "타워 뽑기 시\nLv2 등장 확률 +10%"),
                R(25, "머지달인", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Merge, RuleTrigger.OnMerge, RuleCondition.None, 0f, RuleEffect.Scripted, 1.05f, 30f, RuleValueKind.Multiplier, 30, "MergeMastery", "머지할 때마다\n결과 타워 피해 +5%\n최대 30스택"),
                R(26, "양산형", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Merge, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.RollCostMod, 0.80f, 0f, RuleValueKind.Multiplier, 0, "", "타워 뽑기 비용\n20% 감소"),
                R(27, "복제묘", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Merge, RuleTrigger.OnMerge, RuleCondition.None, 0f, RuleEffect.Scripted, 0.25f, 0f, RuleValueKind.Flat, 0, "CloneCat", "머지 시 25% 확률로\n재료 타워 1개 보존"),
                R(28, "황금손", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Merge, RuleTrigger.OnTowerRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 0.30f, 0f, RuleValueKind.Flat, 0, "GoldenHand", "타워 뽑기 시 30% 확률로\n상위 레벨 등장"),
                R(29, "보드초월", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Merge, RuleTrigger.OnMerge, RuleCondition.None, 0f, RuleEffect.Scripted, 1.02f, 0f, RuleValueKind.Multiplier, 0, "BoardTranscend", "머지할 때마다\n모든 타워 피해 +2%"),
                R(30, "납주사위", RuleTier.Silver, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.ExtraRerollPrep, 1f, 0f, RuleValueKind.Flat, 0, "", "준비 도박에서\n무료 리롤 +1"),
                R(31, "행운의눈", RuleTier.Silver, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.FaceWeightMod, 0.10f, 6f, RuleValueKind.Flat, 0, "", "주사위 6 눈이\n나올 확률 +10%"),
                R(32, "빠른손", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnReroll, RuleCondition.None, 0f, RuleEffect.Scripted, 2f, 0f, RuleValueKind.Flat, 0, "RerollAdvantage", "리롤한 주사위를 두 번 굴려\n더 좋은 쪽을 선택"),
                R(33, "주사위세공", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnReroll, RuleCondition.None, 0f, RuleEffect.Scripted, 1f, 2f, RuleValueKind.Flat, 0, "DiceCraft", "리롤할 때 낮은 눈을\n최대 2개 자동 개조"),
                R(34, "한번더", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.ExtraRerollPrep, 2f, 0f, RuleValueKind.Flat, 0, "", "준비 도박에서\n무료 리롤 +2"),
                R(35, "운명개조", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 1f, 0f, RuleValueKind.Flat, 0, "FateForge", "굴림 후 주사위 1개를\n원하는 눈으로 지정"),
                R(36, "여섯주사위", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 6f, 5f, RuleValueKind.Flat, 0, "SixthDie", "주사위 6개를 굴리고\n가장 좋은 5개를 사용"),
                R(37, "리롤마스터", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnReroll, RuleCondition.None, 0f, RuleEffect.Scripted, 1f, 0f, RuleValueKind.Flat, 0, "RerollMaster", "리롤로 족보가 나빠지면 롤백\n무료 리롤도 +1"),
                R(38, "페어수집", RuleTier.Silver, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.HandTierAtLeast, 1f, RuleEffect.HandTierBonus, 0.10f, 0f, RuleValueKind.Flat, 0, "", "원페어 이상이면\n배당 보너스 +10%"),
                R(39, "식스러버", RuleTier.Silver, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 6f, RuleValueKind.Flat, 0, "SixLover", "정산 시 6 눈 1개마다\n배당 보너스 +5%"),
                R(40, "풀하우스왕", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.HandTierIs, 4f, RuleEffect.PayoutMultModTier, 1.50f, 4f, RuleValueKind.Multiplier, 0, "", "풀하우스 족보의\n배당 1.5배"),
                R(41, "스트보상", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnDiceRoll, RuleCondition.HandTierIs, 6f, RuleEffect.Scripted, 1f, 6f, RuleValueKind.Flat, 0, "StraightReward", "스트레이트가 나오면\n추가 보상 획득"),
                R(42, "트리플특화", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.HandTierAtLeast, 3f, RuleEffect.HandTierBonus, 0.30f, 0f, RuleValueKind.Flat, 0, "", "트리플 이상이면\n배당 보너스 +30%"),
                R(43, "포카인드", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.HandTierIs, 5f, RuleEffect.PayoutMultModTier, 2f, 5f, RuleValueKind.Multiplier, 0, "", "포카드 족보의\n배당 2배"),
                R(44, "야추광", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.HandTierIs, 7f, RuleEffect.Scripted, 3f, 0f, RuleValueKind.Multiplier, 0, "YachtMania", "야추가 나오면\n최종 배당 3배"),
                R(45, "완벽한손", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 1f, 0f, RuleValueKind.Flat, 0, "PerfectHand", "굴림 결과의 족보를\n1단계 상승"),
                R(46, "큰손", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.PayoutMultMod, 1.10f, 0f, RuleValueKind.Multiplier, 0, "", "모든 도박 정산의\n배당 +10%"),
                R(47, "베팅상한", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 1.50f, 0f, RuleValueKind.Multiplier, 0, "BetCap", "최대 베팅 가능 금액\n50% 증가"),
                R(48, "잭팟사냥", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.PayoutMultMod, 1.25f, 0f, RuleValueKind.Multiplier, 0, "", "모든 도박 정산의\n배당 +25%"),
                R(49, "연승보너스", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 0.10f, 5f, RuleValueKind.Flat, 5, "WinStreak", "이익 정산이 이어질수록\n배당 +10%, 최대 5스택"),
                R(50, "복리", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnWaveClear, RuleCondition.None, 0f, RuleEffect.InterestRate, 0.05f, 0f, RuleValueKind.Flat, 0, "Interest", "웨이브 클리어 시\n보유 골드의 5% 이자"),
                R(51, "더블다운", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 2f, 0f, RuleValueKind.Multiplier, 0, "DoubleDown", "도박 정산 후\n올인 도전 기회 발생"),
                R(52, "황금주사위", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.PayoutMultMod, 2f, 0f, RuleValueKind.Multiplier, 0, "", "모든 도박 정산의\n배당 2배"),
                R(53, "잭팟러시", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Payout, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 0.50f, 0f, RuleValueKind.Flat, 0, "JackpotRush", "큰 베팅일수록\n추가 배당이 크게 증가"),
                R(54, "짠손", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.RollCostMod, 0.85f, 0f, RuleValueKind.Multiplier, 0, "", "타워 뽑기 비용\n15% 감소"),
                R(55, "사냥보상", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnEnemyKilled, RuleCondition.None, 0f, RuleEffect.KillRewardMod, 1.15f, 0f, RuleValueKind.Multiplier, 0, "", "적 처치 보상\n15% 증가"),
                R(56, "풍요", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnEnemyKilled, RuleCondition.None, 0f, RuleEffect.KillRewardMod, 1.30f, 0f, RuleValueKind.Multiplier, 0, "", "적 처치 보상\n30% 증가"),
                R(57, "클리어보너스", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnWaveClear, RuleCondition.None, 0f, RuleEffect.ClearBonusMod, 1.50f, 0f, RuleValueKind.Multiplier, 0, "", "웨이브 클리어 보상\n50% 증가"),
                R(58, "자린고비", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.RollCostMod, 0.70f, 0f, RuleValueKind.Multiplier, 0, "", "타워 뽑기 비용\n30% 감소"),
                R(59, "황금시대", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnEnemyKilled, RuleCondition.None, 0f, RuleEffect.Scripted, 1.60f, 1.50f, RuleValueKind.Multiplier, 0, "GoldenAge", "처치 보상 +60%\n클리어 보상 +50%"),
                R(60, "부자몸조심", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.Passive, RuleCondition.GoldAtLeast, 1000f, RuleEffect.Scripted, 0.03f, 1000f, RuleValueKind.Flat, 0, "RichGuard", "골드 1000 이상이면\n골드가 화력으로 전환"),
                R(61, "시작자본", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnWaveStart, RuleCondition.WaveIndexAtLeast, 1f, RuleEffect.Scripted, 3f, 2f, RuleValueKind.Multiplier, 0, "SeedCapital", "웨이브 시작 시\n자금과 타워를 추가 획득"),
                R(62, "모험심", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnPayout, RuleCondition.StakeRatioAtLeast, 0.50f, RuleEffect.Scripted, 1.20f, 0.50f, RuleValueKind.Multiplier, 0, "HighRoller", "보유 골드의 50% 이상 베팅 시\n정산 보상 +20%"),
                R(63, "벼랑끝", RuleTier.Gold, RuleDomain.Defense, SynergyTag.Base, RuleTrigger.Passive, RuleCondition.BaseHpBelow, 0.50f, RuleEffect.TowerDamageMod, 1.30f, 0f, RuleValueKind.Multiplier, 0, "", "기지 HP 50% 이하일 때\n타워 피해 +30%"),
                R(64, "손실보전", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.BetRefundOnLoss, 0.30f, 0f, RuleValueKind.Flat, 0, "", "도박 손실 발생 시\n손실액의 30% 환급"),
                R(65, "올인보상", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnPayout, RuleCondition.StakeRatioAtLeast, 1f, RuleEffect.Scripted, 2f, 0f, RuleValueKind.Multiplier, 0, "AllInReward", "전액 베팅 정산 시\n보상 2배"),
                R(66, "파산직전", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnEnemyKilled, RuleCondition.GoldBelow, 100f, RuleEffect.Scripted, 3f, 100f, RuleValueKind.Multiplier, 0, "Brink", "골드 100 이하일 때\n처치 보상 3배"),
                R(67, "도박중독", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 0.02f, 0f, RuleValueKind.Multiplier, 0, "Addict", "도박 정산할 때마다\n이후 배당 +2% 누적"),
                R(68, "튼튼한벽", RuleTier.Silver, RuleDomain.Defense, SynergyTag.Base, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.BaseMaxHpMod, 1.20f, 0f, RuleValueKind.Multiplier, 0, "", "기지 최대 HP\n20% 증가"),
                R(69, "응급수리", RuleTier.Silver, RuleDomain.Defense, SynergyTag.Base, RuleTrigger.OnWaveClear, RuleCondition.None, 0f, RuleEffect.BaseRepairPct, 0.05f, 0f, RuleValueKind.Flat, 0, "", "웨이브 클리어 시\n기지 HP 5% 회복"),
                R(70, "방벽", RuleTier.Gold, RuleDomain.Defense, SynergyTag.Base, RuleTrigger.OnBaseHit, RuleCondition.None, 0f, RuleEffect.LeakDamageReduceMod, 0.75f, 0f, RuleValueKind.Multiplier, 0, "", "기지 피해를 받을 때\n누수 피해 25% 감소"),
                R(71, "자동포탑", RuleTier.Gold, RuleDomain.Defense, SynergyTag.Base, RuleTrigger.OnBaseHit, RuleCondition.None, 0f, RuleEffect.Scripted, 1f, 0f, RuleValueKind.Flat, 0, "BaseTurret", "기지가 피해를 받으면\n자동 반격 발생"),
                R(72, "불사요새", RuleTier.Platinum, RuleDomain.Defense, SynergyTag.Base, RuleTrigger.OnWaveClear, RuleCondition.None, 0f, RuleEffect.Scripted, 1.50f, 0.10f, RuleValueKind.Multiplier, 0, "Fortress", "기지 최대 HP +50%\n클리어 시 HP 10% 회복")
            };
        }
    }
}
