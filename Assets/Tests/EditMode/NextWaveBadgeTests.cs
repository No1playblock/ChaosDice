using System.Reflection;
using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class NextWaveBadgeTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        [TestCase(5, "Spike", "\u25B2")]
        [TestCase(10, "Boss", "\u2605")]
        [TestCase(4, "None", "")]
        [TestCase(20, "Boss", "\u2605")]
        public void BadgeClassification_AndLegacySymbolContract_AreStable(
            int waveNumber,
            string expectedKind,
            string expectedSymbol)
        {
            var getBadge = typeof(ChaosDiceRuntimeUI).GetMethod("GetNextWaveBadge", PrivateStatic);
            var getSymbol = typeof(ChaosDiceRuntimeUI).GetMethod("GetNextWaveBadgeSymbol", PrivateStatic);
            Assert.That(getBadge, Is.Not.Null);
            Assert.That(getSymbol, Is.Not.Null);

            var badge = getBadge.Invoke(null, new object[] { new System.Numerics.BigInteger(waveNumber) });
            Assert.That(badge.ToString(), Is.EqualTo(expectedKind));
            Assert.That(getSymbol.Invoke(null, new[] { badge }), Is.EqualTo(expectedSymbol));
        }
    }
}
