using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class WaveBossPresentationTests
    {
        [Test]
        public void BossWave_SpawnsBossFirstAndExactlyOnce()
        {
            var wave = ChaosDiceDefaults.CreateWave(10, CreateBaseEnemies());

            Assert.That(wave.SpawnPlan.First().Archetype, Is.EqualTo(EnemyArchetype.Boss));
            Assert.That(wave.SpawnPlan.Count(enemy =>
                enemy.Archetype == EnemyArchetype.Boss), Is.EqualTo(1));
        }

[Test]
        public void BossWave_MobOrderMatchesLegacyInterleaveWithoutBoss()
        {
            var baseEnemies = CreateBaseEnemies();
            var wave = ChaosDiceDefaults.CreateWave(10, baseEnemies);
            var actualMobs = wave.SpawnPlan.Skip(1).ToArray();
            var expectedMobs = CreateLegacyMobQueue(10, baseEnemies);

            CollectionAssert.AreEqual(
                expectedMobs.Select(enemy => enemy.Archetype),
                actualMobs.Select(enemy => enemy.Archetype));
        }

[TestCase(5)]
        [TestCase(9)]
        public void NonBossWave_StillUsesLegacyInterleaveOrder(int waveNumber)
        {
            var baseEnemies = CreateBaseEnemies();
            var wave = ChaosDiceDefaults.CreateWave(waveNumber, baseEnemies);
            var expected = CreateLegacyMobQueue(waveNumber, baseEnemies);

            CollectionAssert.AreEqual(
                expected.Select(enemy => enemy.Archetype),
                wave.SpawnPlan.Select(enemy => enemy.Archetype));
        }

        [Test]
        public void BossLeadDelay_UsesPositiveCountdownAfterImmediateBossSpawn()
        {
            Assert.That(WaveSystem.BOSS_LEAD_DELAY, Is.EqualTo(2.0f));

            var source = File.ReadAllText(Path.Combine(
                Directory.GetCurrentDirectory(),
                "Assets/Scripts/ChaosDice/Core/WaveSystem.cs"));
            StringAssert.Contains("spawnTimer -= deltaTime", source);
            StringAssert.Contains("spawnTimer = BOSS_LEAD_DELAY", source);
        }

        [Test]
        public void WaveBanner_FitsInsideClearTransitionAndKeepsReadableFloor()
        {
            Assert.That(CombatScreenVfx.WAVE_BANNER_DURATION,
                Is.LessThan(GameLoopManager.WAVE_CLEAR_TO_PREP_DELAY));
            Assert.That(
                ObjectPoolManager.ReadableDuration(
                    CombatScreenVfx.WAVE_BANNER_DURATION,
                    ObjectPoolManager.MIN_READABLE_TEXT,
                    2) / 2f,
                Is.GreaterThanOrEqualTo(ObjectPoolManager.MIN_READABLE_TEXT));
        }

        [Test]
        public void WaveBanner_HandlesExistingWaveCuesWithoutAddingANewCue()
        {
            var source = File.ReadAllText(Path.Combine(
                Directory.GetCurrentDirectory(),
                "Assets/Scripts/ChaosDice/UI/CombatScreenVfx.cs"));
            StringAssert.Contains("case CueKind.WaveStart:", source);
            StringAssert.Contains("case CueKind.WaveClear:", source);
            StringAssert.Contains("manager.CurrentWave", source);
            StringAssert.Contains("EnsureRuntimeWaveBanner", source);
            StringAssert.Contains("Application.isPlaying", source);
        }

[Test]
        public void WaveClearReward_FliesPaidAmountWithoutASecondEconomyWrite()
        {
            var managerSource = File.ReadAllText(Path.Combine(
                Directory.GetCurrentDirectory(),
                "Assets/Scripts/ChaosDice/Core/GameLoopManager.cs"));
            var paidAt = managerSource.IndexOf("economy.AddGold(paidClearReward);",
                System.StringComparison.Ordinal);
            var flightAt = managerSource.IndexOf(
                "PlaySettlementGoldFlight(paidClearReward, intensity);",
                System.StringComparison.Ordinal);

            Assert.That(paidAt, Is.GreaterThanOrEqualTo(0));
            Assert.That(flightAt, Is.GreaterThan(paidAt));
            StringAssert.Contains("if (paidClearReward > 0)", managerSource);

            var poolSource = File.ReadAllText(Path.Combine(
                Directory.GetCurrentDirectory(),
                "Assets/Scripts/ChaosDice/Core/ObjectPoolManager.cs"));
            var methodStart = poolSource.IndexOf(
                "public void PlaySettlementGoldFlight",
                System.StringComparison.Ordinal);
            var methodEnd = poolSource.IndexOf(
                "\n        public ",
                methodStart + 1,
                System.StringComparison.Ordinal);
            var methodSource = poolSource.Substring(methodStart, methodEnd - methodStart);
            StringAssert.DoesNotContain("AddGold", methodSource);
        }

        [Test]
        public void BossAndSpikeAnnouncements_UseExistingCuesAndReadableTiming()
        {
            Assert.That(CombatScreenVfx.BOSS_WARN_DURATION, Is.EqualTo(1.0f));
            Assert.That(CombatScreenVfx.BOSS_INTRO_DURATION,
                Is.LessThan(WaveSystem.BOSS_LEAD_DELAY));
            Assert.That(CombatScreenVfx.BOSS_DISPLAY_NAME, Is.EqualTo("코요테 두목"));
            Assert.That(ChaosDiceDefaults.IsSpikeWave(5), Is.True);
            Assert.That(ChaosDiceDefaults.IsSpikeWave(10), Is.False);

            var source = File.ReadAllText(Path.Combine(
                Directory.GetCurrentDirectory(),
                "Assets/Scripts/ChaosDice/UI/CombatScreenVfx.cs"));
            StringAssert.Contains("case CueKind.SpikeWarn:", source);
            StringAssert.Contains("case CueKind.BossSpawn:", source);
            StringAssert.Contains("위험! 대형 적 출현", source);
            StringAssert.Contains("signal.WorldPos", source);
            StringAssert.Contains("ObjectPoolManager.MIN_READABLE_TEXT", source);
            StringAssert.DoesNotContain("Camera", source);
        }

        [Test]
        public void EnemyHealthBarPriority_AlwaysKeepsBossFirst()
        {
            var baseEnemies = CreateBaseEnemies();
            var boss = new EnemyRuntime
            {
                Id = 99,
                Definition = baseEnemies.Single(enemy =>
                    enemy.Archetype == EnemyArchetype.Boss),
                Position = new UnityEngine.Vector2(0f, 4.55f)
            };
            var gruntDefinition = baseEnemies.Single(enemy =>
                enemy.Archetype == EnemyArchetype.Grunt);
            var candidates = new List<EnemyRuntime>
            {
                new EnemyRuntime { Id = 1, Definition = gruntDefinition, Position = new UnityEngine.Vector2(0f, -4f) },
                new EnemyRuntime { Id = 2, Definition = gruntDefinition, Position = new UnityEngine.Vector2(0f, -3f) },
                new EnemyRuntime { Id = 3, Definition = gruntDefinition, Position = new UnityEngine.Vector2(0f, -2f) },
                new EnemyRuntime { Id = 4, Definition = gruntDefinition, Position = new UnityEngine.Vector2(0f, -1f) },
                new EnemyRuntime { Id = 5, Definition = gruntDefinition, Position = new UnityEngine.Vector2(0f, 0f) },
                boss
            };

            var method = typeof(WaveSystem).GetMethod(
                "CompareEnemyHealthBarPriority",
                System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Static);
            Assert.That(method, Is.Not.Null);
            var comparison = (System.Comparison<EnemyRuntime>)System.Delegate.CreateDelegate(
                typeof(System.Comparison<EnemyRuntime>),
                method);
            candidates.Sort(comparison);

            Assert.That(candidates[0], Is.SameAs(boss));

            var source = File.ReadAllText(Path.Combine(
                Directory.GetCurrentDirectory(),
                "Assets/Scripts/ChaosDice/Core/WaveSystem.cs"));
            StringAssert.Contains("private const int EnemyHealthBarCapacity = 24;", source);
            StringAssert.Contains("private static bool ShouldShowEnemyHealthBar", source);
        }

        private static EnemyDefinition[] CreateLegacyMobQueue(
            int waveNumber, EnemyDefinition[] baseEnemies)
        {
            var kind = waveNumber % 10 == 0
                ? WaveKind.Boss
                : waveNumber % 5 == 0 ? WaveKind.Spike : WaveKind.Normal;
            var budget = ChaosDiceDefaults.CalculateWaveBudget(waveNumber);
            var types = new List<EnemyDefinition>();
            var counts = new List<int>();

            AddLegacyMob(types, counts, baseEnemies, EnemyArchetype.Grunt, budget,
                kind == WaveKind.Spike ? 0.20f : 0.50f);
            AddLegacyMob(types, counts, baseEnemies, EnemyArchetype.Runner, budget,
                kind == WaveKind.Spike ? 0.70f : kind == WaveKind.Boss ? 0.50f : 0.30f);
            AddLegacyMob(types, counts, baseEnemies, EnemyArchetype.Brute, budget,
                kind == WaveKind.Spike ? 0.10f : kind == WaveKind.Boss ? 0f : 0.20f);

            return LegacyInterleave(types, counts);
        }

        private static void AddLegacyMob(
            List<EnemyDefinition> types,
            List<int> counts,
            EnemyDefinition[] baseEnemies,
            EnemyArchetype archetype,
            float budget,
            float share)
        {
            if (share <= 0f) return;
            var enemy = baseEnemies.Single(item => item.Archetype == archetype);
            types.Add(enemy);
            counts.Add(UnityEngine.Mathf.Max(
                1, UnityEngine.Mathf.RoundToInt(budget * share / enemy.SpawnCost)));
        }

        private static EnemyDefinition[] LegacyInterleave(
            List<EnemyDefinition> types, List<int> counts)
        {
            var total = counts.Sum();
            var queue = new EnemyDefinition[total];
            var placed = new int[counts.Count];
            for (var position = 0; position < total; position++)
            {
                var selected = -1;
                var selectedDeficit = float.NegativeInfinity;
                for (var i = 0; i < counts.Count; i++)
                {
                    if (placed[i] >= counts[i]) continue;
                    var expected = (position + 1f) * counts[i] / total;
                    var deficit = expected - placed[i];
                    if (deficit > selectedDeficit)
                    {
                        selected = i;
                        selectedDeficit = deficit;
                    }
                }

                queue[position] = types[selected];
                placed[selected]++;
            }

            return queue;
        }

        private static EnemyDefinition[] CreateBaseEnemies()
        {
            return new[]
            {
                Enemy(EnemyArchetype.Grunt, 40f, 1.0f, 1.0f),
                Enemy(EnemyArchetype.Runner, 18f, 1.8f, 0.6f),
                Enemy(EnemyArchetype.Brute, 140f, 0.55f, 4.0f),
                Enemy(EnemyArchetype.Boss, 500f, 0.40f, 1.0f)
            };
        }

        private static EnemyDefinition Enemy(
            EnemyArchetype archetype, float hp, float speed, float cost)
        {
            return new EnemyDefinition
            {
                Archetype = archetype,
                MaxHp = hp,
                MoveSpeed = speed,
                SpawnCost = cost,
                GoldReward = 1,
                LeakDamage = 1
            };
        }
    }
}
