using System;
using System.Collections.Generic;
using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice.BalanceLab
{
    // Chooses among all 32 hold masks by enumerating every outcome of the next legal roll.
    // This is a one-roll expectation, recalculated after each observed roll; settlement
    // remains entirely in YahtzeeGambleSystem/RuleDraftSystem/CommanderAbilitySystem.
    internal static class LabDicePlanner
    {
        internal struct Decision
        {
            public int HoldMask;
            public double CurrentScore, ExpectedScore;
            public bool Reroll;
        }

        internal static Decision Choose(IReadOnlyList<int> dice, BigInteger stake, CommanderProfile commander,
            RuleDraftSystem rules, YahtzeeGambleSystem gamble, bool boardFull)
        {
            var active = new bool[73];
            foreach (var rule in rules.ActiveRules)
                if (rule.RuleId >= 0 && rule.RuleId < active.Length) active[rule.RuleId] = true;
            var original = new int[5];
            var values = new int[5];
            for (var i = 0; i < values.Length; i++) original[i] = values[i] = dice[i];
            var current = Score(values, stake, commander, rules, active, boardFull);
            var best = new Decision { HoldMask = 31, CurrentScore = current, ExpectedScore = current };
            var bias = gamble.BiasedFaceProbability;
            var biasedFace = gamble.BiasedFace;
            for (var mask = 0; mask < 31; mask++)
            {
                Array.Copy(original, values, values.Length);
                var expected = Enumerate(values, 0, mask, 1d, stake, commander, rules, active,
                    boardFull, biasedFace, bias);
                if (expected > best.ExpectedScore + 1e-9)
                {
                    best.HoldMask = mask;
                    best.ExpectedScore = expected;
                }
            }
            best.Reroll = best.HoldMask != 31;
            return best;
        }

        private static double Enumerate(int[] dice, int index, int mask, double probability, BigInteger stake,
            CommanderProfile commander, RuleDraftSystem rules, bool[] active, bool boardFull,
            int biasedFace, float bias)
        {
            if (index == dice.Length) return probability * Score(dice, stake, commander, rules, active, boardFull);
            if ((mask & (1 << index)) != 0)
                return Enumerate(dice, index + 1, mask, probability, stake, commander, rules, active,
                    boardFull, biasedFace, bias);
            var sum = 0d;
            for (var face = 1; face <= 6; face++)
            {
                dice[index] = face;
                var p = biasedFace == 0 ? 1d / 6d
                    : face == biasedFace ? bias : (1d - bias) / 5d;
                sum += Enumerate(dice, index + 1, mask, probability * p, stake, commander,
                    rules, active, boardFull, biasedFace, bias);
            }
            return sum;
        }

        private static double Score(int[] dice, BigInteger stake, CommanderProfile commander,
            RuleDraftSystem rules, bool[] active, bool boardFull)
        {
            var rank = YahtzeeGambleSystem.EvaluateRank(dice);
            var tier = (int)rank;
            var payout = (double)YahtzeeGambleSystem.CalculateMultiplier(stake, rank, commander, rules);
            var six = 0; var one = 0; var low = 0; var sum = 0;
            for (var i = 0; i < dice.Length; i++)
            {
                if (dice[i] == 6) six++;
                if (dice[i] == 1) one++;
                if (dice[i] <= 3) low++;
                sum += dice[i];
            }
            // Active augments give strategic value beyond the core rank payout. These
            // weights guide choices only; they are never used to calculate real rewards.
            if (active[45]) payout = tier <= 3 ? 0d : payout * 1.55d;
            if (active[39]) payout += six * 0.05d;
            if (active[42] && tier >= 3) payout += tier * 0.07d;
            if (active[44] && rank == YahtzeeRank.Yahtzee) payout += 4d;
            if (active[48] && tier >= 5) payout += payout * 0.35d;
            var utility = payout;
            if (active[30]) utility += six * 0.10d;
            if (active[31]) utility += one * 0.05d;
            if (active[32]) utility += sum * 0.01d;
            if (active[33] && six >= 2) utility += 0.65d;
            if (active[34]) utility += low * 0.07d;
            if (active[35] && rank == YahtzeeRank.Yahtzee) utility += 1.5d;
            if (active[36]) utility += sum * 0.015d;
            if (active[37] && tier >= 3 && !boardFull) utility += 1.25d;
            if (active[38]) utility += tier * 0.03d;
            if (active[41] && rank == YahtzeeRank.Straight && !boardFull) utility += 1.25d;
            if (commander != null && commander.Archetype == CommanderArchetype.DiceCraft) utility += six * 0.03d;
            return utility;
        }
    }
}
