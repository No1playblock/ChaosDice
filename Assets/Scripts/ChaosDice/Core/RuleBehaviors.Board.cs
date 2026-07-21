using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public sealed class LuckyHandBehavior : RuleBehaviorBase
    {
        public override string Key => "LuckyHand";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.TowerRollFrame == null || UnityEngine.Random.value >= context.Rule.EffectValue)
            {
                return;
            }

            args.TowerRollFrame.PromoteAtLeast(2);
            context.EmitConfiguredTel(args.WorldPosition, args.TowerRollFrame.ResultLevel);
        }
    }

    public sealed class MergeMasteryBehavior : RuleBehaviorBase
    {
        public override string Key => "MergeMastery";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.MergeFrame == null || args.TargetId == 0 || rule.EffectValue <= 0f || rule.MaxStacks <= 0)
            {
                return;
            }

            var stack = context.RuntimeState.AddStack(RuleRuntimeScope.Tower, rule.RuleId, args.TargetId, 1, rule.MaxStacks);
            var entry = context.RuntimeState.Get(RuleRuntimeScope.Tower, rule.RuleId, args.TargetId);
            entry.DamageMultiplier = Mathf.Pow(rule.EffectValue, stack);
            context.RuntimeState.Set(RuleRuntimeScope.Tower, rule.RuleId, args.TargetId, entry);
            context.EmitConfiguredTel(args.WorldPosition, stack);
        }
    }

    public sealed class MassProduceBehavior : RuleBehaviorBase
    {
        public override string Key => "MassProduce";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null)
            {
                return;
            }

            mods.TowerRollCostMultiplier *= 1f - rule.EffectValue * context.RuntimeState.Get(rule.RuleId).StackCount;
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.TowerRollFrame == null)
            {
                return;
            }

            var entry = context.RuntimeState.Get(rule.RuleId);
            entry.StackCount++;
            entry.ResetFlags |= RuleRuntimeReset.OnWaveEnd;
            context.RuntimeState.Set(rule.RuleId, entry);
            context.EmitConfiguredTel(args.WorldPosition, entry.StackCount);
        }
    }

    public sealed class CloneCatBehavior : RuleBehaviorBase
    {
        public override string Key => "CloneCat";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.MergeFrame == null || UnityEngine.Random.value >= context.Rule.EffectValue)
            {
                return;
            }

            args.MergeFrame.PreserveMaterial = true;
            context.EmitConfiguredTel(args.WorldPosition, context.Rule.EffectValue);
        }
    }

    public sealed class GoldenHandBehavior : RuleBehaviorBase
    {
        public override string Key => "GoldenHand";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.TowerRollFrame == null || UnityEngine.Random.value >= context.Rule.EffectValue)
            {
                return;
            }

            args.TowerRollFrame.PromoteAtLeast(args.TowerRollFrame.BaseLevel + Math.Sign(args.TowerRollFrame.BaseLevel));
            context.EmitConfiguredTel(args.WorldPosition, args.TowerRollFrame.ResultLevel);
        }
    }

    public sealed class BoardTranscendBehavior : RuleBehaviorBase
    {
        public override string Key => "BoardTranscend";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule != null && rule.EffectValue > 0f)
            {
                mods.TowerDamageMultiplier *= Mathf.Pow(rule.EffectValue, context.RuntimeState.Get(rule.RuleId).StackCount);
            }
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.MergeFrame == null)
            {
                return;
            }

            var entry = context.RuntimeState.Get(rule.RuleId);
            entry.StackCount++;
            context.RuntimeState.Set(rule.RuleId, entry);
            context.EmitConfiguredTel(args.WorldPosition, entry.StackCount);
        }
    }

}
