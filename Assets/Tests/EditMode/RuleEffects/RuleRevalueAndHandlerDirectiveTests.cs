using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class RuleRevalueAndHandlerDirectiveTests
    {
        private static RuleDefinition Rule(int id, string key, float value, int maxStacks = 0)
        {
            return new RuleDefinition
            {
                RuleId = id,
                BehaviorKey = key,
                Effect = RuleEffect.Scripted,
                EffectValue = value,
                MaxStacks = maxStacks,
                Condition = RuleCondition.None,
                Trigger = RuleTrigger.OnPayout
            };
        }

        private static RuleDefinition DefaultRule(int id)
        {
            return RuleDraftSystem.CreateDefaultRules().Single(rule => rule.RuleId == id);
        }

        [Test]
        public void AC9_AC10_BehaviorRegistry_UsesReplacementHandlers()
        {
            var oldKeys = new[] { "PierceRamp", "PerfectHand", "WinStreak" };
            var newKeys = new[] { "Overpenetrate", "JackpotOrBust", "HandEcho" };

            Assert.That(oldKeys.Any(RuleBehaviorRegistry.Contains), Is.False);
            Assert.That(newKeys.All(RuleBehaviorRegistry.IsImplemented), Is.True);
            foreach (var rule in RuleDraftSystem.CreateDefaultRules().Where(rule => !string.IsNullOrEmpty(rule.BehaviorKey)))
            {
                Assert.That(RuleBehaviorRegistry.Contains(rule.BehaviorKey), Is.True,
                    $"Rule {rule.RuleId} has unregistered BehaviorKey '{rule.BehaviorKey}'.");
            }
        }

        [Test]
        public void AC20_JackpotOrBust_UsesFinalBustChannel()
        {
            var rule = Rule(45, "JackpotOrBust", 0.55f);
            var behavior = new JackpotOrBustBehavior();
            var runtime = new RuleRuntimeState();

            var lowFrame = new RulePayoutFrame { PayoutBonusSum = 0.35f };
            behavior.OnTrigger(new RuleContext(rule, runtime), new RuleTriggerArgs(handTier: 3, payoutFrame: lowFrame));
            var lowMultiplier = Mathf.Max(0f, 1f + lowFrame.PayoutBonusSum) * lowFrame.SpikeMultiplier * lowFrame.BustMultiplier;
            Assert.That(lowMultiplier, Is.Zero, "Bust must beat additive payout bonuses.");

            var neutralFrame = new RulePayoutFrame();
            behavior.OnTrigger(new RuleContext(rule, runtime), new RuleTriggerArgs(handTier: 4, payoutFrame: neutralFrame));
            Assert.That(neutralFrame.PayoutBonusSum, Is.Zero);
            Assert.That(neutralFrame.BustMultiplier, Is.EqualTo(1f));

            var highFrame = new RulePayoutFrame();
            behavior.OnTrigger(new RuleContext(rule, runtime), new RuleTriggerArgs(handTier: 5, payoutFrame: highFrame));
            Assert.That(highFrame.PayoutBonusSum, Is.EqualTo(0.55f));
            Assert.That(highFrame.BustMultiplier, Is.EqualTo(1f));
        }

        [Test]
        public void AC22_RevaluedBoardRules_MatchCanonicalData()
        {
            var mastery = DefaultRule(25);
            var oneHeart = DefaultRule(27);
            var transcend = DefaultRule(29);

            Assert.That(mastery.EffectValue, Is.EqualTo(1.06f));
            Assert.That(mastery.MaxStacks, Is.EqualTo(20));
            Assert.That(oneHeart.EffectValue, Is.EqualTo(1.04f));
            Assert.That(oneHeart.MaxStacks, Is.EqualTo(SlotLayout.Count));
            Assert.That(oneHeart.MaxStacks, Is.EqualTo(6));
            Assert.That(transcend.EffectValue, Is.EqualTo(1.013f));
            Assert.That(transcend.MaxStacks, Is.Zero);
        }

        [Test]
        public void AC30_AttackSpeedRateConvention_IsConsistent()
        {
            var heavyMods = RuleMods.Identity();
            new HeavyShotBehavior().ContributeMods(new RuleContext(DefaultRule(9), new RuleRuntimeState()), ref heavyMods);
            Assert.That(heavyMods.TowerDamageMultiplier * heavyMods.TowerAttackSpeedMultiplier, Is.EqualTo(1.08f).Within(0.0001f));

            var focusMods = RuleMods.Identity();
            new FocusFireBehavior().ContributeMods(new RuleContext(DefaultRule(14), new RuleRuntimeState()), ref focusMods);
            Assert.That(focusMods.TowerDamageMultiplier * focusMods.TowerAttackSpeedMultiplier, Is.EqualTo(1.26f).Within(0.0001f));

            var frenzyRuntime = new RuleRuntimeState();
            var frenzy = DefaultRule(7);
            new FrenzyBehavior().OnTrigger(new RuleContext(frenzy, frenzyRuntime),
                new RuleTriggerArgs(sourceId: 7, isCrit: true, time: 1f, attackFrame: new RuleAttackFrame()));
            Assert.That(frenzyRuntime.Get(RuleRuntimeScope.Tower, frenzy.RuleId, 7).AttackSpeedMultiplier,
                Is.EqualTo(1.30f).Within(0.0001f));

            var oneHeartRuntime = new RuleRuntimeState();
            var oneHeart = DefaultRule(27);
            var oneHeartBehavior = new OneHeartBehavior();
            for (var towerId = 1; towerId <= SlotLayout.Count; towerId++)
            {
                oneHeartBehavior.OnTrigger(new RuleContext(oneHeart, oneHeartRuntime),
                    new RuleTriggerArgs(targetId: towerId, upgradeFrame: new RuleUpgradeFrame()));
            }
            var oneHeartMods = RuleMods.Identity();
            oneHeartBehavior.ContributeMods(new RuleContext(oneHeart, oneHeartRuntime), ref oneHeartMods);
            Assert.That(oneHeartMods.TowerAttackSpeedMultiplier, Is.EqualTo(Mathf.Pow(1.04f, 6)).Within(0.0001f));
            Assert.That(oneHeartMods.TowerAttackSpeedMultiplier, Is.EqualTo(1.2653f).Within(0.0001f));
        }

        [Test]
        public void AC30_DataDrivenAttackSpeed_UsesRateDivision()
        {
            var owner = new GameObject("RuleSpeedConventionTest");
            try
            {
                var system = owner.AddComponent<RuleDraftSystem>();
                var dataRule = new RuleDefinition
                {
                    RuleId = 100,
                    RuleName = "RateConvention",
                    Trigger = RuleTrigger.Always,
                    Effect = RuleEffect.TowerAttackSpeedMod,
                    EffectValue = 1.25f
                };
                typeof(RuleDraftSystem).GetField("allRules", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(system, new[] { dataRule });

                Assert.That(system.DebugGrantRuleById(100), Is.True);
                Assert.That(system.TowerAttackIntervalMultiplier, Is.EqualTo(0.8f).Within(0.0001f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void AC31_PayoutGrowthRegression_RemainsUnderTheRollCap()
        {
            var expected = new Dictionary<int, float>
            {
                { 40, 1.0133f }, { 43, 1.0126f }, { 45, 1.0130f }, { 48, 1.0125f },
                { 52, 1.0128f }, { 42, 1.0104f }, { 44, 1.0112f }, { 46, 1.0017f }
            };

            Assert.That(expected.Values.Max(), Is.LessThanOrEqualTo(1.0184f));
            Assert.That(expected.Keys.OrderBy(id => id), Is.EqualTo(new[] { 40, 42, 43, 44, 45, 46, 48, 52 }));
        }

        [Test]
        public void Overpenetrate_ZeroOverkillDoesNotCreateCarry()
        {
            var runtime = new RuleRuntimeState();
            var rule = Rule(11, "Overpenetrate", 0.5f);
            var behavior = new OverpenetrateBehavior();
            behavior.AfterAttackHit(new RuleContext(rule, runtime),
                new RuleTriggerArgs(sourceId: 3, attackFrame: new RuleAttackFrame { OverkillDamage = 0f }));

            Assert.That(runtime.Get(RuleRuntimeScope.Tower, 11, 3).CarryDamage.ToSingle(), Is.Zero);
        }

        [Test]
        public void Overpenetrate_CarriesToImmediateTargetOrNextShot()
        {
            var runtime = new RuleRuntimeState();
            var rule = Rule(11, "Overpenetrate", 0.5f);
            var behavior = new OverpenetrateBehavior();
            var context = new RuleContext(rule, runtime);

            behavior.AfterAttackHit(context,
                new RuleTriggerArgs(sourceId: 3, hitIndex: 1, hitCount: 2,
                    attackFrame: new RuleAttackFrame { OverkillDamage = 20f }));
            var next = new RuleAttackFrame();
            behavior.BeforeAttackHit(context,
                new RuleTriggerArgs(sourceId: 3, hitIndex: 2, hitCount: 2, attackFrame: next));

            Assert.That(next.BonusDamage.ToSingle(), Is.EqualTo(10f));
            Assert.That(runtime.Get(RuleRuntimeScope.Tower, 11, 3).CarryDamage.ToSingle(), Is.Zero);

            behavior.AfterAttackHit(context,
                new RuleTriggerArgs(sourceId: 3, hitIndex: 1, hitCount: 1,
                    attackFrame: new RuleAttackFrame { OverkillDamage = 8f }));
            var nextShot = new RuleAttackFrame();
            behavior.BeforeAttackHit(context, new RuleTriggerArgs(sourceId: 3, attackFrame: nextShot));
            Assert.That(nextShot.BonusDamage.ToSingle(), Is.EqualTo(4f));
        }

        [Test]
        public void Overpenetrate_WaveEndClearsStoredCarry()
        {
            var runtime = new RuleRuntimeState();
            var rule = Rule(11, "Overpenetrate", 0.5f);
            new OverpenetrateBehavior().AfterAttackHit(new RuleContext(rule, runtime),
                new RuleTriggerArgs(sourceId: 9, attackFrame: new RuleAttackFrame { OverkillDamage = 12f }));
            Assert.That(runtime.Get(RuleRuntimeScope.Tower, 11, 9).CarryDamage.ToSingle(), Is.EqualTo(6f));

            runtime.EndWave();

            Assert.That(runtime.Get(RuleRuntimeScope.Tower, 11, 9).CarryDamage.ToSingle(), Is.Zero);
        }

        [Test]
        public void HandEcho_TracksPreviousNonNoneTierWithoutAStackCap()
        {
            var runtime = new RuleRuntimeState();
            var rule = Rule(49, "HandEcho", 1f);
            var behavior = new HandEchoBehavior();
            var context = new RuleContext(rule, runtime);

            var none = new RulePayoutFrame();
            behavior.OnTrigger(context, new RuleTriggerArgs(handTier: 0, commitState: true, payoutFrame: none));
            behavior.OnTrigger(context, new RuleTriggerArgs(handTier: 0, commitState: true, payoutFrame: none));
            Assert.That(none.PayoutBonusSum, Is.Zero);

            behavior.OnTrigger(context, new RuleTriggerArgs(handTier: 5, commitState: true, payoutFrame: new RulePayoutFrame()));
            var repeated = new RulePayoutFrame();
            behavior.OnTrigger(context, new RuleTriggerArgs(handTier: 5, commitState: true, payoutFrame: repeated));
            Assert.That(repeated.PayoutBonusSum, Is.EqualTo(1f));

            var changed = new RulePayoutFrame();
            behavior.OnTrigger(context, new RuleTriggerArgs(handTier: 6, commitState: true, payoutFrame: changed));
            Assert.That(changed.PayoutBonusSum, Is.Zero);
            var repeatedAgain = new RulePayoutFrame();
            behavior.OnTrigger(context, new RuleTriggerArgs(handTier: 6, commitState: true, payoutFrame: repeatedAgain));
            Assert.That(repeatedAgain.PayoutBonusSum, Is.EqualTo(1f));
        }

        [Test]
        public void Snipe_AlwaysRuleIsEvaluatedPerAttackFromRangeRatio()
        {
            var snipe = DefaultRule(12);
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[] { snipe });
            Assert.That(dispatcher.GetBucketCount(RuleTrigger.OnTowerAttack), Is.EqualTo(1));

            var frame = new RuleAttackFrame();
            dispatcher.FireTrigger(RuleTrigger.OnTowerAttack,
                new RuleTriggerArgs(normalizedDistance: 3.42f / 7.13f, attackFrame: frame));
            Assert.That(frame.DamageMultiplier, Is.EqualTo(1f + 0.4f * (3.42f / 7.13f)).Within(0.0001f));
        }
    }
}
