using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using BigInteger = System.Numerics.BigInteger;
using Object = UnityEngine.Object;

namespace ChaosDice.Tests
{
    public sealed class AugmentUpgradeTransactionTests
    {
        private GameObject owner;
        private EconomySystem economy;
        private RuleDraftSystem rules;
        private BoardSystem board;
        private TowerUpgradeSystem upgrades;
        [SetUp] public void Setup()
        {
            owner=new GameObject("AugmentUpgradeTransaction");owner.SetActive(false);
            economy=owner.AddComponent<EconomySystem>();rules=owner.AddComponent<RuleDraftSystem>();
            board=owner.AddComponent<BoardSystem>();upgrades=owner.AddComponent<TowerUpgradeSystem>();
            rules.ResetRun();typeof(RuleDraftSystem).GetField("allRules",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(rules,RuleDraftSystem.CreateDefaultRules());
            economy.Configure(rules);economy.ResetRun();economy.AddGold(100000);
            board.Configure(new[]{new TowerDefinition{Faction=TowerFaction.Alley,Range=3}},null,rules,economy);
            typeof(TowerUpgradeSystem).GetProperty("PersistPending",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(upgrades,false);
            upgrades.Configure(board,economy,rules);rules.BeginPreparation(1,economy.Gold,0);
        }
        [TearDown] public void Teardown()=>Object.DestroyImmediate(owner);
        private TowerInstance Tower(int tier=0)
        {
            Assert.That(board.TryAddTower(TowerFaction.Alley,100),Is.True);
            var tower=board.Towers.Last();tower.Tier=tier;return tower;
        }
        [Test] public void SameQuoteIsPaidAndRefundIsVisibleAsNetInvestmentBeforeBoardEvent()
        {
            var tower=Tower();Tower(4);rules.DebugGrantRuleById(26);rules.DebugGrantRuleById(41);rules.DebugGrantRuleById(23);
            rules.Preparation.ReserveStraight();Assert.That(upgrades.BeginUpgrade(tower.Slot),Is.True);
            var quote=upgrades.GetQuotedCost();var before=economy.Gold;Assert.That(upgrades.ConfirmPayment(),Is.True);
            Assert.That((BigInteger)(before-economy.Gold),Is.EqualTo(quote));
            BigInteger observed=-1;void Observe(TowerInstance changed){if(changed.Id==tower.Id)observed=changed.TotalInvested;}
            BoardSystem.TowerUpgraded+=Observe;
            try {Assert.That(upgrades.SelectOption(0),Is.True);} finally {BoardSystem.TowerUpgraded-=Observe;}
            var expected=100+quote-quote*30/100;
            Assert.That(tower.TotalInvested,Is.EqualTo(expected));Assert.That(observed,Is.EqualTo(expected));
            Assert.That(board.GetSellRefund(tower),Is.EqualTo(expected*70/100));Assert.That(rules.Preparation.RefundReserved,Is.False);
        }
        [Test] public void GiftIsNormalOnlyDoesNotIncreaseTierOrRepeatPaidEventsAndPreservesMatching()
        {
            var tower=Tower(2);foreach(var id in new[]{25,28,37,41})rules.DebugGrantRuleById(id);
            rules.Preparation.ReserveMatching(5);rules.Preparation.ReserveStraight();
            Assert.That(upgrades.BeginUpgrade(tower.Slot),Is.True);Assert.That(upgrades.ConfirmPayment(),Is.True);
            if(upgrades.Phase==UpgradePhase.BranchSelecting)Assert.That(upgrades.SelectOption(0),Is.True);
            Assert.That(upgrades.Phase,Is.EqualTo(UpgradePhase.GiftSelecting));Assert.That(tower.Tier,Is.EqualTo(3));
            Assert.That(upgrades.Options.All(x=>x!=null&&!x.IsSummon&&x.Kind!=UpgradeCardKind.Branch),Is.True);
            var investment=tower.TotalInvested;var gold=economy.Gold;
            var mastery=rules.RuntimeState.Get(RuleRuntimeScope.Tower,25,tower.Id).StackCount;
            Assert.That(board.TrySellTower(tower.Id),Is.False);
            Assert.That(upgrades.SelectOption(0),Is.True);Assert.That(tower.Tier,Is.EqualTo(3));
            Assert.That(tower.TotalInvested,Is.EqualTo(investment));Assert.That(economy.Gold,Is.EqualTo(gold));
            Assert.That(rules.RuntimeState.Get(RuleRuntimeScope.Tower,25,tower.Id).StackCount,Is.EqualTo(mastery));
            Assert.That(rules.Preparation.MatchingReservation,Is.EqualTo(5));Assert.That(rules.Preparation.HasPending,Is.False);
        }
        [Test] public void FailedPaymentDoesNotConsumeMatchingRefundOrChangeInvestment()
        {
            var tower=Tower();rules.DebugGrantRuleById(37);rules.DebugGrantRuleById(41);
            rules.Preparation.ReserveMatching(4);rules.Preparation.ReserveStraight();economy.TrySpendGold(economy.Gold);
            Assert.That(upgrades.BeginUpgrade(tower.Slot),Is.True);Assert.That(upgrades.ConfirmPayment(),Is.False);
            Assert.That(rules.Preparation.MatchingReservation,Is.EqualTo(4));Assert.That(rules.Preparation.RefundReserved,Is.True);
            Assert.That(tower.TotalInvested,Is.EqualTo((BigInteger)100));Assert.That(upgrades.CancelQuote(),Is.True);
        }
        [Test] public void MixedDraftRemainsPrepaidAndCannotBeClosedAfterReveal()
        {
            Tower();var before=economy.Gold;var cost=upgrades.GetNextDraftCost(1);
            Assert.That(upgrades.BeginDraft(1),Is.True);Assert.That((BigInteger)(before-economy.Gold),Is.EqualTo(cost));
            Assert.That(upgrades.PaymentSource,Is.EqualTo(UpgradePaymentSource.PaidMixedDraft));
            Assert.That(upgrades.CancelQuote(),Is.False);Assert.That(upgrades.CanClose,Is.False);
        }
        [Test] public void PendingResumeAfterCombatIncomePreservesActualBalanceAndCommitsOnce()
        {
            const string key="ChaosDice.Run.PendingTowerUpgrade";var existed=PlayerPrefs.HasKey(key);var backup=PlayerPrefs.GetString(key);
            var random=Random.state;
            try
            {
                typeof(TowerUpgradeSystem).GetProperty("PersistPending",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(upgrades,true);
                var tower=Tower();Assert.That(upgrades.BeginUpgrade(tower.Slot)&&upgrades.ConfirmPayment(),Is.True);
                var offered=upgrades.Options.Select(x=>x.Id).ToArray();economy.AddGold(99);var actual=economy.Gold;var rng=Random.state;
                var resumed=owner.AddComponent<TowerUpgradeSystem>();resumed.Configure(board,economy,rules);
                Assert.That(resumed.PendingRestoreBlocked,Is.False);Assert.That(resumed.Phase,Is.EqualTo(UpgradePhase.Presenting));
                Assert.That(economy.Gold,Is.EqualTo(actual));Assert.That(Random.state,Is.EqualTo(rng));CollectionAssert.AreEqual(offered,resumed.Options.Select(x=>x.Id));
                Assert.That(upgrades.SelectOption(0),Is.True);var tier=tower.Tier;Assert.That(resumed.SelectOption(0),Is.False);Assert.That(tower.Tier,Is.EqualTo(tier));
            }
            finally {Random.state=random;if(existed)PlayerPrefs.SetString(key,backup);else PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}
        }
        [TestCase("version")] [TestCase("identity")] [TestCase("presence")]
        public void InvalidPendingCheckpointPreservesOriginalAndDoesNotOverwriteLiveMoney(string corruption)
        {
            const string key="ChaosDice.Run.PendingTowerUpgrade";var existed=PlayerPrefs.HasKey(key);var backup=PlayerPrefs.GetString(key);
            var random=Random.state;
            try
            {
                typeof(TowerUpgradeSystem).GetProperty("PersistPending",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(upgrades,true);
                var tower=Tower();rules.Preparation.ReserveMatching(4);rules.Preparation.ReserveStraight();
                Assert.That(upgrades.BeginUpgrade(tower.Slot)&&upgrades.ConfirmPayment(),Is.True);
                var type=typeof(TowerUpgradeSystem).GetNestedType("PendingUpgradeData",BindingFlags.NonPublic);
                var data=JsonUtility.FromJson(SaveManager.ReadPendingTowerUpgrade(),type);
                var ledger=(AugmentPreparationLedger.SaveData)type.GetField("Ledger").GetValue(data);
                if(corruption=="version")ledger.Version=1;
                else if(corruption=="identity")ledger.RunId=System.Guid.NewGuid().ToString("N");
                else ledger.HasPendingTransaction=false; // Do not turn a real payment into absence.
                var original=JsonUtility.ToJson(data);SaveManager.WritePendingTowerUpgrade(original);
                economy.AddGold(99);var balance=economy.Gold;var investment=tower.TotalInvested;
                var live=rules.Preparation;var transaction=live.Pending.Id;var rng=Random.state;
                UnityEngine.TestTools.LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("Pending upgrade restore blocked"));
                var resumed=owner.AddComponent<TowerUpgradeSystem>();resumed.Configure(board,economy,rules);
                Assert.That(resumed.PendingRestoreBlocked,Is.True);Assert.That(SaveManager.ReadPendingTowerUpgrade(),Is.EqualTo(original));
                Assert.That(economy.Gold,Is.EqualTo(balance));Assert.That(tower.TotalInvested,Is.EqualTo(investment));
                Assert.That(rules.Preparation,Is.SameAs(live));Assert.That(live.Pending.Id,Is.EqualTo(transaction));
                Assert.That(live.Pending.Refund,Is.True);Assert.That(live.MatchingReservation,Is.EqualTo(4));
                Assert.That(Random.state,Is.EqualTo(rng));
            }
            finally {Random.state=random;if(existed)PlayerPrefs.SetString(key,backup);else PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}
        }
        [Test] public void LegacyPendingIsPreservedThenExplicitNewRunArchivesItWithoutChangingAccount()
        {
            const string key="ChaosDice.Run.PendingTowerUpgrade",lastKey="ChaosDice.Run.PendingTowerUpgrade.Archive.Last";
            var existed=PlayerPrefs.HasKey(key);var backup=PlayerPrefs.GetString(key);var lastExisted=PlayerPrefs.HasKey(lastKey);var last=PlayerPrefs.GetString(lastKey);
            var meta=SaveManager.LoadMetaGold();var gems=SaveManager.LoadGems();var bell=SaveManager.LoadSilverBell();var high=SaveManager.LoadHighScore();
            var ranks=Enumerable.Range(0,6).SelectMany(id=>Enumerable.Range(0,2).Select(track=>SaveManager.LoadCommanderRank(id,track))).ToArray();
            var numeric=PlayerPrefs.GetString("ChaosDice.Save.NumericV9");string archive=null;
            var raw="{\"Phase\":2,\"TowerId\":7,\"PaidCost\":100,\"TestNonce\":\""+System.Guid.NewGuid().ToString("N")+"\"}";
            try
            {
                SaveManager.WritePendingTowerUpgrade(raw);
                var blocked=owner.AddComponent<TowerUpgradeSystem>();
                UnityEngine.TestTools.LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("Pending upgrade restore blocked"));blocked.Configure(board,economy,rules);
                Assert.That(blocked.PendingRestoreBlocked,Is.True);Assert.That(SaveManager.ReadPendingTowerUpgrade(),Is.EqualTo(raw));
                var priorRun=rules.Preparation.RunId;Assert.That(blocked.TryPrepareExplicitNewRun(),Is.True);archive=SaveManager.LastPendingUpgradeArchiveKey;
                Assert.That(SaveManager.ReadPendingUpgradeArchive(archive),Is.EqualTo(raw));Assert.That(SaveManager.HasPendingTowerUpgrade(),Is.False);
                blocked.ResetRun();rules.ResetRun();Assert.That(blocked.PendingRestoreBlocked,Is.False);Assert.That(rules.Preparation.RunId,Is.Not.EqualTo(priorRun));
                Assert.That(SaveManager.LoadMetaGold(),Is.EqualTo(meta));Assert.That(SaveManager.LoadGems(),Is.EqualTo(gems));Assert.That(SaveManager.LoadSilverBell(),Is.EqualTo(bell));Assert.That(SaveManager.LoadHighScore(),Is.EqualTo(high));
                CollectionAssert.AreEqual(ranks,Enumerable.Range(0,6).SelectMany(id=>Enumerable.Range(0,2).Select(track=>SaveManager.LoadCommanderRank(id,track))));
                Assert.That(PlayerPrefs.GetString("ChaosDice.Save.NumericV9"),Is.EqualTo(numeric));
            }
            finally
            {
                if(archive!=null)PlayerPrefs.DeleteKey(archive);if(lastExisted)PlayerPrefs.SetString(lastKey,last);else PlayerPrefs.DeleteKey(lastKey);
                if(existed)PlayerPrefs.SetString(key,backup);else PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();
            }
        }
        [Test] public void ClearBoundaryWaitsForPaidSelectionAndStartsPreparationOnce()
        {
            var tower=Tower();rules.Preparation.BeginCombat(economy.Gold,board.CurrentNetInvestment,100,false);
            Assert.That(upgrades.BeginUpgrade(tower.Slot)&&upgrades.ConfirmPayment(),Is.True);
            rules.Preparation.CompleteClear(false);rules.EndWaveRuntime();economy.AddGold(80);
            var manager=owner.AddComponent<GameLoopManager>();var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            void Set(string name,object value)=>typeof(GameLoopManager).GetField(name,flags).SetValue(manager,value);
            Set("economy",economy);Set("rules",rules);Set("board",board);Set("upgrades",upgrades);Set("currentWave",(BigInteger)1);
            Set("<State>k__BackingField",GameState.WaveCombat);
            var routine=(System.Collections.IEnumerator)typeof(GameLoopManager).GetMethod("EnterPrepAfterWaveClearDelay",flags).Invoke(manager,new object[]{0L,(BigInteger)1});
            var scale=Time.timeScale;
            try
            {
                Assert.That(routine.MoveNext(),Is.True);Assert.That(routine.MoveNext(),Is.True); // clear delay, then unresolved selection
                Assert.That(manager.State,Is.EqualTo(GameState.WaveCombat));Assert.That(upgrades.SelectOption(0),Is.True);
                var balance=economy.Gold;Assert.That(routine.MoveNext(),Is.False);Assert.That(manager.State,Is.EqualTo(GameState.PrepPhase));
                Assert.That(rules.Preparation.Wave,Is.EqualTo((BigInteger)2));Assert.That(rules.Preparation.B0,Is.EqualTo((BigInteger)balance));
                Assert.That(routine.MoveNext(),Is.False);
            }
            finally {Time.timeScale=scale;}
        }
    }
}
