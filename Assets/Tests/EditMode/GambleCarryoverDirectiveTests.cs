using ChaosDice;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests.EditMode
{
    public sealed class GambleCarryoverDirectiveTests
    {
        [Test]
        public void A_UnusedWaveGrant_ClampsTwoPlusTwoToThree()
        {
            WithGamble(gamble =>
            {
                gamble.ResetRun();
                gamble.GrantWaveGambles();
                Assert.That(gamble.GamblesAvailable, Is.EqualTo(3));
            });
        }

        [Test]
        public void B_OneUseThenGrant_ReachesThree()
        {
            WithGamble(gamble =>
            {
                gamble.ResetRun();
                Assert.That(gamble.TryConsumeGambleCharge(), Is.True);
                gamble.GrantWaveGambles();
                Assert.That(gamble.GamblesAvailable, Is.EqualTo(3));
            });
        }

        [Test]
        public void C_FullBankGrant_RemainsThree()
        {
            WithGamble(gamble =>
            {
                gamble.ResetRun();
                gamble.GrantWaveGambles();
                gamble.GrantWaveGambles();
                Assert.That(gamble.GamblesAvailable, Is.EqualTo(3));
                Assert.That(gamble.IsGambleBankFull, Is.True);
            });
        }

        [Test]
        public void D_FullBank_AllowsExactlyThreeConsumptions()
        {
            WithGamble(gamble =>
            {
                gamble.ResetRun();
                gamble.GrantWaveGambles();

                Assert.That(gamble.TryConsumeGambleCharge(), Is.True);
                gamble.CancelOpenGambleEntry();
                Assert.That(gamble.TryConsumeGambleCharge(), Is.True);
                gamble.CancelOpenGambleEntry();
                Assert.That(gamble.TryConsumeGambleCharge(), Is.True);
                gamble.CancelOpenGambleEntry();

                Assert.That(gamble.HasGambleChargeLeft, Is.False);
                Assert.That(gamble.TryConsumeGambleCharge(), Is.False);
                Assert.That(gamble.GamblesAvailable, Is.Zero);
            });
        }

        [Test]
        public void E_ResetRun_SeedsExactlyTwoCharges()
        {
            WithGamble(gamble =>
            {
                gamble.ResetRun();
                Assert.That(gamble.GamblesAvailable, Is.EqualTo(2));
                Assert.That(gamble.GambleBankMaxValue, Is.EqualTo(3));
            });
        }

        [Test]
        public void F_UnusedWaveGrant_DoesNotResetBackToTwo()
        {
            WithGamble(gamble =>
            {
                gamble.ResetRun();
                gamble.GrantWaveGambles();
                Assert.That(gamble.GamblesAvailable, Is.Not.EqualTo(2));
                Assert.That(gamble.GamblesAvailable, Is.EqualTo(3));
            });
        }

        [Test]
        public void G_AtomicConsume_DecrementsExactlyOnce()
        {
            WithGamble(gamble =>
            {
                gamble.ResetRun();
                var before = gamble.GamblesAvailable;
                Assert.That(gamble.TryConsumeGambleCharge(), Is.True);
                Assert.That(gamble.GamblesAvailable, Is.EqualTo(before - 1));
            });
        }

        [Test]
        public void H_ReserveThenCommit_DecrementsExactlyOnce()
        {
            WithGamble(gamble =>
            {
                gamble.ResetRun();
                var before = gamble.GamblesAvailable;
                Assert.That(gamble.TryOpenGambleEntry(), Is.True);
                Assert.That(gamble.GamblesAvailable, Is.EqualTo(before));
                Assert.That(gamble.TryCommitOpenGambleEntry(), Is.True);
                Assert.That(gamble.GamblesAvailable, Is.EqualTo(before - 1));
                Assert.That(gamble.TryCommitOpenGambleEntry(), Is.False);
                Assert.That(gamble.GamblesAvailable, Is.EqualTo(before - 1));
            });
        }

        [TestCase(1, 30)]
        [TestCase(20, 87)]
        public void ClearReward_UsesRaisedBaseAndUnchangedGrowth(int wave, int expected)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var defaults = typeof(ChaosDiceDefaults);
            var baseReward = (int)defaults.GetField("BaseClearReward", flags).GetRawConstantValue();
            var growth = (int)defaults.GetField("ClearRewardGrowth", flags).GetRawConstantValue();

            Assert.That(baseReward + growth * (wave - 1), Is.EqualTo(expected));
        }

        private static void WithGamble(System.Action<YahtzeeGambleSystem> assertion)
        {
            var host = new GameObject("GambleCarryoverDirectiveTest");
            try
            {
                assertion(host.AddComponent<YahtzeeGambleSystem>());
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
