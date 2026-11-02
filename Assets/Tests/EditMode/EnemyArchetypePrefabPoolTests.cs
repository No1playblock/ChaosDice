using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class EnemyArchetypePrefabPoolTests
    {
        private GameObject owner;
        private ObjectPoolManager pool;
        private RectTransform root;

        [SetUp]
        public void SetUp()
        {
            owner = new GameObject("EnemyArchetypePrefabPoolTests");
            pool = owner.AddComponent<ObjectPoolManager>();
            root = new GameObject("EntityLayer", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(owner.transform, false);
            pool.SetUiRootForTest(root);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(owner);
        }

        [TestCase(EnemyArchetype.Grunt, "Pigeon", 8, 0.92f)]
        [TestCase(EnemyArchetype.Runner, "Squirrel", 6, 0.644f)]
        [TestCase(EnemyArchetype.Brute, "Raccoon", 5, 1.472f)]
        [TestCase(EnemyArchetype.Boss, "Coyote", 8, 2.392f)]
        public void TypedPrefab_HasAuthoredProfile(EnemyArchetype archetype, string prefabName, int frameCount, float visualHeight)
        {
            var prefab = Resources.Load<GameObject>("Combat/EnemyView_" + prefabName);
            Assert.That(prefab, Is.Not.Null);

            var profile = prefab.GetComponent<EnemyViewProfile>();
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.Archetype, Is.EqualTo(archetype));
            Assert.That(profile.WalkFrameCount, Is.EqualTo(frameCount));
            Assert.That(profile.VisualHeight, Is.EqualTo(visualHeight).Within(0.0001f));
            Assert.That(prefab.GetComponent<PooledView>().Kind, Is.EqualTo(PooledViewKind.Enemy));
        }

        [TestCase(EnemyArchetype.Grunt, "Pigeon", 40f, 1f, 4, 1, 1f)]
        [TestCase(EnemyArchetype.Runner, "Squirrel", 18f, 1.8f, 2, 1, 0.6f)]
        [TestCase(EnemyArchetype.Brute, "Raccoon", 140f, 0.55f, 10, 2, 4f)]
        [TestCase(EnemyArchetype.Boss, "Coyote", 500f, 0.4f, 60, 5, 0f)]
        public void TypedPrefab_HasAuthoredGameplayProfile(
            EnemyArchetype archetype,
            string prefabName,
            float maxHp,
            float moveSpeed,
            int goldReward,
            int leakDamage,
            float spawnCost)
        {
            var prefab = Resources.Load<GameObject>("Combat/EnemyView_" + prefabName);
            Assert.That(prefab, Is.Not.Null);

            var profile = prefab.GetComponent<EnemyPrefabProfile>();
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.Archetype, Is.EqualTo(archetype));
            Assert.That(profile.MaxHp, Is.EqualTo(maxHp).Within(0.0001f));
            Assert.That(profile.MoveSpeed, Is.EqualTo(moveSpeed).Within(0.0001f));
            Assert.That(profile.GoldReward, Is.EqualTo(goldReward));
            Assert.That(profile.LeakDamage, Is.EqualTo(leakDamage));
            Assert.That(profile.SpawnCost, Is.EqualTo(spawnCost).Within(0.0001f));
            Assert.That(profile.IsValid(out var error), Is.True, error);
        }

        [Test]
        public void EnemyPrefabCatalog_IsTheWaveDefinitionSource()
        {
            var definitions = EnemyPrefabCatalog.LoadRequired();
            Assert.That(definitions, Has.Length.EqualTo(4));
            Assert.That(definitions[0].Archetype, Is.EqualTo(EnemyArchetype.Grunt));
            Assert.That(definitions[0].MaxHp, Is.EqualTo(40f).Within(0.0001f));
            Assert.That(definitions[1].Archetype, Is.EqualTo(EnemyArchetype.Runner));
            Assert.That(definitions[1].MoveSpeed, Is.EqualTo(1.8f).Within(0.0001f));
            Assert.That(definitions[2].Archetype, Is.EqualTo(EnemyArchetype.Brute));
            Assert.That(definitions[2].LeakDamage, Is.EqualTo(2));
            Assert.That(definitions[3].Archetype, Is.EqualTo(EnemyArchetype.Boss));
            Assert.That(definitions[3].GoldReward, Is.EqualTo(60));
        }

        [TestCase(EnemyArchetype.Grunt, "Pigeon")]
        [TestCase(EnemyArchetype.Runner, "Squirrel")]
        [TestCase(EnemyArchetype.Brute, "Raccoon")]
        [TestCase(EnemyArchetype.Boss, "Coyote")]
        public void TypedPool_ReusesOnlyTheRequestedArchetype(EnemyArchetype archetype, string prefabName)
        {
            var first = pool.GetEnemyView(root, "Enemy_First", archetype);
            Assert.That(first, Is.Not.Null);
            Assert.That(first.GetComponent<EnemyViewProfile>().Archetype, Is.EqualTo(archetype));

            pool.ReleaseView(first);
            var second = pool.GetEnemyView(root, "Enemy_Second", archetype);

            Assert.That(second, Is.SameAs(first));
            Assert.That(second.GetComponent<EnemyViewProfile>().Archetype, Is.EqualTo(archetype));
            Assert.That(Resources.Load<GameObject>("Combat/EnemyView_" + prefabName), Is.Not.Null);
        }
    }
}
