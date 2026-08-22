using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public sealed class YahtzeeGambleSystem : MonoBehaviour
    {
        private const int DiceCount = 5;
        private const int MinFace = 1;
        private const int MaxFace = 6;
        private const int PrepFreeRerolls = 2;
        // GDD #11 R14/F5. 웨이브(=준비단계)당 도박 진입 상한.
        // ⛔ 2026-07-24 현재 이 값은 미검증이다 — 구 검증(정책 편차 0.069 등)은
        //    "라운드당 2회" 격자에서 나온 것이고, 웨이브당 2회는 라운드 환산 10회로
        //    F5가 검증한 격자(1·2·3·5·15) 밖이다. 변경 시 반드시 /balance-check 동반.
        //    FAIL 시 후퇴선은 1(라운드 환산 5회). 3 이상 금지(환산 15회 = 검증된 머니프린터).
        private const int MaxGamblesPerWave = 2;
        // GDD #11 R14 — 미사용 도박 횟수의 이월 상한.
        // ⛔ 4 이상 금지. 3은 임의값이 아니라 발산 경계 바로 아래다 —
        //    상한 4에서는 실전 배당 빌드(실효 EV 2.84)가 24시드 중 21개로 30웨이브를
        //    죽지 않고 통과한다. 안전 여유가 1.13배뿐이다.
        //    근거: design/balance/balance-check-베팅원금-2026-07-26.md §4
        private const int GambleBankMax = 3;

        private const float LuckyPassiveBonus = 0.3f;
        private const float NojangPassiveRefundRate = 0.2f;

        private static readonly float[] Multipliers =
        {
            0f,
            0.1f,
            0.2f,
            0.4f,
            1.1f,
            1.5f,
            2.2f,
            4f
        };

        private readonly int[] dice = new int[DiceCount];
        private readonly bool[] holdMask = new bool[DiceCount];
        private System.Random deterministicRandom;
        private int settlementBalanceBeforeStake;
        private int manualFreeRerollsRemaining;
        private int biasedFace;
        private float biasedFaceProbability;

        private bool openGambleEntryCommitted;
        private bool hasOpenGambleEntry;


        public static event Action<YahtzeeRank, int, int, bool> OnGambleResolved;

        public static event Action<GambleResult> GambleResolved;

        public GambleState State { get; private set; } = GambleState.Idle;
        public IReadOnlyList<int> Dice => dice;
        public int ManualFreeRerollsRemaining => manualFreeRerollsRemaining;

        public int BiasedFace => biasedFace;
        public float BiasedFaceProbability => biasedFaceProbability;
        public int GamblesAvailable { get; private set; }
        public int MaxGamblesPerWaveValue => MaxGamblesPerWave;
        public int GambleBankMaxValue => GambleBankMax;
        public bool IsGambleBankFull => GamblesAvailable >= GambleBankMax;
        public bool HasGambleChargeLeft => GamblesAvailable > 0;
        public bool HasOpenGambleEntry => hasOpenGambleEntry;

        /// <summary>Consumes one charge immediately for an atomic gamble flow.</summary>
        public bool TryConsumeGambleCharge()
        {
            if (!HasGambleChargeLeft)
            {
                return false;
            }

            GamblesAvailable--;
            hasOpenGambleEntry = true;
            openGambleEntryCommitted = true;
            return true;
        }

        /// <summary>Clears an active entry reservation. Uncommitted reservations consume no charge.</summary>
        public void CancelOpenGambleEntry()
        {
            hasOpenGambleEntry = false;
            openGambleEntryCommitted = false;
        }

        /// <summary>
        /// GDD #11 R14 — 웨이브당 MaxGamblesPerWave회를 지급하고 GambleBankMax에서 클램프한다.
        /// 덮어쓰기가 아니라 가산이다. 초과분은 소멸한다(E17b).
        /// </summary>
        public void GrantWaveGambles()
        {
            GamblesAvailable = Mathf.Min(GamblesAvailable + MaxGamblesPerWave, GambleBankMax);
            hasOpenGambleEntry = false;
            openGambleEntryCommitted = false;
        }

        public void ResetRun()
        {
            GamblesAvailable = MaxGamblesPerWave; // 이월분 없음. AC22b ⓔ
            hasOpenGambleEntry = false;
            openGambleEntryCommitted = false;
            ResetSessionFlags();
            State = GambleState.Idle;
        }


        public void BeginManualRoll(CommanderAbilitySystem abilities = null, int freeRerolls = 0)
        {
            BeginRoll(abilities);
            manualFreeRerollsRemaining = Mathf.Max(0, freeRerolls);
            RollUnheld();
            State = GambleState.Holding;
        }

        public void RerollManual(IReadOnlyList<bool> heldDice)
        {
            if (manualFreeRerollsRemaining <= 0) return;
            State = GambleState.Rolling;
            for (var i = 0; i < DiceCount; i++)
            {
                holdMask[i] = heldDice != null && i < heldDice.Count && heldDice[i];
            }

            manualFreeRerollsRemaining--;
            RollUnheld();
            State = GambleState.Holding;
        }

        public void SetManualHolds(IReadOnlyList<bool> heldDice)
        {
            for (var i = 0; i < DiceCount; i++)
            {
                holdMask[i] = heldDice != null && i < heldDice.Count && heldDice[i];
            }
        }


        public GambleResult ResolveManual(int stake, CommanderProfile commander, CommanderAbilitySystem abilities = null, RuleDraftSystem rules = null, int waveIndex = 0, int towerRollCost = 0, int bossBounty = 0)
        {
            if (State == GambleState.Rolling || State == GambleState.Resolving)
            {
                return null;
            }

            var result = ResolveCurrent(Mathf.Max(1, stake), commander, abilities, rules, waveIndex, towerRollCost, bossBounty);
            ResetSessionFlags();
            return result;
        }

        public GambleResult Resolve(int stake, CommanderProfile commander, CommanderAbilitySystem abilities = null, RuleDraftSystem rules = null, int waveIndex = 0, int towerRollCost = 0, int bossBounty = 0)
        {
            if (State == GambleState.Rolling || State == GambleState.Resolving) return null;

            stake = Mathf.Max(1, stake);
            BeginRoll(abilities);
            RollUnheld();
            State = GambleState.Holding;

            var rerolls = PrepFreeRerolls
                + (abilities != null ? abilities.ConsumeFreeRerollsForGamble() : 0)
                + (rules != null ? rules.PrepRerollBonus : 0);
            for (var i = 0; i < rerolls; i++) RerollTowardMostCommonFace();

            if (abilities != null && abilities.TryGrantOttugiRevive(EvaluateRank(dice), this))
            {
                for (var i = 0; i < CommanderAbilitySystem.OttugiReviveRerolls; i++) RerollTowardMostCommonFace();
            }

            var result = ResolveCurrent(stake, commander, abilities, rules, waveIndex, towerRollCost, bossBounty);
            ResetSessionFlags();
            return result;
        }

        public void SetSeed(int seed)
        {
            deterministicRandom = new System.Random(seed);
        }

        public void ClearSeed()
        {
            deterministicRandom = null;
        }

        public bool RollChance(float probability)
        {
            probability = Mathf.Clamp01(probability);
            if (probability <= 0f) return false;
            if (probability >= 1f) return true;
            return (deterministicRandom != null ? deterministicRandom.NextDouble() : UnityEngine.Random.value) < probability;
        }

        public int RollExpectedCount(float expected)
        {
            expected = Mathf.Max(0f, expected);
            var whole = Mathf.FloorToInt(expected);
            return whole + (RollChance(expected - whole) ? 1 : 0);
        }

        public bool TryReviveManual(CommanderAbilitySystem abilities)
        {
            if (manualFreeRerollsRemaining > 0 || abilities == null) return false;
            var rank = EvaluateRank(dice);
            if (!abilities.TryGrantOttugiRevive(rank, this)) return false;
            manualFreeRerollsRemaining = CommanderAbilitySystem.OttugiReviveRerolls;
            State = GambleState.Holding;
            return true;
        }


        public void SetSettlementBalanceBeforeStake(int balanceBeforeStake)
        {
            settlementBalanceBeforeStake = Mathf.Max(0, balanceBeforeStake);
        }


        public void SetFaceBias(int face, float probability)
        {
            if (face < MinFace || face > MaxFace || probability <= 0f)
            {
                ClearFaceBias();
                return;
            }

            biasedFace = face;
            biasedFaceProbability = Mathf.Clamp(probability, 0f, 0.999999f);
        }

        public void ClearFaceBias()
        {
            biasedFace = 0;
            biasedFaceProbability = 0f;
        }

        public bool SetDie(int index, int face)
        {
            if (index < 0 || index >= DiceCount || face < MinFace || face > MaxFace)
            {
                return false;
            }

            dice[index] = face;
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool DebugForceDiceFaces(int first, int second, int third, int fourth, int fifth)
        {
            var values = new[] { first, second, third, fourth, fifth };
            for (var i = 0; i < values.Length; i++)
            {
                if (values[i] < MinFace || values[i] > MaxFace) return false;
            }
            for (var i = 0; i < values.Length; i++) dice[i] = values[i];
            State = GambleState.Holding;
            return true;
        }
#endif

        public static YahtzeeRank EvaluateRank(IReadOnlyList<int> diceValues)
        {
            if (diceValues == null || diceValues.Count != DiceCount)
            {
                return YahtzeeRank.None;
            }

            var counts = new int[MaxFace + 1];
            var uniqueValues = 0;
            var minValue = MaxFace;
            var maxValue = MinFace;
            var bestGroup = 0;
            for (var i = 0; i < diceValues.Count; i++)
            {
                var value = diceValues[i];
                if (value < MinFace || value > MaxFace)
                {
                    return YahtzeeRank.None;
                }

                if (counts[value] == 0)
                {
                    uniqueValues++;
                    minValue = Mathf.Min(minValue, value);
                    maxValue = Mathf.Max(maxValue, value);
                }

                counts[value]++;
                bestGroup = Mathf.Max(bestGroup, counts[value]);
            }

            if (bestGroup == 5)
            {
                return YahtzeeRank.Yahtzee;
            }

            if (bestGroup == 4)
            {
                return YahtzeeRank.FourOfAKind;
            }

            if (uniqueValues == 5 && maxValue - minValue == 4)
            {
                return YahtzeeRank.Straight;
            }

            var pairCount = 0;
            var hasTriple = false;
            for (var face = MinFace; face <= MaxFace; face++)
            {
                if (counts[face] == 3)
                {
                    hasTriple = true;
                }
                else if (counts[face] == 2)
                {
                    pairCount++;
                }
            }

            if (hasTriple && uniqueValues == 2)
            {
                return YahtzeeRank.FullHouse;
            }

            if (hasTriple)
            {
                return YahtzeeRank.Triple;
            }

            if (pairCount == 2)
            {
                return YahtzeeRank.TwoPair;
            }

            if (pairCount == 1)
            {
                return YahtzeeRank.OnePair;
            }

            return YahtzeeRank.None;
        }

        public static float GetMultiplier(YahtzeeRank rank)
        {
            var index = Mathf.Clamp((int)rank, 0, Multipliers.Length - 1);
            return Multipliers[index];
        }

        public static int CalculatePayout(int stake, YahtzeeRank rank)
        {
            return Mathf.RoundToInt(Mathf.Max(0, stake) * Mathf.Max(0f, GetMultiplier(rank)));
        }

        public static float CalculateMultiplier(int stake, YahtzeeRank rank, CommanderProfile commander)
        {
            var multiplier = GetMultiplier(rank);
            if (commander == null)
            {
                return Mathf.Max(0f, multiplier);
            }

            switch (commander.Archetype)
            {
                case CommanderArchetype.Jackpot:
                    if (rank == YahtzeeRank.Yahtzee || rank == YahtzeeRank.FourOfAKind)
                    {
                        multiplier += LuckyPassiveBonus;
                    }
                    break;
            }

            return Mathf.Max(0f, multiplier);
        }

        public static float CalculateMultiplier(int stake, YahtzeeRank rank, CommanderProfile commander, RuleDraftSystem rules)
        {
            var multiplier = CalculateMultiplier(stake, rank, commander);
            if (rules == null)
            {
                return multiplier;
            }

            var rankIndex = Mathf.Clamp((int)rank, 0, rules.PayoutBonusByRank.Length - 1);
            multiplier *= 1f + rules.PayoutBonusFlat + rules.PayoutBonusByRank[rankIndex];
            return Mathf.Max(0f, multiplier);
        }

        public static int CalculatePayout(int stake, YahtzeeRank rank, CommanderProfile commander)
        {
            return Mathf.RoundToInt(Mathf.Max(0, stake) * CalculateMultiplier(stake, rank, commander));
        }

        public static int CalculatePayout(int stake, YahtzeeRank rank, CommanderProfile commander, RuleDraftSystem rules)
        {
            return Mathf.RoundToInt(Mathf.Max(0, stake) * CalculateMultiplier(stake, rank, commander, rules));
        }

        public static int CalculateReturn(int stake, YahtzeeRank rank, CommanderProfile commander)
        {
            var payout = CalculatePayout(stake, rank, commander);
            if (commander != null && commander.Archetype == CommanderArchetype.Downside && payout < stake)
            {
                payout += Mathf.RoundToInt((stake - payout) * NojangPassiveRefundRate);
            }

            return Mathf.Max(0, payout);
        }

        public static int CalculateReturn(int stake, YahtzeeRank rank, CommanderProfile commander, RuleDraftSystem rules)
        {
            var payout = CalculatePayout(stake, rank, commander, rules);
            if (commander != null && commander.Archetype == CommanderArchetype.Downside && payout < stake)
            {
                payout += Mathf.RoundToInt((stake - payout) * NojangPassiveRefundRate);
            }

            if (rules != null && rules.BetRefundOnLoss > 0f && payout < stake)
            {
                payout += Mathf.RoundToInt((stake - payout) * rules.BetRefundOnLoss);
            }

            return Mathf.Max(0, payout);
        }

        private void BeginRoll(CommanderAbilitySystem abilities)
        {
            State = GambleState.Rolling;
            ClearFaceBias();
            abilities?.ConfigureFaceBiasForGamble(this);
            for (var i = 0; i < DiceCount; i++)
            {
                holdMask[i] = false;
            }
        }

        private void RollUnheld()
        {
            for (var i = 0; i < DiceCount; i++)
            {
                if (!holdMask[i])
                {
                    dice[i] = RollDie();
                }
            }

            GameCueBus.Emit(CueKind.DiceRoll, Vector2.zero);
        }

        private int RollDie()
        {
            if (biasedFace >= MinFace && biasedFace <= MaxFace && biasedFaceProbability > 0f)
            {
                var sample = deterministicRandom != null ? deterministicRandom.NextDouble() : UnityEngine.Random.value;
                if (sample < biasedFaceProbability)
                {
                    return biasedFace;
                }

                var normalized = (sample - biasedFaceProbability) / (1d - biasedFaceProbability);
                var otherFaceIndex = Mathf.Clamp((int)(normalized * (MaxFace - MinFace)), 0, 4);
                return otherFaceIndex >= biasedFace - MinFace ? otherFaceIndex + 2 : otherFaceIndex + 1;
            }

            return deterministicRandom != null ? deterministicRandom.Next(MinFace, MaxFace + 1) : UnityEngine.Random.Range(MinFace, MaxFace + 1);
        }

        private void RerollTowardMostCommonFace()
        {
            var bestFace = MinFace;
            var bestCount = -1;
            for (var face = MinFace; face <= MaxFace; face++)
            {
                var count = CountFace(face);
                if (count > bestCount)
                {
                    bestCount = count;
                    bestFace = face;
                }
            }

            for (var i = 0; i < DiceCount; i++)
            {
                holdMask[i] = dice[i] == bestFace;
            }

            RollUnheld();
        }

        private int CountBestGroup()
        {
            var best = 0;
            for (var face = MinFace; face <= MaxFace; face++)
            {
                best = Mathf.Max(best, CountFace(face));
            }

            return best;
        }

        private int CountFace(int face)
        {
            var count = 0;
            for (var i = 0; i < DiceCount; i++)
            {
                if (dice[i] == face)
                {
                    count++;
                }
            }

            return count;
        }

        private GambleResult ResolveCurrent(int stake, CommanderProfile commander, CommanderAbilitySystem abilities, RuleDraftSystem rules, int waveIndex, int towerRollCost, int bossBounty)
        {
            State = GambleState.Resolving;
            ApplyJanggoNoSixRelief(abilities);
            var result = EvaluateWithCommanderRecovery(stake, commander, abilities);
            rules?.ApplyConfirmedDiceRoll(result, waveIndex, towerRollCost, bossBounty);
            abilities?.ApplyPreSettlementModifiers(result, this);
            rules?.ApplyGambleSettlement(result);
            if (abilities != null)
            {
                abilities.ApplySettlementModifiers(result, this, manualFreeRerollsRemaining);
            }
            else if (commander != null)
            {
                ApplyCommanderPassive(result, commander);
            }

            State = GambleState.Payout;
            GambleResolved?.Invoke(result);
            OnGambleResolved?.Invoke(result.Rank, result.Stake, result.ReturnAmount, false);
            State = GambleState.Idle;
            return result;
        }

        private void ApplyJanggoNoSixRelief(CommanderAbilitySystem abilities)
        {
            if (abilities == null || CountFace(CommanderAbilitySystem.JANGGO_LOAD_FACE) > 0
                || !RollChance(abilities.GetJanggoSwapProbability()))
            {
                return;
            }

            var index = -1;
            var lowest = int.MaxValue;
            for (var i = 0; i < DiceCount; i++)
            {
                if (!holdMask[i] && dice[i] < lowest)
                {
                    lowest = dice[i];
                    index = i;
                }
            }

            if (index >= 0) dice[index] = CommanderAbilitySystem.JANGGO_LOAD_FACE;
        }

        private int FindFirstUnheldDie()
        {
            for (var i = 0; i < DiceCount; i++)
            {
                if (!holdMask[i]) return i;
            }

            return -1;
        }

        private GambleResult EvaluateWithCommanderRecovery(int stake, CommanderProfile commander, CommanderAbilitySystem abilities)
        {
            var result = Evaluate(stake);
            if (commander == null || commander.Archetype != CommanderArchetype.ExtraRoll || abilities == null
                || !abilities.ShouldTriggerRecovery(result.Rank, this))
            {
                return result;
            }

            abilities.NotifyRecoveryTriggered();
            for (var i = 0; i < DiceCount; i++)
            {
                if (!holdMask[i]) dice[i] = RollDie();
            }

            return Evaluate(stake);
        }

        private void RerollFacesAtOrBelow(int threshold)
        {
            threshold = Mathf.Clamp(threshold, MinFace, MaxFace);
            for (var i = 0; i < DiceCount; i++)
            {
                if (dice[i] <= threshold)
                {
                    dice[i] = RollDie();
                }
            }
        }

        private GambleResult Evaluate(int stake)
        {
            var sorted = CopySortedDice();
            var rank = EvaluateRank(sorted);
            var multiplier = GetMultiplier(rank);
            return new GambleResult
            {
                Rank = rank,
                Stake = stake,
                BalanceBeforeStake = Mathf.Max(stake, settlementBalanceBeforeStake),
                Dice = sorted,
                Pattern = GetPatternName(rank),
                Multiplier = multiplier,
                Payout = Mathf.RoundToInt(stake * multiplier)
            };
        }

        private int[] CopySortedDice()
        {
            var sorted = new int[DiceCount];
            Array.Copy(dice, sorted, DiceCount);
            Array.Sort(sorted);
            return sorted;
        }

        public static string GetPatternName(YahtzeeRank rank)
        {
            switch (rank)
            {
                case YahtzeeRank.OnePair:
                    return "One Pair";
                case YahtzeeRank.TwoPair:
                    return "Two Pair";
                case YahtzeeRank.Triple:
                    return "Triple";
                case YahtzeeRank.FullHouse:
                    return "Full House";
                case YahtzeeRank.Straight:
                    return "Straight";
                case YahtzeeRank.FourOfAKind:
                    return "Four Kind";
                case YahtzeeRank.Yahtzee:
                    return "Yahtzee";
                default:
                    return "None";
            }
        }

        private static void ApplyCommanderPassive(GambleResult result, CommanderProfile commander)
        {
            result.Multiplier = CalculateMultiplier(result.Stake, result.Rank, commander);
            result.Payout = Mathf.RoundToInt(result.Stake * result.Multiplier);
            if (commander.Archetype == CommanderArchetype.Downside)
            {
                ApplyRefund(result, NojangPassiveRefundRate);
            }
        }

        private void RollAll()
        {
            for (var i = 0; i < DiceCount; i++)
            {
                dice[i] = RollDie();
            }
        }

        private void ResetSessionFlags()
        {
            for (var i = 0; i < DiceCount; i++)
            {
                holdMask[i] = false;
            }

            ClearFaceBias();
            settlementBalanceBeforeStake = 0;
            manualFreeRerollsRemaining = 0;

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


        /// <summary>Reserves an entry without consuming the wave charge.</summary>
        public bool TryOpenGambleEntry()
        {
            if (hasOpenGambleEntry || !HasGambleChargeLeft)
            {
                if (!HasGambleChargeLeft)
                {
                    GameCueBus.Emit(CueKind.GambleLocked, Vector2.zero);
                }
                return false;
            }

            hasOpenGambleEntry = true;
            openGambleEntryCommitted = false;
            return true;
        }

        /// <summary>Consumes the reserved entry when the player confirms the result.</summary>
        public bool TryCommitOpenGambleEntry()
        {
            if (!hasOpenGambleEntry || openGambleEntryCommitted || !HasGambleChargeLeft)
            {
                return false;
            }

            GamblesAvailable--;
            openGambleEntryCommitted = true;
            return true;
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            OnGambleResolved = null;
            GambleResolved = null;
        }
    }
}
