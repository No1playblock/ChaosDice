using System;
using System.Reflection;
using ChaosDice;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class EnemyStatusChannelDirectiveTests
    {
        [Test]
        public void Slow_IsHeldAndExpiresAfterTwoTicks()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Slow, 0.4f, 2f, StatusCategory.Branch, 10);
                Assert.That(status.GetSpeedMultiplier(1), Is.EqualTo(0.6f).Within(1e-5f));

                status.Tick(1f);
                Assert.That(status.GetSpeedMultiplier(1), Is.EqualTo(0.6f).Within(1e-5f));
                status.Tick(1f);
                Assert.That(status.GetSpeedMultiplier(1), Is.EqualTo(1f));
            });
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void NonPositiveDuration_DoesNotCreateEntry(float duration)
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Slow, 0.4f, duration, StatusCategory.Branch, 10);
                Assert.That(status.GetActiveKinds(1), Is.EqualTo(StatusKind.None));
            });
        }

        [Test]
        public void SameKeyRefresh_UpdatesMagnitudeAndRestartsDurationWithoutDuplicate()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Slow, 0.4f, 1f, StatusCategory.Branch, 10);
                status.Tick(0.75f);
                status.ApplyStatus(1, StatusKind.Slow, 0.5f, 1f, StatusCategory.Branch, 10);

                status.Tick(0.5f);
                Assert.That(status.GetSpeedMultiplier(1), Is.EqualTo(0.5f).Within(1e-5f));
                status.Tick(0.51f);
                Assert.That(status.GetSpeedMultiplier(1), Is.EqualTo(1f));
            });
        }

        [Test]
        public void PurgeEnemyAndPurgeAll_ClearOnlyTheirIntendedScope()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Slow, 0.4f, 2f, StatusCategory.Branch, 10);
                status.ApplyStatus(2, StatusKind.Dot, 5f, 2f, StatusCategory.Branch, 20);

                status.PurgeEnemy(1);
                Assert.That(status.GetActiveKinds(1), Is.EqualTo(StatusKind.None));
                Assert.That(status.GetActiveKinds(2), Is.EqualTo(StatusKind.Dot));

                status.PurgeAll();
                Assert.That(status.GetActiveKinds(2), Is.EqualTo(StatusKind.None));
            });
        }

        [Test]
        public void SameCategorySlows_UseMaximumRatherThanMultiplication()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Slow, 0.4f, 2f, StatusCategory.Branch, 10);
                status.ApplyStatus(1, StatusKind.Slow, 0.3f, 2f, StatusCategory.Branch, 20);
                Assert.That(status.GetSpeedMultiplier(1), Is.EqualTo(0.6f).Within(1e-5f));
            });
        }

        [Test]
        public void BranchAndAugmentSlows_MultiplyAcrossCategories()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Slow, 0.409f, 2f, StatusCategory.Branch, 10);
                status.ApplyStatus(1, StatusKind.Slow, 0.30f, 2f, StatusCategory.Augment, 20);
                Assert.That(status.GetSpeedMultiplier(1), Is.EqualTo(0.4137f).Within(1e-4f));
            });
        }

        [Test]
        public void SlowMagnitude_ClampsToPointNinetyNine()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Slow, 1.5f, 2f, StatusCategory.Branch, 10);
                Assert.That(status.GetSpeedMultiplier(1), Is.EqualTo(0.01f).Within(1e-5f));
            });
        }

        [Test]
        public void BlackCatSingleSlow_ProducesDocumentedMultiplier()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Slow, 0.409f, 2f, StatusCategory.Branch, 10);
                Assert.That(status.GetSpeedMultiplier(1), Is.EqualTo(0.591f).Within(1e-4f));
            });
        }

        [Test]
        public void StopOverridesSlow_ThenSlowReturnsAfterStopExpires()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Slow, 0.4f, 3f, StatusCategory.Branch, 10);
                status.ApplyStatus(1, StatusKind.Stop, 999f, 1f, StatusCategory.Branch, 20);
                Assert.That(status.GetSpeedMultiplier(1), Is.Zero);

                status.Tick(1f);
                Assert.That(status.GetSpeedMultiplier(1), Is.EqualTo(0.6f).Within(1e-5f));
            });
        }

        [Test]
        public void StopRefresh_RestartsDuration()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Stop, 0f, 1f, StatusCategory.Branch, 10);
                status.Tick(0.75f);
                status.ApplyStatus(1, StatusKind.Stop, 0f, 1f, StatusCategory.Branch, 10);
                status.Tick(0.5f);
                Assert.That(status.GetSpeedMultiplier(1), Is.Zero);
                status.Tick(0.51f);
                Assert.That(status.GetSpeedMultiplier(1), Is.EqualTo(1f));
            });
        }

        [Test]
        public void Displace_SumsAndRemainsOrthogonalToStop()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Stop, 0f, 2f, StatusCategory.Branch, 1);
                status.ApplyStatus(1, StatusKind.Displace, 0.5f, 2f, StatusCategory.Branch, 2);
                status.ApplyStatus(1, StatusKind.Displace, -0.2f, 2f, StatusCategory.Augment, 3);

                Assert.That(status.GetSpeedMultiplier(1), Is.Zero);
                Assert.That(status.GetDisplacement(1), Is.EqualTo(0.3f).Within(1e-5f));
            });
        }

        [Test]
        public void DisplaceOnly_DoesNotChangeSpeedMultiplier()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Displace, 0.5f, 2f, StatusCategory.Branch, 2);
                Assert.That(status.GetSpeedMultiplier(1), Is.EqualTo(1f));
            });
        }

        [Test]
        public void Dot_UsesStrongestSourceAndDoesNotAffectMovement()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Dot, 5f, 2f, StatusCategory.Branch, 10);
                status.ApplyStatus(1, StatusKind.Dot, 8f, 2f, StatusCategory.Branch, 20);
                status.ApplyStatus(1, StatusKind.Slow, 0.4f, 2f, StatusCategory.Branch, 30);

                Assert.That(status.GetDotDamagePerSecond(1), Is.EqualTo(8f));
                Assert.That(status.GetSpeedMultiplier(1), Is.EqualTo(0.6f).Within(1e-5f));
            });
        }

        [Test]
        public void SameSourceDotRefresh_ReplacesDamageRatherThanAccumulating()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Dot, 5f, 1f, StatusCategory.Branch, 10);
                status.ApplyStatus(1, StatusKind.Dot, 7f, 2f, StatusCategory.Branch, 10);
                Assert.That(status.GetDotDamagePerSecond(1), Is.EqualTo(7f));
                status.Tick(1.5f);
                Assert.That(status.GetDotDamagePerSecond(1), Is.EqualTo(7f));
            });
        }

        [Test]
        public void ActiveKinds_ReturnsBitmaskOrNone()
        {
            WithStatus(status =>
            {
                Assert.That(status.GetActiveKinds(1), Is.EqualTo(StatusKind.None));
                status.ApplyStatus(1, StatusKind.Slow, 0.4f, 2f, StatusCategory.Branch, 10);
                status.ApplyStatus(1, StatusKind.Dot, 5f, 2f, StatusCategory.Branch, 20);
                Assert.That(status.GetActiveKinds(1), Is.EqualTo(StatusKind.Slow | StatusKind.Dot));
            });
        }

        [Test]
        public void SpeedEpsilon_CutsOffCrossCategoryFloatingPointRemainder()
        {
            WithStatus(status =>
            {
                status.ApplyStatus(1, StatusKind.Slow, 0.99f, 2f, StatusCategory.Branch, 10);
                status.ApplyStatus(1, StatusKind.Slow, 0.99f, 2f, StatusCategory.Augment, 20);
                Assert.That(status.GetSpeedMultiplier(1), Is.Zero);
            });
        }

        [Test]
        public void Events_FireForNewEntryAndLastKindExpirationOnly()
        {
            WithStatus(status =>
            {
                var applied = 0;
                var expired = 0;
                Action<int, StatusKind, StatusCategory> onApplied = (_, _, _) => applied++;
                Action<int, StatusKind> onExpired = (_, _) => expired++;
                EnemyStatusSystem.OnStatusApplied += onApplied;
                EnemyStatusSystem.OnStatusExpired += onExpired;
                try
                {
                    status.ApplyStatus(1, StatusKind.Slow, 0.4f, 1f, StatusCategory.Branch, 10);
                    status.ApplyStatus(1, StatusKind.Slow, 0.5f, 2f, StatusCategory.Branch, 20);
                    status.ApplyStatus(1, StatusKind.Slow, 0.3f, 1f, StatusCategory.Branch, 10);
                    Assert.That(applied, Is.EqualTo(2));

                    status.Tick(1.1f);
                    Assert.That(expired, Is.Zero);
                    status.Tick(1f);
                    Assert.That(expired, Is.EqualTo(1));
                }
                finally
                {
                    EnemyStatusSystem.OnStatusApplied -= onApplied;
                    EnemyStatusSystem.OnStatusExpired -= onExpired;
                }
            });
        }

        [Test]
        public void NoStatus_HasNeutralQueriesAndOriginalMovementFactor()
        {
            WithStatus(status =>
            {
                const float moveSpeedActual = 2.25f;
                const float deltaTime = 0.2f;
                var originalDelta = moveSpeedActual * deltaTime;
                var statusDelta = moveSpeedActual * status.GetSpeedMultiplier(99) * deltaTime;

                Assert.That(status.GetSpeedMultiplier(99), Is.EqualTo(1f));
                Assert.That(status.GetDisplacement(99), Is.Zero);
                Assert.That(status.GetDotDamagePerSecond(99), Is.Zero);
                Assert.That(statusDelta, Is.EqualTo(originalDelta));
            });
        }

        [Test]
        public void WaveUpdate_WithNullStatus_IsInertAndDoesNotThrow()
        {
            var host = new GameObject("WaveStatusNullTest");
            try
            {
                var wave = host.AddComponent<WaveSystem>();
                typeof(WaveSystem).GetField("status", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(wave, null);
                Assert.DoesNotThrow(() =>
                    typeof(WaveSystem).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(wave, null));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        private static void WithStatus(Action<EnemyStatusSystem> assertion)
        {
            var host = new GameObject("EnemyStatusChannelDirectiveTest");
            try
            {
                assertion(host.AddComponent<EnemyStatusSystem>());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
    }
}
