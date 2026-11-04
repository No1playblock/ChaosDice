#if UNITY_EDITOR
using System;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class EnemyStatusLayoutTests
    {
        private GameObject owner;
        private static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.SetParent(parent,false);r.sizeDelta=size;return r;
        }
        private static Bounds BoundsOf(RectTransform rect)
        {
            var corners=new Vector3[4];rect.GetWorldCorners(corners);
            var b=new Bounds(corners[0],Vector3.zero);for(var i=1;i<4;i++)b.Encapsulate(corners[i]);return b;
        }
        private static void Lifecycle(EnemyStatusVisual v,string method) { typeof(EnemyStatusVisual).GetMethod(method,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(v,null); }
        [TearDown] public void Cleanup(){if(owner!=null){foreach(var v in owner.GetComponentsInChildren<EnemyStatusVisual>(true))Lifecycle(v,"OnDisable");UnityEngine.Object.DestroyImmediate(owner);}}

        [TestCase(164f)] [TestCase(114f)]
        public void ActualBarBounds_KeepIconsAndValuesAboveBar_AndInFront(float height)
        {
            owner=new GameObject("StatusLayoutFixture",typeof(RectTransform),typeof(Canvas));
            var canvas=owner.GetComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingOrder=20;
            var enemy=Rect("Enemy",owner.transform,new Vector2(height,height));
            var bar=Rect("Health",owner.transform,new Vector2(72,10));bar.anchoredPosition=new Vector2(0,height*.5f+17);
            var visual=enemy.gameObject.AddComponent<EnemyStatusVisual>();
            visual.SetActualRuleStates(3,true,true);visual.Render(StatusKind.Dot,false);visual.BindHealthBar(bar);
            var layer=enemy.Find("EnemyStatusLayer");var row=layer.GetComponent<Canvas>();
            Assert.That(row.overrideSorting,Is.True);Assert.That(row.sortingOrder,Is.GreaterThan(canvas.sortingOrder));
            var badges=layer.Cast<Transform>().Where(t=>t.gameObject.activeSelf).ToArray();
            Assert.That(badges.Select(t=>t.name),Is.EquivalentTo(new[]{"Mark","Vulnerable","Burn"}));
            var barBounds=BoundsOf(bar);
            foreach(var badge in badges)
            {
                Assert.That(BoundsOf((RectTransform)badge).min.y,Is.GreaterThan(barBounds.max.y));
                var label=badge.GetComponentInChildren<TMP_Text>(true);
                Assert.That(BoundsOf(label.rectTransform).min.y,Is.GreaterThan(barBounds.max.y));
                Assert.That(label.textWrappingMode,Is.EqualTo(TextWrappingModes.NoWrap));
            }
            for(var i=0;i<badges.Length;i++)for(var j=i+1;j<badges.Length;j++)
                Assert.That(BoundsOf(badges[i].Find("Value") as RectTransform).Intersects(BoundsOf(badges[j].Find("Value") as RectTransform)),Is.False);
            // Pool disable/reparent/reactivation must reuse the same authored runtime lane.
            var oldId=layer.GetInstanceID();enemy.gameObject.SetActive(false);enemy.gameObject.SetActive(true);
            visual.Render(StatusKind.Stop|StatusKind.Slow,false);visual.BindHealthBar(bar);
            Assert.That(enemy.Find("EnemyStatusLayer").GetInstanceID(),Is.EqualTo(oldId));
            Assert.That(layer.childCount,Is.EqualTo(8));Assert.That(row.sortingOrder,Is.GreaterThan(canvas.sortingOrder));
        }

        [Test] public void BoundLayoutRefresh_AllocatesNoManagedMemoryAfterWarmup()
        {
            owner=new GameObject("StatusLayoutAllocationFixture",typeof(RectTransform),typeof(Canvas));
            var enemy=Rect("Enemy",owner.transform,new Vector2(164,164));
            var bar=Rect("Health",owner.transform,new Vector2(72,10));
            var visual=enemy.gameObject.AddComponent<EnemyStatusVisual>();visual.Render(StatusKind.Slow,false);
            for(var i=0;i<10;i++)visual.BindHealthBar(bar);
            var before=GC.GetAllocatedBytesForCurrentThread();
            for(var i=0;i<100;i++)visual.BindHealthBar(bar);
            var allocated=GC.GetAllocatedBytesForCurrentThread()-before;
            Assert.That(allocated,Is.EqualTo(0));
        }

        [Test] public void DisplacementRemainsActual_WhileOnlyStunBadgeAndValueAreVisible()
        {
            owner=new GameObject("PushDisplayFixture",typeof(RectTransform));
            var status=owner.AddComponent<EnemyStatusSystem>();var visual=owner.AddComponent<EnemyStatusVisual>();
            status.ApplyStatus(1,StatusKind.Displace,4,.25f,StatusCategory.Augment,71);
            status.ApplyStatus(1,StatusKind.Stop,0,1.5f,StatusCategory.Augment,71);
            var kinds=status.GetActiveKinds(1);
            Assert.That((EnemyStatusVisual.VisibleMask(kinds,false)&16)!=0,Is.True,"Semantic mask retains displacement");
            visual.Render(kinds,false);visual.RenderValues(status,1);
            var root=owner.transform.Find("EnemyStatusLayer");
            Assert.That(root.Cast<Transform>().Where(t=>t.gameObject.activeSelf).Select(t=>t.name),Is.EqualTo(new[]{"StunOrbit"}));
            Assert.That(root.Find("PushBar").GetComponentInChildren<TMP_Text>(true).text,Is.Empty);
            Assert.That(root.Find("StunOrbit").GetComponentInChildren<TMP_Text>(true).text,Does.Contain("1.5"));
            Assert.That(status.GetDisplacement(1),Is.EqualTo(4));
            Assert.That(status.GetRemaining(1,StatusKind.Displace),Is.EqualTo(.25f));
            Assert.That(status.GetStopRemaining(1,71),Is.EqualTo(1.5f));
        }

        [Test] public void HiddenPushConsumesNoSlot_OrChangesOtherStatusAlignment()
        {
            owner=new GameObject("PushSlotFixture",typeof(RectTransform));var visual=owner.AddComponent<EnemyStatusVisual>();
            visual.Render(StatusKind.Slow,false);
            var root=owner.transform.Find("EnemyStatusLayer");var slow=(RectTransform)root.Find("SlowRing");
            var withoutPush=slow.anchoredPosition;
            visual.Render(StatusKind.Slow|StatusKind.Displace,false);
            Assert.That(slow.anchoredPosition,Is.EqualTo(withoutPush));
            Assert.That(root.Cast<Transform>().Count(t=>t.gameObject.activeSelf),Is.EqualTo(1));
            Assert.That(root.Find("PushBar").gameObject.activeSelf,Is.False);
            visual.Render(StatusKind.Displace,false);
            Assert.That(root.gameObject.activeSelf,Is.False,"A hidden-only state leaves no empty lane");
        }

        [TestCase(114f)] [TestCase(164f)]
        public void HigherNeighborWithoutStatuses_IsAvoidedStably_AndPoolReleaseRestoresBaseline(float neighborSize)
        {
            owner=new GameObject("NeighborLayoutFixture",typeof(RectTransform),typeof(Canvas));
            owner.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            Canvas.ForceUpdateCanvases();
            var enemy=Rect("Enemy",owner.transform,new Vector2(164,164));
            var bar=Rect("Health",owner.transform,new Vector2(72,10));bar.anchoredPosition=new Vector2(0,99);
            var visual=enemy.gameObject.AddComponent<EnemyStatusVisual>();Lifecycle(visual,"OnEnable");
            visual.SetActualRuleStates(2.7f,true,true);visual.Render(StatusKind.Dot,false);visual.BindHealthBar(bar);
            var burn=(RectTransform)enemy.Find("EnemyStatusLayer/Burn");var baseline=burn.anchoredPosition;
            var bodyBefore=enemy.anchoredPosition;var hpBefore=bar.anchoredPosition;
            var neighbor=Rect("Neighbor",owner.transform,new Vector2(neighborSize,neighborSize));
            neighbor.anchoredPosition=new Vector2(98,135);
            var otherBar=Rect("OtherHealth",neighbor,new Vector2(72,10));otherBar.anchoredPosition=new Vector2(0,neighborSize*.5f+17);
            var other=neighbor.gameObject.AddComponent<EnemyStatusVisual>();Lifecycle(other,"OnEnable");
            other.Render(StatusKind.None,false);other.BindHealthBar(otherBar);
            visual.BindHealthBar(bar);
            Assert.That(burn.anchoredPosition,Is.Not.EqualTo(baseline));
            var shifted=burn.anchoredPosition;
            foreach(Transform badge in enemy.Find("EnemyStatusLayer"))
            {
                if(!badge.gameObject.activeSelf)continue;
                Assert.That(BoundsOf((RectTransform)badge).Intersects(BoundsOf(neighbor)),Is.False);
                Assert.That(BoundsOf(badge.Find("Value") as RectTransform).Intersects(BoundsOf(neighbor)),Is.False);
                Assert.That(BoundsOf((RectTransform)badge).Intersects(BoundsOf(otherBar)),Is.False);
                Assert.That(((RectTransform)badge).sizeDelta,Is.EqualTo(new Vector2(60,60)));
            }
            for(var i=0;i<10;i++)visual.BindHealthBar(bar);
            var before=GC.GetAllocatedBytesForCurrentThread();
            for(var i=0;i<100;i++)visual.BindHealthBar(bar);
            var allocated=GC.GetAllocatedBytesForCurrentThread()-before;
            Assert.That(allocated,Is.EqualTo(0));
            Assert.That(burn.anchoredPosition,Is.EqualTo(shifted),"No accumulating drift");
            neighbor.anchoredPosition+=new Vector2(0,.1f);visual.BindHealthBar(bar);
            Assert.That(burn.anchoredPosition,Is.EqualTo(shifted),"Small height changes keep the valid side");
            Assert.That(enemy.anchoredPosition,Is.EqualTo(bodyBefore));Assert.That(bar.anchoredPosition,Is.EqualTo(hpBefore));
            Lifecycle(other,"OnDisable");neighbor.gameObject.SetActive(false);visual.BindHealthBar(bar);
            Assert.That(burn.anchoredPosition,Is.EqualTo(baseline));
            neighbor.anchoredPosition=new Vector2(-300,-300);neighbor.gameObject.SetActive(true);Lifecycle(other,"OnEnable");
            other.Render(StatusKind.None,false);other.BindHealthBar(otherBar);visual.BindHealthBar(bar);
            Assert.That(burn.anchoredPosition,Is.EqualTo(baseline),"Reborrow has no stale obstacle/offset");
        }
    }
}
#endif
