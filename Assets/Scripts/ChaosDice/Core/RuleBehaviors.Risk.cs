namespace ChaosDice
{
    public sealed class HighRollerBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "HighRoller";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.PayoutFrame == null) return;
            args.PayoutFrame.DeterministicMultiplier *= context.Rule.EffectValue;
            context.EmitTel(args.WorldPosition, context.Rule.EffectValue);
        }
    }

    public sealed class MartingaleBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior, IRulePayoutResolvedBehavior
    {
        public override string Key => "Martingale";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.PayoutFrame == null) return;
            var losses = context.Runtime.Get(context.Rule.RuleId).StackCount;
            args.PayoutFrame.DeterministicMultiplier *= 1f + context.Rule.EffectValue * losses;
            if (losses > 0) context.EmitTel(args.WorldPosition, losses);
        }

        public void OnPayoutResolved(RuleContext context, RuleTriggerArgs args)
        {
            if (!args.CommitState) return;
            var entry = context.Runtime.Get(context.Rule.RuleId);
            if (args.Amount < 0)
            {
                var next = entry.StackCount + 1;
                var maximum = context.Rule.MaxStacks;
                entry.StackCount = maximum > 0 && next > maximum ? maximum : next;
            }
            else
            {
                entry.StackCount = 0;
            }

            context.Runtime.Set(context.Rule.RuleId, entry);
        }
    }

    public sealed class AllInRewardBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "AllInReward";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.PayoutFrame == null) return;
            args.PayoutFrame.DeterministicMultiplier *= context.Rule.EffectValue;
            context.EmitTel(args.WorldPosition, context.Rule.EffectValue);
        }
    }

    public sealed class BrinkBehavior : RuleBehaviorBase
    {
        public override string Key => "Brink";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            if (context.Runtime.CurrentGold <= context.Rule.ConditionParam)
            {
                mods.KillRewardMultiplier *= context.Rule.EffectValue;
            }
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            context.EmitTel(args.WorldPosition, context.Rule.EffectValue);
        }
    }
}
