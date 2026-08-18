using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class TowerSellInUpgradeSheetDirectiveTests
    {
        private const string PendingUpgradeKey = "ChaosDice.Run.PendingTowerUpgrade";

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(PendingUpgradeKey);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(PendingUpgradeKey);
        }

        [Test]
        public void BeginAndCancelSell_OnlyMovesBetweenQuotingAndSelling()
        {
            var owner = CreateFixture(out var board, out var economy, out var upgrades);
            try
            {
                Assert.That(board.RollRandomTower(342), Is.True);
                Assert.That(upgrades.BeginUpgrade(0), Is.True);
                var goldBefore = economy.Gold;

                Assert.That(upgrades.BeginSell(), Is.True);
                Assert.That(upgrades.Phase, Is.EqualTo(UpgradePhase.Selling));
                Assert.That(economy.Gold, Is.EqualTo(goldBefore));
                Assert.That(board.UpgradingSlot, Is.EqualTo(0));

                upgrades.CancelSell();
                Assert.That(upgrades.Phase, Is.EqualTo(UpgradePhase.Quoting));
                Assert.That(economy.Gold, Is.EqualTo(goldBefore));
                Assert.That(board.UpgradingSlot, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void ConfirmSell_RefundsOnce_RemovesTower_AndReleasesUpgradeLock()
        {
            var owner = CreateFixture(out var board, out var economy, out var upgrades);
            var removedCount = 0;
            void CountRemoved(TowerInstance _) => removedCount++;
            BoardSystem.TowerRemoved += CountRemoved;
            try
            {
                Assert.That(board.RollRandomTower(342), Is.True);
                var tower = board.GetTowerAtSlot(0);
                var goldBefore = economy.Gold;
                Assert.That(board.GetSellRefund(tower), Is.EqualTo(171));
                Assert.That(upgrades.BeginUpgrade(0), Is.True);
                Assert.That(upgrades.BeginSell(), Is.True);

                Assert.That(upgrades.ConfirmSell(), Is.True);
                Assert.That(economy.Gold, Is.EqualTo(goldBefore + 171));
                Assert.That(board.Count, Is.Zero);
                Assert.That(removedCount, Is.EqualTo(1));
                Assert.That(board.UpgradingSlot, Is.EqualTo(-1));
                Assert.That(upgrades.Phase, Is.EqualTo(UpgradePhase.Idle));

                Assert.That(upgrades.ConfirmSell(), Is.False);
                Assert.That(economy.Gold, Is.EqualTo(goldBefore + 171));
                Assert.That(removedCount, Is.EqualTo(1));

                Assert.That(board.RollRandomTower(20), Is.True);
                Assert.That(upgrades.BeginUpgrade(0), Is.True);
            }
            finally
            {
                BoardSystem.TowerRemoved -= CountRemoved;
                Object.DestroyImmediate(owner);
            }
        }


        [Test]
        public void ConfirmSell_AllowsASecondTowerToBeSold()
        {
            var owner = CreateFixture(out var board, out var economy, out var upgrades);
            try
            {
                Assert.That(board.RollRandomTower(342), Is.True);
                Assert.That(upgrades.BeginUpgrade(0), Is.True);
                Assert.That(upgrades.BeginSell(), Is.True);
                Assert.That(upgrades.ConfirmSell(), Is.True);
                Assert.That(upgrades.Phase, Is.EqualTo(UpgradePhase.Idle));
                Assert.That(board.Count, Is.Zero);

                Assert.That(board.RollRandomTower(20), Is.True);
                var secondTower = board.GetTowerAtSlot(0);
                var goldBeforeSecondSale = economy.Gold;
                var secondRefund = board.GetSellRefund(secondTower);

                Assert.That(upgrades.BeginUpgrade(0), Is.True);
                Assert.That(upgrades.BeginSell(), Is.True);
                Assert.That(upgrades.ConfirmSell(), Is.True);

                Assert.That(economy.Gold, Is.EqualTo(goldBeforeSecondSale + secondRefund));
                Assert.That(board.Count, Is.Zero);
                Assert.That(board.UpgradingSlot, Is.EqualTo(-1));
                Assert.That(upgrades.Phase, Is.EqualTo(UpgradePhase.Idle));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }


        [Test]
        public void InvalidDrop_NoLongerSellsTower()
        {
            var owner = CreateFixture(out var board, out var economy, out _);
            try
            {
                Assert.That(board.RollRandomTower(342), Is.True);
                var tower = board.GetTowerAtSlot(0);
                var goldBefore = economy.Gold;

                Assert.That(board.ResolveDrop(tower.Id, new Vector2(999f, 999f)), Is.EqualTo(DropResult.Cancelled));
                Assert.That(board.Count, Is.EqualTo(1));
                Assert.That(board.GetTowerAtSlot(0), Is.SameAs(tower));
                Assert.That(economy.Gold, Is.EqualTo(goldBefore));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void SellInput_UsesInputSystemWithoutLegacyInput()
        {
            var path = Path.Combine(
                Application.dataPath,
                "Scripts/ChaosDice/UI/ChaosDiceRuntimeUITowerSell.cs");
            var source = File.ReadAllText(path);

            StringAssert.Contains("using UnityEngine.InputSystem;", source);
            StringAssert.Contains("Keyboard.current", source);
            StringAssert.DoesNotContain("Input.GetKeyDown", source);
        }


        [Test]
        public void SellUi_ReenablesConfirmButtonForEachSellingSession()
        {
            var sellPath = Path.Combine(
                Application.dataPath,
                "Scripts/ChaosDice/UI/ChaosDiceRuntimeUITowerSell.cs");
            var commandPath = Path.Combine(
                Application.dataPath,
                "Scripts/ChaosDice/UI/ChaosDiceRuntimeUIUiCommands.cs");
            var sellSource = File.ReadAllText(sellPath);
            var commandSource = File.ReadAllText(commandPath);

            StringAssert.Contains("if (confirmButton != null) confirmButton.interactable = true;", sellSource);
            StringAssert.Contains("button.interactable = false;", commandSource);
        }


        private static GameObject CreateFixture(
            out BoardSystem board,
            out EconomySystem economy,
            out TowerUpgradeSystem upgrades)
        {
            var owner = new GameObject("TowerSellInUpgradeSheetDirectiveTests");
            economy = owner.AddComponent<EconomySystem>();
            board = owner.AddComponent<BoardSystem>();
            upgrades = owner.AddComponent<TowerUpgradeSystem>();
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
            return owner;
        }
    }
}
