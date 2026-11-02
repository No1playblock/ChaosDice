using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class CardDraftEconomyTests
    {
        private const string PendingUpgradeKey = "ChaosDice.Run.PendingTowerUpgrade";

        [SetUp]
        public void SetUp() => PlayerPrefs.DeleteKey(PendingUpgradeKey);

        [TearDown]
        public void TearDown() => PlayerPrefs.DeleteKey(PendingUpgradeKey);

        [Test]
        public void DraftCost_UsesRunDrawNumber_AndNineDrawsCost486()
        {
            var owner = new GameObject("CardDraftEconomyTests");
            try
            {
                var economy = owner.AddComponent<EconomySystem>();
                Assert.That(economy.GetDraftCost(1, 1), Is.EqualTo((System.Numerics.BigInteger)(14)));
                Assert.That(economy.GetDraftCost(1, 4), Is.EqualTo((System.Numerics.BigInteger)(44)));
                Assert.That(economy.GetDraftCost(2, 1), Is.EqualTo((System.Numerics.BigInteger)(14)));
                Assert.That(economy.GetDraftCost(2, 4), Is.EqualTo((System.Numerics.BigInteger)(44)));
                var sum = 0;
                var expected = new[] { 14, 24, 34, 44, 54, 64, 74, 84, 94 };
                for (var draw = 1; draw <= 9; draw++)
                {
                    var cost = economy.GetDraftCost(draw, draw);
                    Assert.That(cost, Is.EqualTo((System.Numerics.BigInteger)expected[draw - 1]));
                    sum += checked((int)cost);
                }
                Assert.That(sum, Is.EqualTo(486));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void EmptyBoard_DraftPresentsSummons_AndChargesOnlyOnce()
        {
            var owner = CreateFixture(out _, out var economy, out var upgrades, out var board);
            try
            {
                Assert.That(upgrades.BeginDraft(1), Is.True);
                Assert.That(economy.Gold, Is.EqualTo(136));
                Assert.That(upgrades.Phase, Is.EqualTo(UpgradePhase.DraftPresenting));
                Assert.That(CountOptions(upgrades), Is.EqualTo(3));
                for (var i = 0; i < upgrades.Options.Length; i++)
                {
                    Assert.That(upgrades.Options[i].Kind, Is.EqualTo(UpgradeCardKind.Summon));
                    Assert.That(upgrades.Options[i].TargetSlot, Is.GreaterThanOrEqualTo(0));
                    Assert.That(board.GetTowerAtSlot(upgrades.Options[i].TargetSlot), Is.Null);
                }

                Assert.That(upgrades.BeginDraft(1), Is.False);
                Assert.That(economy.Gold, Is.EqualTo(136));
                var selectedOption = upgrades.Options[0];
                Assert.That(upgrades.SelectOption(0), Is.True);
                Assert.That(upgrades.Phase, Is.EqualTo(UpgradePhase.Idle));
                Assert.That(board.Count, Is.EqualTo(1));
                Assert.That(board.GetTowerAtSlot(selectedOption.TargetSlot).Faction, Is.EqualTo(selectedOption.SummonFaction));
                Assert.That(board.GetTowerAtSlot(selectedOption.TargetSlot).TotalInvested, Is.EqualTo((System.Numerics.BigInteger)(14)));
                Assert.That(upgrades.SelectOption(1), Is.False);
                Assert.That(economy.Gold, Is.EqualTo(136));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)]
        public void PartialBoard_EachSlotUsesAnIndependentKindChoice(int pattern)
        {
            var owner = CreateFixture(out _, out _, out var upgrades, out var board);
            try
            {
                Assert.That(board.DebugPlaceTower(TowerFaction.Alley), Is.True);
                var choices = 0;
                SetDraftChoices(upgrades, () => (pattern & (1 << choices++)) != 0);
                Assert.That(upgrades.BeginDraft(1), Is.True);
                Assert.That(choices, Is.EqualTo(3));
                var identities = new System.Collections.Generic.HashSet<string>();
                for (var i = 0; i < upgrades.Options.Length; i++)
                {
                    var option = upgrades.Options[i];
                    Assert.That(option, Is.Not.Null);
                    Assert.That(option.IsSummon, Is.EqualTo((pattern & (1 << i)) != 0), "Slot " + i);
                    Assert.That(identities.Add(OptionIdentity(option)), Is.True);
                    if (option.IsSummon)
                        Assert.That(board.GetTowerAtSlot(option.TargetSlot), Is.Null);
                    else
                    {
                        Assert.That(option.TargetSlot, Is.EqualTo(0));
                        Assert.That(option.TargetTowerId, Is.EqualTo(board.GetTowerAtSlot(0).Id));
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [TestCase(true)] [TestCase(false)]
        public void ExhaustedOrNullCandidates_FallBackWithoutDuplicatesOrMissingCards(bool preferSummon)
        {
            var summons = new System.Collections.Generic.List<UpgradeOption>
            {
                null,
                new UpgradeOption { Kind = UpgradeCardKind.Summon, SummonFaction = TowerFaction.Alley, TargetSlot = 1 },
                new UpgradeOption { Kind = UpgradeCardKind.Summon, SummonFaction = TowerFaction.Sniper, TargetSlot = 2 }
            };
            var upgrades = new System.Collections.Generic.List<UpgradeOption>
            {
                new UpgradeOption { Id = 1, Kind = UpgradeCardKind.Pure, TargetTowerId = 9, TargetSlot = 0 }
            };
            var choices = 0;
            var draw = typeof(TowerUpgradeSystem).GetMethod("DrawDraftOptions",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var drawn = (UpgradeOption[])draw.Invoke(null, new object[] { summons, upgrades, 3,
                (System.Func<bool>)(() => { choices++; return preferSummon; }), (System.Func<int, int>)(upper => 0) });
            Assert.That(choices, Is.EqualTo(3), "Fallback must not condition subsequent kind flips.");
            Assert.That(drawn.Length, Is.EqualTo(3));
            var identities = new System.Collections.Generic.HashSet<string>();
            foreach (var option in drawn)
            {
                Assert.That(option, Is.Not.Null);
                Assert.That(identities.Add(OptionIdentity(option)), Is.True);
            }
            Assert.That(summons.Count, Is.EqualTo(3), "Drawing must not mutate the caller's candidates.");
            Assert.That(upgrades.Count, Is.EqualTo(1));
        }

        [Test]
        public void FewerThanThreeDistinctCandidates_RejectsDraftWithoutChargingOrCloning()
        {
            var owner = CreateFixture(out _, out var economy, out var upgrades, out var board);
            try
            {
                board.Configure(new[] { new TowerDefinition { Faction = TowerFaction.Alley } }, null, null, economy);
                Assert.That(upgrades.BeginDraft(1), Is.False);
                Assert.That(CountOptions(upgrades), Is.Zero);
                Assert.That(economy.Gold, Is.EqualTo(150));
                Assert.That(upgrades.DraftCount, Is.EqualTo(System.Numerics.BigInteger.Zero));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [Test]
        public void FullBoard_DraftContainsOnlyLegalUpgradeTargets()
        {
            var owner = CreateFixture(out _, out var economy, out var upgrades, out var board);
            try
            {
                for (var i = 0; i < board.Capacity; i++)
                    Assert.That(board.DebugPlaceTower((TowerFaction)(i % 3)), Is.True);

                Assert.That(upgrades.BeginDraft(1), Is.True);
                Assert.That(economy.Gold, Is.EqualTo(136));
                for (var i = 0; i < upgrades.Options.Length; i++)
                {
                    Assert.That(upgrades.Options[i].Kind, Is.Not.EqualTo(UpgradeCardKind.Summon));
                    Assert.That(upgrades.Options[i].TargetSlot, Is.GreaterThanOrEqualTo(0));
                    var resolvedTarget = board.GetTowerAtSlot(upgrades.Options[i].TargetSlot);
                    Assert.That(resolvedTarget, Is.Not.Null);
                    Assert.That(upgrades.Options[i].TargetTowerId, Is.EqualTo(resolvedTarget.Id));
                }

                var target = upgrades.Options[0].TargetSlot;
                Assert.That(upgrades.SelectOption(0), Is.True);
                Assert.That(board.GetTowerAtSlot(target).Tier, Is.EqualTo(1));
                Assert.That(board.GetTowerAtSlot(target).TotalInvested, Is.EqualTo((System.Numerics.BigInteger)(14)));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void DraftWithBranchTierTower_PresentsLegalBranchTarget()
        {
            var owner = CreateFixture(out _, out _, out var upgrades, out var board);
            try
            {
                Assert.That(board.DebugPlaceTower(TowerFaction.Alley), Is.True);
                board.GetTowerAtSlot(0).Tier = UpgradeTuning.BranchTier1 - 1;
                Assert.That(upgrades.BeginDraft(1), Is.True);
                Assert.That(CountOptions(upgrades), Is.EqualTo(3));
                var branchCount = 0;
                for (var i = 0; i < upgrades.Options.Length; i++)
                {
                    if (upgrades.Options[i].Kind == UpgradeCardKind.Branch)
                    {
                        branchCount++;
                        Assert.That(upgrades.Options[i].TargetSlot, Is.EqualTo(0));
                    }
                }
                Assert.That(branchCount, Is.GreaterThanOrEqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void DraftCountSurvivesWaveBoundary_AndRefundUsesSharedInvestment()
        {
            var owner = CreateFixture(out _, out var economy, out var upgrades, out var board);
            try
            {
                Assert.That(upgrades.GetNextDraftCost(1), Is.EqualTo((System.Numerics.BigInteger)(14)));
                Assert.That(upgrades.BeginDraft(1), Is.True);
                var selectedSlot = upgrades.Options[0].TargetSlot;
                Assert.That(upgrades.SelectOption(0), Is.True);
                var tower = board.GetTowerAtSlot(selectedSlot);
                Assert.That(board.GetSellRefund(tower), Is.EqualTo((System.Numerics.BigInteger)(7)));
                Assert.That(upgrades.BeginUpgrade(selectedSlot), Is.True);
                Assert.That(upgrades.BeginSell(), Is.True);
                Assert.That(upgrades.ConfirmSell(), Is.True);
                Assert.That(economy.Gold, Is.EqualTo(143));

                Assert.That(upgrades.BeginDraft(1), Is.True);
                Assert.That(economy.Gold, Is.EqualTo(119));
                Assert.That(upgrades.SelectOption(0), Is.True);
                upgrades.BeginWave(2);
                Assert.That(upgrades.DraftCount, Is.EqualTo((System.Numerics.BigInteger)(2)));
                Assert.That(upgrades.GetNextDraftCost(2), Is.EqualTo((System.Numerics.BigInteger)(34)));
                Assert.That(upgrades.GetNextDraftCost(3), Is.EqualTo((System.Numerics.BigInteger)(34)));
                Assert.That(upgrades.DraftCount, Is.EqualTo((System.Numerics.BigInteger)(2)));
                upgrades.ResetRun();
                Assert.That(upgrades.GetNextDraftCost(3), Is.EqualTo((System.Numerics.BigInteger)(14)));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void DraftPendingCardsRestoreWithoutChargingAgain()
        {
            var owner = CreateFixture(out var board, out var economy, out var upgrades, out _);
            try
            {
                Assert.That(upgrades.BeginDraft(1), Is.True);
                var goldAfterDraw = economy.Gold;
                var firstOption = upgrades.Options[0];
                var restored = owner.AddComponent<TowerUpgradeSystem>();
                restored.Configure(board, economy, null);
                Assert.That(restored.Phase, Is.EqualTo(UpgradePhase.DraftPresenting));
                Assert.That(restored.PaidCost, Is.EqualTo((System.Numerics.BigInteger)(14)));
                Assert.That(economy.Gold, Is.EqualTo(goldAfterDraw));
                Assert.That(CountOptions(restored), Is.EqualTo(3));
                Assert.That(restored.Options[0].TargetSlot, Is.EqualTo(firstOption.TargetSlot));
                Assert.That(restored.Options[0].TargetTowerId, Is.EqualTo(firstOption.TargetTowerId));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void SummonDraft_RevalidatesThePromisedEmptySlotBeforeApplying()
        {
            var owner = CreateFixture(out _, out _, out var upgrades, out var board);
            try
            {
                Assert.That(upgrades.BeginDraft(1), Is.True);
                var targetSlot = upgrades.Options[0].TargetSlot;
                while (board.GetTowerAtSlot(targetSlot) == null)
                    Assert.That(board.DebugPlaceTower(TowerFaction.Alley), Is.True);

                Assert.That(upgrades.SelectOption(0), Is.False);
                Assert.That(upgrades.Phase, Is.EqualTo(UpgradePhase.DraftPresenting));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void InsufficientGold_DoesNotChargeOrAdvanceRunDrawCount()
        {
            var owner = CreateFixture(out _, out var economy, out var upgrades, out _);
            try
            {
                Assert.That(economy.TrySpendGold(economy.Gold - 13), Is.True);
                Assert.That(upgrades.BeginDraft(2), Is.False);
                Assert.That(economy.Gold, Is.EqualTo(13));
                Assert.That(upgrades.DraftCount, Is.EqualTo(System.Numerics.BigInteger.Zero));
                Assert.That(upgrades.GetNextDraftCost(3), Is.EqualTo((System.Numerics.BigInteger)(14)));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [Test]
        public void Starting150_AfterTwoLostGambles_ThreeSummonsLeave58()
        {
            var owner = CreateFixture(out _, out var economy, out var upgrades, out var board);
            try
            {
                Assert.That(economy.StartingGold, Is.EqualTo(150));
                Assert.That(economy.Gold, Is.EqualTo(150));
                owner.SetActive(false);
                var gamble = owner.AddComponent<YahtzeeGambleSystem>();
                gamble.ResetRun();
                var manager = owner.AddComponent<GameLoopManager>();
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(GameLoopManager).GetField("economy", flags).SetValue(manager, economy);
                typeof(GameLoopManager).GetField("gamble", flags).SetValue(manager, gamble);
                typeof(GameLoopManager).GetField("<State>k__BackingField", flags).SetValue(manager, GameState.PrepPhase);
                for (var attempt = 0; attempt < 2; attempt++)
                {
                    Assert.That(gamble.TryOpenGambleEntry(), Is.True);
                    Assert.That(manager.TrySpendGambleStake(10), Is.True);
                    Assert.That(gamble.DebugForceDiceFaces(1, 2, 3, 5, 6), Is.True);
                    var loss = manager.ResolveOpenGamble(10);
                    Assert.That(loss, Is.Not.Null);
                    Assert.That(loss.ReturnAmount, Is.EqualTo(System.Numerics.BigInteger.Zero));
                }
                Assert.That(gamble.GamblesAvailable, Is.Zero);
                for (var draw = 0; draw < 3; draw++)
                {
                    Assert.That(upgrades.BeginDraft(1), Is.True);
                    var summon = System.Array.FindIndex(upgrades.Options, option => option != null && option.IsSummon);
                    Assert.That(summon, Is.GreaterThanOrEqualTo(0));
                    var beforeSelection = economy.Gold;
                    Assert.That(upgrades.SelectOption(summon), Is.True);
                    Assert.That(economy.Gold, Is.EqualTo(beforeSelection));
                }
                Assert.That(board.Count, Is.EqualTo(3));
                Assert.That(upgrades.DraftCount, Is.EqualTo((System.Numerics.BigInteger)(3)));
                Assert.That(economy.Gold, Is.EqualTo(58));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [TestCase(false, 13, false)]
        [TestCase(false, 14, true)]
        [TestCase(true, 23, false)]
        [TestCase(true, 24, true)]
        public void DraftAffordability_UsesTheSameCostForUiQueryAndPurchase(bool drewOnce, int availableGold, bool affordable)
        {
            var owner = CreateFixture(out _, out var economy, out var upgrades, out _);
            try
            {
                if (drewOnce)
                {
                    Assert.That(upgrades.BeginDraft(1), Is.True);
                    Assert.That(upgrades.SelectOption(0), Is.True);
                }
                economy.TrySpendGold(economy.Gold - availableGold);
                owner.SetActive(false);
                var manager = owner.AddComponent<GameLoopManager>();
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(GameLoopManager).GetField("economy", flags).SetValue(manager, economy);
                typeof(GameLoopManager).GetField("upgrades", flags).SetValue(manager, upgrades);
                typeof(GameLoopManager).GetField("<State>k__BackingField", flags).SetValue(manager, GameState.PrepPhase);
                var count = upgrades.DraftCount;
                var price = drewOnce ? 24 : 14;
                Assert.That(manager.GetDraftCost(), Is.EqualTo((System.Numerics.BigInteger)(price)));
                Assert.That(manager.CanDrawDraft(), Is.EqualTo(affordable));
                Assert.That(upgrades.BeginDraft(2), Is.EqualTo(affordable));
                Assert.That(economy.Gold, Is.EqualTo(affordable ? availableGold - price : availableGold));
                Assert.That(upgrades.DraftCount, Is.EqualTo((System.Numerics.BigInteger)(count + (affordable ? 1 : 0))));
                Assert.That(manager.GetDraftCost(), Is.EqualTo((System.Numerics.BigInteger)(price + (affordable ? 10 : 0))));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [Test]
        public void InsufficientGambleStake_DoesNotSpendGoldOrCharges()
        {
            var owner = CreateFixture(out _, out var economy, out _, out _);
            try
            {
                economy.TrySpendGold(economy.Gold - 9);
                owner.SetActive(false);
                var gamble = owner.AddComponent<YahtzeeGambleSystem>();
                gamble.ResetRun();
                var manager = owner.AddComponent<GameLoopManager>();
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(GameLoopManager).GetField("economy", flags).SetValue(manager, economy);
                typeof(GameLoopManager).GetField("gamble", flags).SetValue(manager, gamble);
                typeof(GameLoopManager).GetField("<State>k__BackingField", flags).SetValue(manager, GameState.PrepPhase);
                var charges = gamble.GamblesAvailable;
                Assert.That(manager.GambleGold(10), Is.Null);
                Assert.That(economy.Gold, Is.EqualTo(9));
                Assert.That(gamble.GamblesAvailable, Is.EqualTo(charges));
                Assert.That(gamble.TryOpenGambleEntry(), Is.True);
                Assert.That(manager.TrySpendGambleStake(10), Is.False);
                Assert.That(economy.Gold, Is.EqualTo(9));
                Assert.That(gamble.GamblesAvailable, Is.EqualTo(charges));
                Assert.That(gamble.HasOpenGambleEntry, Is.True);
            }
            finally { Object.DestroyImmediate(owner); }
        }

        private static int CountOptions(TowerUpgradeSystem upgrades)
        {
            var count = 0;
            for (var i = 0; i < upgrades.Options.Length; i++)
                if (upgrades.Options[i] != null) count++;
            return count;
        }

        private static string OptionIdentity(UpgradeOption option) =>
            option.Kind + ":" + option.Id + ":" + option.BranchId + ":" + option.SummonFaction + ":" + option.TargetTowerId + ":" + option.TargetSlot;

        private static void SetDraftChoices(TowerUpgradeSystem upgrades, System.Func<bool> chooseSummon) =>
            typeof(TowerUpgradeSystem).GetField("draftSummonChoice", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(upgrades, chooseSummon);

        private static GameObject CreateFixture(
            out BoardSystem board,
            out EconomySystem economy,
            out TowerUpgradeSystem upgrades,
            out BoardSystem ignoredBoard)
        {
            var owner = new GameObject("CardDraftEconomyFixture");
            economy = owner.AddComponent<EconomySystem>();
            board = owner.AddComponent<BoardSystem>();
            upgrades = owner.AddComponent<TowerUpgradeSystem>();
            ignoredBoard = board;
            var definitions = new[]
            {
                new TowerDefinition { Faction = TowerFaction.Alley },
                new TowerDefinition { Faction = TowerFaction.Sniper },
                new TowerDefinition { Faction = TowerFaction.Witch }
            };

            economy.ResetRun();
            board.Configure(definitions, null, null, economy);
            board.ResetRun();
            upgrades.Configure(board, economy, null);
            upgrades.BeginWave(1);
            var choice = 0;
            SetDraftChoices(upgrades, () => choice++ % 2 == 0);
            return owner;
        }
    }
}
