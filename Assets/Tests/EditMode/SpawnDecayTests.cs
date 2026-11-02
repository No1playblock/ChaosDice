using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class SpawnDecayTests
    {
        [TestCase(1, 1.600000f)]
        [TestCase(2, 1.459200f)]
        [TestCase(3, 1.327104f)]
        [TestCase(15, 0.451739f)]
        [TestCase(30, 0.244881f)]
        [TestCase(51, 0.103909f)]
        [TestCase(52, 0.100000f)]
        [TestCase(60, 0.100000f)]
        public void BaseInterval_MatchesPublishedValues(int wave, float expected)
        {
            var interval = ChaosDiceDefaults.CalculateSpawnInterval(wave);
            if (ChaosDiceDefaults.IsSpikeWave(wave))
                interval *= ChaosDiceDefaults.SpikeMultiplier;
            Assert.That(interval, Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void Floor_StartsAtWave52_AndPersists()
        {
            Assert.That(ChaosDiceDefaults.CalculateSpawnInterval(51), Is.GreaterThan(0.10f));
            for (var wave = 52; wave <= 100; wave++)
            {
                var expected = ChaosDiceDefaults.IsSpikeWave(wave) ? 0.10f / 1.30f : 0.10f;
                Assert.That(ChaosDiceDefaults.CalculateSpawnInterval(wave),
                    Is.EqualTo(expected).Within(0.000001f), "Wave " + wave);
            }
        }

        [TestCase(5, 0.731745f)]
        [TestCase(15, 0.347491f)]
        [TestCase(55, 0.076923f)]
        public void Spike_CompressesAfterFloor(int wave, float expected)
        {
            Assert.That(ChaosDiceDefaults.IsSpikeWave(wave), Is.True);
            Assert.That(ChaosDiceDefaults.CalculateSpawnInterval(wave),
                Is.EqualTo(expected).Within(0.0001f));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(int.MinValue)]
        public void NonPositiveWave_UsesWaveOne(int wave)
        {
            Assert.That(ChaosDiceDefaults.CalculateSpawnInterval(wave), Is.EqualTo(1.6f));
        }

        [Test]
        public void Intervals_DoNotIncreaseWithinEachWaveKind()
        {
            var previous = new[] { float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity };
            for (var wave = 1; wave <= 100; wave++)
            {
                var kind = ChaosDiceDefaults.IsBossWave(wave) ? 2 : ChaosDiceDefaults.IsSpikeWave(wave) ? 1 : 0;
                var interval = ChaosDiceDefaults.CalculateSpawnInterval(wave);
                Assert.That(interval, Is.LessThanOrEqualTo(previous[kind]), "Wave " + wave);
                previous[kind] = interval;
            }
        }

        [TestCase(15)]
        [TestCase(52)]
        [TestCase(55)]
        public void GeneratedWave_UsesDecayedSchedule(int wave)
        {
            // Supply a local fixture; schedule generation must not depend on global preload state.
            var enemies = new[]
            {
                new EnemyDefinition { Archetype = EnemyArchetype.Grunt, MaxHp = 40, MoveSpeed = 1f, SpawnCost = 1f },
                new EnemyDefinition { Archetype = EnemyArchetype.Runner, MaxHp = 18, MoveSpeed = 1.8f, SpawnCost = 0.6f },
                new EnemyDefinition { Archetype = EnemyArchetype.Brute, MaxHp = 140, MoveSpeed = 0.55f, SpawnCost = 4f },
                new EnemyDefinition { Archetype = EnemyArchetype.Boss, MaxHp = 500, MoveSpeed = 0.4f, SpawnCost = 1f }
            };
            Assert.That(ChaosDiceDefaults.CreateWave(wave, enemies).SpawnInterval,
                Is.EqualTo(ChaosDiceDefaults.CalculateSpawnInterval(wave)));
        }
    }
}
