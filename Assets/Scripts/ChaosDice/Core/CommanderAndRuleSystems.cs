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
            result.Payout = Mathf.RoundToInt(result.Stake * result.Multiplier);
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
                    var ratio = balance > 0 ? Mathf.Clamp01(result.Stake / (float)balance) : 0f;
                    AddCharge(ratio * GetRankedValue("passive_b", 0f, 0.013f, 0.025f, 0.038f, 0.051f, 0.064f), false);
                    if (pendingPayoutMultiplierUses > 0)
                    {
                        if (YahtzeeGambleSystem.GetMultiplier(result.Rank) >= 1f)
                        {
                            result.Payout = Mathf.RoundToInt(result.Payout * pendingPayoutMultiplier);
                            if (gamble != null && gamble.RollChance(GetRankedValue("ultimate_c", 0f, 0.06f, 0.13f, 0.19f, 0.25f, 0.32f)))
                            {
                                result.Payout += Mathf.RoundToInt(result.Stake * BetSizeVaultBonus);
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
                    var rawLoss = Mathf.Max(0, result.Stake - result.Payout);
                    var baseReturn = result.Payout + result.Refund;
                    var profitFloor = result.Stake + Mathf.RoundToInt(result.Stake * GetRankedValue("ultimate_a", 0f, 0.11f, 0.23f, 0.34f, 0.46f, 0.57f));
                    var reversal = rawLoss;
                    if (rawLoss > 0 && gamble != null && gamble.RollChance(GetRankedValue("ultimate_c", 0f, 0.04f, 0.07f, 0.11f, 0.14f, 0.18f)))
                    {
                        reversal = Mathf.RoundToInt(rawLoss * NojangReversalMult);
                    }

                    var targetReturn = Mathf.Max(baseReturn, Mathf.Max(profitFloor, result.Payout + reversal));
                    result.Refund = Mathf.Max(0, targetReturn - result.Payout);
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


        public GambleResult PreviewSettlement(int stake, YahtzeeRank rank, RuleDraftSystem rules, IReadOnlyList<int> diceValues = null, int balanceBeforeStake = 0)
        {
            stake = Mathf.Max(1, stake);
            var previewRank = commander != null && commander.Archetype == CommanderArchetype.Jackpot && pendingRankLadderUses > 0
                ? PromoteRank(rank, pendingRankLadderSteps)
                : rank;
            var result = new GambleResult
            {
                Rank = previewRank,
                Stake = stake,
                BalanceBeforeStake = Mathf.Max(stake, balanceBeforeStake),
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
            if (commander.Archetype == CommanderArchetype.BetSize && pendingPayoutMultiplierUses > 0
                && YahtzeeGambleSystem.GetMultiplier(result.Rank) >= 1f)
            {
                result.Payout = Mathf.RoundToInt(result.Payout * pendingPayoutMultiplier);
            }
            else if (commander.Archetype == CommanderArchetype.Downside && pendingLossGuard)
            {
                var profitFloor = result.Stake + Mathf.RoundToInt(result.Stake * GetRankedValue("ultimate_a", 0f, 0.11f, 0.23f, 0.34f, 0.46f, 0.57f));
                result.Refund = Mathf.Max(result.Refund, profitFloor - result.Payout);
            }

            UpdateDisplayedMultiplier(result);
            return result;
        }

        private void HandleGambleResolved(YahtzeeRank rank, int stake, int payout, bool isLive)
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
                            bonusCharge = ((stake - payout) / 100f) * GetRankedValue("passive_b", 0f, 0.04f, 0.08f, 0.11f, 0.15f, 0.19f);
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

        private bool ApplyPassive(GambleResult result)
        {
            switch (commander.Archetype)
            {
                case CommanderArchetype.BetSize:
                    var rankMultiplier = YahtzeeGambleSystem.GetMultiplier(result.Rank);
                    var carryRate = GetRankedValue("passive_c", 0f, 0.004f, 0.007f, 0.011f, 0.014f, 0.018f);
                    if (rankMultiplier < 1f)
                    {
                        betSizeLossCarry += result.Stake * carryRate;
                        return carryRate > 0f;
                    }

                    var effectiveStake = result.Stake + Mathf.RoundToInt(betSizeLossCarry);
                    betSizeLossCarry = 0f;
                    var balanceBeforeStake = Mathf.Max(result.Stake, result.BalanceBeforeStake);
                    var ratio = Mathf.Clamp01(result.Stake / (float)balanceBeforeStake);
                    var coeff = GetRankedValue("passive_a", BetSizeRatioCoeff, 0.084f, 0.088f, 0.093f, 0.097f, 0.101f);
                    var bonus = coeff * ratio;
                    result.Payout = Mathf.RoundToInt(effectiveStake * (rankMultiplier + bonus));
                    return bonus > 0f || effectiveStake != result.Stake;

                case CommanderArchetype.Jackpot when result.Rank == YahtzeeRank.Yahtzee || result.Rank == YahtzeeRank.FourOfAKind:
                    AddPayoutMultiplier(result, GetRankedValue("passive_a", LuckyPassiveBonus, 0.33f, 0.35f, 0.38f, 0.41f, 0.43f));
                    if (result.Rank == YahtzeeRank.Yahtzee)
                    {
                        result.Payout += Mathf.RoundToInt(result.Stake * GetRankedValue("passive_c", 0f, 0.15f, 0.29f, 0.43f, 0.58f, 0.72f));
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
                    result.Payout = Mathf.RoundToInt(result.Payout * (1f + comboBonus));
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
            pendingJanggoUltimateBias = false;
            pendingJanggoCarryBias = 0f;
            pendingLuckyUltimateRefund = false;
            pendingOttugiRevive = false;
            pendingOttugiReviveUsed = false;
            pendingBeongaeStorm = false;
            pendingComboIncrement = 0;
            betSizeLossCarry = 0f;
            ultimatePendingResolution = false;
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
        }
    }

    public enum RuleTier { Silver, Gold, Platinum }
    public enum RuleDomain { Tower, Yacht, Gold, Defense }
    public enum SynergyTag { None, Rapid, Pierce, Area, Board, Dice, Hand, Payout, Economy, Risk, Base }
    public enum RuleTrigger { Always, Passive, OnTowerAttack, OnEnemyKilled, OnTowerRoll, OnTowerUpgraded, OnWaveStart, OnWaveClear, OnDiceRoll, OnReroll, OnPayout, OnBet, OnBaseHit, OnGoldSpent }
    public enum RuleCondition { None, EnemyHpBelow, HandTierAtLeast, HandTierIs, DiceFaceCount, WaveIndexAtLeast, WaveIsBoss, GoldAtLeast, GoldBelow, BaseHpBelow, BaseHpAbove, StakeRatioAtLeast, IsCrit }
    public enum RuleEffect { Scripted, TowerDamageMod, TowerAttackSpeedMod, TowerRangeMod, TowerAreaMod, TowerCritChanceMod, TowerCritMultMod, BonusDamagePerHit, TowerPctCurrentHp, DoubleAttackChance, Execute, SellRefundMod, RollCostMod, ExtraRerollPrep, FaceWeightMod, HandTierBonus, PayoutMultModTier, PayoutMultMod, KillRewardMod, ClearBonusMod, BetRefundOnLoss, InterestRate, BaseMaxHpMod, BaseRepairPct, LeakDamageReduceMod }
    public enum RuleValueKind { Multiplier, Flat }
    public enum RuleVisualMarker { None, DotAura, Curse, AreaRing, ConditionalToast }

    [Serializable]
    public sealed class RuleDefinition
    {
        public int RuleId;
        public string RuleName;
        public string IconId;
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
        public TelKind TelKind;

        public bool IsScripted => !string.IsNullOrEmpty(BehaviorKey) || Effect == RuleEffect.Scripted;

        public static string NormalizeDescriptionForDisplay(string description)
        {
            return (description ?? string.Empty)
                .Replace("\\r\\n", " ")
                .Replace("\\n", " ")
                .Replace("\\r", " ")
                .Replace("\r\n", " ")
                .Replace("\n", " ")
                .Replace("\r", " ");
        }
    }

    public sealed class RuleDraftSystem : MonoBehaviour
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

        public int GetTowerRollCost(int baseCost)
        {
            return Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(1, baseCost) * TowerRollCostMultiplier));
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

        public void UpdateCurrentGold(int gold)
        {
            Dispatcher.RuntimeState.UpdateGold(gold);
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

        public void UpdateCurrentTowerRollCost(int cost)
        {
            Dispatcher.RuntimeState.UpdateTowerRollCost(cost);
        }

        public int CurrentTowerRollCost => Dispatcher.RuntimeState.CurrentTowerRollCost;

        public void BeginWaveRuntime()
        {
            Dispatcher.RuntimeState.BeginWave();
            RecalculateModifiers();
        }

        public int ApplyNextWaveOpening(WaveSystem wave)
        {
            if (waveFrame == null) waveFrame = new RuleWaveFrame();
            waveFrame.Reset(wave, 0f);
            Dispatcher.FireWaveStart(waveFrame);
            RecalculateModifiers();
            return waveFrame.FreeTowerCount;
        }

        public void ApplyWaveSpawnProgress(WaveSystem wave, float progress)
        {
            if (waveFrame == null) waveFrame = new RuleWaveFrame();
            waveFrame.Reset(wave, progress);
            Dispatcher.FireWaveProgress(waveFrame);
            RecalculateModifiers();
        }

        public void EndWaveRuntime()
        {
            Dispatcher.RuntimeState.EndWave();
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

        public int GetKillReward(int baseReward, int currentGold)
        {
            var multiplier = KillRewardMultiplier;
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
            return Mathf.RoundToInt(baseDamage * LeakDamageMultiplier);
        }

        public void ApplyGambleSettlement(GambleResult result)
        {
            ApplyGambleSettlementInternal(result, true);
        }

        public void ApplyConfirmedDiceRoll(GambleResult result, int waveIndex, int towerRollCost, int bossBounty)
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
            result.Payout = Mathf.RoundToInt(result.Stake * result.Multiplier);
            result.RuleGoldReward += diceRollFrame.GoldReward;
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
            var bankrollBeforeStake = Dispatcher.RuntimeState.CurrentGold + result.Stake;
            var stakeRatio = bankrollBeforeStake > 0 ? result.Stake / (float)bankrollBeforeStake : 0f;

            var rankIndex = Mathf.Clamp((int)result.Rank, 0, PayoutBonusByRank.Length - 1);
            var bonus = PayoutBonusFlat + PayoutBonusByRank[rankIndex];

            payoutFrame.Reset(!commitState, result.RuleBossBounty);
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

            if (bonus != 0f || payoutFrame.SpikeMultiplier != 1f || payoutFrame.BustMultiplier != 1f || roulette != null)
            {
                result.Payout = Mathf.RoundToInt(result.Payout * payoutMultiplier);
                result.Multiplier = result.Stake > 0 ? result.Payout / (float)result.Stake : 0f;
            }

            if (BetRefundOnLoss > 0f && result.Payout < result.Stake)
            {
                result.Refund = Mathf.Max(result.Refund, Mathf.RoundToInt((result.Stake - result.Payout) * BetRefundOnLoss));
            }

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

        public void RefreshActivationFeedback(int gold, int baseHp, int maxBaseHp, bool announceInitial)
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

        private bool HasRule(int ruleId)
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

        private static bool EvaluateCondition(RuleDefinition rule, int gold, int baseHp, int maxBaseHp, bool wasActive)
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

        private void RecalculateModifiers()
        {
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
                ApplyRuleToModifiers(activeRules[i]);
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
                R(10, "정밀사격", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Pierce, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.2f, 0f, RuleValueKind.Flat, 5, "CritRamp", "치명타를 낼수록 다음 치명타가 더 세진다.", "aim", RuleVisualMarker.None, false, TelKind.None),
                R(11, "과관통", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Pierce, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.50f, 0f, RuleValueKind.Flat, 0, "Overpenetrate", "적을 처치하고 남은 피해의 절반이 다음 적에게 이어진다.", "pierce", RuleVisualMarker.None, false, TelKind.None),
                R(12, "저격안", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Pierce, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.40f, 0f, RuleValueKind.Flat, 0, "Snipe", "사거리가 넓은 타워일수록 더 아프게 때린다.", "aim", RuleVisualMarker.None, false, TelKind.None),
                R(13, "관통탄", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Pierce, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.50f, 0f, RuleValueKind.Flat, 0, "PiercePlus", "모든 공격이 적 하나를 더 꿰뚫는다. 원래 관통하던 타워는 피해가 50% 늘어난다.", "pierce", RuleVisualMarker.None, false, TelKind.None),
                R(14, "일점집중", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Pierce, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 1.80f, 0.70f, RuleValueKind.Multiplier, 0, "FocusFire", "모든 타워의 피해가 80% 오르는 대신 공격 속도가 30% 느려진다.", "pierce", RuleVisualMarker.None, false, TelKind.None),
                R(15, "불씨", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 3.0f, RuleValueKind.Multiplier, 0, "Ember", "타워에 맞은 적은 3초 동안 불타며 피해의 5%씩 지속 피해를 입는다.", "dot", RuleVisualMarker.DotAura, true, TelKind.None),
                R(16, "넓은반경", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 1.20f, 0.02f, RuleValueKind.Multiplier, 0, "WideRadius", "장판이 넓어지고 적이 몰릴수록 더 아프게 터진다.", "splash", RuleVisualMarker.AreaRing, true, TelKind.None),
                R(17, "맹독", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 1.40f, 0f, RuleValueKind.Multiplier, 0, "DotAmp", "모든 지속 피해가 40% 더 아프게 들어간다.", "dot", RuleVisualMarker.DotAura, true, TelKind.None),
                R(18, "확산", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 0f, RuleValueKind.Flat, 0, "Spread", "단일 타워도 맞은 적 주변에 5%의 피해를 흘리고, 광역 타워는 반경이 넓어진다.", "splash", RuleVisualMarker.AreaRing, true, TelKind.None),
                R(19, "다수성", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 0f, RuleValueKind.Flat, 0, "Multikill", "한 번의 공격이 여러 적을 때리면 맞은 적 하나당 그 공격의 피해가 5%씩 커진다.", "splash", RuleVisualMarker.None, false, TelKind.None),
                R(20, "저주", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 1.20f, 0f, RuleValueKind.Multiplier, 0, "Curse", "지속 피해에 걸린 적은 모든 공격을 20% 더 아프게 받는다.", "mark", RuleVisualMarker.Curse, true, TelKind.None),
                R(21, "지옥불", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.012f, 0f, RuleValueKind.Flat, 0, "Hellfire", "모든 지속 피해에 적 최대 체력의 1.2%가 초당 추가로 얹힌다.", "dot", RuleVisualMarker.DotAura, true, TelKind.None),
                R(22, "대역병", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Area, RuleTrigger.OnEnemyKilled, RuleCondition.None, 0f, RuleEffect.Scripted, 1.40f, 1.30f, RuleValueKind.Multiplier, 5, "Pandemic", "지속 피해의 반경이 40%, 피해가 30% 커지고 지속 피해로 죽은 적은 병을 옮긴다.", "dot", RuleVisualMarker.DotAura, true, TelKind.None),
                R(23, "알뜰상인", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Board, RuleTrigger.Always, RuleCondition.None, 0f, RuleEffect.Scripted, 0.50f, 0f, RuleValueKind.Flat, 0, "ThriftyMerchant", "타워를 팔수록 그 웨이브 환급률이 더 올라간다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(24, "되감기", RuleTier.Silver, RuleDomain.Tower, SynergyTag.Board, RuleTrigger.OnTowerUpgraded, RuleCondition.None, 0f, RuleEffect.Scripted, 0.25f, 0f, RuleValueKind.Flat, 0, "UpgradeRewind", "강화 카드의 깎이는 효과가 25% 확률로 적용되지 않는다.", "growth", RuleVisualMarker.None, false, TelKind.None),
                R(25, "단련", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Board, RuleTrigger.OnTowerUpgraded, RuleCondition.None, 0f, RuleEffect.Scripted, 1.06f, 20f, RuleValueKind.Multiplier, 20, "UpgradeMastery", "타워를 강화할 때마다 그 타워의 피해가 6%씩 영구히 오른다. 최대 20번 쌓인다.", "growth", RuleVisualMarker.None, false, TelKind.None),
                R(26, "양산형", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Board, RuleTrigger.OnTowerRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 0.03f, 0f, RuleValueKind.Multiplier, 0, "MassProduce", "타워를 뽑을수록 다음 뽑기가 싸진다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(27, "한마음", RuleTier.Gold, RuleDomain.Tower, SynergyTag.Board, RuleTrigger.OnTowerUpgraded, RuleCondition.None, 0f, RuleEffect.Scripted, 1.04f, 6f, RuleValueKind.Multiplier, 6, "OneHeart", "처음 강화하는 타워마다 모든 타워의 공격 속도가 4%씩 오른다. 최대 6번까지 쌓인다.", "growth", RuleVisualMarker.None, false, TelKind.None),
                R(28, "양갈래", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Board, RuleTrigger.OnTowerUpgraded, RuleCondition.None, 0f, RuleEffect.Scripted, 1f, 0f, RuleValueKind.Flat, 0, "TwinBranch", "갈래를 고를 때 고르지 않은 쪽도 함께 얻는다.", "growth", RuleVisualMarker.None, false, TelKind.None),
                R(29, "보드초월", RuleTier.Platinum, RuleDomain.Tower, SynergyTag.Board, RuleTrigger.OnTowerUpgraded, RuleCondition.None, 0f, RuleEffect.Scripted, 1.013f, 0f, RuleValueKind.Multiplier, 0, "BoardTranscend", "타워를 강화할 때마다 모든 타워의 피해가 1.3%씩 영구히 오르며, 상한이 없다.", "growth", RuleVisualMarker.None, false, TelKind.None),
                R(30, "불씨주사위", RuleTier.Silver, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 6f, RuleValueKind.Flat, 0, "EmberDie", "6이 나온 수만큼 다음 웨이브 동안 타워 공격이 적을 불태운다.", "die", RuleVisualMarker.None, false, TelKind.Status),
                R(31, "연금주사위", RuleTier.Silver, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 1f, 1f, RuleValueKind.Flat, 0, "GoldPip", "1이 나온 주사위는 골드로 바뀐다.", "die", RuleVisualMarker.None, false, TelKind.Gold),
                R(32, "주사위축복", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 0.02f, 0f, RuleValueKind.Flat, 0, "DiceBless", "굴린 눈이 높을수록 다음 웨이브 동안 모든 타워가 세진다.", "die", RuleVisualMarker.None, false, TelKind.Empower),
                R(33, "폭발주사위", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 0.06f, 6f, RuleValueKind.Flat, 0, "BurstDie", "6이 두 개 이상이면 다음 웨이브 시작 시 번개 폭풍이 몰아친다.", "die", RuleVisualMarker.None, false, TelKind.Burst),
                R(34, "한파", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 1f, 0f, RuleValueKind.Flat, 0, "ColdSnap", "낮은 눈이 많을수록 다음 웨이브 시작 시 적을 얼린다.", "die", RuleVisualMarker.None, false, TelKind.None),
                R(35, "주사위폭풍", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.HandTierIs, 7f, RuleEffect.Scripted, 0.50f, 0.50f, RuleValueKind.Flat, 0, "DiceStorm", "야추를 완성하면 다음 웨이브에 운석우가 쏟아진다.", "die", RuleVisualMarker.None, false, TelKind.Burst),
                R(36, "노다지", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.None, 0f, RuleEffect.Scripted, 0.01f, 0f, RuleValueKind.Flat, 0, "Bonanza", "굴린 주사위 눈을 모두 합한 만큼 골드를 받는다.", "die", RuleVisualMarker.None, false, TelKind.Gold),
                R(37, "잭팟주사위", RuleTier.Platinum, RuleDomain.Yacht, SynergyTag.Dice, RuleTrigger.OnDiceRoll, RuleCondition.HandTierAtLeast, 3f, RuleEffect.Scripted, 1f, 0f, RuleValueKind.Flat, 0, "JackpotDie", "같은 눈이 세 개 이상이면 다음 웨이브에 무료 타워를 받는다.", "die", RuleVisualMarker.None, false, TelKind.Spawn),
                R(38, "페어수집", RuleTier.Silver, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.HandTierAtLeast, 1f, RuleEffect.Scripted, 0.02f, 0f, RuleValueKind.Flat, 0, "HandGrade", "맞힌 족보의 등급이 높을수록 보너스 골드를 받는다.", "hand", RuleVisualMarker.None, false, TelKind.Gold),
                R(39, "식스러버", RuleTier.Silver, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 6f, RuleValueKind.Flat, 0, "SixLover", "족보에 들어간 6 하나당 배당이 5%p 오른다.", "hand", RuleVisualMarker.None, false, TelKind.Payout),
                R(40, "풀하우스왕", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnPayout, RuleCondition.HandTierIs, 4f, RuleEffect.PayoutMultModTier, 1.60f, 4f, RuleValueKind.Multiplier, 0, "", "풀하우스를 맞히면 배당이 +60% 터진다.", "hand", RuleVisualMarker.None, false, TelKind.None),
                R(41, "스트보상", RuleTier.Gold, RuleDomain.Yacht, SynergyTag.Hand, RuleTrigger.OnDiceRoll, RuleCondition.HandTierIs, 6f, RuleEffect.Scripted, 2f, 1f, RuleValueKind.Flat, 0, "StraightReward", "스트레이트를 맞히면 골드와 함께 무료 타워 한 기를 받는다.", "hand", RuleVisualMarker.None, false, TelKind.Spawn),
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
                R(55, "폭탄세일", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.Passive, RuleCondition.None, 0f, RuleEffect.Scripted, 0.40f, 0.20f, RuleValueKind.Multiplier, 0, "FireSale", "뽑기를 참을수록 다음 뽑기가 최대 40%까지 싸진다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(56, "미다스", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnTowerAttack, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 5f, RuleValueKind.Multiplier, 0, "MidasTouch", "타워가 적을 때릴 때 낮은 확률로 골드가 떨어진다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(57, "자산가", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnWaveClear, RuleCondition.None, 0f, RuleEffect.Scripted, 0.10f, 0f, RuleValueKind.Multiplier, 0, "AssetHolder", "웨이브를 클리어할 때 아껴둔 골드에 비례해 보너스를 받는다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(58, "황금방패", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.Passive, RuleCondition.GoldAtLeast, 1000f, RuleEffect.Scripted, 0.02f, 1000f, RuleValueKind.Multiplier, 0, "GoldShield", "보유 골드 1000마다 베이스가 받는 피해가 줄어든다.", "bastion", RuleVisualMarker.ConditionalToast, false, TelKind.None),
                R(59, "소비왕", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnGoldSpent, RuleCondition.None, 0f, RuleEffect.Scripted, 0.05f, 100f, RuleValueKind.Multiplier, 0, "Spender", "골드를 쓸수록 다음 웨이브 타워 피해가 오른다.", "growth", RuleVisualMarker.None, false, TelKind.None),
                R(60, "부자몸조심", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.Passive, RuleCondition.GoldAtLeast, 1000f, RuleEffect.Scripted, 0.03f, 1000f, RuleValueKind.Flat, 0, "RichGuard", "갖고 있는 골드 1000마다 모든 타워의 피해가 3% 오른다.", "coin", RuleVisualMarker.ConditionalToast, false, TelKind.None),
                R(61, "연금술", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Economy, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 0.01f, 100f, RuleValueKind.Multiplier, 0, "Alchemy", "도박에서 잃은 골드가 사라지지 않고 타워 화력이 된다.", "coin", RuleVisualMarker.None, false, TelKind.None),
                R(62, "모험심", RuleTier.Silver, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnPayout, RuleCondition.StakeRatioAtLeast, 0.50f, RuleEffect.Scripted, 1.20f, 0.50f, RuleValueKind.Multiplier, 0, "HighRoller", "가진 골드의 절반 이상을 걸면 배당이 20% 오른다.", "risk", RuleVisualMarker.None, false, TelKind.None),
                R(63, "벼랑끝", RuleTier.Gold, RuleDomain.Defense, SynergyTag.Risk, RuleTrigger.Passive, RuleCondition.BaseHpBelow, 0.50f, RuleEffect.TowerDamageMod, 1.30f, 0f, RuleValueKind.Multiplier, 0, "", "베이스 체력이 절반 아래로 떨어지면 모든 타워의 피해가 30% 오른다.", "bastion", RuleVisualMarker.ConditionalToast, false, TelKind.None),
                R(64, "배수진", RuleTier.Gold, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnPayout, RuleCondition.None, 0f, RuleEffect.Scripted, 0.20f, 3f, RuleValueKind.Flat, 3, "Martingale", "도박에서 연달아 질수록 다음 배당이 크게 뛴다.", "risk", RuleVisualMarker.None, false, TelKind.Payout),
                R(65, "올인보상", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnPayout, RuleCondition.StakeRatioAtLeast, 1.0f, RuleEffect.Scripted, 2.00f, 0f, RuleValueKind.Multiplier, 0, "AllInReward", "가진 골드를 전부 걸면 배당이 +100% 오른다.", "risk", RuleVisualMarker.None, false, TelKind.None),
                R(66, "파산직전", RuleTier.Platinum, RuleDomain.Gold, SynergyTag.Risk, RuleTrigger.OnEnemyKilled, RuleCondition.GoldBelow, 100f, RuleEffect.Scripted, 3.00f, 100f, RuleValueKind.Multiplier, 0, "Brink", "골드가 100 이하로 떨어지면 적을 처치할 때 받는 골드가 세 배가 된다.", "risk", RuleVisualMarker.ConditionalToast, false, TelKind.Gold),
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
