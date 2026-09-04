using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class GambleSettlementBurstTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void SettlementText_UsesNetProfitAndUnsignedDetail()
        {
            var displayed = CombatScreenVfx.GetSettlementDisplayAmount(12, 26, 1f, true);

            Assert.That(displayed, Is.EqualTo(14));
            Assert.That(ChaosDiceUGUIHelpers.FormatSigned(displayed), Is.EqualTo("+14"));
            Assert.That(CombatScreenVfx.GetSettlementDetailText(12, 26),
                Is.EqualTo("정산 26 · 베팅 12"));
        }

        [Test]
        public void SettlementText_LossUsesSignedNet()
        {
            var displayed = CombatScreenVfx.GetSettlementDisplayAmount(50, 0, 1f, true);

            Assert.That(displayed, Is.EqualTo(-50));
            Assert.That(ChaosDiceUGUIHelpers.FormatSigned(displayed), Is.EqualTo("-50"));
            Assert.That(CombatScreenVfx.GetSettlementDetailText(50, 0),
                Is.EqualTo("정산 0 · 베팅 50"));
        }

        [Test]
        public void SettlementCountUp_NegativeNetMovesFromZeroDownward()
        {
            Assert.That(CombatScreenVfx.GetSettlementDisplayAmount(50, 0, 0f, true), Is.EqualTo(0));
            Assert.That(CombatScreenVfx.GetSettlementDisplayAmount(50, 0, 0.5f, true),
                Is.LessThan(0).And.GreaterThan(-50));
            Assert.That(CombatScreenVfx.GetSettlementDisplayAmount(50, 0, 1f, true), Is.EqualTo(-50));
        }

        [Test]
        public void SettlementWithoutCountUp_ShowsFinalNetImmediately()
        {
            Assert.That(CombatScreenVfx.GetSettlementDisplayAmount(12, 26, 0f, false), Is.EqualTo(14));
            Assert.That(CombatScreenVfx.GetSettlementDisplayAmount(50, 0, 0f, false), Is.EqualTo(-50));
        }

[Test]
        public void GoldBefore_UsesEventTimeBalancePlusStake()
        {
            Assert.That(CombatScreenVfx.GetSettlementGoldBefore(12, 88), Is.EqualTo(100));
        }

        [TestCase(12, 38, 88, 0.26f)]
        [TestCase(50, 193, 150, 0.715f)]
        public void SettlementIntensity_UsesNetOverGoldBefore(
            int stake, int payout, int currentGold, float expected)
        {
            Assert.That(CombatScreenVfx.GetSettlementIntensity(stake, payout, currentGold),
                Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void SettlementIntensity_LossDoesNotBecomeMoreCelebratory()
        {
            Assert.That(CombatScreenVfx.GetSettlementIntensity(50, 0, 50), Is.Zero);
        }

        [Test]
        public void SettlementIntensity_ClampsAtCap()
        {
            Assert.That(CombatScreenVfx.GetSettlementIntensity(20, 420, 80),
                Is.EqualTo(CombatScreenVfx.SETTLEMENT_INTENSITY_CAP).Within(Tolerance));
        }

        [Test]
        public void SettlementParticleCount_SameRankScalesWithIntensity()
        {
            var low = CombatScreenVfx.GetSettlementParticleCount(36, 0.26f, false);
            var high = CombatScreenVfx.GetSettlementParticleCount(36, 0.715f, false);

            Assert.That(high, Is.GreaterThan(low));
        }

        [Test]
        public void SettlementParticleCount_ClampsBeforeReducedMotionMultiplier()
        {
            var normal = CombatScreenVfx.GetSettlementParticleCount(200, 1f, false);
            var reduced = CombatScreenVfx.GetSettlementParticleCount(200, 1f, true);

            Assert.That(normal, Is.EqualTo(CombatHud.YAHTZEE_MAX_PARTICLES));
            Assert.That(reduced, Is.EqualTo(50));
        }

        [Test]
        public void SettlementAmountScale_IncreasesWithPositiveIntensity()
        {
            Assert.That(CombatScreenVfx.GetSettlementAmountScale(0f), Is.EqualTo(1f).Within(Tolerance));
            Assert.That(CombatScreenVfx.GetSettlementAmountScale(0.715f),
                Is.EqualTo(1.25025f).Within(Tolerance));
        }

    }
}
