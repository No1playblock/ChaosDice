using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using ChaosDice.UI;

namespace ChaosDice.Tests
{
    public sealed class UpgradeCardAugmentLinkTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

        [Test]
        public void UpgradeCopy_PutsActualValuesBeforeRatio_AndDropsLegacyLabel()
        {
            var text = FormatOption(new UpgradeOption
            {
                GainAxis = AxisKind.D,
                LossAxis = AxisKind.None,
                GainAmount = UpgradeTuning.TierScale
            });

            var beforeIndex = text.IndexOf("3", System.StringComparison.Ordinal);
            var afterIndex = text.IndexOf("5", beforeIndex + 1, System.StringComparison.Ordinal);
            var ratioIndex = text.IndexOf("+69%", System.StringComparison.Ordinal);
            Assert.That(beforeIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(afterIndex, Is.GreaterThan(beforeIndex));
            Assert.That(ratioIndex, Is.GreaterThan(afterIndex));
            StringAssert.DoesNotContain("실제 값", text);
        }

        [Test]
        public void UpgradeCopy_UsesUnicodeArrow_NotAsciiArrow()
        {
            var text = FormatOption(new UpgradeOption
            {
                GainAxis = AxisKind.D,
                LossAxis = AxisKind.None,
                GainAmount = UpgradeTuning.TierScale
            });

            StringAssert.Contains("→", text);
            StringAssert.DoesNotContain("->", text);
        }

        [Test]
        public void UpgradeCopy_UsesPaletteGainAndLossColors_WithoutWeakeningLossRow()
        {
            var pure = FormatOption(new UpgradeOption
            {
                GainAxis = AxisKind.D,
                LossAxis = AxisKind.None,
                GainAmount = UpgradeTuning.TierScale
            });
            var tradeoff = FormatOption(new UpgradeOption
            {
                GainAxis = AxisKind.D,
                LossAxis = AxisKind.R,
                GainAmount = UpgradeTuning.TradeoffGain
            });
            var positiveHex = ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.BtnPositive);
            var redHex = ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.Red);

            StringAssert.Contains("<color=#" + positiveHex + ">", pure);
            StringAssert.Contains("<color=#" + redHex + ">손실", tradeoff);
            var lossRow = tradeoff.Substring(tradeoff.IndexOf("손실", System.StringComparison.Ordinal));
            StringAssert.DoesNotContain(ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.TextDisabled), lossRow);
            StringAssert.DoesNotContain(ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.TextSecondary), lossRow);

            var source = TestSourceReader.Ui("TowerUpgradeOverlay");
            StringAssert.Contains("ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.BtnPositive)", source);
            StringAssert.Contains("ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.Red)", source);
            StringAssert.DoesNotContain("#5BA85A", source);
            StringAssert.DoesNotContain("#D82000", source);
        }

        private static string FormatOption(UpgradeOption option)
        {
            var method = typeof(TowerUpgradeScreen).GetMethod("FormatUpgradeOption", PrivateStatic);
            Assert.That(method, Is.Not.Null);
            var tower = new TowerInstance
            {
                Faction = TowerFaction.Alley,
                Upgrade = new UpgradeState()
            };
            var definition = new TowerDefinition
            {
                Faction = TowerFaction.Alley,
                Damage = 3f,
                Range = 3.42f,
                FireInterval = 1f
            };
            return (string)method.Invoke(null, new object[] { option, tower, definition });
        }
    }
}
