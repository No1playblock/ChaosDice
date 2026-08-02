using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class BoardSlotUpgradeIntegrationTests
    {
        private readonly List<GameObject> cleanup = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey("ChaosDice.Run.PendingTowerUpgrade");
            for (var i = cleanup.Count - 1; i >= 0; i--)
            {
                if (cleanup[i] != null) UnityEngine.Object.DestroyImmediate(cleanup[i]);
            }
            cleanup.Clear();
        }

        [Test]
        public void AC1UpgradeCostSequenceUsesRoundedTierScale()
        {
            Assert.That(new[]
            {
                UpgradeTuning.UpgradeCost(1),
                UpgradeTuning.UpgradeCost(2),
                UpgradeTuning.UpgradeCost(3),
                UpgradeTuning.UpgradeCost(4),
                UpgradeTuning.UpgradeCost(5)
            }, Is.EqualTo(new[] { 40, 88, 194, 426, 937 }));
        }

        [Test]
        public void AC4CostAndEffectUseTheSameTierRatio()
        {
            for (var tier = 2; tier <= 8; tier++)
            {
                var costRatio = UpgradeTuning.UpgradeCost(tier) / (float)UpgradeTuning.UpgradeCost(tier - 1);
                var effectRatio = UpgradeTuning.UpgradeEffect(tier) / UpgradeTuning.UpgradeEffect(tier - 1);
                Assert.That(effectRatio, Is.EqualTo(UpgradeTuning.TierScale).Within(0.0001f));
                Assert.That(costRatio, Is.EqualTo(effectRatio).Within(0.012f));
            }
        }

        [Test]
        public void AC5ComparableSpendKeepsFocusedAndDistributedPureOutputWithinTwoPercent()
        {
            var focused = 1f;
            for (var tier = 1; tier <= 2; tier++) focused += UpgradeTuning.UpgradeEffect(tier);
            var focusedTotal = focused + SlotLayout.Count - 1f;

            const int distributedTierOneUpgrades = 3;
            var distributedTotal = SlotLayout.Count + distributedTierOneUpgrades * UpgradeTuning.UpgradeEffect(1);
            var relativeGap = Mathf.Abs(focusedTotal - distributedTotal) / distributedTotal;
            Assert.That(relativeGap, Is.LessThanOrEqualTo(0.02f));
        }

[Test]
        public void AC6FactionAxisUsesFactionSpecificSemantics()
        {
            var state = new UpgradeState { MGain = UpgradeTuning.UpgradeEffect(1) };
            Assert.That(UpgradeTuning.AlleyCritChance(0.10f, state), Is.EqualTo(0.15f).Within(0.0001f));
            Assert.That(UpgradeTuning.BeamSegmentCount(1f, state), Is.EqualTo(2));
            Assert.That(UpgradeTuning.WitchDuration(3f, state), Is.EqualTo(4.5f).Within(0.0001f));
        }

        [Test]
        public void CardDrawAlwaysContainsOnePureAndTwoDistinctTradeoffs()
        {
            var fixture = CreateUpgradeFixture();
            Assert.That(fixture.Upgrades.BeginUpgrade(0), Is.True);
            Assert.That(fixture.Upgrades.ConfirmPayment(), Is.True);
            Assert.That(fixture.Upgrades.Phase, Is.EqualTo(UpgradePhase.Presenting));

            var pure = 0;
            var tradeoffs = new HashSet<int>();
            foreach (var option in fixture.Upgrades.Options)
            {
                if (option.Kind == UpgradeCardKind.Pure) pure++;
                if (option.Kind == UpgradeCardKind.Tradeoff) tradeoffs.Add(option.Id);
            }
            Assert.That(pure, Is.EqualTo(1));
            Assert.That(tradeoffs.Count, Is.EqualTo(2));
        }

        [Test]
        public void AC21AndAC22PaidChoiceCannotCloseAndRestoresWithoutSecondCharge()
        {
            var fixture = CreateUpgradeFixture();
            Assert.That(fixture.Upgrades.BeginUpgrade(0), Is.True);
            Assert.That(fixture.Upgrades.ConfirmPayment(), Is.True);
            var paidGold = fixture.Economy.Gold;
            var optionIds = new[] { fixture.Upgrades.Options[0].Id, fixture.Upgrades.Options[1].Id, fixture.Upgrades.Options[2].Id };

            Assert.That(fixture.Upgrades.CancelQuote(), Is.False);
            Assert.That(fixture.Upgrades.Phase, Is.EqualTo(UpgradePhase.Presenting));

            fixture.Board.EndUpgrade(0, false, 0);
            UnityEngine.Object.DestroyImmediate(fixture.Upgrades);
            var restored = fixture.Board.gameObject.AddComponent<TowerUpgradeSystem>();
            restored.Configure(fixture.Board, fixture.Economy, null);

            Assert.That(restored.Phase, Is.EqualTo(UpgradePhase.Presenting));
            Assert.That(fixture.Economy.Gold, Is.EqualTo(paidGold));
            Assert.That(new[] { restored.Options[0].Id, restored.Options[1].Id, restored.Options[2].Id }, Is.EqualTo(optionIds));
        }

        [Test]
        public void AC13SellingIsLossyAndMonotonicallyWorseAfterEachTier()
        {
            var fixture = CreateBoard();
            var previousNet = 1;
            for (var tier = 0; tier <= 3; tier++)
            {
                int? tierNet = null;
                for (var repeat = 0; repeat < 100; repeat++)
                {
                    fixture.Board.ResetRun();
                    fixture.Economy.ResetRun();
                    fixture.Economy.AddGold(1000);
                    var startingGold = fixture.Economy.Gold;
                    Assert.That(fixture.Economy.TrySpendGold(20), Is.True);
                    Assert.That(fixture.Board.RollRandomTower(20), Is.True);
                    for (var nextTier = 1; nextTier <= tier; nextTier++)
                    {
                        var cost = UpgradeTuning.UpgradeCost(nextTier);
                        Assert.That(fixture.Economy.TrySpendGold(cost), Is.True);
                        Assert.That(fixture.Board.TryBeginUpgrade(0), Is.True);
                        fixture.Board.EndUpgrade(0, true, cost);
                    }

                    var tower = fixture.Board.GetTowerAtSlot(0);
                    Assert.That(fixture.Board.ResolveDrop(tower.Id, new Vector2(0f, -5f)), Is.EqualTo(DropResult.Sold));
                    var net = fixture.Economy.Gold - startingGold;
                    Assert.That(net, Is.LessThan(0));
                    if (tierNet.HasValue) Assert.That(net, Is.EqualTo(tierNet.Value));
                    tierNet = net;
                }

                Assert.That(tierNet.Value, Is.LessThan(previousNet));
                previousNet = tierNet.Value;
            }
        }

        [Test]
        public void AC10TwentySpeedCardsKeepIntervalPositive()
        {
            var state = new UpgradeState();
            for (var i = 0; i < 20; i++) state.AddGain(AxisKind.S, UpgradeTuning.UpgradeEffect(1));
            Assert.That(UpgradeTuning.AttackInterval(0.8f, state), Is.GreaterThan(0f));
        }

        [Test]
        public void AC11RollAndThreeUpgradesTrackTotalInvested()
        {
            var fixture = CreateBoard();
            Assert.That(fixture.Board.RollRandomTower(20), Is.True);
            var tower = fixture.Board.GetTowerAtSlot(0);
            foreach (var cost in new[] { 40, 88, 194 })
            {
                Assert.That(fixture.Board.TryBeginUpgrade(0), Is.True);
                fixture.Board.EndUpgrade(0, true, cost);
            }
            Assert.That(tower.TotalInvested, Is.EqualTo(342));
            Assert.That(tower.Tier, Is.EqualTo(3));
        }

        [Test]
        public void AC19SixFixedSlotsSwapWithoutMergeOrTierChange()
        {
            var fixture = CreateBoard();
            for (var i = 0; i < SlotLayout.Count; i++) Assert.That(fixture.Board.RollRandomTower(20), Is.True);
            Assert.That(fixture.Board.IsFull, Is.True);
            Assert.That(fixture.Board.RollRandomTower(20), Is.False);

            var first = fixture.Board.GetTowerAtSlot(0);
            var second = fixture.Board.GetTowerAtSlot(1);
            Assert.That(fixture.Board.ResolveDrop(first.Id, SlotLayout.WorldOf(1)), Is.EqualTo(DropResult.Swapped));
            Assert.That(fixture.Board.GetTowerAtSlot(0), Is.SameAs(second));
            Assert.That(fixture.Board.GetTowerAtSlot(1), Is.SameAs(first));
            Assert.That(first.Tier, Is.Zero);
            Assert.That(second.Tier, Is.Zero);
        }

        [Test]
        public void BranchGraphCoversEighteenIdsAndPreservesPrimaryPathWhenSiblingGranted()
        {
            var state = new UpgradeState();
            state.AddBranch(0, UpgradeTuning.BranchTier1);
            state.AddBranch(UpgradeTuning.GetSiblingBranch(0), UpgradeTuning.BranchTier1);
            Assert.That(state.Branch1, Is.EqualTo(0));
            Assert.That(state.HasBranch(3), Is.True);
            for (var id = 0; id < UpgradeTuning.BranchCount; id++)
            {
                var sibling = UpgradeTuning.GetSiblingBranch(id);
                Assert.That(sibling, Is.InRange(0, UpgradeTuning.BranchCount - 1));
                Assert.That(UpgradeTuning.GetSiblingBranch(sibling), Is.EqualTo(id));
                Assert.That(UpgradeTuning.BranchExpectedOutputRatio(id), Is.InRange(1.8f, 2.2f), "branch " + id);
            }
            Assert.That(UpgradeTuning.BranchPowerRatio, Is.InRange(1.8f, 2.2f));
        }

        [Test]
        public void BranchTiersStayWithinReachableRange()
        {
            // #29 R8a — 목표 도달권(W10~15) 타워당 평균 강화 2.10회.
            // 문턱이 이보다 높으면 갈래 18종이 도달 불가 구간으로 넘어간다 (2026-08-02 P0-2).
            Assert.That(UpgradeTuning.BranchTier1, Is.EqualTo(2));
            Assert.That(UpgradeTuning.BranchTier2, Is.EqualTo(4));
            Assert.That(UpgradeTuning.BranchTier2, Is.GreaterThan(UpgradeTuning.BranchTier1));
        }


        [Test]
        public void test_all_slots_engage_same_frame()
        {
            var fixture = CreateBoard();
            for (var slot = 0; slot < SlotLayout.Count; slot++)
            {
                Assert.That(fixture.Board.RollRandomTower(20), Is.True);
            }

            var combat = fixture.Board.gameObject.AddComponent<TowerCombat>();
            combat.Configure(fixture.Board, null, null, null);
            var findTarget = typeof(TowerCombat).GetMethod("FindTarget", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(findTarget, Is.Not.Null);
            var enemy = new EnemyRuntime
            {
                Id = 1,
                Definition = new EnemyDefinition { MaxHp = 100f },
                Hp = 100f,
                Position = new Vector2(WaveSystem.DefaultLaneHalfWidth, fixture.Board.GetBaseBoundaryY() + 2.5f)
            };
            var enemies = new List<EnemyRuntime> { enemy };

            for (var slot = 0; slot < SlotLayout.Count; slot++)
            {
                var tower = fixture.Board.GetTowerAtSlot(slot);
                var captured = findTarget.Invoke(combat, new object[] { tower, fixture.Board.GetDefinition(tower), enemies });
                Assert.That(captured, Is.SameAs(enemy), "slot " + slot);
            }
        }

        [Test]
        public void test_range_shorter_than_lane()
        {
            var fixture = CreateBoard();
            Assert.That(fixture.Board.GetLaneLength(), Is.EqualTo(7.13f).Within(0.001f));
            Assert.That(Definitions()[0].Range, Is.LessThan(fixture.Board.GetLaneLength()));
        }

        [Test]
        public void test_range_upgrade_scales_damage_linearly()
        {
            const float enemySpeed = 1f;
            const float damagePerSecond = 10f;
            var baselineRange = UpgradeTuning.TowerRange(3f, new UpgradeState());
            var upgradedRange = UpgradeTuning.TowerRange(3f, new UpgradeState { RGain = 0.5f });
            var baselineDamage = baselineRange / enemySpeed * damagePerSecond;
            var upgradedDamage = upgradedRange / enemySpeed * damagePerSecond;
            Assert.That(upgradedDamage / baselineDamage, Is.InRange(1.47f, 1.53f));
        }

        [Test]
        public void test_saturated_tower_excludes_range_gain_cards()
        {
            var fixture = CreateUpgradeFixture();
            var tower = fixture.Board.GetTowerAtSlot(0);
            tower.Upgrade.RGain = 1.4f;
            Assert.That(UpgradeTuning.IsRangeSaturated(tower, fixture.Board.GetDefinition(tower).Range, fixture.Board.GetLaneLength()), Is.True);
            Assert.That(UpgradeTuning.CardCount, Is.EqualTo(16));

            var drawCards = typeof(TowerUpgradeSystem).GetMethod("DrawCards", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(drawCards, Is.Not.Null);
            var rangeLossSeen = false;
            for (var draw = 0; draw < 1000; draw++)
            {
                drawCards.Invoke(fixture.Upgrades, new object[] { tower, 1 });
                foreach (var option in fixture.Upgrades.Options)
                {
                    Assert.That(option.GainAxis, Is.Not.EqualTo(AxisKind.R));
                    rangeLossSeen |= option.LossAxis == AxisKind.R;
                }
            }
            Assert.That(rangeLossSeen, Is.True);
        }

        [Test]
        public void test_range_loss_restores_card_pool()
        {
            var fixture = CreateUpgradeFixture();
            var tower = fixture.Board.GetTowerAtSlot(0);
            tower.Upgrade.RGain = 1.4f;
            tower.Upgrade.AddCut(AxisKind.R);
            Assert.That(UpgradeTuning.IsRangeSaturated(tower, fixture.Board.GetDefinition(tower).Range, fixture.Board.GetLaneLength()), Is.False);

            var drawCards = typeof(TowerUpgradeSystem).GetMethod("DrawCards", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(drawCards, Is.Not.Null);
            var rangeGainSeen = false;
            for (var draw = 0; draw < 1000 && !rangeGainSeen; draw++)
            {
                drawCards.Invoke(fixture.Upgrades, new object[] { tower, 1 });
                foreach (var option in fixture.Upgrades.Options) rangeGainSeen |= option.GainAxis == AxisKind.R;
            }
            Assert.That(rangeGainSeen, Is.True);
        }

        [Test]
        public void test_slot_position_does_not_affect_output()
        {
            var fixture = CreateBoard();
            var outputs = new float[SlotLayout.Count];
            for (var slot = 0; slot < SlotLayout.Count; slot++)
            {
                Assert.That(fixture.Board.RollRandomTower(20), Is.True);
                var tower = fixture.Board.GetTowerAtSlot(slot);
                var definition = fixture.Board.GetDefinition(tower);
                var engagementSeconds = UpgradeTuning.TowerRange(definition.Range, tower.Upgrade);
                outputs[slot] = engagementSeconds / definition.FireInterval * definition.Damage;
            }

            for (var slot = 1; slot < outputs.Length; slot++)
            {
                var relativeDifference = Mathf.Abs(outputs[slot] - outputs[0]) / outputs[0];
                Assert.That(relativeDifference, Is.LessThanOrEqualTo(0.02f), "slot " + slot);
            }
        }

        private (BoardSystem Board, EconomySystem Economy) CreateBoard()
        {
            var root = new GameObject("BoardSlotUpgradeTests");
            cleanup.Add(root);
            var board = root.AddComponent<BoardSystem>();
            var economy = root.AddComponent<EconomySystem>();
            board.Configure(Definitions(), null, null, economy);
            economy.ResetRun();
            return (board, economy);
        }

        private (BoardSystem Board, EconomySystem Economy, TowerUpgradeSystem Upgrades) CreateUpgradeFixture()
        {
            var fixture = CreateBoard();
            var upgrades = fixture.Board.gameObject.AddComponent<TowerUpgradeSystem>();
            Assert.That(fixture.Board.RollRandomTower(20), Is.True);
            upgrades.Configure(fixture.Board, fixture.Economy, null);
            return (fixture.Board, fixture.Economy, upgrades);
        }

        private static TowerDefinition[] Definitions()
        {
            return new[]
            {
                new TowerDefinition { Faction = TowerFaction.Alley, Color = Color.white, Damage = 10f, FireInterval = 0.5f, Range = 3f },
                new TowerDefinition { Faction = TowerFaction.Sniper, Color = Color.white, Damage = 10f, FireInterval = 0.5f, Range = 3f },
                new TowerDefinition { Faction = TowerFaction.Witch, Color = Color.white, Damage = 10f, FireInterval = 0.5f, Range = 3f }
            };
        }
    }
}
