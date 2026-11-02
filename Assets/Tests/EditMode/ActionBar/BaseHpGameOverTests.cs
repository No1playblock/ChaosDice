using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class BaseHpGameOverTests
    {
        [Test]
        public void LethalLeakFollowedByWaveClear_RemainsGameOver()
        {
            var root = new GameObject("BaseHpGameOverTest");
            root.SetActive(false);

            try
            {
                var economy = root.AddComponent<EconomySystem>();
                var baseHp = root.AddComponent<BaseHPSystem>();
                var score = root.AddComponent<ScoreSystem>();
                var manager = root.AddComponent<GameLoopManager>();

                SetField(manager, "economy", economy);
                SetField(manager, "baseHp", baseHp);
                SetField(manager, "score", score);

                root.SetActive(true);
                economy.ResetRun();
                baseHp.ResetRun();
                score.ResetRun();
                InvokePrivate(manager, "SetState", GameState.WaveCombat);

                var goldBeforeLeak = economy.Gold;
                baseHp.Damage(baseHp.Hp);
                InvokePrivate(manager, "HandleBaseDestroyed");

                Assert.That(baseHp.Hp, Is.Zero);
                Assert.That(manager.State, Is.EqualTo(GameState.GameOver));

                InvokePrivate(manager, "HandleWaveCleared", new WaveDefinition
                {
                    WaveNumber = 1,
                    SpawnPlan = WavePlan.Empty,
                    ClearReward = 777
                });

                Assert.That(manager.State, Is.EqualTo(GameState.GameOver));
                Assert.That(economy.Gold, Is.EqualTo(goldBeforeLeak), "A lost wave must not grant its clear reward.");
                Assert.That(score.WavesSurvived, Is.EqualTo(System.Numerics.BigInteger.Zero));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void GameOver_ClearsCombatantsAndCancelsPendingRoundTransition()
        {
            var root = new GameObject("GameOverCombatCleanupTest");
            root.SetActive(false);
            Action<EnemyRuntime> endRunOnLeak = null;
            try
            {
                var baseHp = root.AddComponent<BaseHPSystem>();
                var score = root.AddComponent<ScoreSystem>();
                var board = root.AddComponent<BoardSystem>();
                var wave = root.AddComponent<WaveSystem>();
                var manager = root.AddComponent<GameLoopManager>();
                endRunOnLeak = _ => InvokePrivate(manager, "HandleBaseDestroyed");
                WaveSystem.EnemyLeaked += endRunOnLeak;
                SetField(manager, "baseHp", baseHp);
                SetField(manager, "score", score);
                SetField(manager, "board", board);
                SetField(manager, "wave", wave);
                root.SetActive(true);
                baseHp.ResetRun();
                score.ResetRun();
                InvokePrivate(manager, "SetState", GameState.WaveCombat);

                var enemies = (List<EnemyRuntime>)GetField(wave, "enemies");
                enemies.Add(new EnemyRuntime
                {
                    Id = 1,
                    Definition = new EnemyDefinition { LeakDamage = baseHp.Hp, MaxHp = 1f },
                    Position = Vector2.down * 10000f
                });
                SetField(wave, "currentWave", new WaveDefinition
                {
                    WaveNumber = 1,
                    SpawnPlan = WavePlan.Empty
                });
                SetField(wave, "running", true);
                var towers = (List<TowerInstance>)GetField(board, "towers");
                towers.Add(new TowerInstance { Id = 1 });

                var transition = (IEnumerator)typeof(GameLoopManager)
                    .GetMethod("EnterPrepAfterWaveClearDelay", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(manager, null);
                Assert.That(transition.MoveNext(), Is.True);

                InvokePrivate(wave, "Update");
                Assert.That(manager.State, Is.EqualTo(GameState.GameOver));
                Assert.That(wave.IsRunning, Is.False);
                Assert.That(wave.Enemies, Is.Empty);
                Assert.That(wave.CurrentWaveNumber, Is.EqualTo(System.Numerics.BigInteger.Zero));
                Assert.That(board.Count, Is.Zero);
                Assert.That(transition.MoveNext(), Is.False);
                Assert.That(manager.CurrentWave, Is.EqualTo((System.Numerics.BigInteger)(1)));
            }
            finally
            {
                WaveSystem.EnemyLeaked -= endRunOnLeak;
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static object GetField(object target, string fieldName)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing field: {fieldName}");
            return field.GetValue(target);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing field: {fieldName}");
            field.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, $"Missing method: {methodName}");
            method.Invoke(target, args);
        }
    }
}
