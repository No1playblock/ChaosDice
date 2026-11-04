using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class DotTickContactTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject owner;
        private ObjectPoolManager pool;

        [SetUp] public void SetUp()
        {
            owner=new GameObject("DotContactFixture",typeof(RectTransform),typeof(Canvas));
            pool=owner.AddComponent<ObjectPoolManager>();
            typeof(ObjectPoolManager).GetField("activeUiRoot",Private).SetValue(pool,owner.transform);
            Call("SetGameSpeedProviderForTest",new System.Func<int>(()=>1));
        }
        [TearDown] public void TearDown()
        {
            var field=typeof(ObjectPoolManager).GetField("impactUiGlowTexture",Private);
            var texture=field.GetValue(pool) as Texture2D;
            field.SetValue(pool,null);
            if(texture!=null) Object.DestroyImmediate(texture);
            Object.DestroyImmediate(owner);
        }
        private object Call(string name,params object[] args)
        {
            return typeof(ObjectPoolManager).GetMethod(name,Private).Invoke(pool,args);
        }
        private void Tick(EnemyRuntime enemy) { Call("ShowDotTickImpact",enemy,new Vector2(-99,-99)); }
        private CombatReadabilityGraphic[] Effects { get { return owner.GetComponentsInChildren<CombatReadabilityGraphic>(true); } }

        [TestCase("Squirrel")]
        [TestCase("Pigeon")]
        [TestCase("Raccoon")]
        [TestCase("Coyote")]
        public void DotTick_UsesOrdinaryContactAndFrontLayerWithThreeMovingFragments(string name)
        {
            var view=Object.Instantiate(Resources.Load<GameObject>("Combat/EnemyView_"+name),owner.transform);
            var enemy=new EnemyRuntime {Id=12,Position=new Vector2(2,3),View=view,ViewProfile=view.GetComponent<EnemyViewProfile>()};
            Tick(enemy);
            var effect=Effects[0];
            var expected=ObjectPoolManager.WorldToUiPosition(TowerCombat.GetOrdinaryImpactPosition(enemy,Vector2.zero));
            Assert.That(effect.rectTransform.anchoredPosition,Is.EqualTo(expected));
            Assert.That(effect.enabled,Is.False,"The central badge must not render.");
            var fragments=effect.GetComponentsInChildren<UnityEngine.UI.RawImage>();
            Assert.That(fragments.Length,Is.EqualTo(3));
            foreach(var fragment in fragments)
            {
                Assert.That(fragment.texture,Is.SameAs(Resources.Load<Texture2D>("VFX/LegacyReplacement/vfx_impact_splash_v2")));
                Assert.That(fragment.uvRect.width,Is.LessThan(.2f));
                Assert.That(fragment.raycastTarget,Is.False);
            }
            var initial=fragments[0].rectTransform.anchoredPosition;
            Assert.That(effect.color,Is.EqualTo(Color.white));
            Assert.That(effect.raycastTarget,Is.False);
            Assert.That(effect.GetComponentInParent<Canvas>().sortingOrder,Is.EqualTo(26));
            Call("UpdateReadableEffects",.05f);
            Assert.That(effect.rectTransform.anchoredPosition,Is.EqualTo(expected));
            Assert.That(effect.gameObject.activeSelf,Is.True);
            if(!SaveManager.LoadReducedMotion())
            {
                Assert.That(fragments[0].rectTransform.anchoredPosition.x,Is.LessThan(initial.x));
                Assert.That(fragments[1].rectTransform.anchoredPosition.x,Is.GreaterThan(4f));
                Assert.That(fragments[2].rectTransform.anchoredPosition.y,Is.LessThan(-3f));
            }
        }
        [Test] public void DenseTicks_DoNotStackButLaterTicksReuseAtNewContact()
        {
            var enemy=new EnemyRuntime {Id=7,Position=Vector2.zero};
            for(var i=0;i<60;i++) Tick(enemy);
            Assert.That(Effects.Length,Is.EqualTo(1));
            Tick(new EnemyRuntime {Id=8,Position=Vector2.one});
            Assert.That(Effects.Length,Is.EqualTo(2));
            Call("UpdateReadableEffects",.3f);
            foreach(var effect in Effects) Assert.That(effect.gameObject.activeSelf,Is.False);
            enemy.Position=new Vector2(3,4);
            Tick(enemy);
            Assert.That(Effects.Length,Is.EqualTo(2));
            Assert.That(Effects[0].gameObject.activeSelf,Is.True);
            Assert.That(Effects[0].rectTransform.anchoredPosition,
                Is.EqualTo(ObjectPoolManager.WorldToUiPosition(TowerCombat.GetOrdinaryImpactPosition(enemy,Vector2.zero))));
            Call("ClearReadableEffects");
            foreach(var effect in Effects) Assert.That(effect.gameObject.activeSelf,Is.False);
        }
        [Test] public void MissingEnemy_DoesNotCreateDecoration() { Tick(null); Assert.That(Effects,Is.Empty); }

        [Test] public void FragmentSlot_ReusedForSplashHasNoLeftoverFragments()
        {
            Tick(new EnemyRuntime {Id=3});
            var effect=Effects[0];
            Call("UpdateReadableEffects",.3f);
            Call("QueueReadableEffect",CombatReadabilityGraphic.Glyph.Splash,Vector2.zero,Vector2.zero,80f,Color.white,.2f,0f,0);
            Assert.That(Effects.Length,Is.EqualTo(1));
            Assert.That(effect.enabled,Is.True);
            Assert.That(effect.sprite.name,Is.EqualTo("vfx_impact_splash_v2"));
            Assert.That(effect.GetComponentsInChildren<UnityEngine.UI.RawImage>().Length,Is.Zero);
        }

        [Test] public void FragmentPool_IsBoundedAndClearHidesEveryShard()
        {
            for(var i=0;i<40;i++) Tick(new EnemyRuntime {Id=i+1});
            Assert.That(Effects.Length,Is.EqualTo(32));
            var fragments=0;
            foreach(var effect in Effects) fragments+=effect.GetComponentsInChildren<UnityEngine.UI.RawImage>().Length;
            Assert.That(fragments,Is.EqualTo(96));
            Call("ClearReadableEffects");
            foreach(var effect in Effects)
                foreach(var fragment in effect.GetComponentsInChildren<UnityEngine.UI.RawImage>(true))
                    Assert.That(fragment.gameObject.activeInHierarchy,Is.False);
        }

        [Test] public void ReducedMotion_KeepsFragmentPositionsAndRotationStillWhileFading()
        {
            var flags=BindingFlags.Static|BindingFlags.NonPublic;
            var cached=typeof(SaveManager).GetField("cachedReducedMotion",flags);
            var hasCached=typeof(SaveManager).GetField("hasCachedReducedMotion",flags);
            var oldCached=cached.GetValue(null);var oldHasCached=hasCached.GetValue(null);
            try
            {
                cached.SetValue(null,true);hasCached.SetValue(null,true);
                Tick(new EnemyRuntime {Id=3});
                var fragment=Effects[0].GetComponentsInChildren<UnityEngine.UI.RawImage>()[0];
                var position=fragment.rectTransform.anchoredPosition;
                var rotation=fragment.rectTransform.localRotation;
                Call("UpdateReadableEffects",.08f);
                Assert.That(fragment.rectTransform.anchoredPosition,Is.EqualTo(position));
                Assert.That(fragment.rectTransform.localRotation,Is.EqualTo(rotation));
                Assert.That(fragment.rectTransform.localScale,Is.EqualTo(Vector3.one));
                Assert.That(fragment.color.a,Is.LessThan(1f));
            }
            finally {cached.SetValue(null,oldCached);hasCached.SetValue(null,oldHasCached);}
        }
    }
}
