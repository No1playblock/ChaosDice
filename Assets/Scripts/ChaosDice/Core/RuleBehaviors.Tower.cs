using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public sealed class HeavyShotBehavior : RuleBehaviorBase
    {
        public override string Key => "HeavyShot";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (!ValidatePositiveParameters(rule, true))
            {
                return;
            }

            mods.TowerDamageMultiplier *= rule.EffectValue;
            mods.TowerAttackSpeedMultiplier *= rule.EffectParam;
        }

        private static bool ValidatePositiveParameters(RuleDefinition rule, bool requireEffectParam)
        {
            if (rule != null && rule.EffectValue > 0f && (!requireEffectParam || rule.EffectParam > 0f))
            {
                return true;
            }

            Debug.LogError("[HeavyShotBehavior] Rule parameters must be positive and come from CSV.");
            return false;
        }
    }

    public sealed class ClawStackBehavior : RuleBehaviorBase
    {
        public override string Key => "ClawStack";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.AttackFrame == null || rule.EffectValue <= 0f || rule.EffectParam <= 0f)
            {
                return;
            }

            var maxStacks = Mathf.RoundToInt(rule.EffectParam);
            var stack = context.RuntimeState.AddStack(RuleRuntimeScope.Enemy, rule.RuleId, args.TargetId, 1, maxStacks);
            var entry = context.RuntimeState.Get(RuleRuntimeScope.Enemy, rule.RuleId, args.TargetId);
            entry.DamageTakenMultiplier = 1f + rule.EffectValue * stack;
            context.RuntimeState.Set(RuleRuntimeScope.Enemy, rule.RuleId, args.TargetId, entry);
            context.EmitConfiguredTel(args.WorldPosition, stack);
        }
    }

    public sealed class HunterInstinctBehavior : RuleBehaviorBase
    {
        public override string Key => "HunterInstinct";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.SourceId == 0 || rule.EffectValue <= 0f || rule.EffectParam <= 0f)
            {
                return;
            }

            var entry = RuleRuntimeEntry.Identity();
            entry.CritChanceAdd = rule.EffectValue;
            entry.ExpiresAt = args.Time + rule.EffectParam;
            context.RuntimeState.Set(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, entry);
            context.EmitConfiguredTel(args.WorldPosition, rule.EffectValue);
        }
    }

    public sealed class ComboRampBehavior : RuleBehaviorBase
    {
        public override string Key => "ComboRamp";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.AttackFrame == null || rule.EffectValue <= 0f || rule.MaxStacks <= 0)
            {
                return;
            }

            var previous = context.RuntimeState.Get(RuleRuntimeScope.Tower,rule.RuleId,args.SourceId);
            var appliedBeforeTrigger = previous.DamageMultiplier > 0f ? previous.DamageMultiplier : 1f;
            var stack = context.RuntimeState.AddStack(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, 1, rule.MaxStacks);
            var entry = context.RuntimeState.Get(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId);
            entry.DamageMultiplier = 1f + rule.EffectValue * stack;
            entry.ResetFlags |= RuleRuntimeReset.OnIdle;
            context.RuntimeState.Set(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, entry);
            // PrepareAttack already multiplied the previous runtime stack. Apply only the change.
            args.AttackFrame.DamageMultiplier *= entry.DamageMultiplier / appliedBeforeTrigger;
            context.EmitConfiguredTel(args.WorldPosition, stack);
        }
    }

    public sealed class FrenzyBehavior : RuleBehaviorBase
    {
        public override string Key => "Frenzy";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || !args.IsCrit || args.SourceId == 0 || rule.EffectValue <= 0f || rule.EffectParam <= 0f)
            {
                return;
            }

            var entry = context.RuntimeState.Get(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId);
            if (entry.ExpiresAt <= args.Time)
            {
                entry = RuleRuntimeEntry.Identity();
            }

            entry.AttackSpeedMultiplier *= rule.EffectValue;
            entry.ExpiresAt = args.Time + rule.EffectParam;
            context.RuntimeState.Set(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, entry);
            context.EmitConfiguredTel(args.WorldPosition, entry.AttackSpeedMultiplier);
        }
    }

    public sealed class LongScopeBehavior : RuleBehaviorBase
    {
        public override string Key => "LongScope";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue <= 0f)
            {
                return;
            }

            mods.TowerRangeMultiplier *= rule.EffectValue;
            mods.TargetFarthestEnemy = true;
        }
    }

    public sealed class CritRampBehavior : RuleBehaviorBase
    {
        public override string Key => "CritRamp";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || !args.IsCrit || rule.EffectValue <= 0f || rule.MaxStacks <= 0)
            {
                return;
            }

            var stack = context.RuntimeState.AddStack(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, 1, rule.MaxStacks);
            var entry = context.RuntimeState.Get(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId);
            entry.CritMultiplierAdd = rule.EffectValue * stack;
            entry.ResetFlags |= RuleRuntimeReset.OnNonCrit;
            context.RuntimeState.Set(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, entry);
            context.EmitConfiguredTel(args.WorldPosition, stack);
        }
    }

    public sealed class OverpenetrateBehavior : RuleBehaviorBase, IRuleAttackResolutionBehavior
    {
        public override string Key => "Overpenetrate";

        public void BeforeAttackHit(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.AttackFrame == null || args.SourceId == 0)
            {
                return;
            }

            var entry = context.RuntimeState.Get(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId);
            var carry = BigDyadic.Max(0, entry.CarryDamage);
            if (carry <= 0f)
            {
                return;
            }

            args.AttackFrame.BonusDamage += carry;
            args.AttackFrame.CarryDamageConsumed = carry;
            entry.CarryDamage = 0f;
            context.RuntimeState.Set(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, entry);
        }

        public void AfterAttackHit(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.AttackFrame == null || args.SourceId == 0
                || rule.EffectValue <= 0f || args.AttackFrame.OverkillDamage <= 0f)
            {
                return;
            }

            var entry = context.RuntimeState.Get(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId);
            entry.CarryDamage = args.AttackFrame.OverkillDamage * rule.EffectValue;
            entry.ResetFlags |= RuleRuntimeReset.OnWaveEnd;
            context.RuntimeState.Set(RuleRuntimeScope.Tower, rule.RuleId, args.SourceId, entry);
            // Carry reservation is information, not a successful subsequent hit.
        }
    }

    public sealed class SnipeBehavior : RuleBehaviorBase, IRulePerTowerAttackBehavior
    {
        public override string Key => "Snipe";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.AttackFrame == null || args.NormalizedDistance <= 0f)
            {
                return;
            }

            // Rule 12 is authored as Always, but this ratio is tower-specific. TowerCombat
            // supplies final tower range / BoardSystem.GetLaneLength() through the attack frame.
            args.AttackFrame.DamageMultiplier *= 1f + context.Rule.EffectValue * args.NormalizedDistance;
            context.EmitConfiguredTel(args.WorldPosition, args.NormalizedDistance);
        }
    }

    public sealed class PiercePlusBehavior : RuleBehaviorBase
    {
        public override string Key => "PiercePlus";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue < 0f)
            {
                return;
            }

            mods.AddsPierceTarget = true;
            mods.PierceDamageMultiplier *= 1f + rule.EffectValue;
        }
    }

    public sealed class EmberBehavior : RuleBehaviorBase
    {
        public override string Key => "Ember";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            var rule = context.Rule;
            if (rule == null || args.AttackFrame == null || rule.EffectValue <= 0f || rule.EffectParam <= 0f)
            {
                return;
            }

            args.AttackFrame.EmberDamageRatio = Mathf.Max(args.AttackFrame.EmberDamageRatio, rule.EffectValue);
            args.AttackFrame.EmberDuration = Mathf.Max(args.AttackFrame.EmberDuration, rule.EffectParam);
            args.AttackFrame.EmberRuleId = rule.RuleId;
            context.EmitConfiguredTel(args.WorldPosition, rule.EffectValue);
        }
    }

    public sealed class WideRadiusBehavior : RuleBehaviorBase
    {
        public override string Key => "WideRadius";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue <= 0f || rule.EffectParam < 0f)
            {
                return;
            }

            mods.TowerAreaMultiplier *= rule.EffectValue;
            mods.DensityDamagePerTargetAdd += rule.EffectParam;
        }
    }

    public sealed class SpreadBehavior : RuleBehaviorBase
    {
        public override string Key => "Spread";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue <= 0f)
            {
                return;
            }

            mods.SpreadDamageRatio = Mathf.Max(mods.SpreadDamageRatio, rule.EffectValue);
            mods.TowerAreaMultiplier *= 1f + rule.EffectValue;
        }
    }

    public sealed class MultikillBehavior : RuleBehaviorBase
    {
        public override string Key => "Multikill";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.AttackFrame == null || args.HitCount <= 1)
            {
                return;
            }

            args.AttackFrame.DamageMultiplier *= 1f + context.Rule.EffectValue * (args.HitCount - 1);
            context.EmitConfiguredTel(args.WorldPosition, args.HitCount);
        }
    }

    public sealed class CurseBehavior : RuleBehaviorBase
    {
        public override string Key => "Curse";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            if (context.Rule != null && context.Rule.EffectValue > 0f)
            {
                mods.DotAffectedDamageMultiplier *= context.Rule.EffectValue;
            }
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.AttackFrame == null || !args.TargetHasDot)
            {
                return;
            }

            args.AttackFrame.DamageMultiplier *= context.Rule.EffectValue;
            context.EmitConfiguredTel(args.WorldPosition, context.Rule.EffectValue);
        }
    }

    public sealed class HellfireBehavior : RuleBehaviorBase
    {
        public override string Key => "Hellfire";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            if (context.Rule != null && context.Rule.EffectValue > 0f)
            {
                mods.DotMaxHpPerTickAdd += context.Rule.EffectValue;
            }
        }
    }

    public sealed class PandemicBehavior : RuleBehaviorBase
    {
        public override string Key => "Pandemic";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue <= 0f || rule.EffectParam <= 0f)
            {
                return;
            }

            mods.TowerAreaMultiplier *= rule.EffectValue;
            mods.TowerDotMultiplier *= rule.EffectParam;
            mods.PandemicEnabled = true;
            mods.PandemicMaxChain = Mathf.Max(mods.PandemicMaxChain, rule.MaxStacks);
        }

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.AttackFrame == null || !args.IsDot || context.Rule == null || args.DotChainDepth >= context.Rule.MaxStacks)
            {
                return;
            }

            args.AttackFrame.PandemicRequested = true;
            context.EmitConfiguredTel(args.WorldPosition, args.DotChainDepth + 1);
        }
    }

    public sealed class FocusFireBehavior : RuleBehaviorBase
    {
        public override string Key => "FocusFire";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue <= 0f || rule.EffectParam <= 0f)
            {
                Debug.LogError("[FocusFireBehavior] Rule parameters must be positive and come from CSV.");
                return;
            }

            mods.TowerDamageMultiplier *= rule.EffectValue;
            mods.TowerAttackSpeedMultiplier *= rule.EffectParam;
        }
    }

    public sealed class DotAmpBehavior : RuleBehaviorBase
    {
        public override string Key => "DotAmp";

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var rule = context.Rule;
            if (rule == null || rule.EffectValue <= 0f)
            {
                Debug.LogError("[DotAmpBehavior] EffectValue must be positive and come from CSV.");
                return;
            }

            mods.TowerDotMultiplier *= rule.EffectValue;
        }
    }
}
