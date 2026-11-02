
using System.IO;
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

            Assert.That(displayed, Is.EqualTo(new System.Numerics.BigInteger(14)));
            Assert.That(ChaosDiceUGUIHelpers.FormatSigned(displayed), Is.EqualTo("+14"));
            Assert.That(CombatScreenVfx.GetSettlementDetailText(12, 26),
                Is.EqualTo("정산 26 - 베팅 12"));
        }

        [Test]
        public void SettlementText_LossUsesSignedNet()
        {
            var displayed = CombatScreenVfx.GetSettlementDisplayAmount(50, 0, 1f, true);

            Assert.That(displayed, Is.EqualTo(new System.Numerics.BigInteger(-50)));
            Assert.That(ChaosDiceUGUIHelpers.FormatSigned(displayed), Is.EqualTo("-50"));
            Assert.That(CombatScreenVfx.GetSettlementDetailText(50, 0),
                Is.EqualTo("정산 0 - 베팅 50"));
        }

        [Test]
        public void SettlementCountUp_NegativeNetMovesFromZeroDownward()
        {
            Assert.That(CombatScreenVfx.GetSettlementDisplayAmount(50, 0, 0f, true), Is.EqualTo((System.Numerics.BigInteger)(0)));
            Assert.That(CombatScreenVfx.GetSettlementDisplayAmount(50, 0, 0.5f, true),
                Is.LessThan((System.Numerics.BigInteger)(0)).And.GreaterThan(new System.Numerics.BigInteger(-50)));
            Assert.That(CombatScreenVfx.GetSettlementDisplayAmount(50, 0, 1f, true), Is.EqualTo((System.Numerics.BigInteger)(-50)));
        }

        [Test]
        public void SettlementWithoutCountUp_ShowsFinalNetImmediately()
        {
            Assert.That(CombatScreenVfx.GetSettlementDisplayAmount(12, 26, 0f, false), Is.EqualTo((System.Numerics.BigInteger)(14)));
            Assert.That(CombatScreenVfx.GetSettlementDisplayAmount(50, 0, 0f, false), Is.EqualTo((System.Numerics.BigInteger)(-50)));
        }

[Test]
        public void GoldBefore_UsesEventTimeBalancePlusStake()
        {
            Assert.That(CombatScreenVfx.GetSettlementGoldBefore(12, 88), Is.EqualTo(new System.Numerics.BigInteger(100)));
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

[TestCase(0f, 0)]
        [TestCase(0.01f, 1)]
        [TestCase(0.26f, 7)]
        [TestCase(0.715f, 18)]
        [TestCase(1f, ObjectPoolManager.CURRENCY_DROP_MAX_ACTIVE)]
        public void SettlementGoldCoinCount_ScalesToSharedActiveCap(float intensity, int expected)
        {
            Assert.That(ObjectPoolManager.SettlementGoldCoinCount(intensity), Is.EqualTo(expected));
        }

        [Test]
        public void SettlementGoldFlight_ReusesOnlyTheFlightLegAndNeverPaysGold()
        {
            var root = Directory.GetCurrentDirectory();
            var pool = File.ReadAllText(Path.Combine(root,
                "Assets/Scripts/ChaosDice/Core/ObjectPoolManager.cs"));
            var start = pool.IndexOf("public void PlaySettlementGoldFlight", System.StringComparison.Ordinal);
            var end = pool.IndexOf("private void FlushPendingGold", start, System.StringComparison.Ordinal);
            var method = pool.Substring(start, end - start);

            StringAssert.Contains("AddCurrencyImage(", method);
            StringAssert.DoesNotContain("twoLeg: true", method);
            StringAssert.DoesNotContain("AddGold(", method);
            StringAssert.Contains("CURRENCY_DROP_MAX_ACTIVE", pool);
        }

[TestCase(10, 40, 20, true)]
        [TestCase(50, 40, 20, false)]
        [TestCase(10, 5, 20, false)]
        [TestCase(20, 40, 20, false)]
        [TestCase(10, -5, 20, false)]
        public void DrawReadyGlow_FiresOnlyWhenSettlementCrossesAffordability(
            int goldBefore, int net, int rollCost, bool expected)
        {
            Assert.That(CombatScreenVfx.ShouldGlowDrawButton(goldBefore, net, rollCost),
                Is.EqualTo(expected));
        }

        [Test]
        public void DrawReadyGlow_UsesRequiredDuration()
        {
            Assert.That(ChaosDiceRuntimeUI.DRAW_READY_GLOW_DURATION,
                Is.EqualTo(0.6f).Within(Tolerance));
        }

[Test]
        public void UiCopy_UsesCountSuffixAndSeparateRuntimeOnlyLabels()
        {
            var root = Directory.GetCurrentDirectory();
            var runtime = File.ReadAllText(Path.Combine(root,
                "Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.cs"));
            var dice = File.ReadAllText(Path.Combine(root,
                "Assets/Scripts/ChaosDice/UI/DiceGambleScreen.cs"));
            var screen = File.ReadAllText(Path.Combine(root,
                "Assets/Scripts/ChaosDice/UI/CombatScreenVfx.cs"));

            StringAssert.Contains("$\"도박 {gamble.GamblesAvailable}회\"", runtime);
            StringAssert.DoesNotContain("$\"도박 x{gamble.GamblesAvailable}\"", runtime);
            StringAssert.Contains("private readonly TextMeshProUGUI[] overlayPayoutTexts = new TextMeshProUGUI[8]", dice);
            StringAssert.Contains("private TextMeshProUGUI overlayPayoutHeader", dice);
            StringAssert.Contains("overlayPayoutHeader.text = \"족보 / 배율 / 정산\"", dice);
            StringAssert.Contains("EnsureRuntimeBurstDetail();", screen);
            StringAssert.Contains("!Application.isPlaying || screenVfxLayerPanel == null || burstDetail != null", screen);
        }




    }
}
