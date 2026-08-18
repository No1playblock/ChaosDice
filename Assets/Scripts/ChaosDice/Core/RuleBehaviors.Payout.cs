using UnityEngine;

namespace ChaosDice
{
    public sealed class JackpotBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "Jackpot";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.PayoutFrame == null || args.PayoutFrame.GetRoll(context.Rule.RuleId) >= context.Rule.EffectParam) return;
            args.PayoutFrame.SpikeMultiplier *= context.Rule.EffectValue;
            context.EmitTel(args.WorldPosition, context.Rule.EffectValue);
        }
    }

    public sealed class BossBetBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "BossBet";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.PayoutFrame == null) return;
            args.PayoutFrame.PayoutBonusSum += context.Rule.EffectValue - 1f;
            context.EmitTel(args.WorldPosition, context.Rule.EffectValue);
        }
    }

    public sealed class JackpotHuntBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "JackpotHunt";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.PayoutFrame == null) return;
            args.PayoutFrame.PayoutBonusSum += context.Rule.EffectValue - 1f;
            context.EmitTel(args.WorldPosition, context.Rule.EffectValue);
        }
    }

    public sealed class HandEchoBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "HandEcho";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.PayoutFrame == null) return;
            var entry = context.Runtime.Get(context.Rule.RuleId);
            // StackCount is intentionally reused as the previous hand-tier slot, not a stack count.
            var previousTier = entry.StackCount;
            if (args.HandTier != 0 && args.HandTier == previousTier)
            {
                args.PayoutFrame.PayoutBonusSum += context.Rule.EffectValue;
                context.EmitTel(Vector2.zero, args.HandTier);
            }

            if (args.CommitState)
            {
                entry.StackCount = args.HandTier;
                context.Runtime.Set(context.Rule.RuleId, entry);
            }
        }
    }

    // InterestRate is consumed centrally by RuleDraftSystem.GetWaveClearInterest.
    public sealed class InterestBehavior : RuleBehaviorBase
    {
        public override string Key => "Interest";
    }

    public sealed class OpeningJackpotBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "OpeningJackpot";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.PayoutFrame == null) return;
            var interval = Mathf.Max(1, Mathf.RoundToInt(context.Rule.EffectParam));
            var round = Mathf.Max(0, args.WaveIndex - 1) / interval;
            var entry = context.Runtime.Get(context.Rule.RuleId);
            if (entry.Flag && entry.Counter == round) return;
            args.PayoutFrame.PayoutBonusSum += context.Rule.EffectValue - 1f;
            context.EmitTel(args.WorldPosition, context.Rule.EffectValue);
            if (!args.CommitState) return;
            entry.Flag = true;
            entry.Counter = round;
            context.Runtime.Set(context.Rule.RuleId, entry);
        }
    }

    public sealed class MegaJackpotBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "MegaJackpot";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.PayoutFrame == null || args.PayoutFrame.GetRoll(context.Rule.RuleId) >= context.Rule.EffectParam) return;
            args.PayoutFrame.SpikeMultiplier *= context.Rule.EffectValue;
            context.EmitTel(args.WorldPosition, context.Rule.EffectValue);
        }
    }

    public sealed class JackpotRushBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "JackpotRush";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.PayoutFrame == null) return;
            args.PayoutFrame.PayoutBonusSum += context.Rule.EffectValue * args.StakeRatio;
            context.EmitTel(args.WorldPosition, context.Rule.EffectValue);
        }
    }
}
