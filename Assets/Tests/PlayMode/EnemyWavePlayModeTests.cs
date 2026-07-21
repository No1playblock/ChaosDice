using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class EnemyWavePlayModeTests
    {
        [UnityTest]
        public IEnumerator EditorPlay_ProgressesFromWaveOneThroughWaveTenWithSpikeAndBoss()
        {
            BalanceDatabaseBootstrap.ResetForTests();
            yield return BalanceDatabaseBootstrap.PreloadAsync();
            Assert.That(BalanceDatabaseBootstrap.IsLoaded, Is.True, BalanceDatabaseBootstrap.LoadFailure);

            var host = new GameObject("EnemyWavePlayModeVerifier");
            var waveSystem = host.AddComponent<WaveSystem>();
            var originalTimeScale = Time.timeScale;
            var sawSpike = false;
            var sawBoss = false;
            var activeWaveNumber = 0;
            List<EnemyArchetype> resolvedArchetypes = null;
            Action<EnemyRuntime> observeResolvedEnemy = enemy =>
            {
                if (resolvedArchetypes == null || enemy == null || enemy.Definition == null)
                {
                    return;
                }

                resolvedArchetypes.Add(enemy.Definition.Archetype);
                sawBoss |= activeWaveNumber == 10 && enemy.Definition.Archetype == EnemyArchetype.Boss;
            };
            WaveSystem.EnemyKilled += observeResolvedEnemy;
            WaveSystem.EnemyLeaked += observeResolvedEnemy;

            try
            {
                Time.timeScale = 20f;
                for (var waveNumber = 1; waveNumber <= 10; waveNumber++)
                {
                    var definition = ChaosDiceDefaults.CreateWave(waveNumber);
                    sawSpike |= waveNumber == 5
                                && definition.Kind == WaveKind.Spike
                                && Mathf.Approximately(definition.SpawnInterval, WaveSystem.BaseSpawnInterval / ChaosDiceDefaults.SpikeMultiplier);

                    var spawnedArchetypes = new List<EnemyArchetype>();
                    activeWaveNumber = waveNumber;
                    resolvedArchetypes = spawnedArchetypes;
                    waveSystem.BeginWave(waveNumber);
                    var safetyFrames = 0;
                    while (waveSystem.IsRunning && safetyFrames++ < 1000)
                    {
                        var active = new List<EnemyRuntime>(waveSystem.Enemies);
                        for (var i = 0; i < active.Count; i++)
                        {
                            var enemy = active[i];
                            waveSystem.DamageEnemy(enemy, float.MaxValue);
                        }

                        yield return null;
                    }

                    Assert.That(waveSystem.IsRunning, Is.False, "W" + waveNumber + " did not clear.");
                    Assert.That(waveSystem.Spawned, Is.EqualTo(definition.SpawnQueue.Length), "W" + waveNumber);
                    Assert.That(spawnedArchetypes.Count, Is.EqualTo(definition.SpawnQueue.Length), "W" + waveNumber);
                }

                Assert.That(sawSpike, Is.True, "W5 spike interval compression was not observed.");
                Assert.That(sawBoss, Is.True, "W10 boss did not enter the runtime enemy stream.");
            }
            finally
            {
                WaveSystem.EnemyKilled -= observeResolvedEnemy;
                WaveSystem.EnemyLeaked -= observeResolvedEnemy;
                Time.timeScale = originalTimeScale;
                waveSystem.ResetRun();
                UnityEngine.Object.Destroy(host);
            }
        }
    }
}
