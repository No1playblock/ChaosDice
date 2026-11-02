using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class OrdinaryImpactContactTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        [TestCase("Squirrel",EnemyArchetype.Runner)]
        [TestCase("Pigeon",EnemyArchetype.Grunt)]
        [TestCase("Raccoon",EnemyArchetype.Brute)]
        [TestCase("Coyote",EnemyArchetype.Boss)]
        public void CommonContact_IsHorizontallyCenteredAndSlightlyBelowEveryEnemy(string name,EnemyArchetype kind)
        {
            var view=Object.Instantiate(Resources.Load<GameObject>("Combat/EnemyView_"+name));
            try {
                var enemy=new EnemyRuntime {Definition=new EnemyDefinition {Archetype=kind},
                    Position=new Vector2(2,3),View=view,ViewProfile=view.GetComponent<EnemyViewProfile>()};
                var point=TowerCombat.GetOrdinaryImpactPosition(enemy,new Vector2(-20,-30));
                Assert.That(point.x,Is.EqualTo(enemy.Position.x));
                Assert.That(point.y,Is.LessThan(enemy.Position.y));
                Assert.That(point.y,Is.GreaterThan(enemy.Position.y-enemy.ViewProfile.VisualHeight*.25f));
                enemy.Position+=Vector2.one;
                Assert.That(TowerCombat.GetOrdinaryImpactPosition(enemy,Vector2.zero)-point,Is.EqualTo(Vector2.one));
            } finally {Object.DestroyImmediate(view);}
        }
        [Test] public void NullEnemy_UsesSuppliedContact()
        {
            Assert.That(TowerCombat.GetOrdinaryImpactPosition(null,new Vector2(4,5)),Is.EqualTo(new Vector2(4,5)));
        }
        [Test] public void HitCanvas_IsAboveEntitiesAndBelowMarkerHudWithoutReorderingSiblings()
        {
            var owner=new GameObject("ImpactLayerTest");var pool=owner.AddComponent<ObjectPoolManager>();
            var root=new GameObject("EntityCanvas",typeof(RectTransform),typeof(Canvas));root.transform.SetParent(owner.transform,false);
            root.GetComponent<Canvas>().sortingOrder=20;
            var enemy=new GameObject("ExistingEnemy",typeof(RectTransform));enemy.transform.SetParent(root.transform,false);
            var hud=new GameObject("ExistingHud",typeof(RectTransform),typeof(Canvas));hud.transform.SetParent(root.transform,false);hud.GetComponent<Canvas>().overrideSorting=true;hud.GetComponent<Canvas>().sortingOrder=40;
            typeof(ObjectPoolManager).GetField("activeUiRoot",Private).SetValue(pool,root.transform);
            try {
                Assert.That((bool)typeof(ObjectPoolManager).GetMethod("EnsureImpactUiFrames",Private).Invoke(pool,null),Is.True);
                var hit=root.transform.Find("OrdinaryImpactFrames").GetComponent<Canvas>();
                Assert.That(hit.overrideSorting,Is.True);
                Assert.That(hit.sortingOrder,Is.GreaterThan(root.GetComponent<Canvas>().sortingOrder));
                Assert.That(hit.sortingOrder,Is.LessThan(30));
                Assert.That(hit.sortingOrder,Is.LessThan(hud.GetComponent<Canvas>().sortingOrder));
                Assert.That(enemy.transform.GetSiblingIndex(),Is.LessThan(hud.transform.GetSiblingIndex()));
                Assert.That(hit.GetComponentsInChildren<UnityEngine.UI.RawImage>(true).Length,Is.EqualTo(32));
            } finally {
                var field=typeof(ObjectPoolManager).GetField("impactUiGlowTexture",Private);
                var texture=(Texture2D)field.GetValue(pool);field.SetValue(pool,null);if(texture!=null)Object.DestroyImmediate(texture);
                Object.DestroyImmediate(owner);
            }
        }
    }
}
