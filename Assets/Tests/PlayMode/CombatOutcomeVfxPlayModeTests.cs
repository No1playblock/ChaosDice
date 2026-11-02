#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class CombatOutcomeVfxPlayModeTests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,Private).Invoke(o,args);
        static void Set(object o,string name,object value)=>o.GetType().GetField(name,Private).SetValue(o,value);
        [UnityTest] public IEnumerator AuthoredScene_ActualOutcomeArt_Numbers_ShieldCore_AndCleanup()
        {
            var bootstrap=typeof(GameLoopManager).Assembly.GetType("ChaosDice.BalanceDatabaseBootstrap");
            yield return (IEnumerator)bootstrap.GetMethod("PreloadAsync",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,null);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/SampleScene.unity",new LoadSceneParameters(LoadSceneMode.Single));
            var loop=UnityEngine.Object.FindFirstObjectByType<GameLoopManager>();
            var until=Time.realtimeSinceStartup+30;
            while(!loop.IsBootReady&&Time.realtimeSinceStartup<until)yield return null;
            Assert.That(loop.IsBootReady,Is.True);
            var systems=loop.gameObject;var pool=systems.GetComponent<ObjectPoolManager>();var combat=systems.GetComponent<TowerCombat>();
            var wave=systems.GetComponent<WaveSystem>();var hp=systems.GetComponent<BaseHPSystem>();
            var evidence=Path.GetFullPath("Temp/CombatVfx-20261030/screenshots");Directory.CreateDirectory(evidence);
            var oldScale=Time.timeScale;
            try
            {
                loop.StartRun(0);yield return null;
                if(loop.Rules.IsPanelOpen)loop.ApplyRuleChoice(0);
                loop.DebugClearRules();loop.DebugPlaceTower(TowerFaction.Alley);loop.DebugPlaceTower(TowerFaction.Witch);loop.DebugPlaceTower(TowerFaction.Sniper);
                loop.Economy.AddGold(1000);
                foreach(var id in new[]{6,11,13,16,18,58,68,71,72})loop.DebugGrantRule(id);
                loop.StartWave();yield return null;
                combat.enabled=false;wave.enabled=false;
                yield return new WaitForSecondsRealtime(1f);
                Time.timeScale=0;
                while(wave.Spawned < wave.TargetCount)Call(wave,"SpawnEnemy");
                var enemies=wave.Enemies.ToArray();Assert.That(enemies.Length,Is.GreaterThanOrEqualTo(4));
                for(var i=0;i<enemies.Length;i++){enemies[i].Position=new Vector2((i%3-1)*1.4f,1.7f+(i/3)*.7f);enemies[i].Hp=10;}
                Call(wave,"RefreshEnemyViews",false);Call(wave,"RefreshRuleStatusVisuals");
                yield return null;yield return Capture(evidence,"01-shield-ready-thorn-strip");
                Assert.That(loop.Rules.GoldShieldAvailable,Is.True);
                var type=typeof(TowerCombat).GetNestedType("AttackHit",BindingFlags.NonPublic);
                Action<EnemyRuntime,int,int,int> hit=(enemy,damage,bonus,cause)=>
                {
                    var h=Activator.CreateInstance(type);
                    Action<string,object> set=(n,v)=>type.GetField(n).SetValue(h,v);
                    set("Enemy",enemy);set("Damage",(BigDyadic)damage);set("ExecuteBonus",(BigDyadic)bonus);set("SourceTowerId",loop.Board.Towers[0].Id);
                    set("HitPosition",enemy.Position);set("VisualAttackId",RuleCombatVisuals.NextAttack());set("ExtraPierceTarget",cause==13);set("CarryConsumed",cause==11);
                    Call(combat,"ApplyDamageNow",h);
                };
                hit(enemies[0],10,8,6);hit(enemies[1],3,0,11);hit(enemies[2],3,0,13);
                pool.ShowAppliedDoubleHitMarker(enemies[2].Position);
                TestContext.WriteLine(string.Join("\n",pool.GetComponentsInChildren<Canvas>(true).Select(c=>c.name+" order="+c.sortingOrder+" layer="+c.gameObject.layer).ToArray()));
                yield return null;yield return Capture(evidence,"02-execution-carry-extra-x2-actual-numbers");
                var root=(RectTransform)typeof(ObjectPoolManager).GetField("ruleImpactRoot",Private).GetValue(pool);
                var probe=root.GetComponentsInChildren<UnityEngine.UI.Image>().Where(x=>x.enabled).Select(x=>x.name+" active="+x.gameObject.activeInHierarchy+" sprite="+x.sprite.name+" rect="+x.rectTransform.rect+" local="+x.rectTransform.localPosition+" world="+x.transform.position+" scale="+x.transform.lossyScale+" cull="+x.canvasRenderer.cull+" color="+x.color+" canvas="+x.canvas.renderMode+" canvasScale="+x.canvas.scaleFactor+" depth="+x.depth).ToArray();
                File.WriteAllLines(Path.Combine(evidence,"render-probe.txt"),probe.Concat(new[]{"root="+root.rect+" pos="+root.position+" scale="+root.lossyScale+" parent="+root.parent.name}));
                Assert.That(root.GetComponent<Canvas>().overrideSorting,Is.True);
                Assert.That(root.GetComponent<Canvas>().sortingOrder,Is.EqualTo(26));
                var marker=root.GetComponentsInChildren<TMPro.TextMeshProUGUI>().First(x=>x.enabled);marker.ForceMeshUpdate();
                File.AppendAllText(Path.Combine(evidence,"render-probe.txt"),"\nmarker="+marker.text+" hasTimes="+marker.font.HasCharacter('×')+" characters="+string.Join(",",marker.textInfo.characterInfo.Take(marker.textInfo.characterCount).Select(c=>c.character+":"+c.isVisible).ToArray()));
                Assert.That((int)typeof(ObjectPoolManager).GetProperty("ActiveRuleImpactCount",Private).GetValue(pool),Is.EqualTo(3));
                Call(pool,"UpdateRuleImpactPool",1f);
                var remaining=wave.Enemies[0];remaining.Position=new Vector2(0,wave.BaseCenter.y+.05f);
                new SpikeFieldBehavior().TickWave(new RuleContext(loop.Rules.GetRuleById(68),loop.Rules.RuntimeState),wave,.01f);
                yield return null;yield return Capture(evidence,"03-thorn-actual-damage");
                var settlement=typeof(WaveSystem).Assembly.GetType("ChaosDice.RunSettlement").GetMethod("Leak",BindingFlags.Static|BindingFlags.NonPublic);
                var leak=new EnemyRuntime{Id=999999,Definition=new EnemyDefinition{LeakDamage=10000}};
                var before=hp.Hp;settlement.Invoke(null,new object[]{leak,hp,loop.Rules,wave});
                Assert.That(hp.Hp,Is.EqualTo(before));Assert.That(loop.Rules.RuntimeState.Get(72).Flag,Is.False);
                Time.timeScale=1;yield return new WaitForSeconds(.21f);Time.timeScale=0;
                var shieldIcon=GameObject.Find("ChaosDiceUI/ChaosDiceCanvas/Root/MainHUD/BaseHpGauge/GoldShieldRemaining").GetComponent<UnityEngine.UI.Image>();
                Assert.That(shieldIcon.enabled,Is.False,"Consumed HP-side shield must finish collapsing");
                yield return null;yield return Capture(evidence,"04-shield-consumed-core-preserved");
                Call(pool,"UpdateRuleImpactPool",1f);
                settlement.Invoke(null,new object[]{leak,hp,loop.Rules,wave});Assert.That(hp.Hp,Is.EqualTo(1));
                Call(pool,"UpdateRuleImpactPool",.1f);yield return null;yield return Capture(evidence,"05-core-lethal-prevention-hp-one");
                pool.ClearBattleVisuals();Assert.That((int)typeof(ObjectPoolManager).GetProperty("ActiveRuleImpactCount",Private).GetValue(pool),Is.Zero);
                TestContext.WriteLine("Actual saved SampleScene; production ApplyDamageNow/RunSettlement; diagnostic controlled hits; HP shield unchanged then core=1; fixed pool=24; no scoring submission.");
            }
            finally {Time.timeScale=oldScale;}
        }
        static IEnumerator Capture(string folder,string name)
        {
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+".png"));yield return null;
        }
    }
}
#endif
