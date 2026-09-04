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
    }
}
