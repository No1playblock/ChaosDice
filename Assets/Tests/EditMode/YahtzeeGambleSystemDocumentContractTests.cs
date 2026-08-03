using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class YahtzeeGambleSystemDocumentContractTests
    {
        [Test]
        public void RankOrderMatchesAuthoritativeGdd()
        {
            Assert.That((int)YahtzeeRank.None, Is.EqualTo(0));
            Assert.That((int)YahtzeeRank.OnePair, Is.EqualTo(1));
            Assert.That((int)YahtzeeRank.TwoPair, Is.EqualTo(2));
            Assert.That((int)YahtzeeRank.Triple, Is.EqualTo(3));
            Assert.That((int)YahtzeeRank.FullHouse, Is.EqualTo(4));
            Assert.That((int)YahtzeeRank.FourOfAKind, Is.EqualTo(5));
            Assert.That((int)YahtzeeRank.Straight, Is.EqualTo(6));
            Assert.That((int)YahtzeeRank.Yahtzee, Is.EqualTo(7));
        }

        [Test]
        public void BasePayoutMultipliersMatchAuthoritativeGdd()
        {
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.None), Is.EqualTo(0f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.OnePair), Is.EqualTo(0.1f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.TwoPair), Is.EqualTo(0.2f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.Triple), Is.EqualTo(0.4f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.FullHouse), Is.EqualTo(1.1f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.FourOfAKind), Is.EqualTo(1.5f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.Straight), Is.EqualTo(2.2f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.Yahtzee), Is.EqualTo(4f));
        }

        [Test]
        public void FourOfAKindAndStraightSettleAtDocumentedPayouts()
        {
            Assert.That(
                YahtzeeGambleSystem.EvaluateRank(new[] { 6, 6, 6, 6, 5 }),
                Is.EqualTo(YahtzeeRank.FourOfAKind));
            Assert.That(
                YahtzeeGambleSystem.EvaluateRank(new[] { 1, 2, 3, 4, 5 }),
                Is.EqualTo(YahtzeeRank.Straight));
            Assert.That(
                YahtzeeGambleSystem.CalculatePayout(100, YahtzeeRank.FourOfAKind),
                Is.EqualTo(150));
            Assert.That(
                YahtzeeGambleSystem.CalculatePayout(100, YahtzeeRank.Straight),
                Is.EqualTo(220));
        }

        [Test]
        public void G1_FirstTwoConfirmedEntriesSucceedAndThirdIsBlocked()
        {
            WithHarness((manager, gamble, economy) =>
            {
                Assert.That(GameLoopRequestBus.RequestOpenGambleEntry(), Is.True);
                Assert.That(gamble.GamblesThisWave, Is.Zero, "opening must not consume");
                Assert.That(GameLoopRequestBus.RequestGambleCharge(), Is.True, "first confirm");
                gamble.CancelOpenGambleEntry();

                Assert.That(GameLoopRequestBus.RequestOpenGambleEntry(), Is.True);
                Assert.That(gamble.GamblesThisWave, Is.EqualTo(1), "second opening must not consume");
                Assert.That(GameLoopRequestBus.RequestGambleCharge(), Is.True, "second confirm");
                gamble.CancelOpenGambleEntry();

                Assert.That(GameLoopRequestBus.RequestOpenGambleEntry(), Is.False);
                Assert.That(gamble.GamblesThisWave, Is.EqualTo(2));
                Assert.That(gamble.GamblesLeftThisWave, Is.Zero);
                Assert.That(economy.Gold, Is.EqualTo(100));
            });
        }

        [Test]
        public void G2_CancelBeforeConfirmationConsumesNeitherChargeNorGold()
        {
            WithHarness((manager, gamble, economy) =>
            {
                var goldBefore = economy.Gold;
                Assert.That(GameLoopRequestBus.RequestOpenGambleEntry(), Is.True);
                Assert.That(gamble.HasOpenGambleEntry, Is.True);
                Assert.That(gamble.GamblesThisWave, Is.Zero);

                gamble.CancelOpenGambleEntry();

                Assert.That(economy.Gold, Is.EqualTo(goldBefore));
                Assert.That(gamble.GamblesThisWave, Is.Zero);
                Assert.That(gamble.GamblesLeftThisWave, Is.EqualTo(2));
                Assert.That(gamble.HasOpenGambleEntry, Is.False);
                Assert.That(GameLoopRequestBus.RequestOpenGambleEntry(), Is.True,
                    "closing with X must allow reopening without losing a charge");
                gamble.CancelOpenGambleEntry();
            });
        }

        [UnityTest]
        public IEnumerator G3_WaveClearRestoresTwoGambleEntriesForNextWave()
        {
            yield return BalanceDatabaseBootstrap.PreloadAsync();
            Assert.That(BalanceDatabaseBootstrap.IsLoaded, Is.True, BalanceDatabaseBootstrap.LoadFailure);

            var go = new GameObject("YahtzeeHardCap_G3");
            try
            {
                var manager = go.AddComponent<GameLoopManager>();
                manager.StartRun(0);
                if (manager.State == GameState.RuleDraft)
                {
                    manager.ApplyRuleChoice(0);
                }

                Assert.That(manager.State, Is.EqualTo(GameState.PrepPhase));
                var gamble = manager.Gamble;

                Assert.That(gamble.TryConsumeGambleCharge(), Is.True, "W1 first entry");
                gamble.CancelOpenGambleEntry();
                Assert.That(gamble.TryConsumeGambleCharge(), Is.True, "W1 second entry");
                gamble.CancelOpenGambleEntry();
                Assert.That(gamble.TryConsumeGambleCharge(), Is.False, "W1 third entry");

                manager.StartWave();
                Assert.That(manager.State, Is.EqualTo(GameState.WaveCombat));
                CompleteWave(manager, 1);
                Assert.That(manager.CurrentWave, Is.EqualTo(2));
                Assert.That(manager.State, Is.EqualTo(GameState.PrepPhase));
                Assert.That(gamble.GamblesThisWave, Is.Zero);
                Assert.That(gamble.GamblesLeftThisWave, Is.EqualTo(2));

                Assert.That(gamble.TryConsumeGambleCharge(), Is.True, "W2 first entry");
                gamble.CancelOpenGambleEntry();
                Assert.That(gamble.TryConsumeGambleCharge(), Is.True, "W2 second entry");
                gamble.CancelOpenGambleEntry();
                Assert.That(gamble.TryConsumeGambleCharge(), Is.False, "W2 third entry");
                Assert.That(gamble.GamblesThisWave, Is.EqualTo(2));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void G4b_RoundBoundarySignalDoesNotResetWaveCharges()
        {
            WithHarness((manager, gamble, economy) =>
            {
                Assert.That(GameLoopRequestBus.RequestGambleCharge(), Is.True);
                gamble.CancelOpenGambleEntry();
                Assert.That(GameLoopRequestBus.RequestGambleCharge(), Is.True);
                gamble.CancelOpenGambleEntry();

                WaveSystem.EmitRoundBoundary(2);

                Assert.That(gamble.GamblesThisWave, Is.EqualTo(2));
                Assert.That(gamble.GamblesLeftThisWave, Is.Zero);
                Assert.That(GameLoopRequestBus.RequestGambleCharge(), Is.False);
            });
        }

        [Test]
        public void G5_RunResetClearsConsumedCharges()
        {
            WithHarness((manager, gamble, economy) =>
            {
                Assert.That(GameLoopRequestBus.RequestGambleCharge(), Is.True);
                SetState(manager, GameState.GameOver);
                gamble.ResetRun();

                Assert.That(gamble.GamblesThisWave, Is.Zero);
                Assert.That(gamble.GamblesLeftThisWave, Is.EqualTo(2));
                Assert.That(gamble.State, Is.EqualTo(GambleState.Idle));
            });
        }

        [Test]
        public void G6_WaveCombatEntryIsBlockedWithoutConsumingCharge()
        {
            WithHarness((manager, gamble, economy) =>
            {
                SetState(manager, GameState.WaveCombat);

                Assert.That(GameLoopRequestBus.RequestGambleCharge(), Is.False);
                Assert.That(gamble.GamblesThisWave, Is.Zero);
                Assert.That(gamble.GamblesLeftThisWave, Is.EqualTo(2));
            });
        }

        [UnityTest]
        public IEnumerator G7_OpenSettlementCommitsTheLastChargeOnConfirmation()
        {
            yield return BalanceDatabaseBootstrap.PreloadAsync();
            Assert.That(BalanceDatabaseBootstrap.IsLoaded, Is.True, BalanceDatabaseBootstrap.LoadFailure);

            var go = new GameObject("YahtzeeHardCap_G7");
            try
            {
                var economy = go.AddComponent<EconomySystem>();
                var gamble = go.AddComponent<YahtzeeGambleSystem>();
                var manager = go.AddComponent<GameLoopManager>();
                SetPrivate(manager, "economy", economy);
                SetPrivate(manager, "gamble", gamble);
                SetState(manager, GameState.PrepPhase);
                economy.ResetRun();

                Assert.That(gamble.TryConsumeGambleCharge(), Is.True, "first confirmed gamble");
                gamble.CancelOpenGambleEntry();
                Assert.That(gamble.TryOpenGambleEntry(), Is.True, "reserve final gamble");
                Assert.That(gamble.GamblesThisWave, Is.EqualTo(1), "reservation must not consume final charge");
                Assert.That(manager.TrySpendGambleStake(10), Is.True);
                gamble.BeginManualRoll();
                Assert.That(gamble.DebugForceDiceFaces(1, 2, 3, 4, 5), Is.True);

                var result = manager.ResolveOpenGamble(10);

                Assert.That(result, Is.Not.Null);
                Assert.That(gamble.GamblesThisWave, Is.EqualTo(2));
                Assert.That(gamble.HasOpenGambleEntry, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [UnityTest]
        public IEnumerator G8_NonBoundaryWaveClearResetsCharges()
        {
            yield return BalanceDatabaseBootstrap.PreloadAsync();
            Assert.That(BalanceDatabaseBootstrap.IsLoaded, Is.True, BalanceDatabaseBootstrap.LoadFailure);

            var go = new GameObject("YahtzeeHardCap_G8");
            try
            {
                var manager = go.AddComponent<GameLoopManager>();
                manager.StartRun(0);
                if (manager.State == GameState.RuleDraft)
                {
                    manager.ApplyRuleChoice(0);
                }

                SetPrivate(manager, "currentWave", 2);
                var gamble = manager.Gamble;
                Assert.That(gamble.TryConsumeGambleCharge(), Is.True, "W2 first entry");
                gamble.CancelOpenGambleEntry();
                Assert.That(gamble.TryConsumeGambleCharge(), Is.True, "W2 second entry");
                gamble.CancelOpenGambleEntry();

                CompleteWave(manager, 2);

                Assert.That(manager.CurrentWave, Is.EqualTo(3));
                Assert.That(WaveSystem.IsRoundBoundary(manager.CurrentWave), Is.False);
                Assert.That(gamble.GamblesThisWave, Is.Zero);
                Assert.That(gamble.GamblesLeftThisWave, Is.EqualTo(2));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [UnityTest]
        public IEnumerator G9_UnusedChargesDoNotCarryIntoNextWave()
        {
            yield return BalanceDatabaseBootstrap.PreloadAsync();
            Assert.That(BalanceDatabaseBootstrap.IsLoaded, Is.True, BalanceDatabaseBootstrap.LoadFailure);

            var go = new GameObject("YahtzeeHardCap_G9");
            try
            {
                var manager = go.AddComponent<GameLoopManager>();
                manager.StartRun(0);
                if (manager.State == GameState.RuleDraft)
                {
                    manager.ApplyRuleChoice(0);
                }

                SetPrivate(manager, "currentWave", 2);
                var gamble = manager.Gamble;
                Assert.That(gamble.GamblesThisWave, Is.Zero);
                Assert.That(gamble.GamblesLeftThisWave, Is.EqualTo(2));

                CompleteWave(manager, 2);

                Assert.That(manager.CurrentWave, Is.EqualTo(3));
                Assert.That(gamble.GamblesThisWave, Is.Zero);
                Assert.That(gamble.GamblesLeftThisWave, Is.EqualTo(2), "unused charges must reset, not carry to four");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [UnityTest]
        public IEnumerator G10_DraftChoiceDoesNotResetWaveChargesTwice()
        {
            yield return BalanceDatabaseBootstrap.PreloadAsync();
            Assert.That(BalanceDatabaseBootstrap.IsLoaded, Is.True, BalanceDatabaseBootstrap.LoadFailure);

            var go = new GameObject("YahtzeeHardCap_G10");
            try
            {
                var manager = go.AddComponent<GameLoopManager>();
                manager.StartRun(0);
                Assert.That(manager.State, Is.EqualTo(GameState.RuleDraft));
                manager.ApplyRuleChoice(0);
                Assert.That(manager.State, Is.EqualTo(GameState.PrepPhase));

                SetPrivate(manager, "currentWave", 6);
                CompleteWave(manager, 6);
                Assert.That(manager.CurrentWave, Is.EqualTo(7));
                Assert.That(manager.State, Is.EqualTo(GameState.RuleDraft));

                var gamble = manager.Gamble;
                Assert.That(gamble.TryConsumeGambleCharge(), Is.True, "W7 first entry before draft choice");
                gamble.CancelOpenGambleEntry();
                Assert.That(gamble.TryConsumeGambleCharge(), Is.True, "W7 second entry before draft choice");
                gamble.CancelOpenGambleEntry();
                Assert.That(gamble.GamblesLeftThisWave, Is.Zero);

                manager.ApplyRuleChoice(0);

                Assert.That(manager.State, Is.EqualTo(GameState.PrepPhase));
                Assert.That(gamble.GamblesThisWave, Is.EqualTo(2));
                Assert.That(gamble.GamblesLeftThisWave, Is.Zero, "draft selection must not perform a second wave reset");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void CompleteWave(GameLoopManager manager, int waveNumber)
        {
            var handleWaveCleared = typeof(GameLoopManager).GetMethod(
                "HandleWaveCleared",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(handleWaveCleared, Is.Not.Null);
            handleWaveCleared.Invoke(manager, new object[] { ChaosDiceDefaults.CreateWave(waveNumber) });
        }





        private static void WithHarness(Action<GameLoopManager, YahtzeeGambleSystem, EconomySystem> action)
        {
            var go = new GameObject("YahtzeeHardCapTests");
            GameLoopManager manager = null;
            try
            {
                var economy = go.AddComponent<EconomySystem>();
                var gamble = go.AddComponent<YahtzeeGambleSystem>();
                manager = go.AddComponent<GameLoopManager>();
                SetPrivate(manager, "economy", economy);
                SetPrivate(manager, "gamble", gamble);
                SetState(manager, GameState.PrepPhase);
                economy.ResetRun();
                InvokeLifecycle(manager, "OnEnable");
                action(manager, gamble, economy);
            }
            finally
            {
                if (manager != null) InvokeLifecycle(manager, "OnDisable");
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void SetPrivate<T>(object target, string fieldName, T value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private static void SetState(GameLoopManager manager, GameState state)
        {
            var method = typeof(GameLoopManager).GetMethod("SetState", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(manager, new object[] { state });
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }
    }
}
