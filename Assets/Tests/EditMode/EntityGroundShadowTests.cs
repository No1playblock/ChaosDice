using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class EntityGroundShadowTests
    {
        private GameObject owner;
        private ObjectPoolManager pool;
        private RectTransform root;
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [SetUp]
        public void SetUp()
        {
            owner = new GameObject("GroundShadowTests");
            pool = owner.AddComponent<ObjectPoolManager>();
            root = new GameObject("EntityLayer", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(owner.transform, false);
            pool.SetUiRootForTest(root);
        }

        [TearDown]
        public void TearDown() { Object.DestroyImmediate(owner); }

        private PooledView Spawn(EnemyArchetype archetype)
        {
            var view = pool.GetEnemyView(root, "Enemy");
            pool.ApplyView(view, ChaosVisuals.CircleSprite, Color.white, "", Vector2.zero,
                WaveSystem.GetEnemyVisualHeight(archetype), 1f, 20);
            return view.GetComponent<PooledView>();
        }

        private void Invoke(string name, params object[] args)
        {
            typeof(ObjectPoolManager).GetMethod(name, Private).Invoke(pool, args);
        }

        [Test]
        public void Diameter_UsesEachArchetypesOwnVisualHeight()
        {
            var grunt = Spawn(EnemyArchetype.Grunt);
            var boss = Spawn(EnemyArchetype.Boss);
            var shadows = root.Find("ShadowRoot").GetComponentsInChildren<Image>();
            Assert.That(shadows.Length, Is.EqualTo(2));
            Assert.That(shadows[0].rectTransform.sizeDelta.x,
                Is.EqualTo(grunt.RectTransform.rect.height * ObjectPoolManager.SHADOW_DIAMETER_RATIO).Within(0.001f));
            Assert.That(shadows[1].rectTransform.sizeDelta.x,
                Is.EqualTo(boss.RectTransform.rect.height * ObjectPoolManager.SHADOW_DIAMETER_RATIO).Within(0.001f));
            Assert.That(shadows[1].rectTransform.sizeDelta.x, Is.GreaterThan(shadows[0].rectTransform.sizeDelta.x));
        }

        [Test]
        public void DeathEvent_ReturnsShadowBeforeDeathAnimation()
        {
            var view = Spawn(EnemyArchetype.Grunt);
            var enemy = new EnemyRuntime { View = view.gameObject };
            Invoke("HandleEnemyKilledForVfx", enemy);
            Invoke("PlayEnemyDeath", Vector2.zero, EnemyArchetype.Grunt, 0);
            Assert.That(root.Find("ShadowRoot").GetComponentsInChildren<Image>().Length, Is.Zero);
            Assert.That(root.GetComponentsInChildren<PooledView>().Length, Is.EqualTo(1));
        }

        [Test]
        public void Disabled_CreatesNoContainerOrImages()
        {
            var view = pool.GetEnemyView(root, "Enemy").GetComponent<PooledView>();
            pool.ApplyGroundShadow(view, view.RectTransform, 100f, false);
            Assert.That(root.Find("ShadowRoot"), Is.Null);
        }

        [Test]
        public void Container_IsSharedFirstSiblingWithSolidCircle()
        {
            Spawn(EnemyArchetype.Grunt);
            Spawn(EnemyArchetype.Boss);
            var container = root.Find("ShadowRoot");
            container.SetAsLastSibling();
            Invoke("LateUpdate");
            Assert.That(container.GetSiblingIndex(), Is.Zero);
            foreach (var image in container.GetComponentsInChildren<Image>())
            {
                Assert.That(image.transform.parent, Is.SameAs(container));
                Assert.That(image.sprite, Is.SameAs(ChaosVisuals.CircleSprite));
                Assert.That(image.color, Is.EqualTo(new Color(24f / 255f, 24f / 255f, 24f / 255f, 0.22f)));
                Assert.That(image.rectTransform.sizeDelta.x, Is.EqualTo(image.rectTransform.sizeDelta.y));
                Assert.That(image.raycastTarget, Is.False);
            }
        }

        [Test]
        public void CombatVfxAndDeathViews_DoNotCreateShadows()
        {
            Invoke("GetCombatImageView", "Projectile");
            Invoke("PlayEnemyDeath", Vector2.zero, EnemyArchetype.Grunt, 0);
            Assert.That(root.Find("ShadowRoot"), Is.Null);
        }

        [Test]
        public void ReleaseTwentyTimes_ReusesOneShadowWithoutActiveLeak()
        {
            for (var i = 0; i < 20; i++) pool.ReleaseView(Spawn(EnemyArchetype.Grunt).gameObject);
            var container = root.Find("ShadowRoot");
            Assert.That(container.childCount, Is.EqualTo(1));
            Assert.That(container.GetComponentsInChildren<Image>().Length, Is.Zero);
        }

        [Test]
        public void MissingEntityLayer_IsNullSafe()
        {
            pool.SetUiRootForTest(null);
            Assert.DoesNotThrow(() => pool.ApplyGroundShadow(null, null, 100f, true));
            Assert.That(root.Find("ShadowRoot"), Is.Null);
        }

        [Test]
        public void PickedUpTower_HidesShadowAndDropRestoresIt()
        {
            var view = Spawn(EnemyArchetype.Grunt);
            view.Kind = PooledViewKind.Tower;
            typeof(PooledView).GetField("isDragging", Private).SetValue(view, true);
            typeof(PooledView).GetField("dragPickedUp", Private).SetValue(view, true);
            Invoke("LateUpdate");
            Assert.That(root.Find("ShadowRoot").GetComponentsInChildren<Image>().Length, Is.Zero);
            view.ClearDrag();
            Invoke("LateUpdate");
            Assert.That(root.Find("ShadowRoot").GetComponentsInChildren<Image>().Length, Is.EqualTo(1));
        }

        [Test]
        public void Background_ShadowFollowsItAndPreservesExistingSiblingOrder()
        {
            var background = new GameObject("GameplayBackground", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(root, false);
            var boundary = new GameObject("BaseBoundaryLine", typeof(RectTransform));
            boundary.transform.SetParent(root, false);
            var view = Spawn(EnemyArchetype.Grunt);
            var container = root.Find("ShadowRoot");
            Assert.That(container.GetSiblingIndex(), Is.EqualTo(background.transform.GetSiblingIndex() + 1));
            container.SetAsLastSibling();
            Invoke("LateUpdate");
            Assert.That(container.GetSiblingIndex(), Is.EqualTo(background.transform.GetSiblingIndex() + 1));
            Assert.That(boundary.transform.GetSiblingIndex(), Is.LessThan(view.transform.GetSiblingIndex()));
            Assert.That(background.transform.GetSiblingIndex(), Is.Zero);
        }

        [Test]
        public void ChangingRoot_RemovesOldShadows()
        {
            Spawn(EnemyArchetype.Grunt);
            pool.SetUiRootForTest(null);
            Assert.That(root.Find("ShadowRoot"), Is.Null);
        }
    }
}