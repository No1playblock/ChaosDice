using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class EnemyWhiteSilhouetteTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject owner;
        private ObjectPoolManager pool;
        private WaveSystem wave;
        private bool savedMotion;
        private IList enemies;

        [SetUp] public void SetUp()
        {
            savedMotion=SaveManager.LoadReducedMotion(); SaveManager.SaveReducedMotion(false);
            owner=new GameObject("WhiteHitFixture");
            pool=owner.AddComponent<ObjectPoolManager>();
            var layer=new GameObject("EntityLayer",typeof(RectTransform));layer.transform.SetParent(owner.transform,false);
            pool.SetUiRootForTest((RectTransform)layer.transform);
            wave=owner.AddComponent<WaveSystem>();wave.Configure(pool);
            typeof(WaveSystem).GetMethod("Awake",Private).Invoke(wave,null);
            enemies=(IList)typeof(WaveSystem).GetField("enemies",Private).GetValue(wave);
        }
        [TearDown] public void TearDown()
        {
            Object.DestroyImmediate(owner); SaveManager.SaveReducedMotion(savedMotion);
        }
        private EnemyRuntime Enemy(int id)
        {
            var enemy=new EnemyRuntime {Id=id,Hp=100,Position=Vector2.up*2,
                Definition=new EnemyDefinition{Archetype=EnemyArchetype.Grunt,MaxHp=100,Color=Color.cyan},
                View=pool.GetEnemyView(owner.transform,"WhiteHit_"+id)};
            enemies.Add(enemy);return enemy;
        }
        private static Image ImageOf(EnemyRuntime enemy)
        {
            var p=enemy.View.GetComponent<PooledView>();return p.UiVisualImage!=null?p.UiVisualImage:p.UiImage;
        }

        [Test] public void PositiveHit_IsIndependent_NoRestart_AndPreservesOriginalMaterialColorAndAnimation()
        {
            var a=Enemy(1);var b=Enemy(2);var image=ImageOf(a);var other=ImageOf(b);
            var custom=new Material(Shader.Find("UI/Default"));image.material=custom;
            try
            {
                Assert.That(wave.DamageEnemy(a,1),Is.True);var flash=image.GetComponent<EnemyHitSilhouette>();
                Assert.That(flash.IsApplied,Is.True);Assert.That(other.material,Is.Not.SameAs(image.material));
                Assert.That(a.HitFlashRemaining,Is.EqualTo(.08f));var material=image.material;
                a.HitFlashRemaining=.03f;a.HitFlashCooldown=.11f;
                var first=image.sprite;a.AnimPhase+=1;
                wave.DamageEnemy(a,1);
                Assert.That(a.HitFlashRemaining,Is.EqualTo(.03f));Assert.That(a.Hp,Is.EqualTo((BigDyadic)98));
                Assert.That(image.material,Is.SameAs(material));Assert.That(image.sprite,Is.Not.SameAs(first));
                a.HitFlashRemaining=0;wave.DamageEnemy(a,1);
                Assert.That(flash.IsApplied,Is.False);Assert.That(image.material,Is.SameAs(custom));
                Assert.That(a.HitFlashRemaining,Is.Zero,"normal interval after a flash cannot immediately restart");
                a.HitFlashCooldown=0;wave.DamageEnemy(a,1);Assert.That(flash.IsApplied,Is.True);
                SaveManager.SaveReducedMotion(true);wave.DamageEnemy(a,0);
                Assert.That(flash.IsApplied,Is.False);Assert.That(image.material,Is.SameAs(custom));
            }
            finally {Object.DestroyImmediate(custom);}
        }

        [Test] public void ZeroNegativeInvalidAndDot_DoNotStart_WhileDamageRemainsExact()
        {
            var a=Enemy(1);
            Assert.That(wave.DamageEnemy(a,0),Is.True);Assert.That(wave.DamageEnemy(a,-7),Is.True);
            Assert.That(wave.DamageEnemy(null,1),Is.False);Assert.That(wave.DamageEnemy(new EnemyRuntime(),1),Is.False);
            for(var i=0;i<20;i++)wave.DamageEnemy(a,.25f,showHitFeedback:false);
            Assert.That(a.Hp,Is.EqualTo((BigDyadic)95));Assert.That(a.HitFlashRemaining,Is.Zero);
            Assert.That(ImageOf(a).GetComponent<EnemyHitSilhouette>(),Is.Null);
            SaveManager.SaveReducedMotion(true);wave.DamageEnemy(a,1);Assert.That(a.HitFlashRemaining,Is.Zero);
        }

        [Test] public void PoolReturnReacquireAndRunReset_RestoreCustomMaterialAndReleaseFlashState()
        {
            var a=Enemy(1);var image=ImageOf(a);var original=image.material;
            wave.DamageEnemy(a,1);var flash=image.GetComponent<EnemyHitSilhouette>();var view=a.View;
            pool.ReleaseView(view);
            Assert.That(flash.IsApplied,Is.False);Assert.That(image.material,Is.SameAs(original));
            var reused=pool.GetEnemyView(owner.transform,"Reacquired");
            var p=reused.GetComponent<PooledView>();var reusedImage=p.UiVisualImage!=null?p.UiVisualImage:p.UiImage;
            Assert.That(reusedImage.material.shader.name,Is.Not.EqualTo("ChaosDice/UI/EnemyHitSilhouette"));
            // This runtime still belongs to the wave; its normal run cleanup must also clear timers.
            a.View=reused;wave.ResetRun();
            Assert.That(a.View,Is.Null);Assert.That(a.HitFlashRemaining,Is.Zero);Assert.That(a.HitFlashCooldown,Is.Zero);
            Assert.That(view.activeSelf,Is.False);
        }

        [Test] public void MaterialIsSharedImmutable_ButRestorationIsPerImage_AndDisableRestoresAlphaTint()
        {
            var a=Enemy(1);var b=Enemy(2);var left=ImageOf(a);var right=ImageOf(b);
            var tint=new Color(.2f,.4f,.7f,.53f);left.color=tint;
            var first=left.gameObject.AddComponent<EnemyHitSilhouette>();var second=right.gameObject.AddComponent<EnemyHitSilhouette>();
            var original=left.material;first.SetFlashing(true);second.SetFlashing(true);
            Assert.That(left.material,Is.SameAs(right.material));Assert.That(left.color,Is.EqualTo(tint));
            left.gameObject.SetActive(false);
            // Ordinary MonoBehaviour lifecycle does not run in EditMode. Exercise its exact hook;
            // real GameObject deactivation is separately checked in the PlayMode fixture.
            typeof(EnemyHitSilhouette).GetMethod("OnDisable",Private).Invoke(first,null);
            Assert.That(first.IsApplied,Is.False);Assert.That(left.material,Is.SameAs(original));Assert.That(left.color,Is.EqualTo(tint));
            Assert.That(second.IsApplied,Is.True);
        }

        [Test] public void Lifetime_EndsAtEightHundredthsGameSeconds_AndPauseDoesNotConsumeIt()
        {
            var a=Enemy(1);wave.DamageEnemy(a,1);var flash=ImageOf(a).GetComponent<EnemyHitSilhouette>();
            WaveSystem.AdvanceHitFeedback(a,0);Assert.That(a.HitFlashRemaining,Is.EqualTo(.08f));
            WaveSystem.AdvanceHitFeedback(a,.079f);wave.DamageEnemy(a,0);
            Assert.That(flash.IsApplied,Is.True);Assert.That(a.HitFlashRemaining,Is.EqualTo(.001f).Within(.00001f));
            WaveSystem.AdvanceHitFeedback(a,.00101f);wave.DamageEnemy(a,0);
            Assert.That(flash.IsApplied,Is.False);Assert.That(a.HitFlashRemaining,Is.Zero);
            Assert.That(a.HitFlashCooldown,Is.GreaterThan(.079f));
        }
    }
}
