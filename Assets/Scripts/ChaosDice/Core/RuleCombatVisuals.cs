using System;
using UnityEngine;

namespace ChaosDice
{
    public readonly struct RuleCombatVisualSignal
    {
        public readonly int RuleId, WaveId, EnemyLifeId, TowerId;
        public readonly long AttackId;
        public readonly Vector2 Position;
        public readonly float Radius;
        public RuleCombatVisualSignal(int ruleId, Vector2 position, int waveId, int enemyLifeId, int towerId, long attackId, float radius = 0)
        { RuleId=ruleId; Position=position; WaveId=waveId; EnemyLifeId=enemyLifeId; TowerId=towerId; AttackId=attackId; Radius=radius; }
    }

    // Observations of successful outcomes only. No delayed Enemy reference, damage, or economic writes.
    public static class RuleCombatVisuals
    {
        public static event Action<RuleCombatVisualSignal> Applied;
        private static long sequence;
        public static long NextAttack() => ++sequence;
        public static void Publish(in RuleCombatVisualSignal signal) => Applied?.Invoke(signal);
        public static int SelectHitCause(bool executionKilled, bool carryConsumed, bool extraTarget, bool expandedTarget, int fallback = 0)
            => executionKilled ? 6 : carryConsumed ? 11 : extraTarget ? 13 : expandedTarget ? 16 : fallback;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Applied=null; sequence=0; }
    }

}
