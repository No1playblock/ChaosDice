using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class PayoutRowAndBranchDescTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

        [Test]
        public void PayoutRow_ShowsStakeMultiplierAndPayoutAsFormula()
        {
            var method = typeof(DiceGambleScreen).GetMethod("FormatPayoutRow", PrivateStatic);

            Assert.That(method, Is.Not.Null);
            Assert.That(method.Invoke(null, new object[] { 50, 4f, 200 }),
                Is.EqualTo("50 x 4 = 200"));
        }

        [Test]
        public void PayoutRow_UsesOnlyAsciiAndHangul()
        {
            var method = typeof(DiceGambleScreen).GetMethod("FormatPayoutRow", PrivateStatic);
            var formatted = (string)method.Invoke(null, new object[] { 50, 4f, 200 });

            Assert.That(formatted.All(IsAllowedUiCharacter), Is.True);
        }

        private static bool IsAllowedUiCharacter(char value)
        {
            return value <= 0x7f
                || value >= 0xac00 && value <= 0xd7a3
                || value >= 0x1100 && value <= 0x11ff
                || value >= 0x3130 && value <= 0x318f;
        }
    }
}
