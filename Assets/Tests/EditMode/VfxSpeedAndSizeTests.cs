using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class VfxSpeedAndSizeTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void ReadableDuration_FlashFloorScalesAtOneAndTwoTimes()
        {
            Assert.That(ObjectPoolManager.ReadableDuration(0.08f, 0.15f, 1), Is.EqualTo(0.15f).Within(Tolerance));
            Assert.That(ObjectPoolManager.ReadableDuration(0.08f, 0.15f, 2), Is.EqualTo(0.30f).Within(Tolerance));
        }

        [Test]
        public void ReadableDuration_TextNominalWinsAtOneAndTwoTimes()
        {
            Assert.That(ObjectPoolManager.ReadableDuration(0.80f, 0.25f, 1), Is.EqualTo(0.80f).Within(Tolerance));
            Assert.That(ObjectPoolManager.ReadableDuration(0.80f, 0.25f, 2), Is.EqualTo(0.80f).Within(Tolerance));
        }

        [Test]
        public void ReadableDuration_ZeroSpeedUsesOneTimesFloor()
        {
            Assert.That(ObjectPoolManager.ReadableDuration(0.12f, 0.15f, 0), Is.EqualTo(0.15f).Within(Tolerance));
        }

        [Test]
        public void BulletFlightTime_IsShorterThanPebbleFlightTime()
        {
            Assert.That(ObjectPoolManager.BULLET_FLIGHT_TIME, Is.LessThan(ObjectPoolManager.PROJECTILE_FLIGHT_TIME));
        }

        [Test]
        public void PebbleSize_IsSmallerThanBulletSize()
        {
            Assert.That(ObjectPoolManager.PROJECTILE_SIZE_PEBBLE, Is.LessThan(ObjectPoolManager.PROJECTILE_SIZE_BULLET));
        }

        [Test]
        public void ReadableFlashFloor_IsShorterThanTextFloor()
        {
            Assert.That(ObjectPoolManager.MIN_READABLE_FLASH, Is.LessThan(ObjectPoolManager.MIN_READABLE_TEXT));
        }

        [Test]
        public void WaveHitFlash_StoresTheAppliedReadableDuration()
        {
            var owner = new GameObject("VfxSpeedHitFlashTest");
            try
            {
                var wave = owner.AddComponent<WaveSystem>();
                wave.SetGameSpeedProviderForTest(() => 2);

                var enemiesField = typeof(WaveSystem).GetField("enemies", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(enemiesField, Is.Not.Null);
                var enemies = (IList)enemiesField.GetValue(wave);
                var enemy = new EnemyRuntime
                {
                    Id = 1,
                    Definition = new EnemyDefinition
                    {
                        Archetype = EnemyArchetype.Grunt,
                        Color = Color.white,
                        MaxHp = 10f,
                        MoveSpeed = 1f
                    },
                    Hp = 10f
                };
                enemies.Add(enemy);

                Assert.That(wave.DamageEnemy(enemy, 1f), Is.True);
                Assert.That(enemy.HitFlashRemaining, Is.EqualTo(0.30f).Within(Tolerance));
                Assert.That(enemy.HitFlashDuration, Is.EqualTo(enemy.HitFlashRemaining).Within(Tolerance));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void Source_UsesNamedSizeKnobsAndLeavesProjectileFlightUnfloored()
        {
            var path = Path.Combine(Directory.GetCurrentDirectory(),
                "Assets/Scripts/ChaosDice/Core/ObjectPoolManager.cs");
            var source = File.ReadAllText(path);

            StringAssert.DoesNotContain("isSniper ? 0.38f : 0.20f", source);
            StringAssert.DoesNotContain("startSize = 0.42f", source);
            StringAssert.DoesNotContain("TowerImpactVfxKind.Splash ? 0.72f : 0.48f", source);
            StringAssert.Contains("isSniper ? PROJECTILE_SIZE_BULLET : PROJECTILE_SIZE_PEBBLE", source);
            StringAssert.Contains("startSize = MUZZLE_FLASH_SIZE", source);
            StringAssert.Contains("TowerImpactVfxKind.Splash ? IMPACT_SIZE_SPLASH : IMPACT_SIZE", source);
            StringAssert.Contains("var duration = pending.Duration > 0f ? pending.Duration : PROJECTILE_FLIGHT_TIME", source);
            StringAssert.Contains("startLifetime = duration", source);
            StringAssert.DoesNotContain("ReadableDuration(PROJECTILE_FLIGHT_TIME", source);
        }
    }
}
