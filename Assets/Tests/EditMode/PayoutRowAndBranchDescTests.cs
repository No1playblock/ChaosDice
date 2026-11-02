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
            Assert.That(method.Invoke(null, new object[] { new System.Numerics.BigInteger(50), 4f, new System.Numerics.BigInteger(200) }),
                Is.EqualTo("50 x 4 = 200"));
        }

        [Test]
        public void PayoutRow_UsesOnlyAsciiAndHangul()
        {
            var method = typeof(DiceGambleScreen).GetMethod("FormatPayoutRow", PrivateStatic);
            var formatted = (string)method.Invoke(null, new object[] { new System.Numerics.BigInteger(50), 4f, new System.Numerics.BigInteger(200) });

            Assert.That(formatted.All(IsAllowedUiCharacter), Is.True);
        }

        [Test]
        public void BranchEffects_AreUnique()
        {
            var effects = GetStringArray("BranchEffects");

            Assert.That(effects.Distinct().Count(), Is.EqualTo(effects.Length));
        }

        [Test]
        public void BranchVisuals_AreUnique()
        {
            var visuals = GetStringArray("BranchVisuals");

            Assert.That(visuals.Distinct().Count(), Is.EqualTo(visuals.Length));
        }

        [Test]
        public void BranchDescriptionArrays_MatchBranchNamesAndCount()
        {
            var names = GetStringArray("BranchNames");
            var effects = GetStringArray("BranchEffects");
            var visuals = GetStringArray("BranchVisuals");

            Assert.That(names.Length, Is.EqualTo(18));
            Assert.That(effects.Length, Is.EqualTo(names.Length));
            Assert.That(visuals.Length, Is.EqualTo(names.Length));
        }

        [Test]
        public void BranchDescriptionArrays_ContainNoBlankEntries()
        {
            Assert.That(GetStringArray("BranchEffects").All(value => !string.IsNullOrWhiteSpace(value)), Is.True);
            Assert.That(GetStringArray("BranchVisuals").All(value => !string.IsNullOrWhiteSpace(value)), Is.True);
        }

        private static string[] GetStringArray(string fieldName)
        {
            var field = typeof(TowerUpgradeScreen).GetField(fieldName, PrivateStatic);

            Assert.That(field, Is.Not.Null);
            return (string[])field.GetValue(null);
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
