using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class ThriftyMerchantDirectiveTests
    {
        private static RuleDefinition ThriftyRule()
        {
            return RuleDraftSystem.CreateDefaultRules().Single(rule => rule.RuleId == 23);
        }

        [Test]
        public void test_registry_thrifty_is_implemented()
        {
            Assert.That(RuleBehaviorRegistry.IsImplemented("ThriftyMerchant"), Is.True);
        }

        [Test]
        public void test_zero_sales_adds_nothing()
        {
            var owner = CreateFixture(out var board, out _, out var rules);
            try
            {
                Assert.That(rules.DebugGrantRuleById(23), Is.True);
                var tower = new TowerInstance { TotalInvested = 342 };

                Assert.That(rules.SellRefundRateAdd, Is.Zero);
                Assert.That(board.GetSellRefund(tower),
                    Is.EqualTo(Mathf.FloorToInt(UpgradeTuning.SellRefundRate * tower.TotalInvested)));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void test_ramp_accumulates_per_sale()
        {
            var owner = CreateFixture(out _, out _, out var rules);
            try
            {
                Assert.That(rules.DebugGrantRuleById(23), Is.True);
                var rule = ThriftyRule();

                rules.NotifyTowerSold(Vector2.zero);
                rules.NotifyTowerSold(Vector2.zero);
                rules.NotifyTowerSold(Vector2.zero);

                var expected = rule.EffectValue * UpgradeTuning.ThriftyRampPercentPointScale * 3;
                Assert.That(rules.SellRefundRateAdd, Is.EqualTo(expected).Within(0.000001f));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void test_ramp_resets_on_wave_end()
        {
            var owner = CreateFixture(out _, out _, out var rules);
            try
            {
                Assert.That(rules.DebugGrantRuleById(23), Is.True);
                rules.NotifyTowerSold(Vector2.zero);
                Assert.That(rules.RuntimeState.Get(23).StackCount, Is.EqualTo(1));

                rules.EndWaveRuntime();

                Assert.That(rules.RuntimeState.Get(23).StackCount, Is.Zero);
                Assert.That(rules.SellRefundRateAdd, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void test_e7_refund_below_roll_cost()
        {
            var owner = CreateFixture(out var board, out _, out var rules);
            try
            {
                Assert.That(rules.DebugGrantRuleById(23), Is.True);
                rules.UpdateCurrentTowerRollCost(20);

                var refund = board.GetSellRefund(new TowerInstance { TotalInvested = 10000 });

                Assert.That(refund, Is.LessThanOrEqualTo(19));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void test_e7_skipped_when_rollcost_unset()
        {
            var owner = CreateFixture(out var board, out _, out var rules);
            try
            {
                Assert.That(rules.CurrentTowerRollCost, Is.Zero);

                var refund = board.GetSellRefund(new TowerInstance { TotalInvested = 100 });

                Assert.That(refund, Is.GreaterThan(0));
                Assert.That(refund, Is.EqualTo(50));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void test_first_sale_uses_pre_ramp_rate()
        {
            var owner = CreateFixture(out var board, out var economy, out var rules);
            try
            {
                Assert.That(rules.DebugGrantRuleById(23), Is.True);
                Assert.That(board.RollRandomTower(342), Is.True);
                var tower = board.GetTowerAtSlot(0);
                var expectedRefund = Mathf.FloorToInt(
                    UpgradeTuning.SellRefundRate * tower.TotalInvested);
                var goldBefore = economy.Gold;

                Assert.That(board.TrySellTower(tower.Id), Is.True);

                Assert.That(economy.Gold - goldBefore, Is.EqualTo(expectedRefund));
                var rule = ThriftyRule();
                var expectedRamp = rule.EffectValue * UpgradeTuning.ThriftyRampPercentPointScale;
                Assert.That(rules.SellRefundRateAdd, Is.EqualTo(expectedRamp).Within(0.000001f));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        private static GameObject CreateFixture(
            out BoardSystem board,
            out EconomySystem economy,
            out RuleDraftSystem rules)
        {
            var owner = new GameObject("ThriftyMerchantDirectiveTests");
            economy = owner.AddComponent<EconomySystem>();
            rules = owner.AddComponent<RuleDraftSystem>();
            board = owner.AddComponent<BoardSystem>();
            economy.ResetRun();
            rules.ResetRun();
            typeof(RuleDraftSystem).GetField("allRules", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(rules, RuleDraftSystem.CreateDefaultRules());
            board.Configure(new[]
            {
                new TowerDefinition { Faction = TowerFaction.Alley },
                new TowerDefinition { Faction = TowerFaction.Sniper },
                new TowerDefinition { Faction = TowerFaction.Witch }
            }, null, rules, economy);
            board.ResetRun();
            return owner;
        }
    }
}
