using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice.Tests
{
    public sealed class AugmentFactorViewTests
    {
        [UnityTest] public IEnumerator InactiveOverlayReplaysTheImmutableConfirmedSnapshotWithoutRebuildingSiblings()
        {
            AugmentSettlementFactors.ResetRun();
            var owner=new GameObject("FactorViewFixture");owner.SetActive(false);
            var labelObject=new GameObject("ExistingFactorLabel",typeof(RectTransform),typeof(TextMeshProUGUI));labelObject.transform.SetParent(owner.transform,false);
            var label=labelObject.GetComponent<TMP_Text>();
            var highlights=Enumerable.Range(0,5).Select(i=>new GameObject("ExistingHighlight"+i)).ToArray();
            foreach(var child in highlights)child.transform.SetParent(owner.transform,false);
            var view=owner.AddComponent<AugmentSettlementFactorView>();var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            typeof(AugmentSettlementFactorView).GetField("factors",flags).SetValue(view,label);
            typeof(AugmentSettlementFactorView).GetField("finalOnesHighlights",flags).SetValue(view,highlights);
            var names=Enumerable.Range(0,owner.transform.childCount).Select(i=>owner.transform.GetChild(i).name).ToArray();
            var result=new GambleResult{DiceInSlotOrder=new[]{1,2,1,5,3}};
            typeof(GambleResult).GetProperty("ConfirmedReturnAmount").SetValue(result,(BigInteger)99);
            typeof(GambleResult).GetProperty("AugmentFactors").SetValue(result,AugmentSettlementFactors.Combine(null,new[]{new AugmentSettlementFactor(31,"추가 골드 계산 +100")}));
            try
            {
                AugmentSettlementFactors.Publish(result);owner.SetActive(true);yield return null;
                StringAssert.Contains("계산 +100",label.text);StringAssert.Contains("실제 총입금 99",label.text);
                Assert.That(highlights[0].activeSelf&&highlights[2].activeSelf,Is.True);
                Assert.That(highlights[1].activeSelf||highlights[3].activeSelf||highlights[4].activeSelf,Is.False);
                CollectionAssert.AreEqual(names,Enumerable.Range(0,owner.transform.childCount).Select(i=>owner.transform.GetChild(i).name));
                label.text="unchanged on duplicate";AugmentSettlementFactors.Publish(result);Assert.That(label.text,Is.EqualTo("unchanged on duplicate"));
                AugmentSettlementFactors.ResetRun();Assert.That(label.text,Is.Empty);Assert.That(highlights.Any(x=>x.activeSelf),Is.False);
                AugmentSettlementFactors.Publish(result);owner.SetActive(false);AugmentSettlementFactors.ResetRun();owner.SetActive(true);yield return null;
                Assert.That(label.text,Is.Empty);Assert.That(highlights.Any(x=>x.activeSelf),Is.False);
            }
            finally {Object.DestroyImmediate(owner);AugmentSettlementFactors.ResetRun();}
        }
        [UnityTest] public IEnumerator ReceiptResetsInTheActiveViewAndAfterDisableResetEnable()
        {
            var owner=new GameObject("ReceiptResetFixture");owner.SetActive(false);
            var rules=owner.AddComponent<RuleDraftSystem>();var ledger=rules.RuntimeState.Preparation;
            ledger.BeginPreparation(1,1000,0,false);ledger.BeginPaidUpgrade(ledger.Quote(100,false,false,false),1,false);ledger.CompletePaidUpgrade(0,false);
            var labelObject=new GameObject("ExistingReceipt",typeof(RectTransform),typeof(TextMeshProUGUI));labelObject.transform.SetParent(owner.transform,false);
            var label=labelObject.GetComponent<TMP_Text>();var view=owner.AddComponent<AugmentUpgradeReceiptView>();var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            typeof(AugmentUpgradeReceiptView).GetField("rules",flags).SetValue(view,rules);typeof(AugmentUpgradeReceiptView).GetField("receipt",flags).SetValue(view,label);
            try
            {
                owner.SetActive(true);yield return null;StringAssert.Contains("실제 지불 100",label.text);
                rules.ResetRun();Assert.That(label.text,Is.Empty);
                label.text="old receipt";owner.SetActive(false);rules.ResetRun();owner.SetActive(true);yield return null;Assert.That(label.text,Is.Empty);
            }
            finally {Object.DestroyImmediate(owner);}
        }
    }
}
