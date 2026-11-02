#if UNITY_EDITOR
using System;
using System.Collections;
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
    public sealed class SettlementCoinHudPivotPlayModeTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        [UnityTest]
        public IEnumerator AuthoredLeftPivot_TwoPaidSuccesses_RebindAndDoubleSpeed_KeepCoinsVisibleAndCreditOnce()
        {
            var preload = typeof(GameLoopManager).Assembly.GetType("ChaosDice.BalanceDatabaseBootstrap");
            yield return (IEnumerator)preload.GetMethod("PreloadAsync", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, null);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/SampleScene.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var loop = UnityEngine.Object.FindFirstObjectByType<GameLoopManager>();
            var deadline = Time.realtimeSinceStartup + 30;
            while (!loop.IsBootReady && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(loop.IsBootReady, Is.True);
            loop.StartRun(0); yield return null;
            if (loop.Rules.IsPanelOpen) loop.ApplyRuleChoice(0);
            foreach (var rule in loop.Rules.ActiveRules.ToArray()) loop.Rules.DebugRevokeRuleById(rule.RuleId);
            yield return null; yield return null;
            var uiType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("ChaosDice.ChaosDiceRuntimeUI")).First(t => t != null);
            var ui = Resources.FindObjectsOfTypeAll(uiType).Cast<MonoBehaviour>().First(t => t.gameObject.activeInHierarchy);
            var screen = uiType.GetProperty("DiceGamble", Private).GetValue(ui);
            var type = screen.GetType();
            Func<string,object> field = name => type.GetField(name, Private).GetValue(screen);
            var view = (Component)uiType.GetField("gambleSettlementView", Private).GetValue(ui);
            Func<string,object> reference = name => view.GetType().GetProperty(name).GetValue(view);
            var icon = (RectTransform)reference("HudIcon");
            var hud = (TMP_Text)reference("HudGold");
            var bar = (RectTransform)ui.transform.Find("ChaosDiceCanvas/Root/MainHUD/TopResourceBar");
            var originalPivot = icon.pivot; var originalIconPose = icon.anchoredPosition;
            var originalSpeed = SaveManager.LoadGameSpeed(); var originalMotion = SaveManager.LoadReducedMotion();
            var random = UnityEngine.Random.state;
            var settings = uiType.GetField("settingsScreen", Private).GetValue(ui);
            var setSpeed = settings.GetType().GetMethod("SetSettingsGameSpeed", Private | BindingFlags.Public);
            var output = Path.GetFullPath("Temp/SettlementCoinPivotFix-20261101/after/two-successes"); Directory.CreateDirectory(output);
            long lastId = 0;
            try
            {
                SaveManager.SaveReducedMotion(false);
                for (var attempt = 0; attempt < 2; attempt++)
                {
                    setSpeed.Invoke(settings, new object[] { attempt + 1 });
                    if (attempt > 0) loop.Gamble.GrantWaveGambles(); // controlled next-wave charge; no money credit
                    uiType.GetMethod("CacheGeneratedReferences", Private).Invoke(ui, null);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(bar);
                    yield return null; yield return null;
                    Assert.That(bar.rect.height, Is.EqualTo(132).Within(.01));
                    Assert.That(icon.pivot, Is.EqualTo(originalPivot));
                    Assert.That(icon.pivot, Is.EqualTo(new Vector2(0,.5f)), "current authored layout regression trigger");
                    Click(ui,"OpenGamble"); yield return null;
                    type.GetMethod("SetDiceStake", Private).Invoke(screen,new object[]{new BigInteger(100),0});
                    var before = new BigInteger(loop.Economy.Gold);
                    Click(ui,"DiceRoll"); yield return new WaitForSecondsRealtime(1.1f);
                    var dice = (int[])typeof(YahtzeeGambleSystem).GetField("dice",Private).GetValue(loop.Gamble);
                    Array.Copy(new[]{4,4,4,4,4},dice,5);
                    Click(ui,"DiceConfirm");
                    var credited = new BigInteger(loop.Economy.Gold);
                    Assert.That(credited,Is.GreaterThan(before));
                    Assert.That(((GameObject)type.GetProperty("DiceOverlayPanel",Private).GetValue(screen)).activeSelf,Is.False);
                    var id=(long)field("latestDisplayedSettlementId");Assert.That(id,Is.GreaterThan(lastId));lastId=id;
                    var sawPop=false;var sawLanded=false;var sawFlight=false;var sawHudChange=false;
                    deadline=Time.realtimeSinceStartup+8;
                    while((bool)field("settlementShowing")&&Time.realtimeSinceStartup<deadline)
                    {
                        var flying=(Image[])reference("FlyingCoins");var pile=(Image[])reference("PileCoins");
                        var visible=flying.Where(i=>i.enabled&&i.gameObject.activeInHierarchy&&i.color.a>.01f).ToArray();
                        foreach(var image in visible)
                        {
                            Assert.That(image.canvasRenderer.cull,Is.False);
                            Assert.That(image.canvasRenderer.GetInheritedAlpha(),Is.GreaterThan(.01f));
                            var camera=image.canvas.rootCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:image.canvas.rootCanvas.worldCamera;
                            var p=RectTransformUtility.WorldToScreenPoint(camera,image.rectTransform.TransformPoint(image.rectTransform.rect.center));
                            Assert.That(p.x,Is.InRange(0,Screen.width));Assert.That(p.y,Is.InRange(0,Screen.height));
                        }
                        var launched=(int)field("settlementLaunchedCoins");var arrived=(int)field("settlementArrivedCoins");
                        if(!sawPop&&visible.Length>0&&launched==0)
                        {ScreenCapture.CaptureScreenshot(Path.Combine(output,"success-"+attempt+"-01-pop.png"));sawPop=true;}
                        if(!sawLanded&&pile.Any(i=>i.enabled)&&launched==0)
                        {ScreenCapture.CaptureScreenshot(Path.Combine(output,"success-"+attempt+"-02-landed.png"));sawLanded=true;}
                        if(!sawFlight&&visible.Length>0&&launched>0)
                        {ScreenCapture.CaptureScreenshot(Path.Combine(output,"success-"+attempt+"-03-flight.png"));sawFlight=true;}
                        if(arrived>0&&hud.text!=before.ToString("N0"))sawHudChange=true;
                        Assert.That(new BigInteger(loop.Economy.Gold),Is.EqualTo(credited),"visual callbacks cannot credit money");
                        yield return null;
                    }
                    Assert.That((bool)field("settlementShowing"),Is.False);
                    Assert.That(sawPop&&sawLanded&&sawFlight&&sawHudChange,Is.True,"all stages must be visible at speed "+(attempt+1));
                    Assert.That(hud.text,Is.EqualTo(credited.ToString("N0")));
                    Assert.That(icon.anchoredPosition,Is.EqualTo(originalIconPose));
                    ScreenCapture.CaptureScreenshot(Path.Combine(output,"success-"+attempt+"-04-arrived.png"));yield return null;
                    TestContext.WriteLine("success="+attempt+"; speed="+(attempt+1)+"; id="+id+"; before="+before+"; ledger="+credited+"; hud="+hud.text+"; pivot="+icon.pivot);
                }
            }
            finally
            {
                type.GetMethod("CancelSuccessPresentation",Private).Invoke(screen,null);
                setSpeed.Invoke(settings,new object[]{originalSpeed});SaveManager.SaveReducedMotion(originalMotion);UnityEngine.Random.state=random;
            }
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
