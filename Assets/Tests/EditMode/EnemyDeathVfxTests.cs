using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class EnemyDeathVfxTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(EnemyArchetype.Grunt, 4)]
        [TestCase(EnemyArchetype.Runner, 6)]
        [TestCase(EnemyArchetype.Brute, 6)]
        [TestCase(EnemyArchetype.Boss, 6)]
        public void FrameCount_MatchesAuthoredSpecies(EnemyArchetype archetype, int expected)
        {
            Assert.That(ObjectPoolManager.GetEnemyDeathFrameCount(archetype), Is.EqualTo(expected));
        }

        [TestCase(EnemyArchetype.Grunt, 0, 0.4167f)]
        [TestCase(EnemyArchetype.Runner, 0, 0.55f)]
        [TestCase(EnemyArchetype.Brute, 1, 0.63f)]
        [TestCase(EnemyArchetype.Boss, 2, 0.75f)]
        public void NominalDuration_MatchesSpeciesAndTier(
            EnemyArchetype archetype,
            int variant,
            float expected)
        {
            Assert.That(
                ObjectPoolManager.GetEnemyDeathNominalDuration(archetype, variant),
                Is.EqualTo(expected).Within(0.01f));
        }

        [Test]
        public void PigeonAtTwoSpeed_HitsTextReadabilityFloor()
        {
            var duration = ObjectPoolManager.GetEnemyDeathEffectiveDuration(
                EnemyArchetype.Grunt,
                0,
                2,
                false);

            Assert.That(duration, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(duration / 2f, Is.GreaterThanOrEqualTo(ObjectPoolManager.MIN_READABLE_TEXT));
        }

        [Test]
        public void ReducedMotion_ShowsLastFrameAndFadeOnly()
        {
            WithPool((pool, root) =>
            {
                PlayDeath(pool, EnemyArchetype.Boss, 2);
                var item = GetDeathItem(pool, 0);
                var last = item.Frames[item.Frames.Length - 1];

                Assert.That(item.AnimationDuration, Is.Zero);
                Assert.That(item.FadeDuration, Is.EqualTo(ObjectPoolManager.MIN_READABLE_TEXT).Within(0.001f));
                Assert.That(item.Image.sprite, Is.SameAs(last));
                Assert.That(item.HitFlashDuration, Is.Zero);
                Assert.That(item.HitSilhouette.IsApplied, Is.False);

                Invoke(pool, "UpdateEnemyDeathVfx", item.FadeDuration * 0.5f);
                Assert.That(item.Image.sprite, Is.SameAs(last));
                Assert.That(item.Image.color.a, Is.EqualTo(0.5f).Within(0.02f));
            }, true);
        }

        [TestCase(EnemyArchetype.Grunt, "pigeon")]
        [TestCase(EnemyArchetype.Runner, "squirrel")]
        [TestCase(EnemyArchetype.Brute, "raccoon")]
        [TestCase(EnemyArchetype.Boss, "coyote")]
        public void Sprites_LoadEveryAuthoredFrame(EnemyArchetype archetype, string species)
        {
            var count = ObjectPoolManager.GetEnemyDeathFrameCount(archetype);
            for (var i = 0; i < count; i++)
            {
                var path = "EnemyDeath/" + species + "/enemy_" + species + "_death_f" + (i + 1).ToString("00");
                Assert.That(Resources.Load<Sprite>(path), Is.Not.Null, species + " frame " + (i + 1));
            }
        }

        [Test]
        public void DeathView_IsSeparateNonInteractiveAndBelowLivingEnemy()
        {
            WithPool((pool, root) =>
            {
                var living = pool.GetEnemyView(root, "LivingEnemy");
                Assert.That(living, Is.Not.Null);

                PlayDeath(pool, EnemyArchetype.Grunt);
                Invoke(pool, "SortEnemyDeathViewsBelowLivingEnemies");

                var item = GetDeathItem(pool, 0);
                Assert.That(item.View.GetComponent<PooledView>(), Is.Null);
                Assert.That(item.Image.raycastTarget, Is.False);
                Assert.That(item.View.transform.GetSiblingIndex(), Is.LessThan(living.transform.GetSiblingIndex()));
            });
        }

        [Test]
        public void DeathAnimation_PlaysOnceThenFadesOnLastFrame()
        {
            WithPool((pool, root) =>
            {
                PlayDeath(pool, EnemyArchetype.Grunt);
                var item = GetDeathItem(pool, 0);
                var first = item.Frames[0];
                var last = item.Frames[item.Frames.Length - 1];
                Assert.That(item.Image.sprite, Is.SameAs(first));
                Assert.That(item.Image.color.a, Is.EqualTo(1f).Within(0.001f));

                Invoke(pool, "UpdateEnemyDeathVfx", item.AnimationDuration + item.FadeDuration * 0.5f);
                Assert.That(item.Image.sprite, Is.SameAs(last));
                Assert.That(item.Image.color.a, Is.EqualTo(0.5f).Within(0.02f));

                Invoke(pool, "UpdateEnemyDeathVfx", item.FadeDuration * 0.6f);
                Assert.That(GetDeathItems(pool).Count, Is.EqualTo(0));
            });
        }

        [Test]
        public void DeathViewCap_DropsTheOldestVisualOnly()
        {
            WithPool((pool, root) =>
            {
                PlayDeath(pool, EnemyArchetype.Grunt);
                var oldest = GetDeathItem(pool, 0);
                for (var i = 1; i <= ObjectPoolManager.DEATH_MAX_ACTIVE; i++)
                {
                    PlayDeath(pool, EnemyArchetype.Grunt);
                }

                var active = GetDeathItems(pool);
                Assert.That(active.Count, Is.EqualTo(ObjectPoolManager.DEATH_MAX_ACTIVE));
                Assert.That(active.Contains(oldest), Is.False);
            });
        }

        [Test]
        public void KillCue_KeepsUnitMagnitudeAndRoutesArchetypeViaEnemyKilled()
        {
            var owner = new GameObject("EnemyDeathKillCueTest");
            GameCueSignal captured = default;
            EnemyRuntime killedEnemy = null;
            var cueCount = 0;
            var killCount = 0;
            GameCueHandler cueHandler = delegate(in GameCueSignal signal)
            {
                if (signal.Kind != CueKind.EnemyKill) return;
                captured = signal;
                cueCount++;
            };
            System.Action<EnemyRuntime> killHandler = enemy =>
            {
                killedEnemy = enemy;
                killCount++;
            };
            GameCueBus.OnGameCue += cueHandler;
            WaveSystem.EnemyKilled += killHandler;
            try
            {
                var wave = owner.AddComponent<WaveSystem>();
                var enemy = NewEnemy(EnemyArchetype.Boss, 1f, 9);
                GetEnemies(wave).Add(enemy);

                Assert.That(wave.DamageEnemy(enemy, 1f), Is.True);
                Assert.That(wave.DamageEnemy(enemy, 1f), Is.False);
                Assert.That(killCount, Is.EqualTo(1));
                Assert.That(cueCount, Is.EqualTo(1));
                Assert.That(captured.Magnitude, Is.EqualTo(1f));
                Assert.That(captured.Variant, Is.EqualTo(2));
                Assert.That(killedEnemy, Is.SameAs(enemy));

                WithPool((pool, root) =>
                {
                    Invoke(pool, "HandleEnemyKilledForVfx", killedEnemy);
                    var item = GetDeathItem(pool, 0);
                    Assert.That(item.Frames.Length, Is.EqualTo(6));
                    Assert.That(
                        item.AnimationDuration + item.FadeDuration,
                        Is.EqualTo(0.75f).Within(0.01f));
                });
            }
            finally
            {
                GameCueBus.OnGameCue -= cueHandler;
                WaveSystem.EnemyKilled -= killHandler;
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void DeathPlayback_DoesNotSettleKillRewardsTwice()
        {
            WithPool((pool, root) =>
            {
                var waveOwner = new GameObject("EnemyDeathBalanceTest");
                var gold = 100;
                var kills = 0;
                var bells = 0;
                System.Action<EnemyRuntime> settle = enemy =>
                {
                    gold += checked((int)enemy.Definition.GoldReward);
                    kills++;
                    bells++;
                };
                WaveSystem.EnemyKilled += settle;
                try
                {
                    var wave = waveOwner.AddComponent<WaveSystem>();
                    var enemy = NewEnemy(EnemyArchetype.Grunt, 1f, 7);
                    GetEnemies(wave).Add(enemy);
                    wave.DamageEnemy(enemy, 1f);

                    PlayDeath(pool, EnemyArchetype.Grunt);
                    for (var i = 0; i < 20; i++)
                    {
                        Invoke(pool, "UpdateEnemyDeathVfx", 0.05f);
                    }

                    Assert.That(gold, Is.EqualTo(107));
                    Assert.That(kills, Is.EqualTo(1));
                    Assert.That(bells, Is.EqualTo(1));
                }
                finally
                {
                    WaveSystem.EnemyKilled -= settle;
                    Object.DestroyImmediate(waveOwner);
                }
            });
        }

        [Test]
        public void LeakCue_DoesNotCreateDeathView()
        {
            WithPool((pool, root) =>
            {
                var signal = new GameCueSignal(CueKind.LeakDamage, Vector2.zero, 0.1f, 2);
                Invoke(pool, "HandleCombatVfxCue", signal);
                Assert.That(GetDeathItems(pool).Count, Is.EqualTo(0));
            });
        }

        [Test]
        public void LethalHitFlash_IsInheritedThenReturnsToWhite()
        {
            WithPool((pool, root) =>
            {
                PlayDeath(pool, EnemyArchetype.Grunt);
                var item = GetDeathItem(pool, 0);
                Assert.That(item.HitSilhouette.IsApplied, Is.True);
                Assert.That(item.Image.material.shader.name, Is.EqualTo("ChaosDice/UI/EnemyHitSilhouette"));

                Invoke(pool, "UpdateEnemyDeathVfx", item.HitFlashDuration);
                Assert.That(item.HitSilhouette.IsApplied, Is.False);
                Assert.That(item.Image.color.r, Is.EqualTo(1f).Within(0.001f));
                Assert.That(item.Image.color.g, Is.EqualTo(1f).Within(0.001f));
                Assert.That(item.Image.color.b, Is.EqualTo(1f).Within(0.001f));
                Assert.That(item.Image.color.a, Is.GreaterThan(0f));
            });
        }

        private static EnemyRuntime NewEnemy(EnemyArchetype archetype, float hp, int reward)
        {
            return new EnemyRuntime
            {
                Id = 1,
                Definition = new EnemyDefinition
                {
                    Archetype = archetype,
                    MaxHp = hp,
                    GoldReward = reward
                },
                Hp = hp,
                Position = Vector2.zero
            };
        }

        private static IList GetEnemies(WaveSystem wave)
        {
            return (IList)typeof(WaveSystem).GetField("enemies", PrivateInstance).GetValue(wave);
        }

        private static void PlayDeath(
            ObjectPoolManager pool,
            EnemyArchetype archetype,
            int variant = 0)
        {
            Invoke(pool, "PlayEnemyDeath", Vector2.zero, archetype, variant);
        }

        private static IList GetDeathItems(ObjectPoolManager pool)
        {
            return (IList)typeof(ObjectPoolManager)
                .GetField("activeEnemyDeathVfx", PrivateInstance)
                .GetValue(pool);
        }

        private static EnemyDeathVfxItem GetDeathItem(ObjectPoolManager pool, int index)
        {
            return (EnemyDeathVfxItem)GetDeathItems(pool)[index];
        }

        private static object Invoke(ObjectPoolManager pool, string methodName, params object[] args)
        {
            var method = typeof(ObjectPoolManager).GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            return method.Invoke(pool, args);
        }

        private static void WithPool(
            System.Action<ObjectPoolManager, RectTransform> assertion,
            bool reducedMotion = false)
        {
            var originalReducedMotion = SaveManager.LoadReducedMotion();
            var owner = new GameObject("EnemyDeathPoolTest");
            var rootObject = new GameObject("EntityLayer", typeof(RectTransform));
            var root = rootObject.GetComponent<RectTransform>();
            try
            {
                SaveManager.SaveReducedMotion(reducedMotion);
                var pool = owner.AddComponent<ObjectPoolManager>();
                pool.SetUiRootForTest(root);
                assertion(pool, root);
            }
            finally
            {
                SaveManager.SaveReducedMotion(originalReducedMotion);
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(rootObject);
            }
        }
    }
}
