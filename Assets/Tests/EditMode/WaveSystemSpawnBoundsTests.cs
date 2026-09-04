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
    }
}
