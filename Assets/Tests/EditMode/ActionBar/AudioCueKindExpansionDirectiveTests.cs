using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class AudioCueKindExpansionDirectiveTests
    {
        private const string CatalogPath = "Assets/Audio/Settings/AudioCueCatalog.asset";

        [Test]
        public void CueKinds_AreAppendedWithoutRenumberingExistingKinds()
        {
            Assert.That((int)CueKind.TowerCrit, Is.EqualTo(22));
            Assert.That((int)CueKind.HandResolve, Is.EqualTo(23));
            Assert.That((int)CueKind.BetTick, Is.EqualTo(24));
            Assert.That((int)CueKind.BetConfirm, Is.EqualTo(25));
            Assert.That((int)CueKind.DiceReroll, Is.EqualTo(26));
            Assert.That((int)CueKind.GambleLocked, Is.EqualTo(27));
            Assert.That((int)CueKind.PayoutTick, Is.EqualTo(28));
        }

        [Test]
        public void HandResolve_HasExactRowsForNonYahtzeeRanksOnly()
        {
            var catalog = LoadCatalog();
            for (var variant = 0; variant <= (int)YahtzeeRank.Straight; variant++)
            {
                Assert.That(catalog.TryGet(CueKind.HandResolve, variant, out var entry), Is.True, $"variant {variant}");
                Assert.That(entry.Variant, Is.EqualTo(variant));
            }

            Assert.That(catalog.TryGet(CueKind.HandResolve, (int)YahtzeeRank.Yahtzee, out _), Is.False);
        }

        [Test]
        public void UltimateActivate_HasSixExactRowsAndKeepsWildcardFallback()
        {
            var catalog = LoadCatalog();
            for (var commanderId = 0; commanderId <= 5; commanderId++)
            {
                Assert.That(catalog.TryGet(CueKind.UltimateActivate, commanderId, out var entry), Is.True);
                Assert.That(entry.Variant, Is.EqualTo(commanderId));
            }

            Assert.That(catalog.TryGet(CueKind.UltimateActivate, 9, out var fallback), Is.True);
            Assert.That(fallback.Variant, Is.EqualTo(-1));
        }

        [Test]
        public void EnemyKill_BossAndBruteUseDifferentExactRows()
        {
            var catalog = LoadCatalog();
            Assert.That(catalog.TryGet(CueKind.EnemyKill, 1, out var brute), Is.True);
            Assert.That(catalog.TryGet(CueKind.EnemyKill, 2, out var boss), Is.True);
            Assert.That(brute.Variant, Is.EqualTo(1));
            Assert.That(boss.Variant, Is.EqualTo(2));
        }

        [TestCase(200, 0.4f)]
        [TestCase(3000, 3.5f)]
        public void PayoutTickTiming_UsesSharedConstants(int payout, float duration)
        {
            var expectedCount = Mathf.Clamp(
                Mathf.RoundToInt(payout / (float)ChaosDiceRuntimeUI.GOLD_PER_TICK),
                ChaosDiceRuntimeUI.TICK_MIN,
                ChaosDiceRuntimeUI.TICK_MAX);
            var expectedInterval = duration * 0.6f / expectedCount;

            Assert.That(ChaosDiceRuntimeUI.GetPayoutTickCount(payout), Is.EqualTo(expectedCount));
            Assert.That(ChaosDiceRuntimeUI.GetPayoutTickInterval(payout, duration), Is.EqualTo(expectedInterval).Within(0.000001f));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void NonPositivePayout_EmitsNoTicks(int payout)
        {
            Assert.That(ChaosDiceRuntimeUI.GetPayoutTickCount(payout), Is.Zero);
            Assert.That(ChaosDiceRuntimeUI.GetPayoutTickInterval(payout, 3.5f), Is.Zero);
        }

        private static AudioCueCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCueCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            return catalog;
        }
    }
}
