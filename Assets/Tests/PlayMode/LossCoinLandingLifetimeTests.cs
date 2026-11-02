#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice.Tests
{
    public sealed class LossCoinLandingLifetimeTests
    {
        private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        [UnityTest]
        public IEnumerator RealLoss_LastCoinHoldsInRealtime_AfterCardClose_ThenFades_CleansOnReentryAndDestruction()
        {
            var preload=typeof(GameLoopManager).Assembly.GetType("ChaosDice.BalanceDatabaseBootstrap");
            yield return (IEnumerator)preload.GetMethod("PreloadAsync",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,null);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/SampleScene.unity",new LoadSceneParameters(LoadSceneMode.Single));
            var loop=UnityEngine.Object.FindFirstObjectByType<GameLoopManager>();
            var deadline=Time.realtimeSinceStartup+30;
            while(!loop.IsBootReady&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(loop.IsBootReady,Is.True);
            var uiType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("ChaosDice.ChaosDiceRuntimeUI")).First(t=>t!=null);
            var ui=Resources.FindObjectsOfTypeAll(uiType).Cast<MonoBehaviour>().First(t=>t.gameObject.activeInHierarchy);
            uiType.GetMethod("OnApplicationFocus",Private).Invoke(ui,new object[]{true});
            var screen=uiType.GetProperty("DiceGamble",Private).GetValue(ui);var type=screen.GetType();
            Func<string,object> field=n=>type.GetField(n,Private).GetValue(screen);
            var view=(Component)uiType.GetField("gambleSettlementView",Private).GetValue(ui);
            Func<string,object> reference=n=>view.GetType().GetProperty(n).GetValue(view);
            var flying=(Image[])reference("FlyingCoins");var hud=(TMP_Text)reference("HudGold");var card=(RectTransform)reference("Card");
            var originalSpeed=SaveManager.LoadGameSpeed();var originalMotion=SaveManager.LoadReducedMotion();var random=UnityEngine.Random.state;
            var settings=uiType.GetField("settingsScreen",Private).GetValue(ui);
            var setSpeed=settings.GetType().GetMethod("SetSettingsGameSpeed",Private|BindingFlags.Public);
            var output=Path.GetFullPath("Temp/LossCoinLinger-20261101/captures");Directory.CreateDirectory(output);
            var records=new List<string>{"speed,observedLanding,fadeStartAfterLanding,hiddenAfterLanding,ledger"};
            try
            {
                SaveManager.SaveReducedMotion(false);
                Assert.That((float)reference("LossLandingHold"),Is.EqualTo(.8f));
                Assert.That((float)reference("LossFadeDuration"),Is.EqualTo(.25f));
                for(var speed=1;speed<=2;speed++)
                {
                    loop.StartRun(0);yield return null;if(loop.Rules.IsPanelOpen)loop.ApplyRuleChoice(0);
                    foreach(var rule in loop.Rules.ActiveRules.ToArray())loop.Rules.DebugRevokeRuleById(rule.RuleId);
                    setSpeed.Invoke(settings,new object[]{speed});yield return null;yield return null;
                    yield return ResolveLoss(ui,screen,loop,100);
                    var ledger=loop.Economy.Gold;Assert.That(ledger,Is.EqualTo(50));
                    var count=(int)field("settlementPlannedCoins");Assert.That(count,Is.EqualTo(10));var last=count-1;
                    deadline=Time.realtimeSinceStartup+5;
                    while(((byte[])field("settlementCoinStates"))[last]!=5&&Time.realtimeSinceStartup<deadline)yield return null;
                    Assert.That(((byte[])field("settlementCoinStates"))[last],Is.EqualTo(5),
                        "showing="+field("settlementShowing")+" motion="+field("settlementMotion")
                        +" t="+field("settlementElapsed")+" launched="+field("settlementLaunchedCoins")
                        +" landed="+field("settlementLandedCoins")+" states="+string.Join(",",((byte[])field("settlementCoinStates")).Take(count)));
                    var landed=Time.realtimeSinceStartup;var position=flying[last].rectTransform.anchoredPosition;var rotation=flying[last].rectTransform.localRotation;
                    var alpha=flying[last].color.a;Assert.That(alpha,Is.GreaterThan(.9f));
                    ScreenCapture.CaptureScreenshot(Path.Combine(output,"speed-"+speed+"-01-last-landed.png"));
                    if(speed==1)
                    {
                        type.GetMethod("CloseSettlementResult",Private).Invoke(screen,null);
                        Assert.That(card.gameObject.activeSelf,Is.False,"receipt close must not cut the floor coins");
                    }
                    var fadeStart=-1f;var capturedHold=false;var capturedFade=false;
                    deadline=landed+2;
                    while(flying[last].enabled&&Time.realtimeSinceStartup<deadline)
                    {
                        var age=Time.realtimeSinceStartup-landed;
                        Assert.That(new BigInteger(loop.Economy.Gold),Is.EqualTo(new BigInteger(ledger)));
                        Assert.That(flying[last].rectTransform.anchoredPosition,Is.EqualTo(position));
                        Assert.That(flying[last].rectTransform.localRotation,Is.EqualTo(rotation));
                        if(age<.74f)Assert.That(flying[last].color.a,Is.EqualTo(alpha).Within(.001f));
                        if(fadeStart<0&&flying[last].color.a<alpha*.98f)fadeStart=age;
                        if(!capturedHold&&age>.62f&&age<.79f)
                        {ScreenCapture.CaptureScreenshot(Path.Combine(output,"speed-"+speed+"-02-hold.png"));capturedHold=true;}
                        if(!capturedFade&&flying[last].color.a<alpha*.75f&&flying[last].color.a>alpha*.1f)
                        {ScreenCapture.CaptureScreenshot(Path.Combine(output,"speed-"+speed+"-03-fade.png"));capturedFade=true;}
                        Assert.That(flying[last].canvasRenderer.cull,Is.False);
                        yield return null;
                    }
                    var hidden=Time.realtimeSinceStartup-landed;
                    Assert.That(flying[last].enabled,Is.False);Assert.That(capturedHold&&capturedFade,Is.True);
                    Assert.That(fadeStart,Is.InRange(.77f,.94f));Assert.That(hidden,Is.InRange(1.02f,1.18f));
                    Assert.That(hud.text,Is.EqualTo(ledger.ToString("N0")));
                    records.Add(speed+","+landed+","+fadeStart+","+hidden+","+ledger);
                    ScreenCapture.CaptureScreenshot(Path.Combine(output,"speed-"+speed+"-04-cleared.png"));
                    deadline=Time.realtimeSinceStartup+2;while((bool)field("settlementShowing")&&Time.realtimeSinceStartup<deadline)yield return null;
                    Assert.That((bool)field("settlementShowing"),Is.False);Assert.That(flying.Any(i=>i.enabled),Is.False);
                }
                // Reopening a fresh transaction replaces the old floor, never accumulates its coins.
                yield return ResolveLoss(ui,screen,loop,10);
                deadline=Time.realtimeSinceStartup+4;while((int)field("settlementLandedCoins")==0&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(flying.Any(i=>i.enabled),Is.True);var beforeReopen=loop.Economy.Gold;
                loop.Gamble.GrantWaveGambles();yield return null;Click(ui,"OpenGamble");yield return null;
                Assert.That(flying.Any(i=>i.enabled),Is.False);Assert.That(loop.Economy.Gold,Is.EqualTo(beforeReopen));
                type.GetMethod("CloseDiceOverlay",Private|BindingFlags.Public).Invoke(screen,null);yield return null;
                yield return ResolveLoss(ui,screen,loop,10);
                deadline=Time.realtimeSinceStartup+4;while((int)field("settlementLandedCoins")==0&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(flying.Any(i=>i.enabled),Is.True);var beforeDestroy=loop.Economy.Gold;
                UnityEngine.Object.Destroy(view.gameObject);yield return null;
                Assert.That((bool)field("settlementShowing"),Is.False);Assert.That((bool)field("settlementMotion"),Is.False);
                Assert.That(loop.Economy.Gold,Is.EqualTo(beforeDestroy));
                File.WriteAllLines(Path.Combine(output,"timing.csv"),records);TestContext.WriteLine(string.Join("\n",records));
            }
            finally
            {
                type.GetMethod("CancelSuccessPresentation",Private).Invoke(screen,null);
                setSpeed.Invoke(settings,new object[]{originalSpeed});SaveManager.SaveReducedMotion(originalMotion);UnityEngine.Random.state=random;
            }
        }
        private static IEnumerator ResolveLoss(Component ui,object screen,GameLoopManager loop,int stake)
        {
            loop.Gamble.GrantWaveGambles();yield return null;
            Click(ui,"OpenGamble");yield return null;
            screen.GetType().GetMethod("SetDiceStake",Private).Invoke(screen,new object[]{new BigInteger(stake),0});
            var before=loop.Economy.Gold;Click(ui,"DiceRoll");yield return new WaitForSecondsRealtime(1.1f);
            var dice=(int[])typeof(YahtzeeGambleSystem).GetField("dice",Private).GetValue(loop.Gamble);Array.Copy(new[]{1,2,3,4,6},dice,5);
            Click(ui,"DiceConfirm");Assert.That(loop.Economy.Gold,Is.EqualTo(before-stake));yield return null;
        }
        private static void Click(Component ui,string command)
        {
            var tagType=ui.GetType().Assembly.GetType("ChaosDice.UiCommandTag");
            var tag=ui.GetComponentsInChildren(tagType,true).Cast<Component>().First(t=>tagType.GetField("Command").GetValue(t).ToString()==command&&t.gameObject.activeInHierarchy&&t.GetComponent<Button>()!=null);
            var button=tag.GetComponent<Button>();Assert.That(button.interactable,Is.True,command);button.onClick.Invoke();
        }
    }
}
#endif
