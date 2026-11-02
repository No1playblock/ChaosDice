using BigInteger = System.Numerics.BigInteger;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    internal static class DiceRuleMath
    {
        public static int Sum(int[] dice)
        {
            var sum = 0;
            if (dice == null) return sum;
            for (var i = 0; i < dice.Length; i++) sum += dice[i];
            return sum;
        }

        public static int BestGroup(int[] dice)
        {
            var best = 0;
            if (dice == null) return best;
            for (var i = 0; i < dice.Length; i++)
            {
                var count = 0;
                for (var j = 0; j < dice.Length; j++)
                {
                    if (dice[j] == dice[i]) count++;
                }
                if (count > best) best = count;
            }
            return best;
        }

        public static RuleRuntimeEntry Reserve(RuleContext context, float value)
        {
            var entry = context.RuntimeState.Get(context.Rule.RuleId);
            entry.Value += value;
            entry.ResetFlags |= RuleRuntimeReset.PromoteOnWaveStart | RuleRuntimeReset.ClearActiveOnWaveEnd;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
            return entry;
        }
    }

    public sealed class EmberDieBehavior : RuleBehaviorBase, IRuleWaveStartBehavior
    {
        public override string Key => "EmberDie";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.DiceRollFrame == null) return;
            var count = args.CountDiceFace(Mathf.RoundToInt(context.Rule.EffectParam));
            if (count <= 0) return;
            var entry = DiceRuleMath.Reserve(context, context.Rule.EffectValue * count);
            entry.Counter += count;
            entry.ExpiresAt = args.DiceRollFrame.EmberDuration;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var entry = context.RuntimeState.Get(context.Rule.RuleId);
            if (entry.ActiveValue <= 0f) return;
            if (entry.ActiveValue > mods.EmberDamageRatio) mods.EmberDamageRatio = entry.ActiveValue;
            if (entry.ExpiresAt > mods.EmberDuration) mods.EmberDuration = entry.ExpiresAt;
            mods.EmberRuleId = context.Rule.RuleId;
        }

        public void OnWaveStart(RuleContext context, RuleWaveFrame frame)
        {
            var entry = context.RuntimeState.Get(context.Rule.RuleId);
            if (entry.ActiveValue <= 0f) return;
            context.EmitTel(Vector2.zero, (float)entry.Counter);
            entry.Counter = 0;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }
    }

    public sealed class GoldPipBehavior : RuleBehaviorBase
    {
        public override string Key => "GoldPip";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.DiceRollFrame == null) return;
            var count = args.CountDiceFace(Mathf.RoundToInt(context.Rule.EffectParam));
            if (count <= 0) return;
            var reward = context.Runtime.Preparation.OnesCredit(args.DiceRollFrame.Stake,count);
            args.DiceRollFrame.GoldReward += reward;
            context.EmitTel(Vector2.zero, (float)reward);
        }
    }

    public sealed class DiceBlessBehavior : RuleBehaviorBase, IRuleWaveStartBehavior
    {
        public override string Key => "DiceBless";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.Dice == null) return;
            var sum = DiceRuleMath.Sum(args.Dice);
            var entry = DiceRuleMath.Reserve(context, context.Rule.EffectValue * sum);
            entry.Counter += sum;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }

        public override void ContributeMods(RuleContext context, ref RuleMods mods)
        {
            var value = context.RuntimeState.Get(context.Rule.RuleId).ActiveValue;
            if (value != 0f) mods.TowerDamageMultiplier *= 1f + value;
        }

        public void OnWaveStart(RuleContext context, RuleWaveFrame frame)
        {
            var entry = context.RuntimeState.Get(context.Rule.RuleId);
            if (entry.ActiveValue == 0f) return;
            context.EmitTel(Vector2.zero, (float)entry.Counter);
            entry.Counter = 0;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }
    }

    public sealed class BurstDieBehavior : RuleBehaviorBase, IRuleWaveStartBehavior
    {
        public override string Key => "BurstDie";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null) return;
            var count = args.CountDiceFace(Mathf.RoundToInt(context.Rule.EffectParam));
            if (count < 2) return;
            var entry = DiceRuleMath.Reserve(context, context.Rule.EffectValue * count);
            entry.StackCount += count;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }

        public void OnWaveStart(RuleContext context, RuleWaveFrame frame)
        {
            var entry = context.RuntimeState.Get(context.Rule.RuleId);
            if (entry.ActiveValue == 0f || frame.Wave == null) return;
            frame.Wave.DamageAllEnemiesByMaxHpRatio(entry.ActiveValue, context.Rule.RuleId);
            context.EmitTel(Vector2.zero, entry.StackCount);
            entry.ActiveValue = 0f;
            entry.StackCount = 0;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }
    }

    public sealed class DiceStormBehavior : RuleBehaviorBase, IRuleWaveProgressBehavior
    {
        public override string Key => "DiceStorm";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null) return;
            var entry = DiceRuleMath.Reserve(context, context.Rule.EffectValue);
            entry.ExpiresAt = context.Rule.EffectParam;
            entry.Flag = false;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }

        public void OnWaveProgress(RuleContext context, RuleWaveFrame frame)
        {
            var entry = context.RuntimeState.Get(context.Rule.RuleId);
            if (entry.ActiveValue == 0f || entry.Flag || frame.Wave == null || frame.SpawnProgress < entry.ExpiresAt) return;
            frame.Wave.DamageAllEnemiesByMaxHpRatio(entry.ActiveValue, context.Rule.RuleId);
            context.EmitTel(Vector2.zero, 1f);
            entry.Flag = true;
            entry.ActiveValue = 0f;
            context.RuntimeState.Set(context.Rule.RuleId, entry);
        }
    }

    public sealed class BonanzaBehavior : RuleBehaviorBase
    {
        public override string Key => "Bonanza";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.DiceRollFrame == null || args.Dice == null) return;
            var sum = DiceRuleMath.Sum(args.Dice);
            var reward = GoldMath.RoundProduct(sum * args.DiceRollFrame.Stake, context.Rule.EffectValue);
            args.DiceRollFrame.GoldReward += reward;
            context.EmitTel(Vector2.zero, sum);
        }
    }

    public sealed class JackpotDieBehavior : RuleBehaviorBase
    {
        public override string Key => "JackpotDie";
        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.Dice != null && args.DiceRollFrame != null)
            {
                context.Runtime.Preparation.ReserveMatching(DiceRuleMath.BestGroup(args.Dice));
                args.DiceRollFrame.RecordFactor(context.Rule.RuleId, "잭팟주사위 · 확정 매치 " + DiceRuleMath.BestGroup(args.Dice) + " · 증가분 예약 " + context.Runtime.Preparation.MatchingBonus(context.Runtime.Preparation.MatchingReservation).ToSingle().ToString("0.##"));
            }
        }
    }

    public sealed class HandGradeBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "HandGrade";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.PayoutFrame == null) return;
            var reward = GoldMath.RoundProduct(args.HandTier * args.Amount, context.Rule.EffectValue);
            args.PayoutFrame.GoldReward += reward;
            context.EmitTel(Vector2.zero, args.HandTier);
        }
    }

    public sealed class SixLoverBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "SixLover";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.PayoutFrame == null) return;
            var count = args.CountDiceFace(Mathf.RoundToInt(context.Rule.EffectParam));
            if (count <= 0) return;
            args.PayoutFrame.PayoutBonusSum += context.Rule.EffectValue * count;
            context.EmitTel(Vector2.zero, count);
        }
    }

    public sealed class StraightRewardBehavior : RuleBehaviorBase
    {
        public override string Key => "StraightReward";
        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.DiceRollFrame != null && args.HandTier == 6)
            {
                context.Runtime.Preparation.ReserveStraight();
                args.DiceRollFrame.RecordFactor(context.Rule.RuleId, "스트레이트 투자 · 실제 환급 예약 1개 확정");
            }
        }
    }

    public sealed class TripleScaleBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "TripleScale";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.PayoutFrame == null) return;
            args.PayoutFrame.PayoutBonusSum += context.Rule.EffectValue * (args.HandTier - 2);
            context.EmitTel(Vector2.zero, args.HandTier);
        }
    }

    public sealed class YachtManiaBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "YachtMania";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (context.Rule == null || args.PayoutFrame == null) return;
            args.PayoutFrame.PayoutBonusSum += context.Rule.EffectValue - 1f;
            var reward = GoldMath.RoundProduct(args.PayoutFrame.BossBounty, context.Rule.EffectParam);
            args.PayoutFrame.GoldReward += reward;
            context.EmitTel(Vector2.zero, (float)reward);
        }
    }

    public sealed class JackpotOrBustBehavior : RuleBehaviorBase, IRulePayoutSettlementBehavior
    {
        public override string Key => "JackpotOrBust";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.PayoutFrame == null || context.Rule == null) return;
            var tier = args.HandTier;
            if (tier <= 3)
            {
                args.PayoutFrame.BustMultiplier = 0f;
                args.PayoutFrame.RecordFactor(context.Rule.RuleId, "일확천금 · 실제 기본 배당 무지급");
            }
            else if (tier >= 5)
            {
                args.PayoutFrame.PayoutBonusSum += context.Rule.EffectValue;
                args.PayoutFrame.RecordFactor(context.Rule.RuleId, "일확천금 · 실제 배당 보너스 +" + (context.Rule.EffectValue * 100f).ToString("0.##") + "%");
            }
            else return; // Neutral hands do not activate an effect.
            context.EmitTel(Vector2.zero, tier);
        }
    }

}
