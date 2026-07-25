using System;
using System.Collections;

using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;


// 이 이벤트는 현재 구독자가 0이다(GDD #12 R6b) — 삭제 금지, #28 부활 대비.
namespace ChaosDice.Tests
{
    public sealed class WaveRoundBoundaryTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void W1_RoundLengthIsIndependentFiveWaveConstant()
        {
            var roundLength = typeof(WaveSystem).GetField(
                nameof(WaveSystem.RoundLength),
                BindingFlags.Public | BindingFlags.Static);
            var spikePeriod = typeof(ChaosDiceDefaults).GetField(
                "SpikePeriod",
                BindingFlags.NonPublic | BindingFlags.Static);

            Assert.That(WaveSystem.RoundLength, Is.EqualTo(5));
            Assert.That(roundLength, Is.Not.Null);
            Assert.That(spikePeriod, Is.Not.Null);
            Assert.That(roundLength.DeclaringType, Is.EqualTo(typeof(WaveSystem)));
            Assert.That(spikePeriod.DeclaringType, Is.EqualTo(typeof(ChaosDiceDefaults)));
        }

        [Test]
        public void W2_RoundIndexMapsWavesOneThroughTwentyOne()
        {
            for (var wave = 1; wave <= 21; wave++)
            {
                var expected = ((wave - 1) / 5) + 1;
                Assert.That(WaveSystem.RoundIndex(wave), Is.EqualTo(expected), "W" + wave);
            }
        }

        [Test]
        public void W3_OnlyFirstWaveOfEachRoundIsBoundary()
        {
            var expectedBoundaries = new HashSet<int> { 1, 6, 11, 16, 21 };
            for (var wave = 1; wave <= 21; wave++)
            {
                Assert.That(
                    WaveSystem.IsRoundBoundary(wave),
                    Is.EqualTo(expectedBoundaries.Contains(wave)),
                    "W" + wave);
            }
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(-99)]
        public void W4_NonPositiveWavesClampToRoundOne(int wave)
        {
            Assert.That(WaveSystem.RoundIndex(wave), Is.EqualTo(1));
            Assert.That(WaveSystem.IsRoundBoundary(wave), Is.True);
        }

        [Test]
        public void W5_SequentialWavesOneThroughSixEmitOneAndTwo()
        {
            WithManager(manager =>
            {
                var received = new List<int>();
                Action<int> listener = received.Add;
                WaveSystem.RoundBoundaryReached += listener;
                try
                {
                    for (var wave = 1; wave <= 6; wave++)
                    {
                        EnterWave(manager, wave);
                    }

                    Assert.That(received, Is.EqualTo(new[] { 1, 2 }));
                }
                finally
                {
                    WaveSystem.RoundBoundaryReached -= listener;
                }
            });
        }

        [UnityTest]
        public IEnumerator W6_WaveOneDraftAndCardSelectionEmitBoundaryOnce()
        {
            yield return BalanceDatabaseBootstrap.PreloadAsync();
            Assert.That(BalanceDatabaseBootstrap.IsLoaded, Is.True, BalanceDatabaseBootstrap.LoadFailure);

            var go = new GameObject("WaveRoundBoundaryTests_W6");
            var received = new List<int>();
            Action<int> listener = received.Add;
            WaveSystem.RoundBoundaryReached += listener;
            try
            {
                var manager = go.AddComponent<GameLoopManager>();
                manager.StartRun(0);
                Assert.That(manager.State, Is.EqualTo(GameState.RuleDraft));
                manager.ApplyRuleChoice(0);

                Assert.That(received, Is.EqualTo(new[] { 1 }));
            }
            finally
            {
                WaveSystem.RoundBoundaryReached -= listener;
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [TestCase(7)]
        [TestCase(15)]
        [TestCase(20)]
        public void W7_NonBoundaryDraftWavesDoNotEmit(int wave)
        {
            WithManager(manager =>
            {
                var received = new List<int>();
                Action<int> listener = received.Add;
                WaveSystem.RoundBoundaryReached += listener;
                try
                {
                    EnterWave(manager, wave);
                    Assert.That(received, Is.Empty);
                }
                finally
                {
                    WaveSystem.RoundBoundaryReached -= listener;
                }
            });
        }

        [UnityTest]
        public IEnumerator W8_RestartAfterWaveEightReEmitsRoundOne()
        {
            yield return BalanceDatabaseBootstrap.PreloadAsync();
            Assert.That(BalanceDatabaseBootstrap.IsLoaded, Is.True, BalanceDatabaseBootstrap.LoadFailure);

            var go = new GameObject("WaveRoundBoundaryTests_W8");
            var received = new List<int>();
            Action<int> listener = received.Add;
            WaveSystem.RoundBoundaryReached += listener;
            try
            {
                var manager = go.AddComponent<GameLoopManager>();
                manager.StartRun(0);
                EnterWave(manager, 8);
                manager.StartRun(0);

                Assert.That(received, Is.EqualTo(new[] { 1, 1 }));
            }
            finally
            {
                WaveSystem.RoundBoundaryReached -= listener;
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void WithManager(Action<GameLoopManager> action)
        {
            var go = new GameObject("WaveRoundBoundaryTests");
            try
            {
                action(go.AddComponent<GameLoopManager>());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void EnterWave(GameLoopManager manager, int wave)
        {
            var waveField = typeof(GameLoopManager).GetField("currentWave", PrivateInstance);
            var enterMethod = typeof(GameLoopManager).GetMethod("EnterPrepPhaseOrRuleDraft", PrivateInstance);
            Assert.That(waveField, Is.Not.Null);
            Assert.That(enterMethod, Is.Not.Null);
            waveField.SetValue(manager, wave);
            enterMethod.Invoke(manager, null);
        }
    }
}
