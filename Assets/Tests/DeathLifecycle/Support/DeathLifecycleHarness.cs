using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChaosDice.Tests.DeathLifecycle
{
    // Drives production methods; reflection only wires fixture-owned private dependencies.
    public sealed class DeathLifecycleHarness : IDisposable
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly GameObject owner;
        private readonly GameObject settlementOwner;
        private readonly UnityEngine.Random.State randomState;
        private readonly WaveSystem wave;
        private readonly ObjectPoolManager pool;
        private readonly EconomySystem economy;
        private readonly ScoreSystem score;
        private readonly Action<EnemyRuntime> settle;
        private readonly Action<EnemyRuntime> observe;
        private readonly bool vfx;
        private int events;
        private int sequence;
        private EnemyRuntime retired;
        private EnemyRuntime reused;
        private GameObject retiredView;
        private long initialGold;

        public DeathLifecycleHarness(bool enableVfx)
        {
            vfx = enableVfx;
            randomState = UnityEngine.Random.state;
            UnityEngine.Random.InitState(20261023);
            owner = new GameObject("DeathLifecycleFixture");
            owner.SetActive(false);
            pool = owner.AddComponent<ObjectPoolManager>();
            Set(pool, "initialEnemyCapacity", 0);
            Set(pool, "initialTowerCapacity", 0);
            pool.enabled = false;
            wave = owner.AddComponent<WaveSystem>();
            wave.enabled = false; // All wave ticks are explicitly scheduled, even in PlayMode.
            economy = owner.AddComponent<EconomySystem>();
            score = owner.AddComponent<ScoreSystem>();
            var root = new GameObject("EntityLayer", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(owner.transform, false);
            Invoke(pool, "SetUiRootForTest", root);
            wave.Configure(pool);
            Set(wave, "hasCachedBaseBoundary", true);
            Set(wave, "cachedBaseBoundaryY", 0f);
            owner.SetActive(true);
            economy.ResetRun();
            score.ResetRun();
            initialGold = economy.Gold;

            // The inactive GLM never boots, loads a run, subscribes globally, or saves.
            // Its actual kill handler invokes RunSettlement.Kill and production feedback.
            settlementOwner = new GameObject("DeathLifecycleSettlement");
            settlementOwner.SetActive(false);
            var loop = settlementOwner.AddComponent<GameLoopManager>();
            Set(loop, "economy", economy);
            Set(loop, "score", score);
            settle = (Action<EnemyRuntime>)Delegate.CreateDelegate(typeof(Action<EnemyRuntime>),
                loop, typeof(GameLoopManager).GetMethod("HandleEnemyKilled", Private));
            observe = enemy =>
            {
                events++;
                Assert.That(enemy.View, Is.Null, "R3: view reference cleared before event");
                Assert.That(wave.ContainsEnemy(enemy), Is.False, "R2: removed before event");
                if (retiredView != null) Assert.That(retiredView.activeSelf, Is.False, "R3: returned before event");
                Trace("death-event-before-settlement", enemy);
            };
            WaveSystem.EnemyKilled += observe;
            WaveSystem.EnemyKilled += settle;
            if (vfx)
            {
                if (Application.isPlaying) pool.enabled = true; // Exercises real OnEnable/OnDisable.
                else WaveSystem.EnemyKilled += OnEditModeDeathVfx;
            }
        }

        /// <summary>Runs single lethal, same-frame duplicate, respawn and stale-target schedules.</summary>
        public void RunSchedule()
        {
            wave.BeginWave(1);
            retired = wave.Enemies[0];
            Assert.That(retired.Definition.Archetype, Is.EqualTo(EnemyArchetype.Grunt));
            Assert.That(retired.Hp, Is.EqualTo((BigDyadic)10), "W1: round(40 * 0.24) = 10");
            Assert.That(retired.Definition.GoldReward, Is.EqualTo(4));
            retiredView = retired.View;
            Assert.That(retiredView, Is.Not.Null);
            Trace("spawn-W1-first-Grunt", retired);
            Assert.That(wave.DamageEnemy(retired, 1000f), Is.True);
            AssertTotals(1, 4);
            Trace("single-lethal-returned", retired);
            var lethalFrame = Time.frameCount;
            Assert.That(wave.DamageEnemy(retired, 1000f), Is.False);
            Assert.That(Time.frameCount, Is.EqualTo(lethalFrame), "R2: same-frame schedule");
            AssertTotals(1, 4);
            Trace("same-frame-duplicate-ignored", retired);

            // W1 interleaves Grunt and Runner. Preserve that cursor and leave non-Grunts alone.
            do
            {
                Assert.That(wave.Spawned < wave.TargetCount, Is.True, "W1 must contain another Grunt");
                Invoke(wave, "SpawnEnemy");
                reused = wave.Enemies[wave.Enemies.Count - 1];
                Trace("next-W1-cursor-entry", reused);
            } while (reused.Definition.Archetype != EnemyArchetype.Grunt);
            Assert.That(reused.Definition.Archetype, Is.EqualTo(EnemyArchetype.Grunt));
            Assert.That(reused, Is.Not.SameAs(retired));
            Assert.That(reused.Id, Is.Not.EqualTo(retired.Id));
            Assert.That(reused.View, Is.SameAs(retiredView), "R4: prove actual view reuse");
            Assert.That(reused.View.activeInHierarchy, Is.True);
            Assert.That(reused.Hp, Is.EqualTo((BigDyadic)10));
            Assert.That(reused.HitFlashRemaining, Is.Zero);
            Assert.That(reused.HitFlashDuration, Is.Zero);
            Assert.That(wave.DamageEnemy(retired, 1000f), Is.False);
            Assert.That(reused.Hp, Is.EqualTo((BigDyadic)10));
            AssertTotals(1, 4);
            Trace("reused-view-stale-target-ignored", reused);
        }

        /// <summary>Checks a callback in a later frame and VFX completion against fixed expected totals.</summary>
        public void FinishSchedule()
        {
            Assert.That(wave.DamageEnemy(retired, 1000f), Is.False);
            Assert.That(reused.Hp, Is.EqualTo((BigDyadic)10));
            Trace("later-callback-ignored", reused);
            Assert.That(wave.DamageEnemy(reused, 1000f), Is.True);
            AssertTotals(2, 8);
            var deaths = (IList)typeof(ObjectPoolManager).GetField("activeEnemyDeathVfx", Private).GetValue(pool);
            Assert.That(deaths.Count, Is.EqualTo(vfx ? 2 : 0), "R5: comparison actually changes VFX");
            Invoke(pool, "UpdateEnemyDeathVfx", 10f);
            Assert.That(deaths.Count, Is.Zero);
            AssertTotals(2, 8);
            Trace("second-kill-and-vfx-complete", reused);
        }

        private void AssertTotals(int expectedKills, long expectedGoldDelta)
        {
            Assert.That(events, Is.EqualTo(expectedKills), "R2: death event count");
            Assert.That(score.Kills, Is.EqualTo(new System.Numerics.BigInteger(expectedKills)), "R2: production score");
            Assert.That(economy.Gold - initialGold, Is.EqualTo(expectedGoldDelta), "R2/R5: production gold");
        }

        private void OnEditModeDeathVfx(EnemyRuntime enemy) => Invoke(pool, "HandleEnemyKilledForVfx", enemy);
        private void Trace(string action, EnemyRuntime enemy) => TestContext.WriteLine(
            $"schedule={++sequence}; action={action}; seed=20261023; frame={Time.frameCount}; tick=manual; " +
            $"vfx={vfx}; enemy={enemy.Id}; hp={enemy.Hp}; view={(enemy.View != null ? enemy.View.GetInstanceID() : 0)}; " +
            $"events={events}; kills={score.Kills}; goldDelta={economy.Gold - initialGold}");
        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);
        private static object Invoke(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Private).Invoke(target, args);

        /// <summary>Removes only fixture subscriptions and objects and restores random state.</summary>
        public void Dispose()
        {
            WaveSystem.EnemyKilled -= observe;
            WaveSystem.EnemyKilled -= settle;
            if (vfx && !Application.isPlaying) WaveSystem.EnemyKilled -= OnEditModeDeathVfx;
            Object.DestroyImmediate(owner);
            Object.DestroyImmediate(settlementOwner);
            UnityEngine.Random.state = randomState;
        }
    }
}
