using BigInteger = System.Numerics.BigInteger;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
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
            // The actual kill settlement already emits its credited gold and existing coin drop.
        }
    }

    public sealed class FireSaleBehavior : RuleBehaviorBase
    {
        public override string Key => "FireSale";
        // Quote/transaction policy owns the coupon. No roll-cost modifiers.
        internal static float Discount(RuleDefinition rule, BigInteger waves) => 0f;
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

            var reward = ((ExactRational)args.WaveIndex / ExactRational.FromSingle(rule.EffectParam)).Floor() + Math.Sign(rule.EffectParam);
            args.AttackFrame.GoldReward += reward;
            // Successful credit emits the existing coin feedback in TowerCombat.
        }
    }

    public sealed class AssetHolderBehavior : RuleBehaviorBase
    {
        public override string Key => "AssetHolder";
        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.EconomyFrame == null) return;
            args.EconomyFrame.GoldReward += context.Runtime.Preparation.ClearAssetCredit(context.Runtime.Preparation.Investment);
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

            // Approved #58 is snapshotted and consumed by RuleDraftSystem / RunSettlement.
            // It no longer contributes gold-proportional mitigation.
        }
    }

    public sealed class SpenderBehavior : RuleBehaviorBase
    {
        public override string Key => "Spender";
        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            mods.TowerDamageMultiplier *= 1f + context.Runtime.Preparation.ActiveSpender.ToSingle();
        }
        // Typed, actual-money ledger hooks replace the broad trigger accumulation.
    }

    public sealed class RichGuardBehavior : RuleBehaviorBase
    {
        public override string Key => "RichGuard";
        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            mods.TowerDamageMultiplier *= 1f + context.Runtime.Preparation.RichBonus.ToSingle();
        }
        // Typed, actual-money ledger hooks replace the broad trigger accumulation.
    }

    public sealed class AlchemyBehavior : RuleBehaviorBase
    {
        public override string Key => "Alchemy";
        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            mods.TowerDamageMultiplier *= 1f + context.Runtime.Preparation.ActiveAlchemy.ToSingle();
        }
        // Typed, actual-money ledger hooks replace the broad trigger accumulation.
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

            var outcome = ResolveMultiplier(rule.EffectParam, rule.EffectValue, args.PayoutFrame.GetRoll(rule.RuleId));
            args.PayoutFrame.SpikeMultiplier *= outcome;
            args.PayoutFrame.RecordFactor(rule.RuleId, outcome == 0f ? "룰렛 · 실제 배당 무지급" : outcome == 1f ? "룰렛 · 기본 배당 유지" : "룰렛 · 실제 배당 ×" + outcome.ToString("0.##"));
            context.EmitConfiguredTel(args.WorldPosition, outcome);
        }
    }

}
