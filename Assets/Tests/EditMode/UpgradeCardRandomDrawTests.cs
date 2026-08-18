using System;
using System.Linq;
using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class UpgradeCardRandomDrawTests
    {
        private const int DrawCount = 3;
        private const int DistributionTrials = 10000;

        [Test]
        public void test_draw_returns_three_distinct_cards()
        {
            var eligible = UpgradeTuning.EligibleCardIds(false);
            for (var seed = 0; seed < 1000; seed++)
            {
                var random = new Random(seed);
                var drawn = UpgradeTuning.DrawCardIds(eligible, DrawCount, random.Next);
                Assert.That(drawn.Distinct().Count(), Is.EqualTo(DrawCount), "seed=" + seed);
            }
        }

        [Test]
        public void test_draw_has_no_type_quota()
        {
            var eligible = UpgradeTuning.EligibleCardIds(false);
            var observed = new bool[DrawCount + 1];
            for (var seed = 0; seed < 1000; seed++)
            {
                var random = new Random(seed);
                var drawn = UpgradeTuning.DrawCardIds(eligible, DrawCount, random.Next);
                observed[drawn.Count(IsPure)] = true;
            }

            Assert.That(observed[0], Is.True, "순수 카드가 없는 조합이 관측되어야 한다.");
            Assert.That(observed[2], Is.True, "순수 카드가 2장인 조합이 관측되어야 한다.");
        }

        [Test]
        public void test_pure_count_distribution_matches_spec()
        {
            var percentages = MeasurePureCountPercentages(false, DistributionTrials, 31027);
            AssertDistribution(percentages, new[] { 39.3, 47.1, 12.9, 0.7 }, new[] { 1.5, 1.5, 1.5, 0.5 });
            TestContext.Out.WriteLine("16-card pure-count %: " + Format(percentages));
        }

        [Test]
        public void test_pure_count_distribution_when_range_retired()
        {
            var percentages = MeasurePureCountPercentages(true, DistributionTrials, 48109);
            AssertDistribution(percentages, new[] { 38.2, 49.1, 12.3, 0.5 }, new[] { 1.5, 1.5, 1.5, 0.5 });
            TestContext.Out.WriteLine("12-card pure-count %: " + Format(percentages));
        }

        [Test]
        public void test_each_card_presented_uniformly()
        {
            var eligible = UpgradeTuning.EligibleCardIds(false);
            var presentations = new int[UpgradeTuning.CardCount];
            var random = new Random(79201);
            for (var trial = 0; trial < DistributionTrials; trial++)
            {
                foreach (var cardId in UpgradeTuning.DrawCardIds(eligible, DrawCount, random.Next))
                {
                    presentations[cardId]++;
                }
            }

            var percentages = presentations.Select(count => count * 100.0 / DistributionTrials).ToArray();
            for (var cardId = 0; cardId < percentages.Length; cardId++)
            {
                Assert.That(percentages[cardId], Is.EqualTo(18.75).Within(1.5), "cardId=" + cardId);
            }

            TestContext.Out.WriteLine("per-card presentation %: " + Format(percentages));
        }

        [Test]
        public void test_retired_range_cards_never_presented()
        {
            var eligible = UpgradeTuning.EligibleCardIds(true);
            var random = new Random(93481);
            for (var trial = 0; trial < DistributionTrials; trial++)
            {
                var drawn = UpgradeTuning.DrawCardIds(eligible, DrawCount, random.Next);
                Assert.That(drawn.Any(id => UpgradeTuning.CardGainAxis(id) == AxisKind.R), Is.False, "trial=" + trial);
            }
        }

        [Test]
        public void test_eligible_pool_sizes()
        {
            Assert.That(UpgradeTuning.EligibleCardIds(false), Has.Count.EqualTo(16));
            Assert.That(UpgradeTuning.EligibleCardIds(true), Has.Count.EqualTo(12));
        }

        private static double[] MeasurePureCountPercentages(bool rangeSaturated, int trials, int seed)
        {
            var eligible = UpgradeTuning.EligibleCardIds(rangeSaturated);
            var occurrences = new int[DrawCount + 1];
            var random = new Random(seed);
            for (var trial = 0; trial < trials; trial++)
            {
                var drawn = UpgradeTuning.DrawCardIds(eligible, DrawCount, random.Next);
                occurrences[drawn.Count(IsPure)]++;
            }

            return occurrences.Select(count => count * 100.0 / trials).ToArray();
        }

        private static void AssertDistribution(double[] actual, double[] expected, double[] tolerance)
        {
            for (var pureCount = 0; pureCount < actual.Length; pureCount++)
            {
                Assert.That(actual[pureCount], Is.EqualTo(expected[pureCount]).Within(tolerance[pureCount]), "pureCount=" + pureCount);
            }
        }

        private static bool IsPure(int cardId)
        {
            return cardId < UpgradeTuning.PureCardCount;
        }

        private static string Format(double[] percentages)
        {
            return string.Join(", ", percentages.Select(value => value.ToString("F2")));
        }
    }
}
