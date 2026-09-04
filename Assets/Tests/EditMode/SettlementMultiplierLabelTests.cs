using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class SettlementMultiplierLabelTests
    {
        private const float Tolerance = 0.0001f;

        [TestCase(50, 193, 3.86f)]
        [TestCase(50, 110, 2.2f)]
        [TestCase(50, 10, 0.2f)]
        [TestCase(0, 100, 0f)]
        public void EffectiveMultiplier_UsesActualReturnAmount(
            int stake, int payout, float expected)
        {
            Assert.That(CombatScreenVfx.GetEffectiveMultiplier(stake, payout),
                Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void SettlementLabel_UsesEffectiveMultiplierInsteadOfStaticTable()
        {
            Assert.That(
                CombatScreenVfx.GetSettlementLabel(YahtzeeRank.Straight, 50, 193),
                Is.EqualTo("Straight  ×3.86"));
        }

        [Test]
        public void SettlementNumbers_CrossCheckFromTheSameStakeAndPayout()
        {
            const int stake = 50;
            const int payout = 193;
            var multiplier = CombatScreenVfx.GetEffectiveMultiplier(stake, payout);
            var net = CombatScreenVfx.GetSettlementDisplayAmount(stake, payout, 1f, true);

            Assert.That(payout / (float)stake, Is.EqualTo(multiplier).Within(Tolerance));
            Assert.That(payout - stake, Is.EqualTo(net));
            Assert.That(CombatScreenVfx.GetSettlementDetailText(stake, payout),
                Is.EqualTo("정산 193 · 베팅 50"));
        }
    }
}
