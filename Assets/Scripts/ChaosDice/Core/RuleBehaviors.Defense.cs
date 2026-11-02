using UnityEngine;

namespace ChaosDice
{
    public sealed class FlawlessSealBehavior : RuleBehaviorBase
    {
        public override string Key => "FlawlessSeal";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.EconomyFrame == null) return;
            var remainingBonus = context.Rule.EffectValue - 1f;
            args.EconomyFrame.ClearRewardMultiplier *= 1f + remainingBonus / (1f + context.Runtime.WaveLeakDamage);
            context.EmitTel(args.WorldPosition, args.EconomyFrame.ClearRewardMultiplier);
        }
    }

    public sealed class TauntWallBehavior : RuleBehaviorBase, IRuleEnemyNearBaseBehavior
    {
        public override string Key => "TauntWall";

        public void OnEnemyNearBase(RuleContext context, int enemyId, Vector2 worldPosition)
        {
            var entry = context.Runtime.Get(RuleRuntimeScope.Enemy, context.Rule.RuleId, enemyId);
            if (entry.Flag) return;
            entry.Flag = true;
            entry.DamageTakenMultiplier = context.Rule.EffectValue;
            context.Runtime.Set(RuleRuntimeScope.Enemy, context.Rule.RuleId, enemyId, entry);
            context.EmitTel(worldPosition, context.Rule.EffectValue);
        }
    }

    public sealed class UndyingCoreBehavior : RuleBehaviorBase, IRuleBaseLethalBehavior
    {
        public override string Key => "UndyingCore";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var stacks = context.Runtime.Get(context.Rule.RuleId).StackCount;
            if (stacks > 0) mods.TowerDamageMultiplier *= Mathf.Pow(context.Rule.EffectValue, stacks);
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            context.Runtime.AddStack(context.Rule.RuleId, 1, context.Rule.MaxStacks);
            if (args.EconomyFrame != null)
            {
                args.EconomyFrame.BaseRepairPercent += context.Rule.EffectParam;
            }
            context.EmitTel(args.WorldPosition, context.Runtime.Get(context.Rule.RuleId).StackCount);
        }

        public bool TryPreventLethal(RuleContext context, int incomingDamage, Vector2 worldPosition)
        {
            var entry = context.Runtime.Get(context.Rule.RuleId);
            if (entry.Flag || incomingDamage <= 0) return false;
            entry.Flag = true;
            context.Runtime.Set(context.Rule.RuleId, entry);
            RuleCombatVisuals.Publish(new RuleCombatVisualSignal(72, worldPosition, 0, 0, 0, RuleCombatVisuals.NextAttack()));
            return true;
        }
    }
}
