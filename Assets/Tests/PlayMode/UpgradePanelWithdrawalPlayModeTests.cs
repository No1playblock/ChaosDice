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
using TMPro;
namespace ChaosDice.Tests
{
    public sealed class UpgradePanelWithdrawalPlayModeTests
    {
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        static readonly string Output=Path.GetFullPath("Temp/UpgradePanelWithdrawal-20261102/runtime");
        bool hadPending;string originalPending;
        [SetUp] public void PreservePending(){Directory.CreateDirectory(Output);hadPending=SaveManager.HasPendingTowerUpgrade();originalPending=SaveManager.ReadPendingTowerUpgrade();SaveManager.ClearPendingTowerUpgrade();}
        [TearDown] public void RestorePending()
        {
            if(hadPending)SaveManager.WritePendingTowerUpgrade(originalPending);else SaveManager.ClearPendingTowerUpgrade();
            var restored=SaveManager.HasPendingTowerUpgrade()==hadPending&&SaveManager.ReadPendingTowerUpgrade()==originalPending;
            File.WriteAllText(Path.Combine(Output,"pending-save-restoration.json"),"{\"hadPendingBefore\":"+hadPending.ToString().ToLowerInvariant()+",\"restoredExactly\":"+restored.ToString().ToLowerInvariant()+"}");
            Assert.That(restored,Is.True,"restore original pending presence and byte-for-byte payload in NUnit finally/teardown");
        }
        static Transform SceneObject(string name)=>Resources.FindObjectsOfTypeAll<Transform>().Single(x=>x.gameObject.scene.IsValid()&&x.name==name);
        static object Call(object o,string n,params object[] a)=>o.GetType().GetMethods(Flags).First(x=>x.Name==n&&x.GetParameters().Length==a.Length).Invoke(o,a);
        static int Cuts(TowerInstance t)=>t.Upgrade.DCut+t.Upgrade.SCut+t.Upgrade.MCut+t.Upgrade.RCut;
        static int Suppressed(TowerInstance t)=>t.Upgrade.FeedbackSuppressedD+t.Upgrade.FeedbackSuppressedS+t.Upgrade.FeedbackSuppressedM+t.Upgrade.FeedbackSuppressedR;
        static void AssertWithdrawn()
        {
            var root=SceneObject("UpgradeTransaction");Assert.That(root.gameObject.activeSelf,Is.False);
            var presenter=root.GetComponents<MonoBehaviour>().Single(x=>x.GetType().Name=="AugmentUpgradeReceiptView");
            Assert.That(presenter.enabled,Is.False);Assert.That(root.GetComponentsInChildren<TMP_Text>(true).Any(t=>t.enabled&&t.gameObject.activeInHierarchy),Is.False);
            foreach(var type in new[]{typeof(TowerUpgradeSystem),typeof(RuleDraftSystem)})
            {
                var changed=(Delegate)type.GetField("Changed",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                Assert.That(changed?.GetInvocationList().Any(d=>ReferenceEquals(d.Target,presenter))??false,Is.False,"withdrawn presenter must not subscribe to Changed");
            }
        }
        static IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Output,name+".png"),texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);
        }
        [UnityTest] public IEnumerator ActualUpgradeAndRewindSuppression_NoStandalonePaper_PreservesPaymentAndExistingCards()
        {
            Directory.CreateDirectory(Output);
            var bootstrap=typeof(GameLoopManager).Assembly.GetType("ChaosDice.BalanceDatabaseBootstrap");
            yield return (IEnumerator)bootstrap.GetMethod("PreloadAsync",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,null);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/SampleScene.unity",new LoadSceneParameters(LoadSceneMode.Single));
            var loop=UnityEngine.Object.FindFirstObjectByType<GameLoopManager>();var deadline=Time.realtimeSinceStartup+30;
            while(!loop.IsBootReady&&Time.realtimeSinceStartup<deadline)yield return null;Assert.That(loop.IsBootReady,Is.True);
            var uiType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("ChaosDice.ChaosDiceRuntimeUI")).First(t=>t!=null);
            var ui=Resources.FindObjectsOfTypeAll(uiType).Cast<MonoBehaviour>().First(x=>x.gameObject.activeInHierarchy);Call(ui,"OnApplicationFocus",true);
            var random=UnityEngine.Random.state;var upgrades=loop.GetComponent<TowerUpgradeSystem>();var trace=new List<string>();
            typeof(TowerUpgradeSystem).GetProperty("PersistPending",Flags).SetValue(upgrades,false);
            try
            {
                for(var scenario=0;scenario<2;scenario++)
                {
                    loop.StartRun(0);yield return null;if(loop.Rules.IsPanelOpen)loop.ApplyRuleChoice(0);loop.Rules.DebugClearRules();
                    loop.Economy.AddGold(1850);Assert.That(loop.DebugPlaceTower(TowerFaction.Alley),Is.True);
                    var tower=loop.Board.Towers[0];if(scenario==1)Assert.That(loop.DebugGrantRule(24),Is.True);
                    yield return new WaitForSecondsRealtime(1.6f);AssertWithdrawn();
                    Assert.That(upgrades.BeginUpgrade(tower.Slot),Is.True);var before=loop.Economy.Gold;
                    UnityEngine.Random.InitState(20261125);
                    Assert.That(upgrades.ConfirmPayment(),Is.True);var paid=upgrades.PaidCost;
                    Assert.That(loop.Economy.Gold,Is.EqualTo(before-(long)paid));
                    Assert.That(upgrades.Phase,Is.EqualTo(UpgradePhase.Presenting));
                    yield return null;
                    Assert.That(SceneObject("TowerUpgradeOverlay").gameObject.activeInHierarchy,Is.True,"existing upgrade UI remains visible");
                    yield return null;yield return Capture(scenario==0?"01-existing-upgrade-cards":"03-existing-rewind-cards");
                    var choice=scenario==0?0:Array.FindIndex(upgrades.Options,x=>x!=null&&x.HasLoss);
                    Assert.That(choice,Is.GreaterThanOrEqualTo(0),"production hand includes requested choice");
                    if(scenario==1)
                    {
                        // Keep the authored 25% rule unchanged. Seed its real next chance roll.
                        for(var seed=1;seed<10000;seed++){UnityEngine.Random.InitState(seed);var state=UnityEngine.Random.state;if(UnityEngine.Random.value<.01f){UnityEngine.Random.state=state;break;}}
                    }
                    var cuts=Cuts(tower);var suppression=Suppressed(tower);
                    Assert.That(upgrades.SelectOption(choice),Is.True);yield return null;
                    Assert.That(upgrades.Phase,Is.EqualTo(UpgradePhase.Idle));Assert.That(tower.Tier,Is.EqualTo(1));
                    Assert.That(loop.Economy.Gold,Is.EqualTo(before-(long)paid));Assert.That(tower.TotalInvested,Is.EqualTo(paid));
                    Assert.That(loop.Rules.Preparation.LastCreditedRefund,Is.EqualTo(System.Numerics.BigInteger.Zero));
                    if(scenario==1){Assert.That(upgrades.LastLossSuppressed,Is.True);Assert.That(Cuts(tower),Is.EqualTo(cuts));Assert.That(Suppressed(tower),Is.EqualTo(suppression+1));}
                    AssertWithdrawn();yield return new WaitForSecondsRealtime(.8f);AssertWithdrawn();
                    yield return Capture(scenario==0?"02-after-normal-upgrade-no-paper":"04-after-rewind-suppressed-no-paper");
                    trace.Add("scenario="+scenario+", goldBefore="+before+", paid="+paid+", goldAfter="+loop.Economy.Gold+", invested="+tower.TotalInvested+", refund="+loop.Rules.Preparation.LastCreditedRefund+", tier="+tower.Tier+", suppressed="+upgrades.LastLossSuppressed+", panelActive=false, presenterEnabled=false, ChangedSubscriptions=0");
                }
                Assert.That(SceneObject("ClearTransaction").GetComponents<MonoBehaviour>().Any(x=>x.GetType().Name=="AugmentClearReceiptView"),Is.True,"clear presenter is preserved");
                File.WriteAllLines(Path.Combine(Output,"upgrade-and-rewind-trace.txt"),trace);
            }
            finally{UnityEngine.Random.state=random;}
        }
    }
}
#endif
