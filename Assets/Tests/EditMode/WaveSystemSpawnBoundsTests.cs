using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class WaveSystemSpawnBoundsTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private const int SamplesPerArchetype = 1000;

        [TestCase(EnemyArchetype.Grunt)]
        [TestCase(EnemyArchetype.Runner)]
        [TestCase(EnemyArchetype.Brute)]
        [TestCase(EnemyArchetype.Boss)]
        public void SpawnPosition_KeepsEntireSquareEnemyViewInsideLane(EnemyArchetype archetype)
        {
            var host = new GameObject("WaveSystemSpawnBoundsTest");
            try
            {
                var wave = host.AddComponent<WaveSystem>();
                var createSpawnPosition = typeof(WaveSystem).GetMethod("CreateSpawnPosition", PrivateInstance);
                var getEnemyVisualHeight = typeof(WaveSystem).GetMethod("GetEnemyVisualHeight", PrivateStatic);
                Assert.That(createSpawnPosition, Is.Not.Null);
                Assert.That(getEnemyVisualHeight, Is.Not.Null);

                var halfVisualWidth = (float)getEnemyVisualHeight.Invoke(null, new object[] { archetype }) * 0.5f;
                UnityEngine.Random.InitState(20260904);

                for (var sample = 0; sample < SamplesPerArchetype; sample++)
                {
                    var position = (Vector2)createSpawnPosition.Invoke(wave, new object[] { archetype });
                    Assert.That(
                        Mathf.Abs(position.x) + halfVisualWidth,
                        Is.LessThanOrEqualTo(WaveSystem.DefaultLaneHalfWidth + 1e-4f),
                        $"archetype={archetype}, sample={sample}, x={position.x}");
                }
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
        [TestCase(EnemyArchetype.Grunt, "Combat/EnemyView_Pigeon", 8)]
        [TestCase(EnemyArchetype.Runner, "Combat/EnemyView_Squirrel", 6)]
        [TestCase(EnemyArchetype.Brute, "Combat/EnemyView_Raccoon", 5)]
        [TestCase(EnemyArchetype.Boss, "Combat/EnemyView_Coyote", 8)]
        public void Archetype_resolves_to_prefab_with_matching_authored_profile(
            EnemyArchetype archetype,
            string expectedResourcePath,
            int expectedWalkFrameCount)
        {
            var resolvePrefabPath = typeof(ObjectPoolManager).GetMethod(
                "GetEnemyViewPrefabResourcePath",
                PrivateStatic);
            Assert.That(resolvePrefabPath, Is.Not.Null);

            var resourcePath = (string)resolvePrefabPath.Invoke(null, new object[] { archetype });
            Assert.That(resourcePath, Is.EqualTo(expectedResourcePath));

            var prefab = Resources.Load<GameObject>(resourcePath);
            Assert.That(prefab, Is.Not.Null, $"Missing enemy prefab at Resources/{resourcePath}.");

            var pooledView = prefab.GetComponent<PooledView>();
            Assert.That(pooledView, Is.Not.Null, "Enemy prefab must inherit its pooling bindings.");
            Assert.That(pooledView.Kind, Is.EqualTo(PooledViewKind.Enemy));

            var profile = prefab.GetComponent<EnemyViewProfile>();
            Assert.That(profile, Is.Not.Null, "Enemy prefab must have an authored visual profile.");
            Assert.That(profile.Archetype, Is.EqualTo(archetype));
            Assert.That(pooledView.EnemyProfile, Is.SameAs(profile));
            Assert.That(profile.WalkFrameCount, Is.EqualTo(expectedWalkFrameCount));

            for (var frameIndex = 0; frameIndex < profile.WalkFrameCount; frameIndex++)
            {
                Assert.That(profile.GetWalkSprite(frameIndex), Is.Not.Null, $"Missing walk frame {frameIndex}.");
            }
        }
    }
}
