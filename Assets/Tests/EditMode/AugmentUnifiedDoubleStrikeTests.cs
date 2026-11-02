#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
namespace ChaosDice.Tests
{
    public sealed class AugmentUnifiedDoubleStrikeTests : Legacy31Fixture
    {
        private readonly List<ResultContribution> results=new List<ResultContribution>();
        private void Prepare(float chance)
        {
            Grant(5);typeof(RuleDraftSystem).GetProperty("TowerDoubleAttackChance").SetValue(rules,chance);
            definition.Faction=TowerFaction.Alley;definition.AttackType=TowerAttackType.Single;definition.Damage=100;
            definition.Range=10;definition.CritChance=0;tower.Faction=TowerFaction.Alley;
            ((List<TowerInstance>)typeof(BoardSystem).GetField("towers",Private).GetValue(board)).Add(tower);
            results.Clear();ResultFeedback.Applied+=Observe;
        }
        private void Observe(ResultContribution value){if(value.Resource==ResultResource.Damage)results.Add(value);}
        [TearDown] public void Unsubscribe()=>ResultFeedback.Applied-=Observe;
        private void Fire(EnemyRuntime target)=>Call(combat,"Fire",tower,definition,target);
        private void Tick(float dt)=>Call(combat,"UpdatePendingHits",dt);
        private float Flight=>(float)typeof(ObjectPoolManager).GetField("PROJECTILE_FLIGHT_TIME",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).GetValue(null);
        [Test] public void SuccessfulCycle_TwoRealHits_OwnedOnce_NoThirdDamage_IndependentBlueContribution()
        {
            Prepare(1);var enemy=Enemy(1,1000,1000);enemy.Position=Vector2.up;
            Fire(enemy);Tick(Flight+.001f);
            Assert.That(enemy.Hp,Is.EqualTo((BigDyadic)900));Assert.That(results.Count,Is.EqualTo(1));
            Tick(TowerCombat.DoubleStrikeGap*.4f);Assert.That(enemy.Hp,Is.EqualTo((BigDyadic)900));
            Tick(TowerCombat.DoubleStrikeGap*.7f);Assert.That(enemy.Hp,Is.EqualTo((BigDyadic)800));
            Assert.That(results.Count,Is.EqualTo(2));Assert.That(results[0].ExactBase,Is.EqualTo((BigDyadic)100));
            Assert.That(results[1].ExactBase,Is.EqualTo((BigDyadic)0));Assert.That(results[1].ExactTotal,Is.EqualTo((BigDyadic)100));
            Assert.That(results[1].ImpactSequence,Is.Not.EqualTo(results[0].ImpactSequence));
            Tick(10);Assert.That(enemy.Hp,Is.EqualTo((BigDyadic)800));
        }
        [TestCase(0f,900,1)][TestCase(1f,800,2)] public void FailureAndLongFrame_AreSingleOrExactlyDouble(float chance,int hpLeft,int count)
        {
            Prepare(chance);var enemy=Enemy(1,1000,1000);enemy.Position=Vector2.up;
            Fire(enemy);Tick(2);
            Assert.That(enemy.Hp,Is.EqualTo((BigDyadic)hpLeft));Assert.That(results.Count,Is.EqualTo(count));
        }
        [Test] public void FirstHitKill_AndReusedIdentity_DoNotProduceGhostEchoOrRetarget()
        {
            Prepare(1);var enemy=Enemy(1,50,1000);enemy.Position=Vector2.up;var kills=0;
            Action<EnemyRuntime> killed=_=>kills++;WaveSystem.EnemyKilled+=killed;
            try
            {
                Fire(enemy);Tick(Flight+.001f);Assert.That(kills,Is.EqualTo(1));
                var replacement=Enemy(1,1000,1000);Tick(1);
                Assert.That(replacement.Hp,Is.EqualTo((BigDyadic)1000));Assert.That(results.Count,Is.EqualTo(1));
                Assert.That(results[0].ExactTotal,Is.EqualTo((BigDyadic)50));Assert.That(kills,Is.EqualTo(1));
            }
            finally{WaveSystem.EnemyKilled-=killed;}
        }
        [Test] public void Multishot_RollsDoubleOncePerCycle_AndKeepsExistingSubshotCount()
        {
            Prepare(1);tower.Upgrade.AddBranch(0,1);var enemy=Enemy(1,1000,1000);enemy.Position=Vector2.up;
            UnityEngine.Random.InitState(7215);for(var i=0;i<3;i++){var unused=UnityEngine.Random.value;}
            var expectedNext=UnityEngine.Random.value;UnityEngine.Random.InitState(7215);
            Fire(enemy);Assert.That(UnityEngine.Random.value,Is.EqualTo(expectedNext),"one cycle roll plus two existing crit rolls");
            Tick(2);Assert.That(enemy.Hp,Is.EqualTo((BigDyadic)600));Assert.That(results.Count,Is.EqualTo(4));
        }
        [Test] public void PureAdditionalDamageFormat_HasNoZeroBaseline_AndSameFramePairsDoNotMerge()
        {
            var owner=new GameObject("DoubleContributionFixture");
            try
            {
                var pool=owner.AddComponent<ObjectPoolManager>();var format=typeof(ObjectPoolManager).GetMethod("FormatDamageContribution",Private|BindingFlags.Static);
                var value=new ResultContribution(ResultResource.Damage,1,Vector2.zero,(BigDyadic)0,(BigDyadic)300,true,7);
                var text=(string)format.Invoke(null,new object[]{value});
                Assert.That(text,Is.EqualTo("<color=#4DA3FF>+300</color>"));
                var sum=ResultContribution.Sum(value,value);Assert.That(sum.ImpactSequence,Is.EqualTo(7));
            }
            finally{UnityEngine.Object.DestroyImmediate(owner);}
        }
        [Test] public void AreaDot_TickRollOnce_TwoActualContributions_NoDuplicatedFieldOrBurnRegistration()
        {
            Prepare(1);Grant(15);typeof(RuleDraftSystem).GetProperty("TowerDoubleAttackChance").SetValue(rules,1f);
            definition.Faction=TowerFaction.Witch;tower.Faction=TowerFaction.Witch;definition.AttackType=TowerAttackType.AreaDoT;definition.DotTickDamage=10;
            var a=Enemy(1,1000,1000);var b=Enemy(2,1000,1000);a.Position=Vector2.up;b.Position=Vector2.up*1.5f;
            var field=new TowerCombat.AreaDotField{Definition=definition,SourceTower=tower,SourceTowerId=tower.Id,
                Radius=3,FeedbackBaseRadius=3,RadiusWithoutWide=3,DamageScale=1,Duration=3,TickInterval=.5f};
            Call(combat,"ApplyAreaDotTick",field);
            Assert.That(a.Hp,Is.EqualTo((BigDyadic)990));Assert.That(b.Hp,Is.EqualTo((BigDyadic)990));
            var dotCount=((System.Collections.IList)typeof(RuleRuntimeState).GetField("dots",Private).GetValue(rules.RuntimeState)).Count;
            Tick(.13f);Assert.That(a.Hp,Is.EqualTo((BigDyadic)980));Assert.That(b.Hp,Is.EqualTo((BigDyadic)980));
            Assert.That(results.Count,Is.EqualTo(4));
            Assert.That(((System.Collections.IList)typeof(RuleRuntimeState).GetField("dots",Private).GetValue(rules.RuntimeState)).Count,Is.EqualTo(dotCount));
            Assert.That(combat.ActiveAreaDotFields.Count,Is.Zero,"do not clone an AoE field to represent the echo");
        }
    }
}
#endif
