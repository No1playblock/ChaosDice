using System;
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
                    SpawnQueue = Array.Empty<EnemyDefinition>(),
                    ClearReward = 777
                });

                Assert.That(manager.State, Is.EqualTo(GameState.GameOver));
                Assert.That(economy.Gold, Is.EqualTo(goldBeforeLeak), "A lost wave must not grant its clear reward.");
                Assert.That(score.WavesSurvived, Is.Zero);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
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
