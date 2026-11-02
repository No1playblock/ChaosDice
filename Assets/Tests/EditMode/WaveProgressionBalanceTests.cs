using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class WaveProgressionBalanceTests
    {
        [Serializable] public sealed class WaveResult
        {
            public int Wave, Planned, Spawned, Kills, Leaks, BaseDamage, BaseHp, Gold, Towers, Draws;
            public float KillRate;
        }
        [Serializable] public sealed class RunResult
        {
            public string Build, Augment, Gambling;
            public int Seed, DeathWave, FirstUnderpoweredWave, FinalPressureWaves;
            public List<int> RuleIds = new List<int>();
            public List<WaveResult> Waves = new List<WaveResult>();
        }
        [Serializable] public sealed class Suite
        {
            public float WaveBoundaryY;
            public List<RunResult> Runs = new List<RunResult>();
        }
        private const string PendingKey = "ChaosDice.Run.PendingTowerUpgrade";
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const string GeometryPath = "Assets/Tests/EditMode/Fixtures/sample-scene-wave-geometry.json";
        [Serializable] private sealed class GeometrySnapshot { public string SceneSha256; public float BoundaryY; }

        [Test]
        public void EarlyCampaign_AllBaseRosters_AverageAtLeast95PercentKillsEachWave()
        {
            var suite = RunSuite(50, 3, false, true);
            WriteSuite("final-early", suite);
            foreach (var build in suite.Runs.GroupBy(r => r.Build))
            for (var wave = 1; wave <= 3; wave++)
                Assert.That(build.Select(r => r.Waves[wave - 1].KillRate).Average(), Is.GreaterThanOrEqualTo(0.95f), build.Key + " Wave " + wave);
        }

        [Test]
        public void GrowthCampaign_RepresentativePolicies_HaveShortFinalPressureAndLaterDefeat()
        {
            var suite = RunSuite(20, 20, true);
            WriteSuite("final-growth", suite);
            Assert.That(suite.Runs.All(r => r.DeathWave >= 9 && r.DeathWave <= 20), Is.True);
            var deaths = suite.Runs.Select(r => r.DeathWave).OrderBy(w => w).ToArray();
            Assert.That(deaths[deaths.Length / 2], Is.InRange(10, 14));
            Assert.That(suite.Runs.Count(r => r.FinalPressureWaves >= 1 && r.FinalPressureWaves <= 3)
                / (float)suite.Runs.Count, Is.GreaterThanOrEqualTo(0.95f));
        }

        [Test]
        public void IntroAndTail_UseDifferentDifficultyAndPositiveValues()
        {
            for (var wave = 1; wave <= 3; wave++)
                Assert.That(ChaosDiceDefaults.CreateWave(wave).SpawnPlan.All(e => e.Archetype != EnemyArchetype.Brute), Is.True);
            Assert.That(ChaosDiceDefaults.CreateWave(4).SpawnPlan.Any(e => e.Archetype == EnemyArchetype.Brute), Is.True);
            Assert.That(ChaosDiceDefaults.ScaleHp(40, 14), Is.GreaterThan(40 * Mathf.Pow(ChaosDiceDefaults.HpGrowth, 13)));
            for (var wave = 1; wave <= 30; wave++)
                Assert.That(ChaosDiceDefaults.CreateWave(wave).SpawnPlan.All(e => e.MaxHp > 0 && e.MoveSpeed > 0 && e.LeakDamage >= 1), Is.True);
        }

        public static Suite RunSuite(int seeds, int maxWave, bool growth, bool allBuilds = false)
        {
            WaveProgressionBalance.ResetCache();
            var towerParser = typeof(EconomySystem).Assembly.GetType("ChaosDice.TowerDatabaseCsv")
                .GetMethod("ParseRequired", BindingFlags.Static | BindingFlags.NonPublic);
            var towers = (TowerDefinition[])towerParser.Invoke(null,
                new object[] { File.ReadAllText("Assets/StreamingAssets/Balance/tower_database.csv") });
            var ruleParser = typeof(EconomySystem).Assembly.GetType("ChaosDice.RuleDatabaseCsv")
                .GetMethod("ParseOrDefault", BindingFlags.Static | BindingFlags.NonPublic);
            var rules = (RuleDefinition[])ruleParser.Invoke(null,
                new object[] { File.ReadAllText("Assets/StreamingAssets/Balance/rule_database.csv"), RuleDraftSystem.CreateDefaultRules() });
            var boundary = ReadSceneBoundary();
            var suite = new Suite { WaveBoundaryY = boundary };
            var randomState = UnityEngine.Random.state;
            var layoutFlags = BindingFlags.Static | BindingFlags.NonPublic;
            var origin = (Vector2)typeof(SlotLayout).GetField("origin", layoutFlags).GetValue(null);
            var offsets = (Vector2[])((Vector2[])typeof(SlotLayout).GetField("offsets", layoutFlags).GetValue(null)).Clone();
            var positions = Enumerable.Range(0, SlotLayout.Count).Select(SlotLayout.WorldOf).ToArray();
            var hadPending = PlayerPrefs.HasKey(PendingKey);
            var oldPending = PlayerPrefs.GetString(PendingKey);
            try
            {
                var builds = allBuilds
                    ? (from a in Enumerable.Range(0, 4) from m in Enumerable.Range(0, 4 - a) select new[] { a, m, 3 - a - m }).ToArray()
                    : new[] { new[] { 1, 1, 1 }, new[] { 3, 0, 0 }, new[] { 2, 1, 0 }, new[] { 0, 2, 1 }, new[] { 0, 0, 3 } };
                var augments = growth ? new[] { "None", "Double25", "Typical" } : new[] { "None" };
                var gambling = growth ? new[] { "Poor", "Auto", "Lucky" } : new[] { "Poor" };
                foreach (var build in builds)
                foreach (var augment in augments)
                foreach (var gamble in gambling)
                for (var seed = 0; seed < seeds; seed++)
                {
                    PlayerPrefs.DeleteKey(PendingKey);
                    suite.Runs.Add(RunOne(build, augment, gamble, 20261003 + seed, maxWave, growth, towers, rules, boundary));
                }
            }
            finally
            {
                UnityEngine.Random.state = randomState;
                SlotLayout.Configure(origin, offsets);
                SlotLayout.ConfigureWorldPositions(positions);
                if (hadPending) PlayerPrefs.SetString(PendingKey, oldPending); else PlayerPrefs.DeleteKey(PendingKey);
            }
            return suite;
        }

        internal static float ReadSceneBoundary()
        {
            var geometry = JsonUtility.FromJson<GeometrySnapshot>(File.ReadAllText(GeometryPath));
            Assert.That(geometry.SceneSha256, Is.EqualTo(SceneHash()),
                "Saved scene geometry changed. Explicitly recapture it in the loaded Editor scene before running campaign checks.");
            return geometry.BoundaryY;
        }

        public static float CaptureSceneGeometry()
        {
            var liveWave = UnityEngine.Object.FindObjectsByType<WaveSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(w => w.gameObject.scene.path == ScenePath);
            Assert.That(liveWave, Is.Not.Null, "Open the saved SampleScene to explicitly capture geometry.");
            Assert.That(liveWave.gameObject.scene.isDirty, Is.False, "Save authored geometry before capturing it.");
            var boundary = ReadBoundary(liveWave);
            Directory.CreateDirectory(Path.GetDirectoryName(GeometryPath));
            File.WriteAllText(GeometryPath, JsonUtility.ToJson(new GeometrySnapshot { SceneSha256 = SceneHash(), BoundaryY = boundary }, true));
            return boundary;
        }

        private static string SceneHash()
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(ScenePath))).Replace("-", "");
        }

        private static float ReadBoundary(WaveSystem liveWave)
        {
            var line = (Transform)typeof(WaveSystem).GetField("baseBoundaryLine", InstanceFlags).GetValue(liveWave);
            var layer = (Transform)typeof(WaveSystem).GetField("entityLayerRoot", InstanceFlags).GetValue(liveWave);
            return ObjectPoolManager.UiToWorldPosition(layer.InverseTransformPoint(line.position)).y;
        }

        public static object SaveSuite(string name, int seeds, int maxWave, bool growth, bool allBuilds = false)
        {
            var suite = RunSuite(seeds, maxWave, growth, allBuilds);
            WriteSuite(name, suite);
            return suite.Runs.GroupBy(r => r.Build + "/" + r.Augment + "/" + r.Gambling).Select(g => new
            {
                Scenario = g.Key, Trials = g.Count(),
                DeathMin = g.Min(r => r.DeathWave), DeathMax = g.Max(r => r.DeathWave),
                DeathMean = g.Average(r => r.DeathWave),
                EarlyKillRate = g.SelectMany(r => r.Waves).Where(w => w.Wave <= 3).Average(w => w.KillRate),
                PressureMean = g.Average(r => r.FinalPressureWaves),
                PressureMin = g.Min(r => r.FinalPressureWaves), PressureMax = g.Max(r => r.FinalPressureWaves)
            }).ToArray();
        }

        private static void WriteSuite(string name, Suite suite)
        {
            Directory.CreateDirectory("Temp/WaveBalance");
            File.WriteAllText("Temp/WaveBalance/" + name + ".json", JsonUtility.ToJson(suite));
        }

        private static RunResult RunOne(int[] composition, string augment, string gambling, int seed,
            int maxWave, bool growth, TowerDefinition[] definitions, RuleDefinition[] ruleDefinitions, float boundary)
        {
            var owner = new GameObject("WaveProgressionBalanceFixture");
            Action<EnemyRuntime> onKilled = null, onLeaked = null;
            try
            {
                UnityEngine.Random.InitState(seed);
                var economy = owner.AddComponent<EconomySystem>();
                var board = owner.AddComponent<BoardSystem>();
                var status = owner.AddComponent<EnemyStatusSystem>();
                var wave = owner.AddComponent<WaveSystem>();
                var combat = owner.AddComponent<TowerCombat>();
                var rules = owner.AddComponent<RuleDraftSystem>();
                var hp = owner.AddComponent<BaseHPSystem>();
                var upgrades = owner.AddComponent<TowerUpgradeSystem>();
                var gamble = owner.AddComponent<YahtzeeGambleSystem>();
                typeof(BaseHPSystem).GetField("startingHp", InstanceFlags).SetValue(hp, 100);
                hp.ResetRun(); economy.ResetRun(); gamble.ResetRun(); gamble.SetSeed(seed);
                rules.DebugClearRules();
                typeof(RuleDraftSystem).GetField("allRules", InstanceFlags).SetValue(rules, ruleDefinitions);
                economy.Configure(rules); board.Configure(definitions, null, rules, economy);
                wave.Configure(null, board, rules); combat.Configure(board, wave, null, rules, economy, null);
                typeof(WaveSystem).GetField("status", InstanceFlags).SetValue(wave, status);
                // Start() normally caches the UI boundary. EditMode fixtures must supply the same world boundary.
                typeof(WaveSystem).GetField("cachedBaseBoundaryY", InstanceFlags).SetValue(wave, boundary);
                typeof(WaveSystem).GetField("hasCachedBaseBoundary", InstanceFlags).SetValue(wave, true);
                upgrades.Configure(board, economy, rules);
                if (augment == "Double25") Assert.That(rules.DebugGrantRuleById(5), Is.True);
                // Representative ordinary Silver choice, then Silver/Gold at actual milestones.
                if (augment == "Typical") GrantOrdinaryCombatRule(rules);
                GamblePrep(economy, gamble, rules, gambling, 1);
                var slot = 0;
                for (var faction = 0; faction < 3; faction++)
                for (var n = 0; n < composition[faction]; n++)
                {
                    var cost = economy.GetDraftCost(1, slot + 1);
                    Assert.That(economy.TrySpendGold(cost), Is.True);
                    Assert.That(board.TryAddTowerAtSlot((TowerFaction)faction, slot++, cost), Is.True);
                }
                // Prescribed initial rosters compare combat strengths; later offers are real random drafts.
                typeof(TowerUpgradeSystem).GetField("draftCount", InstanceFlags).SetValue(upgrades, 3);
                var run = new RunResult
                {
                    Build = $"Alley{composition[0]}/Magician{composition[1]}/Witch{composition[2]}",
                    Augment = augment, Gambling = gambling, Seed = seed
                };
                WaveResult row = null;
                onKilled = enemy =>
                {
                    row.Kills++;
                    economy.AddGold(rules.GetKillReward(enemy.Definition.GoldReward, economy.Gold));
                };
                onLeaked = enemy =>
                {
                    row.Leaks++;
                    var before = hp.Hp;
                    hp.Damage(rules.GetLeakDamage(enemy.Definition.LeakDamage));
                    row.BaseDamage += before - hp.Hp;
                };
                WaveSystem.EnemyKilled += onKilled; WaveSystem.EnemyLeaked += onLeaked;
                var streak = 0;
                for (var number = 1; number <= maxWave; number++)
                {
                    upgrades.BeginWave(number); rules.BeginWaveRuntime();
                    if (number > 1)
                    {
                        gamble.GrantWaveGambles();
                        if (growth) GamblePrep(economy, gamble, rules, gambling, number);
                    }
                    if (augment == "Typical" && (number == 7 || number == 15)) GrantOrdinaryCombatRule(rules);
                    if (growth) PurchaseGrowth(upgrades, board, number);
                    row = new WaveResult { Wave = number, Towers = board.Count, Draws = checked((int)upgrades.DraftCount) };
                    wave.BeginWave(number); row.Planned = checked((int)wave.TargetCount);
                    for (var step = 0; step < 8000 && wave.IsRunning && hp.Hp > 0; step++)
                    {
                        wave.AdvanceWave(0.05f); combat.AdvanceCombat(0.05f);
                    }
                    Assert.That(!wave.IsRunning || hp.Hp == 0, Is.True, "Wave exceeded 400 seconds.");
                    row.Spawned = checked((int)wave.Spawned);
                    row.BaseHp = hp.Hp;
                    // Lethal waves stop immediately: unresolved incoming enemies are not successful kills.
                    row.KillRate = row.Kills / (float)Mathf.Max(1, row.Planned);
                    if (hp.Hp > 0)
                    {
                        Assert.That(row.Kills + row.Leaks, Is.EqualTo(row.Planned));
                        economy.AddGold(rules.GetClearReward(ChaosDiceDefaults.CreateWave(number).ClearReward));
                    }
                    row.Gold = checked((int)economy.Gold); run.Waves.Add(row);
                    if (row.KillRate < 0.5f)
                    {
                        streak++;
                        if (run.FirstUnderpoweredWave == 0) run.FirstUnderpoweredWave = number;
                    }
                    else streak = 0;
                    if (hp.Hp == 0)
                    {
                        run.DeathWave = number;
                        run.FinalPressureWaves = streak;
                        wave.ResetRun();
                        break;
                    }
                }
                run.RuleIds.AddRange(rules.ActiveRules.Select(r => r.RuleId));
                return run;
            }
            finally
            {
                WaveSystem.EnemyKilled -= onKilled; WaveSystem.EnemyLeaked -= onLeaked;
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }

        private static void GamblePrep(EconomySystem economy, YahtzeeGambleSystem gamble,
            RuleDraftSystem rules, string scenario, int wave)
        {
            for (var attempt = 0; attempt < 2 && economy.Gold >= 10; attempt++)
            {
                Assert.That(gamble.TryConsumeGambleCharge(), Is.True);
                Assert.That(economy.TrySpendGold(10), Is.True);
                GambleResult result;
                if (scenario == "Auto") result = gamble.Resolve(10, null, rules: rules, waveIndex: wave);
                else
                {
                    if (scenario == "Lucky") gamble.DebugForceDiceFaces(2, 2, 2, 2, 5);
                    else gamble.DebugForceDiceFaces(1, 2, 3, 5, 6);
                    result = gamble.ResolveManual(10, null, rules: rules, waveIndex: wave);
                }
                Assert.That(result, Is.Not.Null);
                economy.AddGold(result.ReturnAmount + result.RuleGoldReward);
                gamble.CancelOpenGambleEntry();
            }
        }

        private static void PurchaseGrowth(TowerUpgradeSystem upgrades, BoardSystem board, int wave)
        {
            for (var purchase = 0; purchase < 12 && upgrades.BeginDraft(wave); purchase++)
            {
                var best = -1; var bestScore = float.NegativeInfinity;
                for (var i = 0; i < upgrades.Options.Length; i++)
                {
                    var offer = upgrades.Options[i];
                    if (offer == null) continue;
                    var score = offer.IsSummon ? 100f : offer.Kind == UpgradeCardKind.Branch ? 90f
                        : offer.GainAxis == AxisKind.D ? 70f : offer.GainAxis == AxisKind.S ? 65f
                        : offer.GainAxis == AxisKind.R ? 55f : 50f;
                    if (offer.HasLoss && (offer.LossAxis == AxisKind.D || offer.LossAxis == AxisKind.S)) score -= 30f;
                    if (score > bestScore) { best = i; bestScore = score; }
                }
                Assert.That(best, Is.GreaterThanOrEqualTo(0));
                Assert.That(upgrades.SelectOption(best), Is.True);
            }
        }

        private static void GrantOrdinaryCombatRule(RuleDraftSystem rules)
        {
            // Actual 40/35/25 tier shares, sampled offensive choices; no timer-dependent scripted buffs.
            var tierRoll = UnityEngine.Random.value;
            var pool = tierRoll < 0.40f ? new[] { 8, 9, 16 }
                : tierRoll < 0.75f ? new[] { 4, 5, 17, 18 } : new[] { 6, 13, 14 };
            var available = pool.Where(id => !rules.ActiveRules.Any(r => r.RuleId == id)).ToArray();
            if (available.Length > 0)
                Assert.That(rules.DebugGrantRuleById(available[UnityEngine.Random.Range(0, available.Length)]), Is.True);
        }
    }
}
