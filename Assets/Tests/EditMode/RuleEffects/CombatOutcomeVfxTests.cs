using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using BigInteger = System.Numerics.BigInteger;
using Object = UnityEngine.Object;

namespace ChaosDice.Tests
{
    public sealed class CombatOutcomeVfxTests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        GameObject owner;
        RuleDraftSystem rules;
        WaveSystem wave;
        BaseHPSystem hp;
        TowerCombat combat;
        List<EnemyRuntime> enemies;
        readonly List<RuleCombatVisualSignal> visuals=new List<RuleCombatVisualSignal>();
        readonly List<ResultContribution> numbers=new List<ResultContribution>();
        static void Set(object o,string f,object v)=>o.GetType().GetField(f,Private).SetValue(o,v);
        static object Call(object o,string m,params object[] args)=>o.GetType().GetMethod(m,Private).Invoke(o,args);
        [SetUp] public void Setup()
        {
            owner=new GameObject("CombatOutcomeFixture");owner.SetActive(false);
            rules=owner.AddComponent<RuleDraftSystem>();wave=owner.AddComponent<WaveSystem>();hp=owner.AddComponent<BaseHPSystem>();
            Set(rules,"allRules",RuleDraftSystem.CreateDefaultRules());
            combat=owner.AddComponent<TowerCombat>();var status=owner.AddComponent<EnemyStatusSystem>();
            Set(wave,"status",status);Set(wave,"running",true);Set(wave,"hasCachedBaseBoundary",true);Set(wave,"cachedBaseBoundaryY",0f);
            Set(combat,"wave",wave);Set(combat,"rules",rules);hp.ResetRun();
            enemies=(List<EnemyRuntime>)typeof(WaveSystem).GetField("enemies",Private).GetValue(wave);
            visuals.Clear();numbers.Clear();RuleCombatVisuals.Applied+=visuals.Add;ResultFeedback.Applied+=numbers.Add;
        }
        [TearDown] public void Teardown()
        {RuleCombatVisuals.Applied-=visuals.Add;ResultFeedback.Applied-=numbers.Add;Object.DestroyImmediate(owner);}
        EnemyRuntime Enemy(int id,int health=100,Vector2 position=default)
        {var e=new EnemyRuntime{Id=id,Hp=health,Position=position,Definition=new EnemyDefinition{MaxHp=100,LeakDamage=100,MoveSpeed=1}};enemies.Add(e);return e;}
        object Hit(EnemyRuntime e,int damage,int bonus=0,bool extra=false,bool expanded=false,bool spread=false,long attack=1)
        {
            var type=typeof(TowerCombat).GetNestedType("AttackHit",BindingFlags.NonPublic);var h=Activator.CreateInstance(type);
            Action<string,object> set=(n,v)=>type.GetField(n).SetValue(h,v);
            set("Enemy",e);set("Damage",(BigDyadic)damage);set("ExecuteBonus",(BigDyadic)bonus);set("SourceTowerId",7);
            set("ExtraPierceTarget",extra);set("ExpandedTarget",expanded);set("VisualAttackId",attack);set("HitPosition",e.Position);set("IsSpreadSecondary",spread);
            return h;
        }
        void Leak(EnemyRuntime e)
        {
            typeof(WaveSystem).Assembly.GetType("ChaosDice.RunSettlement").GetMethod("Leak",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{e,hp,rules,wave});
        }
        [TestCase(499,false)][TestCase(500,true)]
        public void Shield_ExactBoundary_ZeroIgnored_FirstPositiveOnly(int gold,bool armed)
        {
            rules.DebugGrantRuleById(58);rules.BeginWaveRuntime(2000,gold);
            Assert.That(rules.GoldShieldAvailable,Is.EqualTo(armed));
            Assert.That(rules.TryBlockBaseDamage(0,Vector2.zero),Is.False);
            Assert.That(rules.TryBlockBaseDamage(1,Vector2.zero),Is.EqualTo(armed));
            Assert.That(rules.TryBlockBaseDamage(1,Vector2.zero),Is.False);
            Assert.That(visuals.Count,Is.EqualTo(armed?1:0));
        }
        [Test] public void Shield_Snapshot_NoGoldRecharge_NoOldMitigation_Reset()
        {
            rules.DebugGrantRuleById(58);rules.BeginWaveRuntime(2000,499);
            rules.UpdateCurrentGold(100000);Assert.That(rules.GoldShieldAvailable,Is.False);
            Assert.That(rules.GetLeakDamage(20),Is.EqualTo(20));
            rules.BeginWaveRuntime(2000,500);rules.EndWaveRuntime();Assert.That(rules.GoldShieldAvailable,Is.False);
            rules.BeginWaveRuntime(2000,500);rules.ResetRun();Assert.That(rules.GoldShieldAvailable,Is.False);
        }
        [Test] public void Shield_BeforeCore_PreservesFlawless_CoreLeavesHpOne_AtHpOneNoZeroDamageBug()
        {
            rules.DebugGrantRuleById(58);rules.DebugGrantRuleById(72);rules.BeginWaveRuntime(2000,500);
            var e=Enemy(1);var before=hp.Hp;Leak(e);
            Assert.That(hp.Hp,Is.EqualTo(before));Assert.That(rules.RuntimeState.Get(72).Flag,Is.False);
            Assert.That(rules.RuntimeState.WaveLeakDamage,Is.Zero);Assert.That(numbers,Is.Empty);
            Leak(e);Assert.That(hp.Hp,Is.EqualTo(1));Assert.That(rules.RuntimeState.Get(72).Flag,Is.True);
            Assert.That(visuals.Select(v=>v.RuleId),Is.EqualTo(new[]{58,72}));
            rules.ResetRun();Set(rules,"allRules",RuleDraftSystem.CreateDefaultRules());rules.DebugGrantRuleById(72);Leak(e);Assert.That(hp.Hp,Is.EqualTo(1));
            Assert.That(numbers.Count,Is.EqualTo(1),"No fake zero damage or healing popup");
        }
        [TestCase(100,90,6)][TestCase(100,0,0)][TestCase(200,20,0)][TestCase(20,10,0)]
        public void Execution_ActualCorrectionRequired_ForActualLethal(int damage,int bonus,int expected)
        {
            var e=Enemy(1);Call(combat,"ApplyDamageNow",Hit(e,damage,bonus));
            Assert.That(visuals.Count(v=>v.RuleId==6),Is.EqualTo(expected==6?1:0));
            Assert.That(numbers.Single().Total,Is.EqualTo(Math.Min(100,damage)));
        }
        [Test] public void RetiredEnemy_DoesNotAttachToReusedLife_OrEmitNumbers()
        {
            var old=Enemy(1);enemies.Remove(old);var replacement=Enemy(2);
            Assert.That(Call(combat,"ApplyDamageNow",Hit(old,100,90,true)),Is.False);
            Assert.That(visuals,Is.Empty);Assert.That(numbers,Is.Empty);Assert.That(replacement.Hp,Is.EqualTo((BigDyadic)100));
        }
        [Test] public void Carry_ReservedSilently_OnlySameTowerActualNextHit()
        {
            rules.DebugGrantRuleById(11);var a=Enemy(1,10);Call(combat,"ApplyAttackHitWithCarry",Hit(a,30),1,1);
            Assert.That(visuals,Is.Empty);
            var b=Enemy(2);var other=Hit(b,5);other.GetType().GetField("SourceTowerId").SetValue(other,8);
            Call(combat,"ApplyAttackHitWithCarry",other,1,1);Assert.That(visuals,Is.Empty);
            Call(combat,"ApplyAttackHitWithCarry",Hit(b,5),1,1);
            Assert.That(visuals.Single().RuleId,Is.EqualTo(11));Assert.That(b.Hp,Is.EqualTo((BigDyadic)80));
        }
        [Test] public void HitPriority_OneMajorCause_BaselineHasNone()
        {
            Call(combat,"ApplyDamageNow",Hit(Enemy(1),100,90,true,true));
            Call(combat,"ApplyDamageNow",Hit(Enemy(2),1,0,true,true));
            Call(combat,"ApplyDamageNow",Hit(Enemy(3),1,0,false,true));
            Call(combat,"ApplyDamageNow",Hit(Enemy(4),1));
            Assert.That(visuals.Select(v=>v.RuleId),Is.EqualTo(new[]{6,13,16}));
        }
        [Test] public void Spread_OnlySuccessfulSecondary_ActualNumbersImmediately()
        {
            var e=Enemy(1);Call(combat,"ApplyDamageNow",Hit(e,5,spread:true));
            Assert.That(visuals.Count(v=>v.RuleId==18),Is.EqualTo(2));Assert.That(numbers.Single().Total,Is.EqualTo(5));
            enemies.Remove(e);Call(combat,"ApplyDamageNow",Hit(e,5,spread:true));Assert.That(visuals.Count,Is.EqualTo(2));
        }
        [TestCase(33)][TestCase(35)] public void DiceBatch_HitsOnlyActualVictims_WithUnchangedNumbers(int id)
        {
            var e=Enemy(1);wave.DamageAllEnemiesByMaxHpRatio(.1f,id);
            Assert.That(visuals.Single().RuleId,Is.EqualTo(id));Assert.That(visuals[0].EnemyLifeId,Is.EqualTo(e.Id));
            Assert.That(e.Hp.ToSingle(),Is.EqualTo(90).Within(.001));Assert.That(numbers.Single().Total,Is.EqualTo(10).Within(.001));
            enemies.Clear();wave.DamageAllEnemiesByMaxHpRatio(.1f,id);Assert.That(visuals.Count,Is.EqualTo(1));
        }
        [Test] public void Storm_HalfSpawnLatch_Once_ReservedDoesNotHit()
        {
            rules.DebugGrantRuleById(35);var rule=rules.GetRuleById(35);var runtime=rules.RuntimeState;
            var entry=runtime.Get(35);entry.ActiveValue=.1f;entry.ExpiresAt=.5f;runtime.Set(35,entry);Enemy(1);
            var behavior=new DiceStormBehavior();var frame=new RuleWaveFrame();frame.Reset(wave,.49f);behavior.OnWaveProgress(new RuleContext(rule,runtime),frame);
            Assert.That(visuals,Is.Empty);frame.Reset(wave,.5f);behavior.OnWaveProgress(new RuleContext(rule,runtime),frame);
            behavior.OnWaveProgress(new RuleContext(rule,runtime),frame);Assert.That(visuals.Count,Is.EqualTo(1));
        }
        [Test] public void Thorn_OnlyRealStrip_AndPositiveDamage_SlowBadgeUnchanged()
        {
            rules.DebugGrantRuleById(68);var inside=Enemy(1,100,new Vector2(0,.01f));Enemy(2,100,new Vector2(100,.01f));
            var behavior=new SpikeFieldBehavior();behavior.TickWave(new RuleContext(rules.GetRuleById(68),rules.RuntimeState),wave,.01f);
            Assert.That(visuals.Single().RuleId,Is.EqualTo(68));Assert.That(visuals[0].EnemyLifeId,Is.EqualTo(inside.Id));
            Assert.That(inside.Hp,Is.EqualTo((BigDyadic)95));Assert.That(numbers.Single().Total,Is.EqualTo(5));
        }
        [Test] public void Roar_ThirtyPercentIsExcluded_OnceBelow_WithOriginalDurations()
        {
            rules.DebugGrantRuleById(71);Enemy(1,100,new Vector2(0,1));hp.Repair(100);hp.Damage(70);
            var behavior=new LastRoarBehavior();var context=new RuleContext(rules.GetRuleById(71),rules.RuntimeState);
            behavior.TickWave(context,wave,.01f);Assert.That(visuals,Is.Empty);
            hp.Damage(1);behavior.TickWave(context,wave,.01f);behavior.TickWave(context,wave,.01f);
            Assert.That(visuals.Single().RuleId,Is.EqualTo(71));Assert.That(LastRoarBehavior.PushDuration,Is.EqualTo(.25f));Assert.That(LastRoarBehavior.StunDuration,Is.EqualTo(1.5f));
        }
        [Test] public void Core_ZeroIsIgnored_OnceOnly()
        {
            rules.DebugGrantRuleById(72);Assert.That(rules.TryPreventBaseLethal(0,Vector2.zero),Is.False);
            Assert.That(rules.TryPreventBaseLethal(100,Vector2.zero),Is.True);Assert.That(rules.TryPreventBaseLethal(100,Vector2.zero),Is.False);
            Assert.That(visuals.Single().RuleId,Is.EqualTo(72));
        }
        [Test] public void Midas_CreditsAtPreparation_Once_NoHitRequired_NoInventedDamage()
        {
            rules.DebugGrantRuleById(56);rules.GetRuleById(56).EffectValue=1;
            var economy=owner.AddComponent<EconomySystem>();economy.ResetRun();var before=economy.Gold;
            var board=owner.AddComponent<BoardSystem>();Set(combat,"board",board);Set(combat,"economy",economy);
            Set(wave,"currentWave",new WaveDefinition{WaveNumber=1});
            var e=Enemy(1);var args=new object[]{new TowerInstance{Id=7},new TowerDefinition{Range=10,Damage=5},e,1,1,false,false,0f,0f,0,-1f};
            typeof(TowerCombat).GetMethod("CalculateDamage",Private).Invoke(combat,args);
            Assert.That((BigInteger)economy.Gold-before,Is.EqualTo(BigInteger.One));Assert.That(e.Hp,Is.EqualTo((BigDyadic)100));
            Assert.That(numbers.Single().Resource,Is.EqualTo(ResultResource.Gold));Assert.That(numbers[0].Total,Is.EqualTo(1));
        }
        [Test] public void Core_ClearRepair_ShowsOnlyCappedActualHealing()
        {
            rules.DebugGrantRuleById(72);hp.Repair(100);hp.Damage(1);
            var economy=owner.AddComponent<EconomySystem>();var score=owner.AddComponent<ScoreSystem>();economy.ResetRun();
            typeof(WaveSystem).Assembly.GetType("ChaosDice.RunSettlement").GetMethod("Clear",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{new WaveDefinition{WaveNumber=1},economy,score,hp,rules,wave,null});
            Assert.That(hp.Hp,Is.EqualTo(hp.MaxHp));Assert.That(numbers.Single(n=>n.Resource==ResultResource.Healing).Total,Is.EqualTo(1));
            Assert.That(visuals.Count(v=>v.RuleId==72),Is.Zero,"Wave-clear repair must not ignite the lethal-prevention core");
        }
        [Test] public void ExpandedField_FirstSuccessfulBoundaryOnly_OutsideVictimIsPierceNotExpansion()
        {
            rules.DebugGrantRuleById(16);rules.DebugGrantRuleById(13);
            var board=owner.AddComponent<BoardSystem>();Set(combat,"board",board);
            var definition=new TowerDefinition{Faction=TowerFaction.Witch,DotTickDamage=5,Range=10};
            var type=typeof(TowerCombat).GetNestedType("AreaDotField",BindingFlags.NonPublic);
            var field=Activator.CreateInstance(type);
            Action<string,object> set=(n,v)=>type.GetField(n).SetValue(field,v);
            set("Definition",definition);set("SourceTower",new TowerInstance{Id=7,Faction=TowerFaction.Witch});set("SourceTowerId",7);
            set("Radius",1.2f);set("RadiusWithoutWide",1f);set("DamageScale",1f);set("Duration",3f);set("TickInterval",.5f);
            Enemy(1,100,new Vector2(0,1.1f));Enemy(2,100,new Vector2(0,1.3f));
            Call(combat,"ApplyAreaDotTick",field);Call(combat,"ApplyAreaDotTick",field);
            Assert.That(visuals.Count(v=>v.RuleId==116),Is.EqualTo(1));
            Assert.That(visuals.Where(v=>v.EnemyLifeId==1).All(v=>v.RuleId==16),Is.True);
            Assert.That(visuals.Where(v=>v.EnemyLifeId==2).All(v=>v.RuleId==13),Is.True);
            Assert.That(visuals.Count(v=>v.EnemyLifeId==1),Is.EqualTo(2));Assert.That(numbers.Count,Is.EqualTo(4));
        }
    }
}
