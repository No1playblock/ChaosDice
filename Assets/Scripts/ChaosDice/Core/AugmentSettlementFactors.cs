using System;
using System.Collections.Generic;
using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice
{
    public enum AugmentSettlementKind { Explanation, Income, Adjustment }
    public readonly struct AugmentSettlementFactor
    {
        public readonly int RuleId;
        public readonly string Text;
        public readonly string Label;
        public readonly BigInteger Amount;
        public readonly AugmentSettlementKind Kind;
        public AugmentSettlementFactor(int ruleId, string text)
        { RuleId = ruleId; Text = text; Label = text; Amount = 0; Kind = AugmentSettlementKind.Explanation; }
        public AugmentSettlementFactor(int ruleId, string label, BigInteger amount)
        { RuleId = ruleId; Label = label; Amount = amount; Kind = amount.Sign < 0 ? AugmentSettlementKind.Adjustment : AugmentSettlementKind.Income;
          Text = label + " " + (amount.Sign >= 0 ? "+" : "") + amount.ToString("N0"); }
    }
    public static class AugmentSettlementFactors
    {
        public static event Action<GambleResult> Confirmed;
        public static event Action Cleared;
        public static GambleResult LastConfirmed { get; private set; }
        public static IReadOnlyList<AugmentSettlementFactor> Combine(IReadOnlyList<AugmentSettlementFactor> first, IReadOnlyList<AugmentSettlementFactor> second)
        {
            var values = new List<AugmentSettlementFactor>();
            if (first != null) values.AddRange(first);
            if (second != null) values.AddRange(second);
            return Array.AsReadOnly(values.ToArray());
        }
        public static IReadOnlyList<AugmentSettlementFactor> Capture(GambleResult result, RuleDraftSystem rules)
        {
            var factors = new List<AugmentSettlementFactor>();
            if (result != null && result.AugmentFactors != null)
                foreach (var row in result.AugmentFactors)
                    if (row.Kind == AugmentSettlementKind.Explanation &&
                        (result.IncomeRows == null || !System.Linq.Enumerable.Any(result.IncomeRows, r => r.RuleId == row.RuleId))) factors.Add(row);
            if (result != null && result.IncomeRows != null) factors.InsertRange(0, result.IncomeRows);
            if (rules == null || result == null) return Array.AsReadOnly(factors.ToArray());
            if (rules.HasRule(61))
                factors.Add(new AugmentSettlementFactor(61, "연금술 · 다음 웨이브 피해 +" + ((rules.Preparation.MaximumLossRatio * rules.Preparation.Tuning.AlchemyMax).ToSingle() * 100f).ToString("0.##") + "%"));
            if (rules.HasRule(66))
                factors.Add(new AugmentSettlementFactor(66, "파산직전 · 준비 순도박손실 " + BigInteger.Max(0, -rules.Preparation.GambleDelta) + " · 개전 견적에서 자격 확정"));
            return Array.AsReadOnly(factors.ToArray());
        }
        public static void Publish(GambleResult result)
        {
            if (result == null) return;
            LastConfirmed = result;
            Confirmed?.Invoke(result);
        }
        public static void ResetRun() { LastConfirmed = null; Cleared?.Invoke(); }
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents() { Confirmed = null; Cleared = null; LastConfirmed = null; }
    }
}
