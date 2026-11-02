using BigInteger = System.Numerics.BigInteger;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public sealed class CommanderAbilitySystem : MonoBehaviour
    {
        // 커맨더 GDD #7 F2. 궁극 게이지 만충 칸수 = 도박 정산 횟수.
        // ⚠️ 2026-07-25 12→8. 근거: 준비단계 원금 부족으로 12는 런당 1회밖에 못 터진다
        //    (balance-check-도박-하드캡-2026-07-25.md). 범위 6~20, 후퇴선 10.
        public const int UltimateChargeMax = 8;
        private const float ChargePerGamble = 1f;
        private const float BetSizeRatioCoeff = 0.08f;
        private const float BetSizeUltimateMultiplier = 1.8f;
        private const float OttugiTriggerTier = 0.1f;
        private const float OttugiTriggerP = 0.70f;
        private const int OttugiUltimateRerolls = 2;
        private const int LuckyUltimateRankSteps = 1;
        private const float LuckyPassiveBonus = 0.3f;
        private const float NojangPassiveRefundRate = 0.2f;
        private const float NojangUltimateRefundRate = 1f;
        public const float BetSizeVaultBonus = 0.60f;
        public const int OttugiReviveRerolls = 2;
        public const float NojangReversalMult = 2.0f;
        public const float BeongaeStormMult = 2.0f;
        public const int JANGGO_LOAD_FACE = 6;
        public const float JANGGO_BIAS_P = 0.22f;
        public const float JANGGO_ULT_P = 0.38f;
        private const float BeongaeStreakStep = 0.07f;
        private const int BeongaeUltSurge = 5;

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
        private bool pendingJanggoUltimateBias;
        private float pendingJanggoCarryBias;
        private float ultimateCharge;
        private int comboStreak;
        private int lossStreak;
        private float betSizeLossCarry;
        private BigDyadic? extendedBetSizeLossCarry;
        private bool ultimatePendingResolution;
        private bool pendingLuckyUltimateRefund;
        private bool pendingOttugiRevive;
        private bool pendingOttugiReviveUsed;
        private bool pendingBeongaeStorm;
        private int pendingComboIncrement;
        private GameState currentGameState = GameState.CommanderSelect;

        public static event Action Changed;

        public int UltimateCharge => Mathf.FloorToInt(ultimateCharge + 0.0001f);
        public float UltimateChargeValue => ultimateCharge;
        public int UltimateChargeNeeded => UltimateChargeMax;
        public bool IsUltimateReady => ultimateCharge >= UltimateChargeMax;
        public CommanderProfile Commander => commander;
        public int ComboStreak => comboStreak;
        public bool IsOverdriveActive => false;
        public bool HasPendingSettlementEffect => pendingPayoutMultiplierUses > 0 || pendingRankLadderUses > 0 || pendingLossGuard || pendingFreeRerolls > 0 || pendingJanggoUltimateBias || pendingJanggoCarryBias > 0f || pendingLuckyUltimateRefund || pendingOttugiRevive || pendingBeongaeStorm;

        public void Configure(CommanderProfile profile, MetaProgressionManager meta = null)
        {
            commander = profile;
            ultimateCharge = 0f;
            branchRanks.Clear();
            for (var i = 0; i < BranchIds.Length; i++)
            {
                branchRanks[BranchIds[i]] = profile != null && meta != null
                    ? Mathf.Clamp(meta.GetCommanderBranchRank(profile.Id, BranchIds[i]), 0, MetaConstants.MAX_RANK)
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
                    pendingPayoutMultiplierUses = 1;
                    pendingPayoutMultiplier = GetRankedValue("ultimate_a", BetSizeUltimateMultiplier, 1.87f, 1.94f, 2.01f, 2.08f, 2.15f);
                    chargeRefund = UltimateChargeMax * GetRankedValue("ultimate_b", 0f, 0.020f, 0.040f, 0.062f, 0.085f, 0.105f);
                    break;
                case CommanderArchetype.ExtraRoll:
                    pendingFreeRerolls += gamble.RollExpectedCount(GetRankedValue("ultimate_a", OttugiUltimateRerolls, 2.21f, 2.43f, 2.64f, 2.85f, 3.06f));
                    pendingOttugiRevive = true;
                    pendingOttugiReviveUsed = false;
                    break;
                case CommanderArchetype.Jackpot:
                    pendingRankLadderSteps = gamble.RollExpectedCount(GetRankedValue("ultimate_a", LuckyUltimateRankSteps, 1.10f, 1.20f, 1.30f, 1.40f, 1.49f));
                    pendingRankLadderUses = 1;
                    pendingLuckyUltimateRefund = true;
                    break;
                case CommanderArchetype.Downside:
                    pendingLossGuard = true;
                    break;
                case CommanderArchetype.DiceCraft:
                    pendingJanggoUltimateBias = true;
                    chargeRefund = GetRankedValue("ultimate_b", 0f, 0.18f, 0.35f, 0.53f, 0.71f, 0.88f);
                    break;
                case CommanderArchetype.Combo:
                    comboStreak += gamble.RollExpectedCount(GetRankedValue("ultimate_a", BeongaeUltSurge, 5.20f, 5.40f, 5.65f, 5.85f, 6.05f));
                    chargeRefund = GetRankedValue("ultimate_b", 0f, 0.15f, 0.30f, 0.45f, 0.57f, 0.71f);
                    pendingBeongaeStorm = gamble.RollChance(GetRankedValue("ultimate_c", 0f, 0.04f, 0.07f, 0.11f, 0.14f, 0.18f));
                    break;
            }

            ultimatePendingResolution = true;
            ultimateCharge = Mathf.Clamp(chargeRefund, 0f, UltimateChargeMax);
            GameCueBus.Emit(CueKind.UltimateActivate, Vector2.zero, 1f, commander.CommanderId);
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

        public void ConfigureFaceBiasForGamble(YahtzeeGambleSystem gamble)
        {
            if (gamble == null)
            {
                return;
            }

            if (commander == null || commander.Archetype != CommanderArchetype.DiceCraft)
            {
                gamble.ClearFaceBias();
                return;
            }

            var probability = GetRankedValue("passive_a", JANGGO_BIAS_P, 0.2235f, 0.2270f, 0.2305f, 0.2340f, 0.2375f);
            var changed = false;
            if (pendingJanggoUltimateBias)
            {
                probability = GetRankedValue("ultimate_a", JANGGO_ULT_P, 0.389f, 0.398f, 0.406f, 0.415f, 0.424f);
                pendingJanggoUltimateBias = false;
                pendingJanggoCarryBias = GetRankedValue("ultimate_c", 0f, 0.007f, 0.014f, 0.021f, 0.028f, 0.035f);
                changed = true;
            }
            else if (pendingJanggoCarryBias > 0f)
            {
                probability = Mathf.Min(0.99f, probability + pendingJanggoCarryBias);
                pendingJanggoCarryBias = 0f;
                changed = true;
            }

            gamble.SetFaceBias(JANGGO_LOAD_FACE, probability);
            if (changed) Changed?.Invoke();
        }

        public int GetJanggoNoSixReliefRerolls()
        {
            return 0;
        }

        public int GetRecoveryAttemptCount()
        {
            return commander != null && commander.Archetype == CommanderArchetype.ExtraRoll ? 1 : 0;
        }

        public YahtzeeRank GetRecoveryTriggerRank()
        {
            return commander != null && commander.Archetype == CommanderArchetype.ExtraRoll
                ? YahtzeeRank.OnePair
                : YahtzeeRank.None;
        }

        public int GetRecoveryLowFaceThreshold()
        {
            return 0;
        }

        public float GetRecoveryTriggerProbability()
        {
            if (commander == null || commander.Archetype != CommanderArchetype.ExtraRoll) return 0f;
            return GetRankedValue("passive_a", OttugiTriggerP, 0.74f, 0.79f, 0.83f, 0.88f, 0.92f);
        }

        public bool ShouldTriggerRecovery(YahtzeeRank rank, YahtzeeGambleSystem gamble)
        {
            if (gamble == null || commander == null || commander.Archetype != CommanderArchetype.ExtraRoll) return false;
            var chance = GetRecoveryTriggerProbability();
            if (rank == YahtzeeRank.TwoPair)
            {
                chance *= GetRankedValue("passive_c", 0f, 0.20f, 0.40f, 0.59f, 0.79f, 0.99f);
            }
            else if (rank > YahtzeeRank.OnePair)
            {
                return false;
            }

            return gamble.RollChance(chance);
        }

        public void NotifyRecoveryTriggered()
        {
            if (commander == null || commander.Archetype != CommanderArchetype.ExtraRoll) return;
            AddCharge(GetRankedValue("passive_b", 0f, 0.30f, 0.62f, 0.92f, 1.23f, 1.54f));
        }

        public bool TryGrantOttugiRevive(YahtzeeRank rank, YahtzeeGambleSystem gamble)
        {
            if (!pendingOttugiRevive || pendingOttugiReviveUsed || rank > YahtzeeRank.OnePair || gamble == null) return false;
            pendingOttugiReviveUsed = true;
            var granted = gamble.RollChance(GetRankedValue("ultimate_c", 0f, 0.05f, 0.10f, 0.15f, 0.21f, 0.26f));
            if (granted) Changed?.Invoke();
            return granted;
        }

        public float GetJanggoSwapProbability()
        {
            return commander != null && commander.Archetype == CommanderArchetype.DiceCraft
                ? GetRankedValue("passive_c", 0f, 0.05f, 0.10f, 0.15f, 0.20f, 0.25f)
                : 0f;
        }









        public void ApplyPreSettlementModifiers(GambleResult result, YahtzeeGambleSystem gamble = null)
        {
            if (commander == null || result == null || commander.Archetype != CommanderArchetype.Jackpot || pendingRankLadderUses <= 0)
            {
                return;
            }

            var goldenChance = GetRankedValue("ultimate_c", 0f, 0.007f, 0.013f, 0.020f, 0.026f, 0.033f);
            var goldenLadder = result.Rank != YahtzeeRank.None && gamble != null && gamble.RollChance(goldenChance);
            result.Rank = goldenLadder ? YahtzeeRank.Yahtzee : PromoteRank(result.Rank, pendingRankLadderSteps);
            result.Pattern = YahtzeeGambleSystem.GetPatternName(result.Rank);
            result.Multiplier = YahtzeeGambleSystem.GetMultiplier(result.Rank);
            result.Payout = GoldMath.RoundProduct(result.Stake, result.Multiplier);
            pendingRankLadderUses = 0;
            pendingRankLadderSteps = 0;
            Changed?.Invoke();
        }

        public void ApplySettlementModifiers(GambleResult result, YahtzeeGambleSystem gamble = null, int unusedFreeRerolls = 0)
        {
            if (commander == null || result == null) return;

            var changed = ApplyPassive(result);
            switch (commander.Archetype)
            {
                case CommanderArchetype.BetSize:
                    var balance = result.BalanceBeforeStake;
                    var ratio = balance > 0 ? Mathf.Clamp01(GoldMath.Ratio(result.Stake, balance)) : 0f;
                    AddCharge(ratio * GetRankedValue("passive_b", 0f, 0.013f, 0.025f, 0.038f, 0.051f, 0.064f), false);
                    if (pendingPayoutMultiplierUses > 0)
                    {
                        if (YahtzeeGambleSystem.GetMultiplier(result.Rank) >= 1f)
                        {
                            result.Payout = GoldMath.RoundProduct(result.Payout, pendingPayoutMultiplier);
                            result.IncomeTrace?.Multiply(pendingPayoutMultiplier);
                            result.QuotedMultiplier = (result.QuotedMultiplier ?? result.Multiplier) * pendingPayoutMultiplier;
                            if (gamble != null && gamble.RollChance(GetRankedValue("ultimate_c", 0f, 0.06f, 0.13f, 0.19f, 0.25f, 0.32f)))
                            {
                                result.Payout += GoldMath.RoundProduct(result.Stake, BetSizeVaultBonus);
                                result.IncomeTrace?.Add(GoldMath.RoundProduct(result.Stake, BetSizeVaultBonus));
                                result.QuotedMultiplier = (result.QuotedMultiplier ?? result.Multiplier) + BetSizeVaultBonus;
                            }
                        }

                        pendingPayoutMultiplierUses = 0;
                    }

                    changed = true;
                    break;

                case CommanderArchetype.ExtraRoll:
                    if (ultimatePendingResolution)
                    {
                        AddCharge(unusedFreeRerolls * GetRankedValue("ultimate_b", 0f, 0.12f, 0.25f, 0.37f, 0.50f, 0.62f), false);
                    }

                    pendingOttugiRevive = false;
                    break;

                case CommanderArchetype.Jackpot:
                    if (pendingLuckyUltimateRefund)
                    {
                        var weight = GetLuckyTierWeight(result.Rank);
                        AddCharge(weight * GetRankedValue("ultimate_b", 0f, 0.07f, 0.14f, 0.22f, 0.29f, 0.36f), false);
                        pendingLuckyUltimateRefund = false;
                        changed = true;
                    }

                    break;

                case CommanderArchetype.Downside when pendingLossGuard:
                    var rawLoss = BigInteger.Max(0, result.Stake - result.Payout);
                    var baseReturn = result.Payout + result.Refund;
                    var profitFloor = result.Stake + GoldMath.RoundProduct(result.Stake, GetRankedValue("ultimate_a", 0f, 0.11f, 0.23f, 0.34f, 0.46f, 0.57f));
                    var reversal = rawLoss;
                    var traceReversal = false;
                    if (rawLoss > 0 && gamble != null && gamble.RollChance(GetRankedValue("ultimate_c", 0f, 0.04f, 0.07f, 0.11f, 0.14f, 0.18f)))
                    {
                        reversal = GoldMath.RoundProduct(rawLoss, NojangReversalMult);
                        traceReversal = true;
                    }

                    var targetReturn = BigInteger.Max(baseReturn, BigInteger.Max(profitFloor, result.Payout + reversal));
                    result.Refund = BigInteger.Max(0, targetReturn - result.Payout);
                    result.IncomeTrace?.Guard(profitFloor, traceReversal, NojangReversalMult);
                    if (rawLoss > 0)
                    {
                        AddCharge(UltimateChargeMax * GetRankedValue("ultimate_b", 0f, 0.14f, 0.28f, 0.42f, 0.56f, 0.70f), false);
                    }

                    pendingLossGuard = false;
                    changed = true;
                    break;

                case CommanderArchetype.DiceCraft:
                    var sixCount = CountFace(result.Dice, JANGGO_LOAD_FACE);
                    AddCharge(sixCount * GetRankedValue("passive_b", 0f, 0.018f, 0.035f, 0.053f, 0.071f, 0.088f), false);
                    changed = sixCount > 0 || changed;
                    break;

                case CommanderArchetype.Combo:
                    var won = YahtzeeGambleSystem.GetMultiplier(result.Rank) >= 1f;
                    pendingComboIncrement = won
                        ? (gamble != null && gamble.RollChance(GetRankedValue("passive_c", 0f, 0.04f, 0.09f, 0.13f, 0.17f, 0.21f)) ? 2 : 1)
                        : 0;
                    if (won)
                    {
                        AddCharge(GetRankedValue("passive_b", 0f, 0.04f, 0.09f, 0.13f, 0.17f, 0.21f), false);
                    }

                    pendingBeongaeStorm = false;
                    break;
            }

            UpdateDisplayedMultiplier(result);
            // Native commander arithmetic can overwrite/compound the already augmented
            // payout/refund. No native baseline ledger exists for this path yet.
            if (changed) result.HasFeedbackBaseReturn = false;
            if (changed) Changed?.Invoke();
        }

        private static float GetLuckyTierWeight(YahtzeeRank rank)
        {
            switch (rank)
            {
                case YahtzeeRank.FullHouse: return 0.4f;
                case YahtzeeRank.FourOfAKind: return 0.7f;
                case YahtzeeRank.Straight: return 1.0f;
                case YahtzeeRank.Yahtzee: return 1.5f;
                default: return 0f;
            }
        }


        public GambleResult PreviewSettlement(BigInteger stake, YahtzeeRank rank, RuleDraftSystem rules, IReadOnlyList<int> diceValues = null, BigInteger balanceBeforeStake = default)
        {
            stake = BigInteger.Max(1, stake);
            var previewRank = commander != null && commander.Archetype == CommanderArchetype.Jackpot && pendingRankLadderUses > 0
                ? PromoteRank(rank, pendingRankLadderSteps)
                : rank;
            var result = new GambleResult
            {
                Rank = previewRank,
                Stake = stake,
                BalanceBeforeStake = BigInteger.Max(stake, balanceBeforeStake > 0 ? balanceBeforeStake : rules != null ? rules.CurrentGold : stake),
                Pattern = YahtzeeGambleSystem.GetPatternName(previewRank),
                Multiplier = YahtzeeGambleSystem.GetMultiplier(previewRank),
                QuotedMultiplier = YahtzeeGambleSystem.GetMultiplier(previewRank),
                Payout = YahtzeeGambleSystem.CalculatePayout(stake, previewRank),
                Dice = CopyDice(diceValues)
            };

            result.FeedbackBaseReturn = result.ReturnAmount;
            result.HasFeedbackBaseReturn = commander == null;
            rules?.PreviewGambleSettlement(result);
            if (commander == null)
            {
                UpdateDisplayedMultiplier(result);
                return result;
            }

            ApplyPassive(result, false);
            if (commander.Archetype == CommanderArchetype.BetSize && pendingPayoutMultiplierUses > 0
                && YahtzeeGambleSystem.GetMultiplier(result.Rank) >= 1f)
            {
                result.Payout = GoldMath.RoundProduct(result.Payout, pendingPayoutMultiplier);
                result.QuotedMultiplier = (result.QuotedMultiplier ?? result.Multiplier) * pendingPayoutMultiplier;
            }
            else if (commander.Archetype == CommanderArchetype.Downside && pendingLossGuard)
            {
                var profitFloor = result.Stake + GoldMath.RoundProduct(result.Stake, GetRankedValue("ultimate_a", 0f, 0.11f, 0.23f, 0.34f, 0.46f, 0.57f));
                result.Refund = BigInteger.Max(result.Refund, profitFloor - result.Payout);
            }

            UpdateDisplayedMultiplier(result);
            return result;
        }

        private void HandleGambleResolved(YahtzeeRank rank, BigInteger stake, BigInteger payout, bool isLive)
        {
            var bonusCharge = 0f;
            if (commander != null)
            {
                switch (commander.Archetype)
                {
                    case CommanderArchetype.Jackpot when rank == YahtzeeRank.FourOfAKind || rank == YahtzeeRank.Yahtzee:
                        bonusCharge = GetRankedValue("passive_b", 0f, 0.30f, 0.62f, 0.95f, 1.26f, 1.58f);
                        break;
                    case CommanderArchetype.Downside:
                        // The ultimate's full loss refund intentionally ends the loss streak:
                        // when payout reaches the stake, the player did not lose gold on that gamble.
                        if (payout < stake)
                        {
                            bonusCharge = ((float)(stake - payout) / 100f) * GetRankedValue("passive_b", 0f, 0.04f, 0.08f, 0.11f, 0.15f, 0.19f);
                            lossStreak++;
                        }
                        else
                        {
                            lossStreak = 0;
                        }

                        break;
                    case CommanderArchetype.Combo:
                        // Judge the result from the base rank multiplier, before comboFactor is applied.
                        // Using payout here creates feedback where a high streak turns a losing rank into a win.
                        if (pendingComboIncrement > 0)
                        {
                            comboStreak += pendingComboIncrement;
                        }
                        else if (YahtzeeGambleSystem.GetMultiplier(rank) >= 1f)
                        {
                            comboStreak++;
                        }
                        else
                        {
                            comboStreak = 0;
                        }

                        pendingComboIncrement = 0;
                        break;
                }
            }

            ultimatePendingResolution = false;
            AddCharge(ChargePerGamble + bonusCharge);
        }

        private bool ApplyPassive(GambleResult result, bool commitState = true)
        {
            switch (commander.Archetype)
            {
                case CommanderArchetype.BetSize:
                    var rankMultiplier = YahtzeeGambleSystem.GetMultiplier(result.Rank);
                    var carryRate = GetRankedValue("passive_c", 0f, 0.004f, 0.007f, 0.011f, 0.014f, 0.018f);
                    if (rankMultiplier < 1f && commitState) AccumulateLossCarry(result.Stake, carryRate);
                    if (result.Rank == YahtzeeRank.None) return carryRate > 0f;

                    var effectiveStake = result.Stake;
                    if (rankMultiplier >= 1f)
                    {
                        effectiveStake += (extendedBetSizeLossCarry ?? (BigDyadic)betSizeLossCarry).RoundToEven();
                        if (commitState)
                        {
                            betSizeLossCarry = 0f;
                            extendedBetSizeLossCarry = null;
                        }
                    }
                    var balanceBeforeStake = BigInteger.Max(result.Stake, result.BalanceBeforeStake);
                    var ratio = Mathf.Clamp01(GoldMath.Ratio(result.Stake, balanceBeforeStake));
                    var coeff = GetRankedValue("passive_a", BetSizeRatioCoeff, 0.084f, 0.088f, 0.093f, 0.097f, 0.101f);
                    var bonus = coeff * ratio;
                    var basePayout = GoldMath.RoundProduct(effectiveStake, rankMultiplier + bonus);
                    result.Payout = result.RulePayoutFactor == 1f ? basePayout : GoldMath.RoundProduct(basePayout, result.RulePayoutFactor);
                    if (commitState) result.IncomeTrace?.Rebase(basePayout);
                    result.QuotedMultiplier = GoldMath.Ratio(effectiveStake, result.Stake) * (rankMultiplier + bonus) * result.RulePayoutFactor;
                    return bonus > 0f || effectiveStake != result.Stake;

                case CommanderArchetype.Jackpot when result.Rank == YahtzeeRank.Yahtzee || result.Rank == YahtzeeRank.FourOfAKind:
                    AddPayoutMultiplier(result, GetRankedValue("passive_a", LuckyPassiveBonus, 0.33f, 0.35f, 0.38f, 0.41f, 0.43f));
                    if (result.Rank == YahtzeeRank.Yahtzee)
                    {
                        var luckyBonus = GetRankedValue("passive_c", 0f, 0.15f, 0.29f, 0.43f, 0.58f, 0.72f);
                        result.Payout += GoldMath.RoundProduct(result.Stake, luckyBonus);
                        if (commitState) result.IncomeTrace?.Add(GoldMath.RoundProduct(result.Stake, luckyBonus));
                        result.QuotedMultiplier = (result.QuotedMultiplier ?? result.Multiplier) + luckyBonus;
                    }

                    return true;

                case CommanderArchetype.Downside:
                    var refundRate = GetRankedValue("passive_a", NojangPassiveRefundRate, 0.22f, 0.24f, 0.26f, 0.28f, 0.30f);
                    var streakBonus = lossStreak * GetRankedValue("passive_c", 0f, 0.010f, 0.019f, 0.029f, 0.038f, 0.048f);
                    ApplyRefund(result, refundRate + streakBonus);
                    return result.Payout < result.Stake;

                case CommanderArchetype.Combo when result.Payout > 0:
                    var step = GetRankedValue("passive_a", BeongaeStreakStep, 0.074f, 0.077f, 0.081f, 0.084f, 0.088f);
                    var comboBonus = step * comboStreak * (pendingBeongaeStorm ? BeongaeStormMult : 1f);
                    result.Payout = GoldMath.RoundProduct(result.Payout, (1f + comboBonus));
                    if (commitState) result.IncomeTrace?.Multiply(1f + comboBonus);
                    result.QuotedMultiplier = (result.QuotedMultiplier ?? result.Multiplier) * (1f + comboBonus);
                    return comboBonus > 0f;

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

            if (state == GameState.WaveCombat && commander != null && commander.Archetype == CommanderArchetype.Combo)
            {
                ultimatePendingResolution = false;
            }
        }

        private void AddCharge(float amount, bool notify = true)
        {
            if (commander == null || amount <= 0f)
            {
                return;
            }

            var wasReady = IsUltimateReady;
            ultimateCharge = Mathf.Min(UltimateChargeMax, ultimateCharge + amount);
            if (!wasReady && IsUltimateReady)
            {
                GameCueBus.Emit(CueKind.UltimateReady, Vector2.zero);
            }

            if (notify) Changed?.Invoke();
        }

        private int GetBranchRank(string branchId)
        {
            return branchRanks.TryGetValue(branchId, out var rank) ? Mathf.Clamp(rank, 0, MetaConstants.MAX_RANK) : 0;
        }

        private float GetRankedValue(
            string branchId,
            float baseValue,
            float rank1,
            float rank2,
            float rank3,
            float rank4,
            float rank5)
        {
            switch (GetBranchRank(branchId))
            {
                case 1: return rank1;
                case 2: return rank2;
                case 3: return rank3;
                case 4: return rank4;
                case 5: return rank5;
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
            result.Payout += GoldMath.RoundProduct(result.Stake, bonus);
            result.IncomeTrace?.Add(GoldMath.RoundProduct(result.Stake, bonus));
            result.QuotedMultiplier = (result.QuotedMultiplier ?? result.Multiplier) + bonus;
        }

        private void AccumulateLossCarry(BigInteger stake, float rate)
        {
            if (!extendedBetSizeLossCarry.HasValue && stake >= 0 && stake <= int.MaxValue)
            {
                var legacy = betSizeLossCarry + (int)stake * rate;
                if (!float.IsInfinity(legacy) && !float.IsNaN(legacy) && (double)legacy < int.MaxValue)
                { betSizeLossCarry = legacy; return; }
            }
            extendedBetSizeLossCarry = (extendedBetSizeLossCarry ?? (BigDyadic)betSizeLossCarry) + (BigDyadic)stake * rate;
        }

        private static void UpdateDisplayedMultiplier(GambleResult result)
        {
            if (!result.QuotedMultiplier.HasValue) result.QuotedMultiplier = result.Multiplier;
            result.Payout = BigInteger.Max(0, result.Payout);
            result.IncomeTrace?.ClampPayout();
            result.Multiplier = result.Stake > 0 ? GoldMath.Ratio(result.Payout, result.Stake) : 0f;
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

        private static int CountFace(IReadOnlyList<int> diceValues, int face)
        {
            if (diceValues == null)
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < diceValues.Count; i++)
            {
                if (diceValues[i] == face) count++;
            }

            return count;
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

            result.Refund = BigInteger.Max(result.Refund, GoldMath.RoundProduct(loss, Mathf.Clamp01(refundRate)));
            result.IncomeTrace?.Refund(refundRate);
        }

        private void ClearPendingEffects()
        {
            pendingPayoutMultiplierUses = 0;
            pendingPayoutMultiplier = BetSizeUltimateMultiplier;
            pendingRankLadderSteps = 0;
            pendingRankLadderUses = 0;
            pendingLossGuard = false;
            pendingFreeRerolls = 0;
            pendingJanggoUltimateBias = false;
            pendingJanggoCarryBias = 0f;
            pendingLuckyUltimateRefund = false;
            pendingOttugiRevive = false;
            pendingOttugiReviveUsed = false;
            pendingBeongaeStorm = false;
            pendingComboIncrement = 0;
            betSizeLossCarry = 0f;
            extendedBetSizeLossCarry = null;
            ultimatePendingResolution = false;
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
        }
    }

}
