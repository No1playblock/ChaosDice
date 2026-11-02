using System;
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
        public void SettlementLabel_UsesInjectedKoreanNameAndEffectiveMultiplier()
        {
            var screenVfx = CreateScreenVfx(rank =>
                rank == YahtzeeRank.Straight ? "스트레이트" : rank.ToString());

            var label = screenVfx.GetSettlementLabel(YahtzeeRank.Straight, 50, 193);

            Assert.That(label, Is.EqualTo("스트레이트  x3.86"));
            StringAssert.DoesNotContain("Straight", label);
            StringAssert.DoesNotContain("x2.2", label);
        }

        [TestCase(YahtzeeRank.None, "꽝")]
        [TestCase(YahtzeeRank.Yahtzee, "야추!")]
        public void SettlementLabel_PreservesSpecialLabelsWithoutMultiplier(
            YahtzeeRank rank, string expected)
        {
            var screenVfx = CreateScreenVfx(_ =>
                throw new InvalidOperationException("Special labels must not request a display name."));

            Assert.That(screenVfx.GetSettlementLabel(rank, 50, 193), Is.EqualTo(expected));
        }

        [Test]
        public void SettlementLabel_FallsBackToRecordedEnglishNameWhenProviderIsNull()
        {
            var screenVfx = CreateScreenVfx(null);

            Assert.That(
                screenVfx.GetSettlementLabel(YahtzeeRank.Straight, 50, 193),
                Is.EqualTo("Straight  x3.86"));
        }

        [Test]
        public void SettlementNumbers_CrossCheckFromTheSameStakeAndPayout()
        {
            const int stake = 50;
            const int payout = 193;
            var multiplier = CombatScreenVfx.GetEffectiveMultiplier(stake, payout);
            var net = CombatScreenVfx.GetSettlementDisplayAmount(stake, payout, 1f, true);

            Assert.That(payout / (float)stake, Is.EqualTo(multiplier).Within(Tolerance));
            Assert.That((System.Numerics.BigInteger)(payout - stake), Is.EqualTo(net));
            Assert.That(CombatScreenVfx.GetSettlementDetailText(stake, payout),
                Is.EqualTo("정산 193 - 베팅 50"));
        }

        private static CombatScreenVfx CreateScreenVfx(
            Func<YahtzeeRank, string> displayName)
        {
            return new CombatScreenVfx(
                () => null,
                () => null,
                () => null,
                () => null,
                () => null,
                null,
                null,
                displayName);
        }
    }
}
