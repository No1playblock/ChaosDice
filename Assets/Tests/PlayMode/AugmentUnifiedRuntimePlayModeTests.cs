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
using UnityEngine.EventSystems;
using TMPro;
using BigInteger=System.Numerics.BigInteger;
namespace ChaosDice.Tests
{
    public sealed class AugmentUnifiedRuntimePlayModeTests
    {
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        static readonly string Output=Path.GetFullPath("Temp/AugmentUnified-20261102/runtime");
        GameLoopManager loop; MonoBehaviour ui; object screen; Component view;
        static object Get(object o,string n){var t=o.GetType();var p=t.GetProperty(n,Flags);return p!=null?p.GetValue(o):t.GetField(n,Flags).GetValue(o);}
        static void Set(object o,string n,object v){var t=o.GetType();var p=t.GetProperty(n,Flags);if(p!=null)p.SetValue(o,v);else t.GetField(n,Flags).SetValue(o,v);}
        static object Call(object o,string n,params object[] args)=>o.GetType().GetMethods(Flags).First(m=>m.Name==n&&m.GetParameters().Length==args.Length).Invoke(o,args);
        IEnumerator Load()
        {
            Directory.CreateDirectory(Output);
            var bootstrap=typeof(GameLoopManager).Assembly.GetType("ChaosDice.BalanceDatabaseBootstrap");
            yield return (IEnumerator)bootstrap.GetMethod("PreloadAsync",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,null);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/SampleScene.unity",new LoadSceneParameters(LoadSceneMode.Single));
            loop=UnityEngine.Object.FindFirstObjectByType<GameLoopManager>();var end=Time.realtimeSinceStartup+30;
            while(!loop.IsBootReady&&Time.realtimeSinceStartup<end)yield return null;
            Assert.That(loop.IsBootReady,Is.True);
            var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("ChaosDice.ChaosDiceRuntimeUI")).First(t=>t!=null);
            ui=Resources.FindObjectsOfTypeAll(type).Cast<MonoBehaviour>().First(x=>x.gameObject.activeInHierarchy);
            Call(ui,"OnApplicationFocus",true);screen=Get(ui,"DiceGamble");view=(Component)Get(ui,"gambleSettlementView");
            loop.StartRun(0);yield return null;if(loop.Rules.IsPanelOpen)loop.ApplyRuleChoice(0);loop.Rules.DebugClearRules();yield return null;
        }
        static IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());UnityEngine.Object.Destroy(image);
        }
        void Click(string command)
        {
            var tag=ui.GetComponentsInChildren<Component>(true).First(t=>t!=null&&t.GetType().Name=="UiCommandTag"&&Get(t,"Command").ToString()==command&&t.gameObject.activeInHierarchy);
            var button=tag.GetComponent<Button>();Assert.That(button.interactable,Is.True,command);button.onClick.Invoke();
        }
        [UnityTest] public IEnumerator ActualAutomaticDoubleStrike_TwoParticlesTwoHits_BlueEcho_FirstKillCancelsAndPoolReuses()
        {
            yield return Load();var combat=loop.GetComponent<TowerCombat>();var wave=loop.Wave;var pool=loop.GetComponent<ObjectPoolManager>();
            var savedSpeed=SaveManager.LoadGameSpeed();var savedMotion=SaveManager.LoadReducedMotion();var random=UnityEngine.Random.state;
            var hits=new List<TowerHitObservation>();var numbers=new List<ResultContribution>();var trace=new List<string>();TowerInstance tower=null;
            var doubleRule=loop.Rules.GetRuleById(5);var savedChance=doubleRule.EffectValue;
            Action<TowerHitObservation> observe=h=>{hits.Add(h);if(tower!=null)tower.Cooldown=100;};
            Action<ResultContribution> number=x=>{if(x.Resource==ResultResource.Damage)numbers.Add(x);};
            combat.HitApplied+=observe;ResultFeedback.Applied+=number;
            try
            {
                SaveManager.SaveReducedMotion(false);loop.SetGameSpeed(1);
                doubleRule.EffectValue=1;Assert.That(loop.DebugPlaceTower(TowerFaction.Alley),Is.True);tower=loop.Board.Towers[0];loop.DebugGrantRule(5);
                loop.StartWave();wave.enabled=false;Set(loop.Rules,"TowerDoubleAttackChance",1f);
                var enemy=wave.Enemies[0];enemy.Hp=10000;enemy.Position=new Vector2(0,loop.Board.GetBaseBoundaryY()+1.3f);
                Call(wave,"RefreshEnemyViews",false);tower.Cooldown=0;Time.timeScale=.25f;
                var particles=new ParticleSystem.Particle[80];var sawTwo=false;var sawBlue=false;var captured=false;var deadline=Time.realtimeSinceStartup+10;
                while(hits.Count<2&&Time.realtimeSinceStartup<deadline)
                {
                    var system=(ParticleSystem)Get(pool,"pebbleParticles");
                    if(system!=null){var count=system.GetParticles(particles);sawTwo|=count>=2;
                        for(var i=0;i<count;i++){var c=particles[i].startColor;sawBlue|=c.b>c.r+40;}
                        if(count>=2&&!captured){yield return new WaitForSeconds(.025f);Time.timeScale=0;yield return Capture("01-double-projectiles-and-badge");Time.timeScale=.25f;captured=true;}}
                    yield return null;
                }
                Assert.That(hits.Count,Is.EqualTo(2),"actual hits; chance="+loop.Rules.TowerDoubleAttackChance+", pending="+((IList)Get(combat,"pendingHits")).Count);Assert.That(hits[0].RawDamage,Is.EqualTo(hits[1].RawDamage));
                Assert.That(enemy.Hp,Is.EqualTo((BigDyadic)10000-hits[0].EffectiveDamage-hits[1].EffectiveDamage));
                Assert.That(sawTwo&&sawBlue,Is.True,"real same-shape particle system carries white primary and blue echo");
                Assert.That(numbers.Count,Is.EqualTo(2),"result contribution count");Assert.That(numbers[1].ExactBase,Is.EqualTo((BigDyadic)0));
                Assert.That(numbers[1].ImpactSequence,Is.Not.EqualTo(numbers[0].ImpactSequence));
                yield return Capture("02-second-blue-damage");
                trace.Add("actual auto-fire: hits="+hits.Count+", raw="+hits[0].RawDamage+"+"+hits[1].RawDamage+", hp="+enemy.Hp+", white+blue="+sawTwo+"/"+sawBlue);
                Time.timeScale=1;yield return new WaitForSeconds(.5f);Assert.That(hits.Count,Is.EqualTo(2),"no third hit");
                wave.ResetRun();wave.BeginWave(1);wave.enabled=false;hits.Clear();numbers.Clear();
                enemy=wave.Enemies[0];enemy.Hp=1;enemy.Position=new Vector2(0,loop.Board.GetBaseBoundaryY()+1.3f);
                Call(wave,"RefreshEnemyViews",false);Set(loop.Rules,"TowerDoubleAttackChance",1f);tower.Cooldown=0;
                var oldView=enemy.View;var kills=0;Action<EnemyRuntime> killed=e=>{if(ReferenceEquals(e,enemy))kills++;};WaveSystem.EnemyKilled+=killed;
                try{deadline=Time.realtimeSinceStartup+5;while(hits.Count==0&&Time.realtimeSinceStartup<deadline)yield return null;yield return new WaitForSeconds(.5f);
                    Assert.That(hits.Count,Is.EqualTo(1));Assert.That(kills,Is.EqualTo(1));Assert.That(numbers.Count,Is.EqualTo(1));
                    Assert.That(wave.ContainsEnemy(enemy),Is.False);Assert.That(oldView.activeSelf,Is.False);
                    Assert.That(((IList)Get(pool,"echoProjectiles")).Count,Is.Zero);
                    var returned=pool.GetEnemyView(loop.transform,"DoubleReuse",EnemyArchetype.Grunt);Assert.That(returned.activeSelf,Is.True);pool.ReleaseView(returned);
                    trace.Add("first-hit kill: one capped hit/one death/one contribution; echo trackers empty; enemy view reacquired clean");}
                finally{WaveSystem.EnemyKilled-=killed;}
                File.WriteAllLines(Path.Combine(Output,"automatic-double-strike.txt"),trace);
            }
            finally{doubleRule.EffectValue=savedChance;combat.HitApplied-=observe;ResultFeedback.Applied-=number;wave.enabled=true;wave.ResetRun();loop.SetGameSpeed(savedSpeed);SaveManager.SaveReducedMotion(savedMotion);UnityEngine.Random.state=random;Time.timeScale=1;}
        }
        [UnityTest] public IEnumerator ActualSettlementAndMeasuredOverflow_ScrollReadHold_InterruptAndReducedMotion_DoNotPayTwice()
        {
            yield return Load();var savedMotion=SaveManager.LoadReducedMotion();var random=UnityEngine.Random.state;
            var layout=Get(view,"ReceiptFactors");var card=(RectTransform)Get(view,"Card");var amount=(TMP_Text)Get(view,"Amount");var pile=(RectTransform)Get(view,"Pile");
            var baseline=card.sizeDelta;var top=card.anchoredPosition;var font=amount.fontSize;var pilePos=pile.anchoredPosition;
            var trace=new List<string>();
            try
            {
                SaveManager.SaveReducedMotion(false);foreach(var id in new[]{31,36,39,67})loop.DebugGrantRule(id);
                Click("OpenGamble");yield return null;Call(screen,"SetDiceStake",new BigInteger(100),0);Click("DiceRoll");yield return new WaitForSecondsRealtime(1.1f);
                Array.Copy(new[]{1,1,1,6,6},(int[])Get(loop.Gamble,"dice"),5);Click("DiceConfirm");var paid=loop.Economy.Gold;
                var confirmed=AugmentSettlementFactors.LastConfirmed;Assert.That(confirmed,Is.Not.Null);Assert.That(confirmed.AugmentFactors.Count,Is.GreaterThanOrEqualTo(2));
                yield return new WaitForSecondsRealtime(.8f);Assert.That((int)Get(layout,"FactorCount"),Is.EqualTo(confirmed.AugmentFactors.Count));
                yield return Capture("03-actual-multiple-factor-receipt");
                trace.Add("actual settlement id="+confirmed.SettlementId+", factors="+confirmed.AugmentFactors.Count+", gold="+paid+", return="+confirmed.ConfirmedReturnAmount);
                Call(screen,"CancelSettlementVisual",false);Assert.That(card.sizeDelta,Is.EqualTo(baseline));
                card.gameObject.SetActive(true);((CanvasGroup)Get(view,"Group")).alpha=1;
                var scroll=(ScrollRect)Get(layout,"list");var oldInput=Get(layout,"inputArea");
                var boundary=new GameObject("QA available height boundary",typeof(RectTransform));var boundaryRect=(RectTransform)boundary.transform;
                boundaryRect.SetParent(card.parent,false);boundaryRect.anchorMin=boundaryRect.anchorMax=boundaryRect.pivot=new Vector2(0,1);boundaryRect.anchoredPosition=new Vector2(0,-800);boundaryRect.sizeDelta=new Vector2(1080,1);
                try
                {
                    foreach(var count in new[]{0,1,3,6,12})
                    {
                        Call(layout,"RestoreLayout");Set(layout,"inputArea",boundaryRect);
                        var fixture=new GambleResult{Pattern="레이아웃 검증용 · 실제 지급 없음"};Set(fixture,"SettlementId",5000L+count);
                        Set(fixture,"AugmentFactors",Array.AsReadOnly(Enumerable.Range(0,count).Select(i=>new AugmentSettlementFactor(31,"장문 요인 "+i+" · 실제 적용 금액과 서로 다른 계산 기준을 구분하고 상세 사유를 표시하는 줄바꿈 검증")).ToArray()));
                        Call(layout,"Show",fixture);Canvas.ForceUpdateCanvases();
                        Assert.That(card.sizeDelta.x,Is.EqualTo(baseline.x));Assert.That(card.anchoredPosition,Is.EqualTo(top));Assert.That(amount.fontSize,Is.EqualTo(font));
                        Assert.That(pile.anchoredPosition,Is.EqualTo(pilePos),"bottom anchor already follows growing paper");
                        trace.Add("layout fixture rows="+count+", height="+card.rect.height+", overflow="+Get(layout,"IsOverflowing"));
                    }
                    Assert.That((bool)Get(layout,"IsOverflowing"),Is.True);Set(layout,"readingUntil",Time.unscaledTime-1);
                    yield return null;Canvas.ForceUpdateCanvases();
                    var canvas=view.GetComponentInParent<Canvas>().rootCanvas;var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                    var center=RectTransformUtility.WorldToScreenPoint(camera,scroll.viewport.TransformPoint(scroll.viewport.rect.center));
                    var data=new PointerEventData(EventSystem.current){position=center,scrollDelta=new Vector2(0,-1)};var raycasts=new List<RaycastResult>();EventSystem.current.RaycastAll(data,raycasts);
                    Assert.That(raycasts.Any(x=>x.gameObject==scroll.viewport.gameObject),Is.True,"viewport receives actual UI raycast: active="+scroll.gameObject.activeInHierarchy+", group="+((CanvasGroup)Get(view,"Group")).alpha+", center="+center+", hits="+string.Join(",",raycasts.Select(x=>x.gameObject.name)));
                    ExecuteEvents.ExecuteHierarchy(scroll.viewport.gameObject,data,ExecuteEvents.scrollHandler);
                    Assert.That((bool)Get(layout,"KeepReading"),Is.True);Assert.That(scroll.verticalNormalizedPosition,Is.LessThan(1));
                    yield return Capture("04-overflow-scroll-layout-fixture");
                    ExecuteEvents.ExecuteHierarchy(scroll.viewport.gameObject,data,ExecuteEvents.pointerDownHandler);
                    Set(layout,"readingUntil",Time.unscaledTime-1);Assert.That((bool)Get(layout,"KeepReading"),Is.True,"held pointer defers exit");
                    ExecuteEvents.ExecuteHierarchy(scroll.viewport.gameObject,data,ExecuteEvents.pointerUpHandler);
                    trace.Add("viewport raycast/scroll changes content; pointer hold and release extend read window");
                }
                finally{Call(layout,"RestoreLayout");Set(layout,"inputArea",oldInput);UnityEngine.Object.Destroy(boundary);card.gameObject.SetActive(false);}
                Assert.That(loop.Economy.Gold,Is.EqualTo(paid));Assert.That(card.sizeDelta,Is.EqualTo(baseline));
                SaveManager.SaveReducedMotion(true);Click("OpenGamble");yield return null;Call(screen,"SetDiceStake",new BigInteger(100),0);Click("DiceRoll");yield return new WaitForSecondsRealtime(1.1f);Click("DiceConfirm");paid=loop.Economy.Gold;
                yield return new WaitForSecondsRealtime(.5f);Call(screen,"CancelSettlementVisual",false);
                Assert.That(card.sizeDelta,Is.EqualTo(baseline));Assert.That(loop.Economy.Gold,Is.EqualTo(paid));
                trace.Add("reduced-motion confirmed/interrupt restores authored geometry and no duplicate payment");
                File.WriteAllLines(Path.Combine(Output,"receipt-layout-and-money.txt"),trace);
            }
            finally{Call(screen,"CancelSettlementVisual",false);SaveManager.SaveReducedMotion(savedMotion);UnityEngine.Random.state=random;}
        }
        [UnityTest] public IEnumerator All72OwnedDescriptions_CurrentStateSeparated_ApprovedSpritesConnected()
        {
            yield return Load();var profile=Get(ui,"Profile");var rows=new List<string>{"id\tname\tcurrentState\tdescriptionMatches"};
            Call(ui,"OpenInGameProfileOverlay");Call(profile,"SetInGameProfileTab",0);
            var slot=ui.GetComponentsInChildren<Transform>(true).First(t=>t.name=="AugmentSlot0");
            for(var id=1;id<=72;id++)
            {
                loop.Rules.DebugClearRules();Assert.That(loop.DebugGrantRule(id),Is.True,"grant "+id);Call(profile,"RefreshInGameProfileOverlayData");
                var rule=loop.Rules.GetRuleById(id);var description=slot.Find("Description").GetComponentInChildren<TMP_Text>(true);
                var state=slot.Find("CurrentState").GetComponent<TMP_Text>();
                var expected=RuleNumericFeedback.Read(rule,loop.Rules,loop.Board,loop.Wave,loop.Economy.Gold,loop.GetComponent<BaseHPSystem>().Hp,loop.GetComponent<BaseHPSystem>().MaxHp);
                Assert.That(description.text,Is.EqualTo(rule.Description),"rule "+id);Assert.That(state.text,Is.EqualTo(expected),"state "+id);
                Assert.That(state.text.StartsWith("설정"),Is.False,"static tuning must not repeat in current state");
                rows.Add(id+"\t"+rule.RuleName+"\t"+state.text+"\ttrue");
                if(id==55){yield return new WaitForSecondsRealtime(4);yield return Capture("05-owned-coupon-and-separated-state");}
            }
            loop.Rules.DebugClearRules();foreach(var id in new[]{2,7,58,72})loop.DebugGrantRule(id);
            Call(profile,"RefreshInGameProfileOverlayData");yield return new WaitForSecondsRealtime(4);yield return Capture("06-owned-buff-base-states");
            var graphics=UnityEngine.Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None).Where(x=>x.enabled&&x.canvas!=null).Select(x=>x.name+" | "+(x is Image?(((Image)x).sprite?((Image)x).sprite.name:""):((x as TMP_Text)?.text))+" | size "+x.rectTransform.rect.size+" | "+UnityEditor.AnimationUtility.CalculateTransformPath(x.transform,null)+" | sort "+x.canvas.sortingOrder);
            File.WriteAllLines(Path.Combine(Output,"profile-graphics.txt"),graphics);
            foreach(var key in new[]{"status_burn","status_vulnerable","status_mark","badge_double_strike_blue","icon_discount_coupon","icon_base_shield"})
                Assert.That(Resources.Load<Sprite>("VFX/AugmentUnified/"+key),Is.Not.Null,key);
            File.WriteAllLines(Path.Combine(Output,"owned-72.tsv"),rows);Call(ui,"CloseInGameProfileOverlay");
        }
    }
}
#endif
