using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class RuleStatusAugmentTests
    {
        private GameObject host;
        private WaveSystem wave;
        private EnemyStatusSystem status;
        private BaseHPSystem hp;
        private RuleEffectDispatcher dispatcher;
        private List<EnemyRuntime> enemies;
        private readonly List<RuleTelSignal> signals = new List<RuleTelSignal>();
        private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;

        [SetUp] public void Setup()
        {
            host = new GameObject("RuleStatusTest");
            status = host.AddComponent<EnemyStatusSystem>();
            hp = host.AddComponent<BaseHPSystem>(); hp.ResetRun(); hp.Repair(100);
            wave = host.AddComponent<WaveSystem>();
            Set("status",status); Set("running",true); Set("cachedBaseBoundaryY",-2f); Set("hasCachedBaseBoundary",true);
            var definition = new EnemyDefinition { MaxHp=100, MoveSpeed=1f, LeakDamage=1 };
            Set("currentWave",new WaveDefinition { WaveNumber=1, SpawnPlan=new WavePlan(new[] { definition }, new[] { 2 }), SpawnInterval=10f });
            Set("spawned",new System.Numerics.BigInteger(2)); Set("spawnTimer",100f);
            enemies=(List<EnemyRuntime>)typeof(WaveSystem).GetField("enemies",Flags).GetValue(wave);
            enemies.Add(new EnemyRuntime { Id=1, Definition=definition, Hp=100, Position=new Vector2(0,0) });
            enemies.Add(new EnemyRuntime { Id=2, Definition=definition, Hp=100, Position=new Vector2(0,2) });
            dispatcher=new RuleEffectDispatcher(); signals.Clear(); RuleEffectDispatcher.OnRuleTel+=OnTel;
        }
        [TearDown] public void Teardown()
        {
            RuleEffectDispatcher.OnRuleTel-=OnTel;
            UnityEngine.Object.DestroyImmediate(host);
        }
        private void OnTel(RuleTelSignal signal) => signals.Add(signal);
        private void Set(string field,object value) => typeof(WaveSystem).GetField(field,Flags).SetValue(wave,value);
        private static RuleDefinition Rule(int id) => RuleDraftSystem.CreateDefaultRules().Single(r=>r.RuleId==id);
        private void Bind(params int[] ids) => dispatcher.Reindex(ids.Select(Rule).ToArray());
        private void Opening() { var frame=new RuleWaveFrame();frame.Reset(wave,0);dispatcher.FireWaveStart(frame); }
        private void Roll(params int[] dice) => dispatcher.FireDiceRoll(new RuleTriggerArgs(dice:dice,diceRollFrame:new RuleDiceRollFrame()));
        private void Advance(float dt) => typeof(WaveSystem).GetMethod("AdvanceWave",Flags).Invoke(wave,new object[]{dt});

        [Test] public void Registry_ThreeBehaviorsAreImplemented()
        {
            Assert.That(new[]{"ColdSnap","SpikeField","LastRoar"}.All(RuleBehaviorRegistry.IsImplemented),Is.True);
        }
        [Test] public void ColdSnap_ReservedStrongestRollOnly_OpeningFreezeExpires_NoDuplicateTell()
        {
            Bind(34);Roll(1,2,1,5,6);Roll(1,5,5,6,6);
            Assert.That(status.GetActiveKinds(1),Is.EqualTo(StatusKind.None));Assert.That(signals,Is.Empty);
            dispatcher.RuntimeState.BeginWave();Opening();Opening();
            Assert.That(status.GetSpeedMultiplier(1),Is.Zero);Assert.That(status.GetSpeedMultiplier(2),Is.Zero);
            Assert.That(signals.Count,Is.EqualTo(1)); Assert.That(signals[0].RuleId,Is.EqualTo(34));
            status.Tick(2.99f);Assert.That(status.GetSpeedMultiplier(1),Is.Zero);
            status.Tick(0.02f);Assert.That(status.GetActiveKinds(1),Is.EqualTo(StatusKind.None));
            dispatcher.RuntimeState.EndWave(); dispatcher.RuntimeState.BeginWave();Opening(); Assert.That(signals.Count,Is.EqualTo(1));
        }
        [TestCase(1,0.75f)][TestCase(2,0.5f)]
        public void ColdSnap_OneOrTwoLowFacesSlowWithoutStop(int low,float speed)
        {
            Bind(34);Roll(Enumerable.Repeat(2,low).Concat(new[]{4,5,6}).ToArray());dispatcher.RuntimeState.BeginWave();Opening();
            Assert.That(status.GetSpeedMultiplier(1),Is.EqualTo(speed));
            Assert.That(status.GetActiveKinds(1)&StatusKind.Stop,Is.EqualTo(StatusKind.None));
            status.Tick(low+0.01f);Assert.That(status.GetSpeedMultiplier(1),Is.EqualTo(1f));
        }
        [Test] public void ColdSnap_HighRollAndMissingDice_NoOp()
        {
            Bind(34);Roll(3,4,5,6,6);dispatcher.RuntimeState.BeginWave();Opening();
            Assert.That(signals,Is.Empty);Assert.That(status.GetActiveKinds(1),Is.EqualTo(StatusKind.None));
        }
        [Test] public void ColdSnap_NewSpawnUsesRemainingOpeningWindow_ResetClearsIt()
        {
            Bind(34);Roll(1,1,2,4,6);dispatcher.RuntimeState.BeginWave();Opening();Advance(1f);
            Set("spawned",new System.Numerics.BigInteger(1));Set("nextEnemyId",3);
            typeof(WaveSystem).GetMethod("SpawnEnemy",Flags).Invoke(wave,null);
            Assert.That(status.GetSpeedMultiplier(3),Is.Zero);Assert.That(signals.Count,Is.EqualTo(1));
            status.Tick(2.01f);Assert.That(status.GetSpeedMultiplier(3),Is.EqualTo(1f));
            wave.ResetRun();Assert.That(status.GetActiveKinds(1),Is.EqualTo(StatusKind.None));
        }
        [Test] public void SpikeField_PathOnly_PerEnemyTicks_SlowLingers_NoDotOrTellSpam()
        {
            Bind(68);enemies[0].Position=new Vector2(0,-1f);enemies[1].Position=new Vector2(4,-1f);
            dispatcher.FireWaveTick(wave,0.01f);
            Assert.That(enemies[0].Hp.ToSingle(),Is.EqualTo(95));Assert.That(enemies[1].Hp.ToSingle(),Is.EqualTo(100));
            Assert.That(status.GetSpeedMultiplier(1),Is.EqualTo(0.5f));Assert.That(status.GetDotDamagePerSecond(1),Is.Zero);
            for(var i=0;i<4;i++) dispatcher.FireWaveTick(wave,0.1f);
            Assert.That(enemies[0].Hp.ToSingle(),Is.EqualTo(95));dispatcher.FireWaveTick(wave,0.11f);
            Assert.That(enemies[0].Hp.ToSingle(),Is.EqualTo(90));Assert.That(signals.Count,Is.EqualTo(1));
            enemies[0].Position=new Vector2(0,2f);dispatcher.FireWaveTick(wave,1f);
            Assert.That(enemies[0].Hp.ToSingle(),Is.EqualTo(90));status.Tick(0.37f);Assert.That(status.GetSpeedMultiplier(1),Is.EqualTo(1f));
        }
        [Test] public void SpikeField_SecondEnemyAndLargeFrame_NoCatchupBurst()
        {
            Bind(68);foreach(var e in enemies)e.Position=new Vector2(0,-1f);
            dispatcher.FireWaveTick(wave,3f);
            Assert.That(enemies.All(e=>e.Hp==95),Is.True);Assert.That(signals.Count,Is.EqualTo(2));
        }
        [Test] public void LastRoar_StrictBoundary_OncePerWave_ActualPushStunAndExpiry()
        {
            Bind(71);Opening();hp.Damage(70);dispatcher.FireWaveTick(wave,0.05f);Assert.That(signals,Is.Empty,"HP="+hp.Hp+"/"+hp.MaxHp+"; signals="+string.Join(",",signals.Select(s=>s.RuleId)));
            hp.Damage(1);dispatcher.FireWaveTick(wave,0.05f);
            Assert.That(signals.Count,Is.EqualTo(1));Assert.That(signals[0].WorldPos,Is.EqualTo(wave.BaseCenter));
            var previous=enemies[0].Position.y;Advance(0.05f);Assert.That(enemies[0].Position.y,Is.GreaterThan(previous));
            Assert.That(status.GetSpeedMultiplier(1),Is.Zero);Assert.That(status.GetDisplacement(1),Is.EqualTo(4f));
            hp.Repair(100);hp.Damage(80);Opening();dispatcher.FireWaveTick(wave,0.05f);Assert.That(signals.Count,Is.EqualTo(1));
            status.Tick(1.51f);Assert.That(status.GetActiveKinds(1),Is.EqualTo(StatusKind.None));
            Set("currentWave",new WaveDefinition{WaveNumber=2,SpawnPlan=WavePlan.Empty});Opening();dispatcher.FireWaveTick(wave,0.05f);
            Assert.That(signals.Count,Is.EqualTo(2));
        }
        [Test] public void LastRoar_EmptyAndDestroyedBase_NoEffect_DoesNotConsumeEmptyOpportunity()
        {
            Bind(71);Opening();hp.Damage(80);var saved=enemies.ToArray();enemies.Clear();dispatcher.FireWaveTick(wave,0.1f);
            Assert.That(signals,Is.Empty);enemies.AddRange(saved);dispatcher.FireWaveTick(wave,0.1f);Assert.That(signals.Count,Is.EqualTo(1));
            hp.Damage(100);Set("currentWave",new WaveDefinition{WaveNumber=2});Opening();dispatcher.FireWaveTick(wave,0.1f);Assert.That(signals.Count,Is.EqualTo(1));
        }
        [Test] public void ExplicitEffectTell_NoMarkerRequired_PreviewAndModifiersStaySilent()
        {
            var rule=Rule(56);var frame=new RuleAttackFrame();rule.EffectValue=1;
            dispatcher.Reindex(new[]{rule});var mods=RuleMods.Identity();dispatcher.ContributeMods(ref mods);Assert.That(signals,Is.Empty);
            new MidasTouchBehavior().OnTrigger(new RuleContext(rule,dispatcher.RuntimeState,false),new RuleTriggerArgs(attackFrame:frame));Assert.That(signals,Is.Empty);
            new MidasTouchBehavior().OnTrigger(new RuleContext(rule,dispatcher.RuntimeState),new RuleTriggerArgs(attackFrame:frame));
            Assert.That(signals.Count,Is.EqualTo(1));Assert.That(frame.GoldReward,Is.GreaterThan(System.Numerics.BigInteger.Zero));
        }
        [Test] public void StatusIndicators_DistinguishColdStunSlowDotPush_AndPurge()
        {
            status.ApplyStatus(1,StatusKind.Slow,0.5f,1f,StatusCategory.Augment,34);
            status.ApplyStatus(1,StatusKind.Stop,0f,1f,StatusCategory.Augment,34);
            Assert.That(EnemyStatusVisual.VisibleMask(status.GetActiveKinds(1),status.HasSource(1,34)),Is.EqualTo(3));
            Assert.That(EnemyStatusVisual.VisibleMask(StatusKind.Stop,false),Is.EqualTo(4));
            Assert.That(EnemyStatusVisual.VisibleMask(StatusKind.Dot|StatusKind.Displace,false),Is.EqualTo(24));
            status.PurgeEnemy(1);Assert.That(EnemyStatusVisual.VisibleMask(status.GetActiveKinds(1),status.HasSource(1,34)),Is.Zero);
        }

        [Test] public void Spender_OnlyTypedInvestmentSnapshotsAndNeverEmitsGenericCombatText()
        {
            Bind(59);var ledger=dispatcher.RuntimeState.Preparation;ledger.BeginPreparation(1,1000,0,false);
            dispatcher.FireTrigger(RuleTrigger.OnGoldSpent,new RuleTriggerArgs(amount:100));
            Assert.That(ledger.Spending,Is.Zero);ledger.RecordPurchase(500);ledger.BeginCombat(500,500,100,false);
            Opening();Opening();var mods=RuleMods.Identity();dispatcher.ContributeMods(ref mods);
            Assert.That(mods.TowerDamageMultiplier,Is.EqualTo(1.25f).Within(.000001f));Assert.That(signals,Is.Empty);
        }

        [Test] public void DoubleAttack_ResolvedHitsDoNotRepeatTheCycleOwnedTowerMarker()
        {
            var rules=host.AddComponent<RuleDraftSystem>();
            typeof(RuleDraftSystem).GetField("allRules",Flags).SetValue(rules,new[]{Rule(5)});
            var active=(List<RuleDefinition>)typeof(RuleDraftSystem).GetField("activeRules",Flags).GetValue(rules);
            active.Add(Rule(5));
            var combat=host.AddComponent<TowerCombat>();combat.Configure(null,wave,null,rules);
            var hitType=typeof(TowerCombat).GetNestedType("AttackHit",BindingFlags.NonPublic);
            var hit=Activator.CreateInstance(hitType);
            hitType.GetField("Enemy").SetValue(hit,enemies[0]);hitType.GetField("Damage").SetValue(hit,(BigDyadic)10f);
            hitType.GetField("DoubleAttackApplied").SetValue(hit,true);hitType.GetField("HitPosition").SetValue(hit,enemies[0].Position);
            var apply=typeof(TowerCombat).GetMethod("ApplyDamageNow",Flags);
            Assert.That(apply.Invoke(combat,new[]{hit}),Is.EqualTo(true));Assert.That(signals.Count,Is.Zero);
            Assert.That(enemies[0].Hp.ToSingle(),Is.EqualTo(90));
            enemies.Clear();Assert.That(apply.Invoke(combat,new[]{hit}),Is.EqualTo(false));Assert.That(signals.Count,Is.Zero);
        }

        [Test] public void CombinedFreezeAndStun_ShowsBoth_NoFreezeForColdSlowAlone()
        {
            status.ApplyStatus(1,StatusKind.Slow,0.5f,2f,StatusCategory.Augment,34);
            status.ApplyStatus(1,StatusKind.Stop,0f,1f,StatusCategory.Augment,71);
            Assert.That(status.HasStopSource(1,34),Is.False);
            Assert.That(EnemyStatusVisual.VisibleMask(status.GetActiveKinds(1),status.HasStopSource(1,34)),Is.EqualTo(5));
            status.ApplyStatus(1,StatusKind.Stop,0f,2f,StatusCategory.Augment,34);
            Assert.That(EnemyStatusVisual.VisibleMask(status.GetActiveKinds(1),true,status.HasStopSource(1,34,true)),Is.EqualTo(7));
        }

        [Test] public void NeutralPayoutAndCappedMastery_DoNotEmitFalseActivation()
        {
            new JackpotOrBustBehavior().OnTrigger(new RuleContext(Rule(45),dispatcher.RuntimeState),new RuleTriggerArgs(handTier:4,payoutFrame:new RulePayoutFrame()));
            var rule=Rule(25);dispatcher.RuntimeState.AddStack(RuleRuntimeScope.Tower,25,1,rule.MaxStacks,rule.MaxStacks);
            new UpgradeMasteryBehavior().OnTrigger(new RuleContext(rule,dispatcher.RuntimeState),new RuleTriggerArgs(targetId:1,upgradeFrame:new RuleUpgradeFrame()));
            Assert.That(signals,Is.Empty);
        }
    }

    public sealed class RuleActivationFeedbackPolicyTests
    {
        private static RuleDefinition Rule(int id)
        {
            return RuleDraftSystem.CreateDefaultRules().Single(rule => rule.RuleId == id);
        }

        private static bool ShouldSuppressActivationVfx(RuleDefinition rule, TelKind kind)
        {
            var feedbackType = Type.GetType("ChaosDice.CombatRuleFeedback, ChaosDice.UI");
            Assert.That(feedbackType, Is.Not.Null);
            var policy = feedbackType.GetMethod("ShouldSuppressTowerEmpowerVfx", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(policy, Is.Not.Null);
            return (bool)policy.Invoke(null, new object[] { rule, kind });
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(10)]
        [TestCase(11)]
        [TestCase(12)]
        [TestCase(19)]
        [TestCase(25)]
        [TestCase(29)]
        public void TowerEmpowerFeedbackIsReplacedByDamageIndicators(int ruleId)
        {
            Assert.That(ShouldSuppressActivationVfx(Rule(ruleId), TelKind.Empower), Is.True);
        }

        [TestCase(15, TelKind.Status)]
        [TestCase(20, TelKind.Status)]
        [TestCase(34, TelKind.Status)]
        [TestCase(71, TelKind.Burst)]
        public void StatusAndNonTowerFeedbackArePreserved(int ruleId, TelKind kind)
        {
            Assert.That(ShouldSuppressActivationVfx(Rule(ruleId), kind), Is.False);
        }

        [Test]
        public void TowerStatusFeedbackIsPreserved()
        {
            Assert.That(ShouldSuppressActivationVfx(Rule(15), TelKind.Status), Is.False);
        }
    }
}
