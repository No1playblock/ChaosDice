#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class EnemyWhiteSilhouettePlayModeTests
    {
        private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private static Image Visual(EnemyRuntime e)
        {
            var p=e.View.GetComponent<PooledView>();return p.UiVisualImage!=null?p.UiVisualImage:p.UiImage;
        }
        private static bool Flash(Image image) => image!=null && image.GetComponent<EnemyHitSilhouette>()!=null
            && image.GetComponent<EnemyHitSilhouette>().IsApplied;
        private static bool Hit(TowerCombat combat, EnemyRuntime enemy, float damage, bool dot=false)
        {
            var type=typeof(TowerCombat).GetNestedType("AttackHit",BindingFlags.NonPublic);
            var hit=Activator.CreateInstance(type);
            type.GetField("Enemy").SetValue(hit,enemy);type.GetField("Damage").SetValue(hit,(BigDyadic)damage);
            type.GetField("HitPosition").SetValue(hit,enemy.Position);type.GetField("IsDot").SetValue(hit,dot);
            return (bool)typeof(TowerCombat).GetMethod("ApplyDamageNow",Private).Invoke(combat,new[]{hit});
        }
        [UnityTest] public IEnumerator ActualDamagePath_IndependentTimedWalk_PauseDotFocusFireDeathPoolAndRunCleanup()
        {
            var bootstrap=typeof(GameLoopManager).Assembly.GetType("ChaosDice.BalanceDatabaseBootstrap");
            yield return (IEnumerator)bootstrap.GetMethod("PreloadAsync",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,null);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/SampleScene.unity",new LoadSceneParameters(LoadSceneMode.Single));
            var loop=UnityEngine.Object.FindFirstObjectByType<GameLoopManager>();
            var deadline=Time.realtimeSinceStartup+30;while(!loop.IsBootReady&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(loop.IsBootReady,Is.True);
            var savedSpeed=SaveManager.LoadGameSpeed();var savedMotion=SaveManager.LoadReducedMotion();var random=UnityEngine.Random.state;
            var output=Path.GetFullPath("Temp/EnemyWhiteSilhouette-20261101/captures");Directory.CreateDirectory(output);
            var trace=new List<string>{"speed,gameSecondsUntilRestore,realSecondsUntilRestore"};
            var combat=loop.GetComponent<TowerCombat>();var wave=loop.Wave;var pool=loop.GetComponent<ObjectPoolManager>();
            try
            {
                SaveManager.SaveReducedMotion(false);loop.StartRun(0);yield return null;
                if(loop.Rules.IsPanelOpen)loop.ApplyRuleChoice(0);
                foreach(var r in loop.Rules.ActiveRules.ToArray())loop.Rules.DebugRevokeRuleById(r.RuleId);
                loop.StartWave();yield return null;Assert.That(wave.Enemies.Count,Is.GreaterThan(0));
                combat.enabled=false; // Drive the production resolved-hit endpoint with deterministic nonlethal fixtures.
                typeof(WaveSystem).GetMethod("SpawnEnemy",Private).Invoke(wave,null);
                var a=wave.Enemies[0];var b=wave.Enemies[1];a.Hp=1000;b.Hp=1000;
                a.Position=new Vector2(-1.1f,2.7f);b.Position=new Vector2(1.1f,2.7f);
                typeof(WaveSystem).GetMethod("RefreshEnemyViews",Private).Invoke(wave,new object[]{false});
                var image=Visual(a);var other=Visual(b);var original=image.material;var originalColor=image.color;
                ScreenCapture.CaptureScreenshot(Path.Combine(output,"01-before.png"));yield return null;
                for(var speed=1;speed<=2;speed++)
                {
                    loop.SetGameSpeed(speed);yield return new WaitForSeconds(.2f);
                    var hp=a.Hp;var gameStart=Time.time;var realStart=Time.realtimeSinceStartup;
                    Assert.That(Hit(combat,a,.25f),Is.True);Assert.That(a.Hp,Is.EqualTo(hp-(BigDyadic).25f));
                    Assert.That(Flash(image),Is.True);Assert.That(Flash(other),Is.False);
                    Assert.That(image.color,Is.EqualTo(originalColor));Assert.That(a.HitFlashRemaining,Is.EqualTo(.08f));
                    while(Flash(image)&&Time.realtimeSinceStartup<realStart+1)yield return null;
                    var gameElapsed=Time.time-gameStart;var realElapsed=Time.realtimeSinceStartup-realStart;
                    Assert.That(Flash(image),Is.False);Assert.That(image.material,Is.SameAs(original));
                    Assert.That(gameElapsed,Is.InRange(.055f,.15f));
                    Assert.That(realElapsed,Is.InRange(.02f,.18f));
                    trace.Add(speed+","+gameElapsed+","+realElapsed);
                    // PNG readback can stall a frame. Capture a separate hit after measuring the clock.
                    yield return new WaitForSeconds(.2f);Hit(combat,a,.01f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(output,"02-hit-speed-"+speed+".png"));yield return null;
                    yield return new WaitForSeconds(.12f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(output,"03-restored-speed-"+speed+".png"));yield return null;
                }
                loop.SetGameSpeed(1);yield return new WaitForSeconds(.2f);
                Hit(combat,a,.01f);var remaining=a.HitFlashRemaining;loop.PauseGame();
                yield return new WaitForSecondsRealtime(.12f);
                Assert.That(a.HitFlashRemaining,Is.EqualTo(remaining));Assert.That(Flash(image),Is.True);
                loop.ResumeGame();yield return new WaitForSeconds(.12f);Assert.That(Flash(image),Is.False);
                yield return new WaitForSeconds(.2f);Hit(combat,a,.01f);
                image.gameObject.SetActive(false);Assert.That(Flash(image),Is.False);
                image.gameObject.SetActive(true);yield return new WaitForSeconds(.2f);

                var normalFrames=0;var whiteFrames=0;var spriteChanges=0;var previous=image.sprite;
                var startHp=a.Hp;var hits=0;var end=Time.time+.65f;
                while(Time.time<end)
                {
                    Hit(combat,a,.01f);hits++;
                    if(Flash(image))whiteFrames++;else normalFrames++;
                    if(image.sprite!=previous){spriteChanges++;previous=image.sprite;}
                    Assert.That(Flash(other),Is.False);yield return null;
                }
                Assert.That(a.Hp,Is.EqualTo(startHp-(BigDyadic).01f*hits));
                Assert.That(whiteFrames,Is.GreaterThan(1));Assert.That(normalFrames,Is.GreaterThan(1));Assert.That(spriteChanges,Is.GreaterThan(1));
                trace.Add("focus-fire,hits="+hits+",whiteFrames="+whiteFrames+",normalFrames="+normalFrames+",spriteChanges="+spriteChanges);
                yield return new WaitForSeconds(.2f);Assert.That(Flash(image),Is.False);
                startHp=a.Hp;
                for(var i=0;i<8;i++){Hit(combat,a,.01f,true);Assert.That(Flash(image),Is.False);yield return null;}
                Assert.That(a.Hp,Is.EqualTo(startHp-(BigDyadic).01f*8));
                var status=loop.GetComponent<EnemyStatusSystem>();
                status.ApplyStatus(a.Id,StatusKind.Dot,1,.25f,StatusCategory.Branch,999);
                startHp=a.Hp;yield return new WaitForSeconds(.18f);
                Assert.That(a.Hp<startHp,Is.True);Assert.That(Flash(image),Is.False,"frame-based status DoT must not restart flash");
                status.PurgeEnemy(a.Id);

                SaveManager.SaveReducedMotion(true);yield return new WaitForSeconds(.2f);
                Hit(combat,a,.01f);Assert.That(Flash(image),Is.False);Assert.That(a.HitFlashRemaining,Is.Zero);
                SaveManager.SaveReducedMotion(false);yield return new WaitForSeconds(.2f);
                Hit(combat,a,.01f);Assert.That(Flash(image),Is.True);var oldView=a.View;
                Hit(combat,a,2000);Assert.That(a.View,Is.Null);Assert.That(Flash(image),Is.False);Assert.That(image.material,Is.SameAs(original));
                Assert.That(oldView.activeSelf,Is.False);Assert.That(wave.ContainsEnemy(a),Is.False);
                yield return new WaitForSeconds(.12f);
                var returned=pool.GetEnemyView(loop.transform,"ReacquiredWhiteHit",EnemyArchetype.Grunt);
                var p=returned.GetComponent<PooledView>();var reused=p.UiVisualImage!=null?p.UiVisualImage:p.UiImage;
                Assert.That(Flash(reused),Is.False);Assert.That(reused.material.shader.name,Is.Not.EqualTo("ChaosDice/UI/EnemyHitSilhouette"));pool.ReleaseView(returned);
                Hit(combat,b,.01f);Assert.That(Flash(other),Is.True);wave.ResetRun();
                Assert.That(Flash(other),Is.False);Assert.That(b.View,Is.Null);Assert.That(b.HitFlashRemaining,Is.Zero);Assert.That(b.HitFlashCooldown,Is.Zero);
                ScreenCapture.CaptureScreenshot(Path.Combine(output,"04-run-cleanup.png"));yield return null;
                // Verify the normal auto-target/fire/pending-hit pipeline, not only the resolved-hit fixture.
                Assert.That(loop.Board.DebugPlaceTower(TowerFaction.Alley),Is.True);
                var tower=loop.Board.Towers[0];tower.Cooldown=0;
                wave.BeginWave(1);var automaticTarget=wave.Enemies[0];automaticTarget.Hp=1000;
                // Reach is measured from the board/base center, rather than each tower's slot.
                automaticTarget.Position=new Vector2(0,loop.Board.GetBaseBoundaryY()
                    +Mathf.Min(.5f,loop.Board.GetDefinition(tower).Range*.5f));
                typeof(WaveSystem).GetMethod("RefreshEnemyViews",Private).Invoke(wave,new object[]{false});
                var automaticImage=Visual(automaticTarget);combat.enabled=true;
                deadline=Time.realtimeSinceStartup+3;
                while(automaticTarget.Hp==(BigDyadic)1000&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(automaticTarget.Hp<(BigDyadic)1000,Is.True,"real auto-fire must resolve damage");
                Assert.That(Flash(automaticImage),Is.True,"auto-fire must use the silhouette endpoint");
                combat.enabled=false;
                trace.Add("automatic-tower-hit,hp="+automaticTarget.Hp.ToSingle()+",flash="+Flash(automaticImage));
                ScreenCapture.CaptureScreenshot(Path.Combine(output,"05-automatic-tower-hit.png"));yield return null;
                yield return new WaitForSeconds(.12f);Assert.That(Flash(automaticImage),Is.False);
                ScreenCapture.CaptureScreenshot(Path.Combine(output,"06-automatic-tower-restored.png"));yield return null;
                File.WriteAllLines(Path.Combine(output,"timing-and-lifecycle.csv"),trace);TestContext.WriteLine(string.Join("\n",trace));
            }
            finally
            {
                loop.ResumeGame();wave.ResetRun();combat.enabled=true;loop.SetGameSpeed(savedSpeed);
                SaveManager.SaveReducedMotion(savedMotion);UnityEngine.Random.state=random;
            }
        }
    }
}
#endif
