using UnityEngine;

namespace ChaosDice
{
    public interface IRuleWaveTickBehavior
    {
        void TickWave(RuleContext context, WaveSystem wave, float deltaTime);
    }

    // Undocumented tuning lives here; CSV EffectValue retains its authored meaning.
    public sealed class ColdSnapBehavior : RuleBehaviorBase, IRuleWaveStartBehavior
    {
        public const int LowFaceMax = 2;
        public const int FreezeThreshold = 3;
        public const float MaximumDuration = 3f;
        public override string Key => "ColdSnap";

        public override void OnTrigger(RuleContext context, RuleTriggerArgs args)
        {
            if (args.DiceRollFrame == null || args.Dice == null) return;
            var count = args.CountDiceFace(1) + args.CountDiceFace(2);
            if (count == 0) return;
            // Multiple gambles reserve their strongest roll, rather than infinite CC stacking.
            var entry = context.Runtime.Get(context.Rule.RuleId);
            entry.Value = Mathf.Max(entry.Value, count * context.Rule.EffectValue);
            entry.ResetFlags |= RuleRuntimeReset.PromoteOnWaveStart | RuleRuntimeReset.ClearActiveOnWaveEnd;
            context.Runtime.Set(context.Rule.RuleId, entry);
        }

        public void OnWaveStart(RuleContext context, RuleWaveFrame frame)
        {
            var entry = context.Runtime.Get(context.Rule.RuleId);
            if (frame.Wave == null || entry.ActiveValue <= 0) return;
            var count = entry.ActiveValue;
            entry.ActiveValue = 0;
            context.Runtime.Set(context.Rule.RuleId, entry);
            var hits = frame.Wave.BeginColdSnap(context.Rule.RuleId,
                Mathf.Min(MaximumDuration, count), Mathf.Min(0.5f, count * 0.25f), count >= FreezeThreshold);
            if (hits > 0) context.EmitTel(frame.Wave.Enemies[0].Position, hits);
        }
    }

    public sealed class SpikeFieldBehavior : RuleBehaviorBase, IRuleWaveTickBehavior
    {
        public const float TickInterval = 0.5f;
        public const float TickDamage = 5f;
        public override string Key => "SpikeField";

        public void TickWave(RuleContext context, WaveSystem wave, float deltaTime)
        {
            for (var i = wave.Enemies.Count - 1; i >= 0; i--)
            {
                var enemy = wave.Enemies[i];
                var entry = context.Runtime.Get(RuleRuntimeScope.Enemy, context.Rule.RuleId, enemy.Id);
                if (!wave.IsInSpikeField(enemy.Position)) continue;
                wave.Status.ApplyStatus(enemy.Id, StatusKind.Slow, context.Rule.EffectValue,
                    EnemyStatusSystem.STATUS_LINGER + deltaTime, StatusCategory.Augment, context.Rule.RuleId);
                entry.Value -= deltaTime;
                if (entry.Value > 0f) { context.Runtime.Set(RuleRuntimeScope.Enemy, context.Rule.RuleId, enemy.Id, entry); continue; }
                entry.Value = TickInterval; // At most one tick per simulation frame; no burst catch-up damage.
                var firstHit = !entry.Flag;
                entry.Flag = true;
                context.Runtime.Set(RuleRuntimeScope.Enemy, context.Rule.RuleId, enemy.Id, entry);
                var position = enemy.Position;
                var feedbackDamage = BigDyadic.Min(BigDyadic.Max(0, enemy.Hp), TickDamage);
                if (wave.DamageEnemy(enemy, TickDamage))
                {
                    ResultFeedback.Publish(new ResultContribution(ResultResource.Damage, enemy.Id, position, 0f, feedbackDamage));
                    if (feedbackDamage > 0) RuleCombatVisuals.Publish(new RuleCombatVisualSignal(68, position, wave.GetInstanceID(), enemy.Id, 0, RuleCombatVisuals.NextAttack()));
                }
            }
        }
    }

    public sealed class LastRoarBehavior : RuleBehaviorBase, IRuleWaveStartBehavior, IRuleWaveTickBehavior
    {
        public const float StunDuration = 1.5f;
        public const float PushDuration = 0.25f;
        public const float PushSpeedMultiplier = 4f;
        public override string Key => "LastRoar";

        public void OnWaveStart(RuleContext context, RuleWaveFrame frame)
        {
            var entry = context.Runtime.Get(context.Rule.RuleId);
            if (frame.Wave == null || entry.Counter == frame.Wave.CurrentWaveNumber) return;
            entry.Counter = frame.Wave.CurrentWaveNumber;
            entry.Flag = false;
            context.Runtime.Set(context.Rule.RuleId, entry);
        }

        public void TickWave(RuleContext context, WaveSystem wave, float deltaTime)
        {
            var hp = wave.GetComponent<BaseHPSystem>();
            if (hp == null || hp.Hp <= 0) return;
            // Compare authored percentage as integer units; division can round 30/100 below 0.30.
            var thresholdUnits = Mathf.RoundToInt(context.Rule.ConditionParam * 10000f);
            if ((long)hp.Hp * 10000 >= (long)hp.MaxHp * thresholdUnits) return;
            var entry = context.Runtime.Get(context.Rule.RuleId);
            if (entry.Flag || wave.Enemies.Count == 0) return;
            entry.Flag = true; // Latch before callbacks, including repairs and further damage.
            context.Runtime.Set(context.Rule.RuleId, entry);
            var hits = wave.PushAndStunAll(context.Rule.RuleId, context.Rule.EffectValue * PushSpeedMultiplier, PushDuration, StunDuration);
            if (hits > 0) RuleCombatVisuals.Publish(new RuleCombatVisualSignal(71, wave.BaseCenter, wave.GetInstanceID(), 0, 0, RuleCombatVisuals.NextAttack()));
        }
    }
}
