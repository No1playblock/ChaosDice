using UnityEngine;

namespace ChaosDice
{
    public sealed class UpgradeRewindBehavior : RuleBehaviorBase, IRuleUpgradeSuppressBehavior
    {
        public override string Key => "UpgradeRewind";

        // Keep the established trigger handler seam intact; loss suppression uses the capability interface below.
        public override void OnTrigger(RuleContext context, RuleTriggerArgs args) { }

        public bool TrySuppressLoss(RuleContext context, in UpgradeLossQuery query)
        {
            var rule = context.Rule;
            if (rule == null || query.LossAxis == AxisKind.None || UnityEngine.Random.value >= rule.EffectValue)
            {
                return false;
            }

            context.EmitConfiguredTel(Vector2.zero, rule.EffectValue);
            return true;
        }
    }

    public sealed class UpgradeMasteryBehavior : RuleBehaviorBase
    {
        public override string Key => "UpgradeMastery";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.UpgradeFrame == null || args.TargetId == 0 || rule.EffectValue <= 1f)
            {
                return;
            }

            var maxStacks = rule.MaxStacks > 0 ? rule.MaxStacks : 30;
            var before = context.RuntimeState.Get(RuleRuntimeScope.Tower, rule.RuleId, args.TargetId).StackCount;
            var stack = context.RuntimeState.AddStack(RuleRuntimeScope.Tower, rule.RuleId, args.TargetId, 1, maxStacks);
            if (stack > before)
            {
                args.UpgradeFrame.ExtraGainMult += rule.EffectValue - 1f;
                context.EmitConfiguredTel(args.WorldPosition, stack);
            }
        }
    }

    public sealed class MassProduceBehavior : RuleBehaviorBase
    {
        public override string Key => "MassProduce";
        // Transaction policy handles this effect without a generic trigger or legacy stack.
    }

    public sealed class ThriftyMerchantBehavior : RuleBehaviorBase
    {
        public override string Key => "ThriftyMerchant";
        // Transaction policy handles this effect without a generic trigger or legacy stack.
    }

    public sealed class OneHeartBehavior : RuleBehaviorBase
    {
        public override string Key => "OneHeart";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue <= 1f)
            {
                return;
            }

            mods.TowerAttackSpeedMultiplier *= Mathf.Pow(rule.EffectValue, context.RuntimeState.Get(rule.RuleId).StackCount);
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.UpgradeFrame == null || args.TargetId == 0)
            {
                return;
            }

            var towerEntry = context.RuntimeState.Get(RuleRuntimeScope.Tower, rule.RuleId, args.TargetId);
            if (towerEntry.StackCount > 0)
            {
                return;
            }

            towerEntry.StackCount = 1;
            context.RuntimeState.Set(RuleRuntimeScope.Tower, rule.RuleId, args.TargetId, towerEntry);
            var global = context.RuntimeState.Get(rule.RuleId);
            global.StackCount = Mathf.Min(rule.MaxStacks > 0 ? rule.MaxStacks : SlotLayout.Count, global.StackCount + 1);
            context.RuntimeState.Set(rule.RuleId, global);
            args.UpgradeFrame.GlobalSpeedAdd += rule.EffectValue - 1f;
            context.EmitConfiguredTel(args.WorldPosition, global.StackCount);
        }
    }

    public sealed class TwinBranchBehavior : RuleBehaviorBase
    {
        public override string Key => "TwinBranch";
        // Transaction policy handles this effect without a generic trigger or legacy stack.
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
            if (rule == null || args.UpgradeFrame == null)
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
