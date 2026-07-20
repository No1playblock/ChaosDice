using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class EnemyWaveDataTests
    {
        private static readonly EnemyDefinition[] BaseEnemies =
        {
            Enemy(EnemyArchetype.Grunt, 40f, 1.0f, 4, 1, 1.0f),
            Enemy(EnemyArchetype.Runner, 18f, 1.8f, 2, 1, 0.6f),
            Enemy(EnemyArchetype.Brute, 140f, 0.55f, 10, 2, 4.0f),
            Enemy(EnemyArchetype.Boss, 1200f, 0.40f, 60, 5, 0f)
        };

        [Test]
        public void T1_SpikeAndBossPredicatesGiveBossPriority()
        {
            Assert.That(ChaosDiceDefaults.IsSpikeWave(5), Is.True);
            Assert.That(ChaosDiceDefaults.IsSpikeWave(15), Is.True);
            Assert.That(ChaosDiceDefaults.IsBossWave(10), Is.True);
            Assert.That(ChaosDiceDefaults.IsBossWave(20), Is.True);
            Assert.That(ChaosDiceDefaults.IsSpikeWave(10), Is.False);
        }

        [Test]
        public void T2_HpScalingUsesWaveOneBaseAndExponentialGrowth()
        {
            const float baseHp = 40f;
            Assert.That(ChaosDiceDefaults.ScaleHp(baseHp, 1), Is.EqualTo(40));
            Assert.That(
                ChaosDiceDefaults.ScaleHp(baseHp, 10),
                Is.EqualTo(Mathf.RoundToInt(baseHp * Mathf.Pow(1.30f, 9))));
        }

        [Test]
        public void T3_BountyGrowthRemainsBelowHpGrowth()
        {
            Assert.That(ChaosDiceDefaults.BountyGrowth, Is.LessThan(ChaosDiceDefaults.HpGrowth));
        }

        [Test]
        public void T4_TowerDefenseGrowthMarginRemainsPositive()
        {
            const float mergeGrowth = 2.4f;
            var boardPowerGrowth = Mathf.Pow(
                ChaosDiceDefaults.BudgetGrowth * ChaosDiceDefaults.BountyGrowth,
                Mathf.Log(mergeGrowth, 2f));

            Assert.That(boardPowerGrowth, Is.EqualTo(1.227f).Within(0.002f));
            Assert.That(ChaosDiceDefaults.HpGrowth, Is.GreaterThan(boardPowerGrowth));
        }

        [Test]
        public void T5_SpawnIntervalIsCompressedOnlyForSpikeWaves()
        {
            Assert.That(ChaosDiceDefaults.CalculateSpawnInterval(1), Is.EqualTo(0.8f).Within(0.0001f));
            Assert.That(ChaosDiceDefaults.CalculateSpawnInterval(5), Is.EqualTo(0.44f).Within(0.01f));
            Assert.That(ChaosDiceDefaults.CalculateSpawnInterval(10), Is.EqualTo(0.8f).Within(0.0001f));
        }

        [Test]
        public void T6_ProceduralGenerationNeverCreatesAnEmptyWave()
        {
            for (var waveNumber = 1; waveNumber <= 100; waveNumber++)
            {
                var wave = ChaosDiceDefaults.CreateWave(waveNumber, BaseEnemies);
                Assert.That(wave.SpawnQueue, Is.Not.Null, "W" + waveNumber);
                Assert.That(wave.SpawnQueue.Length, Is.GreaterThanOrEqualTo(1), "W" + waveNumber);
            }
        }

        [Test]
        public void T7_RequiredPowerStrictlyIncreasesWithinEachWaveKind()
        {
            AssertStrictlyIncreasing(WaveKind.Normal);
            AssertStrictlyIncreasing(WaveKind.Spike);
            AssertStrictlyIncreasing(WaveKind.Boss);
        }

        [Test]
        public void T8_GenerationIsDeterministicForTheSameWaveNumber()
        {
            for (var waveNumber = 1; waveNumber <= 30; waveNumber++)
            {
                var left = ChaosDiceDefaults.CreateWave(waveNumber, BaseEnemies);
                var right = ChaosDiceDefaults.CreateWave(waveNumber, BaseEnemies);
                Assert.That(right.WaveNumber, Is.EqualTo(left.WaveNumber));
                Assert.That(right.Kind, Is.EqualTo(left.Kind));
                Assert.That(right.SpawnInterval, Is.EqualTo(left.SpawnInterval));
                Assert.That(right.ClearReward, Is.EqualTo(left.ClearReward));
                Assert.That(right.RequiredPower, Is.EqualTo(left.RequiredPower));
                Assert.That(right.SpawnQueue.Length, Is.EqualTo(left.SpawnQueue.Length));

                for (var i = 0; i < left.SpawnQueue.Length; i++)
                {
                    Assert.That(right.SpawnQueue[i].Archetype, Is.EqualTo(left.SpawnQueue[i].Archetype), "W" + waveNumber + " queue index " + i);
                    Assert.That(right.SpawnQueue[i].MaxHp, Is.EqualTo(left.SpawnQueue[i].MaxHp));
                    Assert.That(right.SpawnQueue[i].GoldReward, Is.EqualTo(left.SpawnQueue[i].GoldReward));
                    Assert.That(right.SpawnQueue[i].MoveSpeed, Is.EqualTo(left.SpawnQueue[i].MoveSpeed));
                    Assert.That(right.SpawnQueue[i].LeakDamage, Is.EqualTo(left.SpawnQueue[i].LeakDamage));
                }
            }
        }

        [TestCase(1, WaveKind.Normal, 6.0f, 6, 0.80f, 64f)]
        [TestCase(5, WaveKind.Spike, 17.0f, 24, 0.44f, 225f)]
        [TestCase(10, WaveKind.Boss, 16.6f, 23, 0.80f, 1171f)]
        [TestCase(15, WaveKind.Spike, 52.8f, 73, 0.44f, 3103f)]
        [TestCase(20, WaveKind.Boss, 51.7f, 70, 0.80f, 16142f)]
        public void WorkedExamplesStayWithinDocumentedTolerance(
            int waveNumber,
            WaveKind expectedKind,
            float expectedBudget,
            int expectedCount,
            float expectedInterval,
            float expectedRequiredPower)
        {
            var wave = ChaosDiceDefaults.CreateWave(waveNumber, BaseEnemies);
            Assert.That(wave.Kind, Is.EqualTo(expectedKind));
            Assert.That(ChaosDiceDefaults.CalculateWaveBudget(waveNumber), Is.EqualTo(expectedBudget).Within(0.1f));
            Assert.That(wave.SpawnQueue.Length, Is.EqualTo(expectedCount).Within(1));
            Assert.That(wave.SpawnInterval, Is.EqualTo(expectedInterval).Within(0.01f));
            Assert.That(wave.RequiredPower, Is.EqualTo(expectedRequiredPower).Within(expectedRequiredPower * 0.02f));
        }

        private static void AssertStrictlyIncreasing(WaveKind kind)
        {
            var previous = float.NegativeInfinity;
            var samples = 0;
            for (var waveNumber = 1; waveNumber <= 30; waveNumber++)
            {
                var wave = ChaosDiceDefaults.CreateWave(waveNumber, BaseEnemies);
                if (wave.Kind != kind)
                {
                    continue;
                }

                Assert.That(wave.RequiredPower, Is.GreaterThan(previous), kind + " W" + waveNumber);
                previous = wave.RequiredPower;
                samples++;
            }

            Assert.That(samples, Is.GreaterThanOrEqualTo(3), kind.ToString());
        }

        private static EnemyDefinition Enemy(
            EnemyArchetype archetype,
            float baseHp,
            float moveSpeed,
            int baseBounty,
            int leakDamage,
            float spawnCost)
        {
            return new EnemyDefinition
            {
                Archetype = archetype,
                MaxHp = baseHp,
                MoveSpeed = moveSpeed,
                GoldReward = baseBounty,
                LeakDamage = leakDamage,
                SpawnCost = spawnCost
            };
        }
    }
}
