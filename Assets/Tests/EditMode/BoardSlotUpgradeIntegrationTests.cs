using System;
using System.Collections.Generic;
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
            for (var tier = 1; tier <= 3; tier++) focused += UpgradeTuning.UpgradeEffect(tier);
            var focusedTotal = focused + 7f;

            var distributedTotal = SlotLayout.Count * (1f + UpgradeTuning.UpgradeEffect(1));
            var relativeGap = Mathf.Abs(focusedTotal - distributedTotal) / distributedTotal;
            Assert.That(relativeGap, Is.LessThanOrEqualTo(0.02f));
        }

        [Test]
        public void AC6MChannelTargetsTheSameExpectedOutputForAllFactions()
        {
            var state = new UpgradeState { MGain = UpgradeTuning.UpgradeEffect(1) };
            var alleyRatio = UpgradeTuning.ExpectedMultiOutput(state);
            const float baseFalloff = 0.70f;
            var sniperRatio = (1f - baseFalloff) / (1f - UpgradeTuning.SniperFalloff(baseFalloff, state));
            var witchRatio = UpgradeTuning.WitchDuration(3f, state) / 3f;
            var outputs = new[] { alleyRatio, sniperRatio, witchRatio };
            for (var i = 1; i < outputs.Length; i++)
            {
                Assert.That(outputs[i] / outputs[0], Is.InRange(0.95f, 1.05f));
            }
            Assert.That(UpgradeTuning.SniperFalloff(baseFalloff, state), Is.LessThanOrEqualTo(UpgradeTuning.PierceFalloffMax));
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
        public void AC19EightFixedSlotsSwapWithoutMergeOrTierChange()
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
                new TowerDefinition { Faction = TowerFaction.Alley, Color = Color.white },
                new TowerDefinition { Faction = TowerFaction.Sniper, Color = Color.white },
                new TowerDefinition { Faction = TowerFaction.Witch, Color = Color.white }
            };
        }
    }
}
