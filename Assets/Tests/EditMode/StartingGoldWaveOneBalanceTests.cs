using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class StartingGoldWaveOneBalanceTests
    {
        [Serializable]
        public sealed class Result
        {
            public string Composition;
            public int Trials;
            public int NoLeakClears;
            public int TotalLeaks;
            public int MaxLeaks;
            public float AverageLeakedHp;
            public int SurvivingClears;
            public int MinimumBaseHp = 100;
            public int TotalBaseDamage;
        }

        // Diagnostic, not an assertion that every randomly offered composition is viable.
        [Test]
        public void WaveOne_ThreeBaseTowers_CompositionSweepHasCompleteAccounting()
        {
            foreach (var result in RunSweep(50))
            {
                Assert.That(result.Trials, Is.EqualTo(50));
                TestContext.WriteLine(JsonUtility.ToJson(result));
            }
        }

        public static List<Result> RunSweep(int seeds, float testDamageScale = 1f)
        {
            var boundary = WaveProgressionBalanceTests.ReadSceneBoundary();
            var parser = typeof(EconomySystem).Assembly.GetType("ChaosDice.TowerDatabaseCsv")
                .GetMethod("ParseRequired", BindingFlags.NonPublic | BindingFlags.Static);
            var definitions = (TowerDefinition[])parser.Invoke(null,
                new object[] { File.ReadAllText("Assets/StreamingAssets/Balance/tower_database.csv") });
            foreach (var definition in definitions)
            {
                definition.Damage *= testDamageScale;
                definition.DotTickDamage *= testDamageScale;
            }
            var results = new List<Result>();
            var randomState = UnityEngine.Random.state;
            var layoutFlags = BindingFlags.NonPublic | BindingFlags.Static;
            var originalOrigin = (Vector2)typeof(SlotLayout).GetField("origin", layoutFlags).GetValue(null);
            var originalOffsets = (Vector2[])((Vector2[])typeof(SlotLayout).GetField("offsets", layoutFlags).GetValue(null)).Clone();
            var originalWorldPositions = new Vector2[SlotLayout.Count];
            for (var slot = 0; slot < SlotLayout.Count; slot++) originalWorldPositions[slot] = SlotLayout.WorldOf(slot);
            try
            {
                for (var alley = 0; alley <= 3; alley++)
                for (var sniper = 0; sniper <= 3 - alley; sniper++)
                {
                    var witch = 3 - alley - sniper;
                    var result = new Result { Composition = $"Alley{alley}/Magician{sniper}/Witch{witch}", Trials = seeds };
                    float leakedHp = 0f;
                    for (var seed = 0; seed < seeds; seed++)
                    {
                        var owner = new GameObject("WaveOneBalanceFixture");
                        Action<EnemyRuntime> onKilled = null;
                        Action<EnemyRuntime> onLeaked = null;
                        try
                        {
                            UnityEngine.Random.InitState(20261003 + seed);
                            var board = owner.AddComponent<BoardSystem>();
                            var status = owner.AddComponent<EnemyStatusSystem>();
                            var wave = owner.AddComponent<WaveSystem>();
                            var combat = owner.AddComponent<TowerCombat>();
                            var rules = owner.AddComponent<RuleDraftSystem>();
                            var baseHp = owner.AddComponent<BaseHPSystem>();
                            // Match the saved SampleScene's 100 HP start; do not edit the scene.
                            typeof(BaseHPSystem).GetField("startingHp", BindingFlags.Instance | BindingFlags.NonPublic)
                                .SetValue(baseHp, 100);
                            baseHp.ResetRun();
                            rules.DebugClearRules();
                            board.Configure(definitions, null, rules, null);
                            wave.Configure(null, board, rules);
                            typeof(WaveSystem).GetField("status", BindingFlags.Instance | BindingFlags.NonPublic)
                                .SetValue(wave, status);
                            typeof(WaveSystem).GetField("cachedBaseBoundaryY", BindingFlags.Instance | BindingFlags.NonPublic)
                                .SetValue(wave, boundary);
                            typeof(WaveSystem).GetField("hasCachedBaseBoundary", BindingFlags.Instance | BindingFlags.NonPublic)
                                .SetValue(wave, true);
                            combat.Configure(board, wave, null, rules, null, null);
                            for (var i = 0; i < alley; i++) Assert.That(board.DebugPlaceTower(TowerFaction.Alley), Is.True);
                            for (var i = 0; i < sniper; i++) Assert.That(board.DebugPlaceTower(TowerFaction.Sniper), Is.True);
                            for (var i = 0; i < witch; i++) Assert.That(board.DebugPlaceTower(TowerFaction.Witch), Is.True);
                            var kills = 0;
                            var leaks = 0;
                            onKilled = enemy => kills++;
                            onLeaked = enemy =>
                            {
                                leaks++;
                                leakedHp += BigDyadic.Max(0, enemy.Hp).ToSingle();
                                baseHp.Damage(enemy.Definition.LeakDamage);
                            };
                            WaveSystem.EnemyKilled += onKilled;
                            WaveSystem.EnemyLeaked += onLeaked;
                            var expectedCount = ChaosDiceDefaults.CreateWave(1).SpawnPlan.Count;
                            wave.BeginWave(1);
                            for (var step = 0; step < 2400 && wave.IsRunning; step++)
                            {
                                wave.AdvanceWave(0.05f);
                                combat.AdvanceCombat(0.05f);
                            }
                            Assert.That(wave.IsRunning, Is.False, "Wave must terminate within 120 seconds.");
                            Assert.That(kills + leaks, Is.EqualTo(expectedCount), "Every Wave 1 enemy must be accounted for.");
                            if (leaks == 0) result.NoLeakClears++;
                            result.TotalLeaks += leaks;
                            result.MaxLeaks = Mathf.Max(result.MaxLeaks, leaks);
                            if (baseHp.Hp > 0) result.SurvivingClears++;
                            result.MinimumBaseHp = Mathf.Min(result.MinimumBaseHp, baseHp.Hp);
                            result.TotalBaseDamage += 100 - baseHp.Hp;
                        }
                        finally
                        {
                            WaveSystem.EnemyKilled -= onKilled;
                            WaveSystem.EnemyLeaked -= onLeaked;
                            UnityEngine.Object.DestroyImmediate(owner);
                        }
                    }
                    result.AverageLeakedHp = result.TotalLeaks > 0 ? leakedHp / result.TotalLeaks : 0f;
                    results.Add(result);
                }
            }
            finally
            {
                UnityEngine.Random.state = randomState;
                SlotLayout.Configure(originalOrigin, originalOffsets);
                SlotLayout.ConfigureWorldPositions(originalWorldPositions);
            }
            return results;
        }
    }
}
