using ChaosDice.UI;
using NUnit.Framework;
using System.Numerics;

namespace ChaosDice.Tests
{
    public sealed class HudAmountTextTests
    {
        [TestCase("0", "0")]
        [TestCase("150", "150")]
        [TestCase("9999", "9,999")]
        [TestCase("10000", "1e4")]
        [TestCase("2147483647", "2.14e9")]
        [TestCase("9223372036854775807", "9.22e18")]
        public void FullLedgerRangeHasBoundedDisplayWithoutFloatRounding(string value, string expected)
            => Assert.That(HudAmountText.Format(BigInteger.Parse(value)), Is.EqualTo(expected));
    }
}
