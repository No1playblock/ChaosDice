using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice
{
    // Display-only ordered prefix attribution. Never awards gold, invokes a producer,
    // or rolls randomness. Prefix differences telescope despite final rounding/caps.
    internal sealed class GambleIncomeTrace
    {
        private sealed class Prefix
        {
            internal int Id; internal string Label;
            internal BigInteger Payout, Refund, Gold;
            internal float Factor = 1f, RefundRate;
        }
        private readonly List<Prefix> prefixes = new List<Prefix>();
        private readonly BigInteger stake, originalPayout, originalRefund;
        internal GambleIncomeTrace(GambleResult result, IReadOnlyList<AugmentSettlementFactor> dice)
        {
            stake = result.Stake; originalPayout = result.Payout; originalRefund = result.Refund;
            var cash = result.RuleGoldReward;
            if (dice != null) foreach (var row in dice) if (row.Kind != AugmentSettlementKind.Explanation) cash -= row.Amount;
            prefixes.Add(new Prefix { Payout = originalPayout, Refund = originalRefund, Gold = cash });
            if (dice != null) foreach (var row in dice) if (row.Kind != AugmentSettlementKind.Explanation)
                Observe(row.RuleId, row.Label, 1f, Last.Gold + row.Amount, 0f);
        }
        private Prefix Last => prefixes[prefixes.Count - 1];
        internal void Observe(int id, string label, float factor, BigInteger gold, float refundRate)
        {
            if (Last.Factor == factor && Last.Gold == gold && Last.RefundRate == refundRate) return;
            prefixes.Add(new Prefix { Id = id, Label = label, Factor = factor, Gold = gold,
                RefundRate = refundRate, Payout = factor == 1f ? originalPayout : GoldMath.RoundProduct(originalPayout, factor), Refund = originalRefund });
        }
        internal void EndRules()
        {
            foreach (var p in prefixes)
                if (p.RefundRate > 0f && p.Payout < stake)
                    p.Refund = BigInteger.Max(p.Refund, GoldMath.RoundProduct(stake - p.Payout, p.RefundRate));
        }
        internal void Rebase(BigInteger basis)
        { foreach (var p in prefixes) p.Payout = p.Factor == 1f ? basis : GoldMath.RoundProduct(basis, p.Factor); }
        internal void ReplacePayout(BigInteger payout)
        { foreach (var p in prefixes) p.Payout = payout; }
        internal void Multiply(float multiplier)
        { foreach (var p in prefixes) p.Payout = GoldMath.RoundProduct(p.Payout, multiplier); }
        internal void Add(BigInteger amount)
        { foreach (var p in prefixes) p.Payout += amount; }
        internal void ClampPayout()
        { foreach (var p in prefixes) p.Payout = BigInteger.Max(0, p.Payout); }
        internal void Refund(float rate)
        {
            foreach (var p in prefixes) if (p.Payout < stake)
                p.Refund = BigInteger.Max(p.Refund, GoldMath.RoundProduct(stake - p.Payout, Mathf.Clamp01(rate)));
        }
        internal void Guard(BigInteger floor, bool reversal, float reversalMultiplier)
        {
            foreach (var p in prefixes)
            {
                var loss = BigInteger.Max(0, stake - p.Payout);
                var recovery = reversal ? GoldMath.RoundProduct(loss, reversalMultiplier) : loss;
                p.Refund = BigInteger.Max(0, BigInteger.Max(p.Payout + p.Refund,
                    BigInteger.Max(floor, p.Payout + recovery)) - p.Payout);
            }
        }
        internal IReadOnlyList<AugmentSettlementFactor> Confirm(GambleResult result, long goldBefore)
        {
            if (Last.Payout != result.Payout || Last.Refund != result.Refund || Last.Gold != result.RuleGoldReward)
            {
                Debug.LogError("Gamble income trace does not match the confirmed producer values.");
                return Array.AsReadOnly(new AugmentSettlementFactor[0]);
            }
            Func<Prefix, BigInteger> credit = p => GoldMath.Credit(goldBefore, p.Payout + p.Refund + p.Gold) - goldBefore;
            var baseline = credit(prefixes[0]);
            var rows = new List<AugmentSettlementFactor>();
            var previous = baseline;
            for (var i = 1; i < prefixes.Count; i++)
            {
                var p = prefixes[i]; var next = credit(p); var amount = next - previous; previous = next;
                var index = rows.FindIndex(r => r.RuleId == p.Id);
                if (index >= 0) { amount += rows[index].Amount; rows.RemoveAt(index); }
                rows.Add(new AugmentSettlementFactor(p.Id, p.Label, amount));
            }
            rows.RemoveAll(r => r.Amount.IsZero);
            result.IncomeBaseline = baseline;
            result.IncomeTraceReconciled = baseline + rows.Aggregate(BigInteger.Zero, (sum, r) => sum + r.Amount) == result.ConfirmedReturnAmount;
            return Array.AsReadOnly(rows.ToArray());
        }
    }
}
