using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using BigInteger = System.Numerics.BigInteger;
using Object = UnityEngine.Object;

namespace ChaosDice.Tests
{
    public sealed class GambleVerificationTests
    {
        private GameObject owner;
        private CommanderAbilitySystem ability;
        private RuleDraftSystem rules;
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [SetUp]
        public void SetUp()
        {
            owner = new GameObject("GambleVerificationFixture");
            ability = owner.AddComponent<CommanderAbilitySystem>();
            rules = owner.AddComponent<RuleDraftSystem>();
            rules.DebugClearRules();
            var defaults = (RuleDefinition[])typeof(RuleDraftSystem).GetMethod("CreateDefaultRules", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            var parser = typeof(RuleDraftSystem).Assembly.GetType("ChaosDice.RuleDatabaseCsv").GetMethod("ParseOrDefault", BindingFlags.Static | BindingFlags.NonPublic);
            var definitions = (RuleDefinition[])parser.Invoke(null, new object[] {System.IO.File.ReadAllText("Assets/StreamingAssets/Balance/rule_database.csv"), defaults});
            Assert.That(definitions, Is.Not.SameAs(defaults), "Use actual runtime CSV definitions");
            typeof(RuleDraftSystem).GetField("allRules", Private).SetValue(rules, definitions);
            rules.UpdateCurrentGold(1000);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(owner);

        private void Configure(CommanderArchetype archetype) => ability.Configure(
            ChaosDiceDefaults.CreateCommanders().Single(c => c.Archetype == archetype));
        private static GambleResult Result(int stake, YahtzeeRank rank = YahtzeeRank.FullHouse, int balance = 1000) =>
            new GambleResult { Stake = stake, BalanceBeforeStake = balance, Rank = rank,
                Payout = YahtzeeGambleSystem.CalculatePayout(stake, rank),
                Multiplier = YahtzeeGambleSystem.GetMultiplier(rank), RuleWaveIndex = 1 };

        [Test]
        public void Daebak_FixedBalance_ReportsAmountInversions()
        {
            Configure(CommanderArchetype.BetSize);
            float previous = 0;
            var inversions = 0;
            for (var stake = 10; stake <= 1000; stake++)
            {
                var preview = ability.PreviewSettlement(stake, YahtzeeRank.FullHouse, null, null, 1000);
                var quoted = preview.QuotedMultiplier ?? preview.Multiplier;
                Assert.That(quoted, Is.EqualTo(1.1f + 0.08f * stake / 1000f).Within(0.000003f));
                if (quoted + 0.000001f < previous)
                {
                    if (inversions < 8) TestContext.WriteLine($"inversion: stake {stake-1}->{stake}, multiplier {previous:R}->{preview.Multiplier:R}, payout={preview.Payout}");
                    inversions++;
                }
                previous = quoted;
            }
            TestContext.WriteLine($"Fixed rank=FullHouse; balance=1000; carries=0; branchRanks=0; inversions={inversions}");
            Assert.That(inversions, Is.Zero, "User-reported displayed multiplier must not fall as stake rises under identical conditions.");
        }

        [TestCase(62, 500)]
        [TestCase(65, 1000)]
        public void StakeRatioAugment_PreviewMatchesCommit(int ruleId, int stake)
        {
            Assert.That(rules.DebugGrantRuleById(ruleId), Is.True);
            var preview = ability.PreviewSettlement(stake, YahtzeeRank.FullHouse, rules, null, 1000);
            rules.UpdateCurrentGold(1000 - stake);
            var committed = Result(stake);
            rules.ApplyGambleSettlement(committed);
            TestContext.WriteLine($"rule={ruleId}; stake={stake}; balance=1000; preview={preview.Payout}; actual={committed.Payout}");
            Assert.That(preview.Payout, Is.EqualTo(committed.Payout));
        }

        [Test]
        public void Daebak_PreviewDoesNotConsumeLossCarry()
        {
            Configure(CommanderArchetype.BetSize);
            typeof(CommanderAbilitySystem).GetField("betSizeLossCarry", Private).SetValue(ability, 100f);
            var first = ability.PreviewSettlement(500, YahtzeeRank.FullHouse, null, null, 1000);
            var second = ability.PreviewSettlement(500, YahtzeeRank.FullHouse, null, null, 1000);
            TestContext.WriteLine($"same preview repeated: {first.Payout}->{second.Payout}");
            Assert.That(second.Payout, Is.EqualTo(first.Payout), "Merely viewing payout rows must not spend carry.");
            Assert.That(typeof(CommanderAbilitySystem).GetField("betSizeLossCarry", Private).GetValue(ability), Is.EqualTo(100f));
        }

        [Test]
        public void Daebak_LossPreviewDoesNotAccumulateCarry()
        {
            Configure(CommanderArchetype.BetSize);
            var branches = (Dictionary<string, int>)typeof(CommanderAbilitySystem).GetField("branchRanks", Private).GetValue(ability);
            branches["passive_c"] = 1;
            for (var i = 0; i < 5; i++) ability.PreviewSettlement(500, YahtzeeRank.None, null, null, 1000);
            Assert.That(typeof(CommanderAbilitySystem).GetField("betSizeLossCarry", Private).GetValue(ability), Is.Zero,
                "A quote is not a lost gamble.");
        }

        [Test]
        public void Daebak_LosingRankStillReceivesRatioBonus()
        {
            Configure(CommanderArchetype.BetSize);
            var result = Result(1000, YahtzeeRank.OnePair);
            ability.ApplySettlementModifiers(result);
            Assert.That(result.Payout, Is.EqualTo(new BigInteger(180)), "GDD: (0.10 + 0.08 * 1.0) * 1000 = 180");
        }

        [Test]
        public void Daebak_DoesNotEraseAllInAugment()
        {
            Configure(CommanderArchetype.BetSize);
            Assert.That(rules.DebugGrantRuleById(65), Is.True);
            rules.UpdateCurrentGold(0);
            var result = Result(1000);
            rules.ApplyGambleSettlement(result);
            var augmented = result.Payout;
            ability.ApplySettlementModifiers(result);
            TestContext.WriteLine($"base=1100; augmented={augmented}; afterCommander={result.Payout}");
            Assert.That(result.Payout, Is.GreaterThanOrEqualTo(augmented), "Positive commander bonus must not erase x2 all-in reward.");
        }

        [TestCase(false, 53)]
        [TestCase(false, 62)]
        [TestCase(false, 65)]
        [TestCase(false, 0)]
        [TestCase(true, 53)]
        [TestCase(true, 62)]
        [TestCase(true, 65)]
        [TestCase(true, 0)]
        public void StakeAugments_AllRanks_MonotonicQuoteAndIndependentRate(bool daebak, int ruleId)
        {
            if (daebak) Configure(CommanderArchetype.BetSize);
            else ability.Configure(null);
            foreach (var id in ruleId == 0 ? new[] {53,62,65} : new[] {ruleId})
                Assert.That(rules.DebugGrantRuleById(id), Is.True);
            var baseRates = new[] {0f, .1f, .2f, .4f, 1.1f, 1.5f, 2.2f, 4f};
            for (var rank = 0; rank < 8; rank++)
            {
                var previous = -1f;
                for (var stake = 10; stake <= 1000; stake++)
                {
                    var result = ability.PreviewSettlement(stake, (YahtzeeRank)rank, rules, null, 1000);
                    var bonus = (ruleId == 0 || ruleId == 53 ? .5f * stake / 1000f : 0f)
                        + ((ruleId == 0 || ruleId == 62) && stake >= 500 ? .2f : 0f)
                        + ((ruleId == 0 || ruleId == 65) && stake == 1000 ? 1f : 0f);
                    var expected = (baseRates[rank] + (daebak && rank > 0 ? .08f * stake / 1000f : 0f)) * (1f + bonus);
                    var quoted = result.QuotedMultiplier.Value;
                    Assert.That(quoted, Is.EqualTo(expected).Within(.00001f), $"rank={rank}; stake={stake}");
                    Assert.That(quoted + .000001f, Is.GreaterThanOrEqualTo(previous));
                    previous = quoted;
                }
            }
            TestContext.WriteLine($"daebak={daebak}; ruleId={ruleId}; ranks=8; stakes=10..1000; independent rate checks=7928");
        }
        [Test]
        public void AllDefaultAugments_HaveImplementedBehaviorAndUniqueIds()
        {
            var defaults = (RuleDefinition[])typeof(RuleDraftSystem).GetMethod("CreateDefaultRules", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            Assert.That(defaults.Select(r => r.RuleId).Distinct().Count(), Is.EqualTo(defaults.Length));
            foreach (var rule in defaults.Where(r => !string.IsNullOrEmpty(r.BehaviorKey)))
                Assert.That(RuleBehaviorRegistry.IsImplemented(rule.BehaviorKey), Is.True, $"{rule.RuleId}:{rule.BehaviorKey}");
            TestContext.WriteLine($"definitions={defaults.Length}; scripted={defaults.Count(r => !string.IsNullOrEmpty(r.BehaviorKey))}; structural validation only");
        }

        [Test]
        public void DeterministicAugmentStack_MatchesIndependentExpectedAmount()
        {
            foreach (var id in new[] {53, 62, 65}) Assert.That(rules.DebugGrantRuleById(id), Is.True);
            rules.UpdateCurrentGold(0);
            var result = Result(1000);
            rules.ApplyGambleSettlement(result);
            // FullHouse=1.1, rush +.5, half-stake +.2, all-in +1 -> x2.7.
            Assert.That(result.Payout, Is.EqualTo(new BigInteger(2970)));
        }
    }
}




