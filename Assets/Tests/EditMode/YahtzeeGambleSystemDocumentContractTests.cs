using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class YahtzeeGambleSystemDocumentContractTests
    {
        [Test]
        public void RankOrderMatchesAuthoritativeGdd()
        {
            Assert.That((int)YahtzeeRank.None, Is.EqualTo(0));
            Assert.That((int)YahtzeeRank.OnePair, Is.EqualTo(1));
            Assert.That((int)YahtzeeRank.TwoPair, Is.EqualTo(2));
            Assert.That((int)YahtzeeRank.Triple, Is.EqualTo(3));
            Assert.That((int)YahtzeeRank.FullHouse, Is.EqualTo(4));
            Assert.That((int)YahtzeeRank.FourOfAKind, Is.EqualTo(5));
            Assert.That((int)YahtzeeRank.Straight, Is.EqualTo(6));
            Assert.That((int)YahtzeeRank.Yahtzee, Is.EqualTo(7));
        }

        [Test]
        public void BasePayoutMultipliersMatchAuthoritativeGdd()
        {
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.None), Is.EqualTo(0f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.OnePair), Is.EqualTo(0.1f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.TwoPair), Is.EqualTo(0.2f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.Triple), Is.EqualTo(0.4f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.FullHouse), Is.EqualTo(1.1f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.FourOfAKind), Is.EqualTo(1.5f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.Straight), Is.EqualTo(2.2f));
            Assert.That(YahtzeeGambleSystem.GetMultiplier(YahtzeeRank.Yahtzee), Is.EqualTo(4f));
        }

        [Test]
        public void FourOfAKindAndStraightSettleAtDocumentedPayouts()
        {
            Assert.That(
                YahtzeeGambleSystem.EvaluateRank(new[] { 6, 6, 6, 6, 5 }),
                Is.EqualTo(YahtzeeRank.FourOfAKind));
            Assert.That(
                YahtzeeGambleSystem.EvaluateRank(new[] { 1, 2, 3, 4, 5 }),
                Is.EqualTo(YahtzeeRank.Straight));
            Assert.That(
                YahtzeeGambleSystem.CalculatePayout(100, YahtzeeRank.FourOfAKind),
                Is.EqualTo(150));
            Assert.That(
                YahtzeeGambleSystem.CalculatePayout(100, YahtzeeRank.Straight),
                Is.EqualTo(220));
        }
    }
}
