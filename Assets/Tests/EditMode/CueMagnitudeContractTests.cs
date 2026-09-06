using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class CueMagnitudeContractTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(EnemyArchetype.Grunt, 0)]
        [TestCase(EnemyArchetype.Runner, 0)]
        [TestCase(EnemyArchetype.Brute, 1)]
        [TestCase(EnemyArchetype.Boss, 2)]
        public void EnemyKill_EmitsUnitNonZeroAudioMagnitude(
            EnemyArchetype archetype,
            int expectedVariant)
        {
            var signal = CaptureEnemyKill(archetype);
            Assert.That(signal.Magnitude, Is.EqualTo(1f));
            Assert.That(signal.Magnitude, Is.GreaterThan(0f));
            Assert.That(signal.Variant, Is.EqualTo(expectedVariant));
        }

        [Test]
        public void EnemyKill_AudioMagnitudeMultiplierIsEqualAcrossAllArchetypes()
        {
            var archetypes = new[]
            {
                EnemyArchetype.Grunt,
                EnemyArchetype.Runner,
                EnemyArchetype.Brute,
                EnemyArchetype.Boss
            };
            var expected = CaptureEnemyKill(archetypes[0]).Magnitude;
            for (var i = 1; i < archetypes.Length; i++)
            {
                Assert.That(CaptureEnemyKill(archetypes[i]).Magnitude, Is.EqualTo(expected));
            }

            Assert.That(expected, Is.EqualTo(1f));
        }

        [Test]
        public void LeakDamage_EmitsNormalizedHpFraction()
        {
            var owner = new GameObject("CueMagnitudeLeakTest");
            var captured = default(GameCueSignal);
            var captureCount = 0;
            GameCueHandler handler = delegate(in GameCueSignal signal)
            {
                if (signal.Kind != CueKind.LeakDamage) return;
                captured = signal;
                captureCount++;
            };
            GameCueBus.OnGameCue += handler;
            try
            {
                var baseHp = owner.AddComponent<BaseHPSystem>();
                var wave = owner.AddComponent<WaveSystem>();
                var enemy = new EnemyRuntime
                {
                    Id = 1,
                    Definition = new EnemyDefinition
                    {
                        Archetype = EnemyArchetype.Grunt,
                        MaxHp = 10f,
                        MoveSpeed = 0f,
                        LeakDamage = 2
                    },
                    Hp = 10f,
                    Position = new Vector2(0f, -100f)
                };
                ((IList)typeof(WaveSystem).GetField("enemies", PrivateInstance).GetValue(wave)).Add(enemy);
                typeof(WaveSystem).GetField("currentWave", PrivateInstance).SetValue(
                    wave,
                    new WaveDefinition
                    {
                        WaveNumber = 1,
                        Kind = WaveKind.Normal,
                        SpawnInterval = 1f,
                        SpawnQueue = Array.Empty<EnemyDefinition>()
                    });
                typeof(WaveSystem).GetField("running", PrivateInstance).SetValue(wave, true);
                var expected = enemy.Definition.LeakDamage / (float)baseHp.MaxHp;

                typeof(WaveSystem).GetMethod("Update", PrivateInstance).Invoke(wave, null);

                Assert.That(captureCount, Is.EqualTo(1));
                Assert.That(captured.Magnitude, Is.InRange(0f, 1f));
                Assert.That(captured.Magnitude, Is.EqualTo(expected).Within(0.0001f));
            }
            finally
            {
                GameCueBus.OnGameCue -= handler;
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void ExplicitMagnitudeEmitSites_MatchReviewedWhitelist()
        {
            var expected = new[]
            {
                "Assets/Scripts/ChaosDice/Core/AudioSystem.cs|CueKind.HandResolve|HandResolveMagnitude",
                "Assets/Scripts/ChaosDice/Core/AudioSystem.cs|CueKind.RuleTel|signal.Magnitude",
                "Assets/Scripts/ChaosDice/Core/BoardSystem.cs|CueKind.TowerSpawn|1f",
                "Assets/Scripts/ChaosDice/Core/CommanderAbilitySystem.cs|CueKind.UltimateActivate|1f",
                "Assets/Scripts/ChaosDice/Core/TowerCombat.cs|CueKind.TowerCrit|hit.CritStacks",
                "Assets/Scripts/ChaosDice/Core/TowerUpgradeSystem.cs|CueKind.BranchPick|appliedTier==UpgradeTuning.BranchTier1?1f:2f",
                "Assets/Scripts/ChaosDice/Core/TowerUpgradeSystem.cs|CueKind.TowerUpgrade|Mathf.Clamp01(appliedTier/(float)UpgradeTuning.CueIntensityTierSpan)",
                "Assets/Scripts/ChaosDice/Core/WaveSystem.cs|CueKind.LeakDamage|leakDamage/(float)maxHp"
            };
            var actual = FindExplicitMagnitudeEmitSites();
            Array.Sort(expected, StringComparer.Ordinal);
            actual.Sort(StringComparer.Ordinal);
            Assert.That(actual, Is.EqualTo(expected));
        }

        private static GameCueSignal CaptureEnemyKill(EnemyArchetype archetype)
        {
            var owner = new GameObject("CueMagnitudeEnemyKillTest");
            var captured = default(GameCueSignal);
            var captureCount = 0;
            GameCueHandler handler = delegate(in GameCueSignal signal)
            {
                if (signal.Kind != CueKind.EnemyKill) return;
                captured = signal;
                captureCount++;
            };
            GameCueBus.OnGameCue += handler;
            try
            {
                var wave = owner.AddComponent<WaveSystem>();
                var enemy = new EnemyRuntime
                {
                    Id = 1,
                    Definition = new EnemyDefinition
                    {
                        Archetype = archetype,
                        MaxHp = 1f,
                        GoldReward = 1
                    },
                    Hp = 1f,
                    Position = Vector2.zero
                };
                ((IList)typeof(WaveSystem).GetField("enemies", PrivateInstance).GetValue(wave)).Add(enemy);
                wave.DamageEnemy(enemy, 1f);
                Assert.That(captureCount, Is.EqualTo(1));
                return captured;
            }
            finally
            {
                GameCueBus.OnGameCue -= handler;
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }

        private static List<string> FindExplicitMagnitudeEmitSites()
        {
            var sites = new List<string>();
            var guids = AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets/Scripts" });
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]).Replace('\\', '/');
                if (!path.EndsWith(".cs", StringComparison.Ordinal)) continue;
                var source = File.ReadAllText(Path.GetFullPath(path));
                var searchAt = 0;
                while (true)
                {
                    var callAt = source.IndexOf("GameCueBus.Emit(", searchAt, StringComparison.Ordinal);
                    if (callAt < 0) break;
                    var openAt = callAt + "GameCueBus.Emit".Length;
                    var closeAt = FindMatchingParenthesis(source, openAt);
                    Assert.That(closeAt, Is.GreaterThan(openAt), path);
                    var arguments = SplitTopLevelArguments(
                        source.Substring(openAt + 1, closeAt - openAt - 1));
                    var magnitude = FindMagnitudeArgument(arguments);
                    if (magnitude != null)
                    {
                        sites.Add(
                            path + "|" + Normalize(arguments[0]) + "|" + Normalize(magnitude));
                    }
                    searchAt = closeAt + 1;
                }
            }
            return sites;
        }

        private static string FindMagnitudeArgument(List<string> arguments)
        {
            for (var i = 0; i < arguments.Count; i++)
            {
                var normalized = Normalize(arguments[i]);
                if (normalized.StartsWith("magnitude:", StringComparison.Ordinal))
                {
                    return normalized.Substring("magnitude:".Length);
                }
            }

            if (arguments.Count < 3)
            {
                return null;
            }

            var third = Normalize(arguments[2]);
            return third.StartsWith("variant:", StringComparison.Ordinal) ? null : third;
        }

        private static int FindMatchingParenthesis(string source, int openAt)
        {
            var depth = 0;
            var inString = false;
            var escaped = false;
            for (var i = openAt; i < source.Length; i++)
            {
                var ch = source[i];
                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == '"')
                    {
                        inString = false;
                    }
                    continue;
                }

                if (ch == '"')
                {
                    inString = true;
                    continue;
                }
                if (ch == '(') depth++;
                else if (ch == ')' && --depth == 0) return i;
            }
            return -1;
        }

        private static List<string> SplitTopLevelArguments(string source)
        {
            var arguments = new List<string>();
            var start = 0;
            var round = 0;
            var square = 0;
            var curly = 0;
            var inString = false;
            var escaped = false;
            for (var i = 0; i < source.Length; i++)
            {
                var ch = source[i];
                if (inString)
                {
                    if (escaped) escaped = false;
                    else if (ch == '\\') escaped = true;
                    else if (ch == '"') inString = false;
                    continue;
                }

                if (ch == '"')
                {
                    inString = true;
                    continue;
                }
                if (ch == '(') round++;
                else if (ch == ')') round--;
                else if (ch == '[') square++;
                else if (ch == ']') square--;
                else if (ch == '{') curly++;
                else if (ch == '}') curly--;
                else if (ch == ',' && round == 0 && square == 0 && curly == 0)
                {
                    arguments.Add(source.Substring(start, i - start));
                    start = i + 1;
                }
            }
            arguments.Add(source.Substring(start));
            return arguments;
        }

        private static string Normalize(string value)
        {
            return Regex.Replace(value, @"\s+", string.Empty);
        }
    }
}
