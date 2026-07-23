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

            var outcome = ResolveMultiplier(rule.EffectParam, rule.EffectValue, args.PayoutFrame.GetRoll(rule.RuleId));
            args.PayoutFrame.SpikeMultiplier *= outcome;
            context.EmitConfiguredTel(args.WorldPosition, outcome);
        }
    }

}
