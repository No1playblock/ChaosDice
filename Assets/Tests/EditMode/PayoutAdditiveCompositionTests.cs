using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class PayoutAdditiveCompositionTests
    {
        [Test]
        public void A1_AllInRewardAloneProducesTwoTimesPayout()
        {
            WithRules(
                rules =>
                {
                    var result = Result(YahtzeeRank.FourOfAKind);
                    rules.ApplyGambleSettlement(result);

                    Assert.That(result.Payout, Is.EqualTo(200));
                    Assert.That(result.Multiplier, Is.EqualTo(2f));
                },
                Scripted(65, "AllInReward", 2f, condition: RuleCondition.StakeRatioAtLeast, conditionParam: 1f));
        }

        [Test]
        public void A2_AdditivePayoutContributionsReachTwoPointSevenWithoutCap()
        {
            WithRules(
                rules =>
                {
                    var result = Result(YahtzeeRank.FourOfAKind);
                    rules.ApplyGambleSettlement(result);

                    Assert.That(result.Payout, Is.EqualTo(270));
                    Assert.That(result.Multiplier, Is.EqualTo(2.7f).Within(0.0001f));
                },
                Scripted(65, "AllInReward", 2f, condition: RuleCondition.StakeRatioAtLeast, conditionParam: 1f),
                Scripted(53, "JackpotRush", 0.5f),
                Scripted(62, "HighRoller", 1.2f, condition: RuleCondition.StakeRatioAtLeast, conditionParam: 0.5f));
        }

        [Test]
        public void A3_NoAugmentsPreserveExactlyOneTimesPayout()
        {
            WithRules(
                rules =>
                {
                    var result = Result(YahtzeeRank.FourOfAKind);
                    rules.ApplyGambleSettlement(result);

                    Assert.That(result.Payout, Is.EqualTo(100));
                    Assert.That(result.Multiplier, Is.EqualTo(1f));
                });
        }

        [Test]
        public void A4_YachtManiaAppliesOnlyToYahtzee()
        {
            WithRules(
                rules =>
                {
                    var yahtzee = Result(YahtzeeRank.Yahtzee);
                    rules.ApplyGambleSettlement(yahtzee);
                    Assert.That(yahtzee.Payout, Is.EqualTo(300));

                    var fourOfAKind = Result(YahtzeeRank.FourOfAKind);
                    rules.ApplyGambleSettlement(fourOfAKind);
                    Assert.That(fourOfAKind.Payout, Is.EqualTo(100));
                },
                Scripted(
                    44,
                    "YachtMania",
                    3f,
                    1f,
                    RuleCondition.HandTierIs,
                    (float)YahtzeeRank.Yahtzee));
        }

        [Test]
        public void A5_FourOfAKindTierBonusAppliesOnlyToConfiguredRank()
        {
            var tierRule = new RuleDefinition
            {
                RuleId = 43,
                Trigger = RuleTrigger.OnPayout,
                Condition = RuleCondition.HandTierIs,
                ConditionParam = (float)YahtzeeRank.FourOfAKind,
                Effect = RuleEffect.PayoutMultModTier,
                EffectValue = 2f,
                EffectParam = (float)YahtzeeRank.FourOfAKind
            };

            WithRules(
                rules =>
                {
                    var fourOfAKind = Result(YahtzeeRank.FourOfAKind);
                    rules.ApplyGambleSettlement(fourOfAKind);
                    Assert.That(fourOfAKind.Payout, Is.EqualTo(200));

                    var straight = Result(YahtzeeRank.Straight);
                    rules.ApplyGambleSettlement(straight);
                    Assert.That(straight.Payout, Is.EqualTo(100));
                },
                tierRule);
        }

        [Test]
        public void R1_ThreeSpikeRulesReceiveIndependentCachedRolls()
        {
            UnityEngine.Random.InitState(20260723);
            var frame = new RulePayoutFrame();
            frame.Reset(false);

            var jackpot = frame.GetRoll(46);
            var megaJackpot = frame.GetRoll(52);
            var roulette = frame.GetRoll(67);

            Assert.That(jackpot, Is.Not.EqualTo(megaJackpot));
            Assert.That(jackpot, Is.Not.EqualTo(roulette));
            Assert.That(megaJackpot, Is.Not.EqualTo(roulette));
            Assert.That(frame.GetRoll(46), Is.EqualTo(jackpot));
            Assert.That(frame.GetRoll(52), Is.EqualTo(megaJackpot));
            Assert.That(frame.GetRoll(67), Is.EqualTo(roulette));
        }

        [Test]
        public void R2_JackpotCanTriggerWhileRouletteLosesAndFinalSpikeIsZero()
        {
            var frame = new RulePayoutFrame();
            var foundSeed = -1;
            for (var seed = 0; seed < 10000; seed++)
            {
                UnityEngine.Random.InitState(seed);
                frame.Reset(false);
                var jackpotRoll = frame.GetRoll(46);
                var rouletteRoll = frame.GetRoll(67);
                if (jackpotRoll < 0.1f && rouletteRoll >= 0.1f && rouletteRoll < 0.5f)
                {
                    foundSeed = seed;
                    break;
                }
            }

            Assert.That(foundSeed, Is.GreaterThanOrEqualTo(0));
            var state = new RuleRuntimeState();
            var args = new RuleTriggerArgs(payoutFrame: frame);
            new JackpotBehavior().OnTrigger(
                new RuleContext(Scripted(46, "Jackpot", 2f, 0.1f), state),
                args);
            new RouletteBehavior().OnTrigger(
                new RuleContext(Scripted(67, "Roulette", 5f, 0.1f), state),
                args);

            Assert.That(frame.SpikeMultiplier, Is.Zero);
            Assert.That(100f * frame.SpikeMultiplier, Is.Zero);
        }

        [Test]
        public void R3_SettlementWithoutSpikeRulesDoesNotAdvanceRandomState()
        {
            const int seed = 90421;
            UnityEngine.Random.InitState(seed);
            var expectedNextRoll = UnityEngine.Random.value;

            WithRules(
                rules =>
                {
                    UnityEngine.Random.InitState(seed);
                    var result = Result(YahtzeeRank.FourOfAKind);
                    rules.ApplyGambleSettlement(result);
                    var actualNextRoll = UnityEngine.Random.value;

                    Assert.That(actualNextRoll, Is.EqualTo(expectedNextRoll));
                },
                Scripted(65, "AllInReward", 2f, condition: RuleCondition.StakeRatioAtLeast, conditionParam: 1f));
        }

        [Test]
        public void R4_PreviewRollsAreDeterministicAndRouletteDoesNotFire()
        {
            var frame = new RulePayoutFrame();
            frame.Reset(true);
            Assert.That(frame.GetRoll(46), Is.EqualTo(0.5f));
            Assert.That(frame.GetRoll(52), Is.EqualTo(0.5f));
            Assert.That(frame.GetRoll(67), Is.EqualTo(0.5f));

            WithRules(
                rules =>
                {
                    var result = Result(YahtzeeRank.FourOfAKind);
                    rules.PreviewGambleSettlement(result);

                    Assert.That(result.Payout, Is.EqualTo(100));
                    Assert.That(result.Multiplier, Is.EqualTo(1f));
                },
                Scripted(67, "Roulette", 5f, 0.1f));
        }

        [Test]
        public void P1_PreviewAndCommittedSettlementMatchWithoutSpikeRules()
        {
            WithRules(
                rules =>
                {
                    var preview = Result(YahtzeeRank.FourOfAKind);
                    var committed = Result(YahtzeeRank.FourOfAKind);

                    rules.PreviewGambleSettlement(preview);
                    rules.ApplyGambleSettlement(committed);

                    Assert.That(preview.Payout, Is.EqualTo(120));
                    Assert.That(committed.Payout, Is.EqualTo(preview.Payout));
                    Assert.That(committed.Multiplier, Is.EqualTo(preview.Multiplier));
                },
                Scripted(62, "HighRoller", 1.2f, condition: RuleCondition.StakeRatioAtLeast, conditionParam: 0.5f));
        }

        [Test]
        public void ApplyGambleSettlementInternalThousandCallsAllocateZeroBytes()
        {
            WithRules(
                rules =>
                {
                    var result = Result(YahtzeeRank.FourOfAKind);
                    rules.ApplyGambleSettlement(result);

                    var before = GC.GetAllocatedBytesForCurrentThread();
                    for (var i = 0; i < 1000; i++)
                    {
                        result.Payout = 100;
                        result.Refund = 0;
                        result.Multiplier = 1f;
                        result.RuleGoldReward = 0;
                        rules.ApplyGambleSettlement(result);
                    }

                    Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
                });
        }

        private static GambleResult Result(YahtzeeRank rank)
        {
            return new GambleResult
            {
                Rank = rank,
                Stake = 100,
                Payout = 100,
                Multiplier = 1f,
                RuleWaveIndex = 1
            };
        }

        private static RuleDefinition Scripted(
            int id,
            string behaviorKey,
            float value,
            float param = 0f,
            RuleCondition condition = RuleCondition.None,
            float conditionParam = 0f)
        {
            return new RuleDefinition
            {
                RuleId = id,
                Trigger = RuleTrigger.OnPayout,
                Condition = condition,
                ConditionParam = conditionParam,
                Effect = RuleEffect.Scripted,
                BehaviorKey = behaviorKey,
                EffectValue = value,
                EffectParam = param
            };
        }

        private static void WithRules(Action<RuleDraftSystem> action, params RuleDefinition[] definitions)
        {
            var go = new GameObject("PayoutAdditiveCompositionTests");
            var rules = go.AddComponent<RuleDraftSystem>();
            try
            {
                Reindex(rules, definitions);
                action(rules);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void Reindex(RuleDraftSystem rules, IReadOnlyCollection<RuleDefinition> definitions)
        {
            var activeRulesField = typeof(RuleDraftSystem).GetField("activeRules", BindingFlags.Instance | BindingFlags.NonPublic);
            var dispatcherField = typeof(RuleDraftSystem).GetField("ruleDispatcher", BindingFlags.Instance | BindingFlags.NonPublic);
            var activeRules = (List<RuleDefinition>)activeRulesField.GetValue(rules);
            activeRules.Clear();
            activeRules.AddRange(definitions);
            ((RuleEffectDispatcher)dispatcherField.GetValue(rules)).Reindex(activeRules);
            typeof(RuleDraftSystem)
                .GetMethod("RecalculateModifiers", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(rules, null);
        }
    }
}
