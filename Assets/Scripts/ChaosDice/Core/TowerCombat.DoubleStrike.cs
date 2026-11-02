using System;
using UnityEngine;

namespace ChaosDice
{
    public sealed partial class TowerCombat
    {
        internal const float DoubleStrikeGap = .12f;
        private bool doubleStrikeCycleActive, doubleStrikeCycleApplied;
        internal bool HasActualDotAt(EnemyRuntime enemy) => IsEnemyDotAffected(enemy);
        private readonly struct DoubleStrikeCycle : IDisposable
        {
            private readonly TowerCombat owner;
            private readonly bool previousActive, previousApplied;
            public readonly bool Applied;
            public DoubleStrikeCycle(TowerCombat owner)
            {
                this.owner=owner;previousActive=owner.doubleStrikeCycleActive;previousApplied=owner.doubleStrikeCycleApplied;
                Applied=owner.rules!=null && owner.rules.TowerDoubleAttackChance>0
                    && UnityEngine.Random.value<owner.rules.TowerDoubleAttackChance;
                owner.doubleStrikeCycleActive=true;owner.doubleStrikeCycleApplied=Applied;
            }
            public void Dispose()
            {owner.doubleStrikeCycleActive=previousActive;owner.doubleStrikeCycleApplied=previousApplied;}
        }
        private static AttackHit CreateDoubleStrikeEcho(in AttackHit first)
        {
            return new AttackHit {Enemy=first.Enemy,Damage=first.Damage,ExecuteBonus=first.ExecuteBonus,
                HitPosition=first.HitPosition,SourceTowerId=first.SourceTowerId,IsDot=first.IsDot,
                HasFeedbackBase=true,FeedbackAugmentOnly=true,DoubleStrikeEcho=true,
                VisualAttackId=first.VisualAttackId,ShotIndex=first.ShotIndex};
        }
        private bool ApplyDoubleStrikeDot(AttackHit hit)
        {
            if (!hit.DoubleAttackApplied) return ApplyDamageNow(hit);
            hit.VisualAttackId=RuleCombatVisuals.NextAttack();
            hit.StatusDamage = hit.Damage;
            hit.Damage *= .5f;hit.ExecuteBonus *= .5f;
            var echo=CreateDoubleStrikeEcho(hit);
            pendingHits.Add(new PendingHit {Hit=echo,Delay=DoubleStrikeGap,HitCount=1,HitIndex=1});
            return ApplyDamageNow(hit);
        }
    }
}
