using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice.Tests
{
    public sealed class AugmentReworkLedgerTests
    {
        private static AugmentPreparationLedger Prep(int gold = 1000, int investment = 0, bool couponOwned = false)
        {
            var ledger = new AugmentPreparationLedger();
            ledger.BeginPreparation(1, gold, investment, couponOwned); return ledger;
        }
        private static void GiveCoupon(AugmentPreparationLedger ledger)
        {
            ledger.BeginCombat(ledger.Gold, ledger.Investment, 300, false);
            ledger.CompleteClear(true); ledger.EndCombat();
            ledger.BeginPreparation(2, ledger.Gold, ledger.Investment, true);
        }
        [TestCase(1000, false, 500)] [TestCase(1000, true, 700)] [TestCase(392, true, 274)]
        public void SaleUsesFinalNetInvestment(int investment, bool merchant, int expected)
            => Assert.That(AugmentPreparationLedger.Sale(investment, merchant), Is.EqualTo((BigInteger)expected));

        [Test] public void ExactCombinedQuoteRefundAndSaleDoesNotManufactureMoney()
        {
            var ledger = Prep(couponOwned: true); GiveCoupon(ledger);
            var quote = ledger.Quote(1000, true, true, true);
            Assert.That(quote.Payable, Is.EqualTo((BigInteger)560)); // independent decimal golden: 1000*.8*.7
            ledger.ReserveStraight(); ledger.BeginPaidUpgrade(quote, 8, false);
            Assert.That(ledger.RequestedRefund, Is.EqualTo((BigInteger)168));
            ledger.CompletePaidUpgrade(168, false);
            Assert.That(ledger.Spending, Is.EqualTo((BigInteger)392));
            Assert.That(AugmentPreparationLedger.Sale(392, true) + 168, Is.EqualTo((BigInteger)442));
            Assert.That(ledger.Quote(1001, true, true, false).Payable, Is.EqualTo((BigInteger)801));
        }
        [Test] public void QuoteRoundsOnlyOnceAndDoesNotCapUnpayableCost()
        {
            var ledger = Prep(couponOwned: true); GiveCoupon(ledger);
            Assert.That(ledger.Quote(2, true, true, true).Payable, Is.EqualTo((BigInteger)2));
            Assert.That(ledger.Quote(1001, true, true, true).Payable, Is.EqualTo((BigInteger)561));
            var huge = BigInteger.Parse("1000000000000000000000000000000000000");
            Assert.That(ledger.Quote(huge, true, true, true).Payable.ToString(), Is.EqualTo("560000000000000000000000000000000000"));
        }
        [TestCase(1,20)] [TestCase(3,60)] [TestCase(5,100)]
        public void OnesUsesStakeAndSingleFloor(int ones, int expected)
        {
            Assert.That(AugmentPreparationLedger.OnesReward(1000, ones), Is.EqualTo((BigInteger)expected));
            Assert.That(AugmentPreparationLedger.OnesReward(1, ones), Is.Zero);
        }
        [TestCase(1000,20)] [TestCase(5000,100)] [TestCase(20000,400)]
        public void AssetClearHasNoCashOrInterestCap(int investment, int expected)
            => Assert.That(AugmentPreparationLedger.ClearAssetReward(investment), Is.EqualTo((BigInteger)expected));

        [Test] public void MatchingAmplifiesIncrementAndOnlyPaidNormalConsumes()
        {
            var ledger = Prep(); ledger.ReserveMatching(3); ledger.ReserveMatching(2);
            Assert.That(ledger.AmplifyGain(1.60f, true), Is.EqualTo(1.78f).Within(.000001f));
            Assert.That(ledger.AmplifyGain(1.6915f, true), Is.EqualTo(1.89895f).Within(.000001f));
            Assert.That(ledger.AmplifyGain(1.60f, false), Is.EqualTo(1.60f));
            ledger.ReserveMatching(5); ledger.ReserveMatching(4);
            Assert.That(ledger.MatchingReservation, Is.EqualTo(5));
            ledger.BeginPaidUpgrade(ledger.Quote(100, false, false, false), 1, true);
            ledger.CompletePaidUpgrade(0, true);
            Assert.That(ledger.FinishGift(2), Is.False); Assert.That(ledger.FinishGift(1), Is.True);
            Assert.That(ledger.MatchingReservation, Is.EqualTo(5));
            ledger.BeginPaidUpgrade(ledger.Quote(100, false, false, false), 1, false); ledger.CompletePaidUpgrade(0, false);
            Assert.That(ledger.MatchingReservation, Is.Zero);
        }
        [Test] public void CouponRequiresWholeIntervalAndRestoresOnlyAfterActualFullRefund()
        {
            var mid = Prep(); GiveCoupon(mid); Assert.That(mid.Coupon, Is.False); // acquired after interval began
            var ledger = Prep(couponOwned:true); GiveCoupon(ledger); Assert.That(ledger.Coupon, Is.True);
            ledger.ReserveStraight(); ledger.ReserveMatching(4);
            var quote=ledger.Quote(100, false, false, true); ledger.BeginPaidUpgrade(quote, 9, false);
            Assert.That(ledger.Coupon, Is.False); Assert.That(ledger.AbortPaidUpgrade(69), Is.False);
            Assert.That(ledger.AbortPaidUpgrade(70), Is.True);
            Assert.That(ledger.Coupon && ledger.RefundReserved, Is.True);
            Assert.That(ledger.MatchingReservation, Is.EqualTo(4));
        }
        [Test] public void PendingAndCombatUpgradePreventNewCouponWhileFreeGiftDoesNotCountAgain()
        {
            var ledger = Prep(couponOwned:true); ledger.BeginCombat(1000,0,300,false);
            ledger.BeginPaidUpgrade(ledger.Quote(100,false,false,false), 1, false);
            ledger.CompleteClear(true); Assert.That(ledger.Coupon, Is.False);
            ledger.CompletePaidUpgrade(0,false); ledger.EndCombat();
            ledger.BeginPreparation(2,900,100,true); ledger.BeginCombat(900,100,300,false);
            ledger.CompleteClear(true); Assert.That(ledger.Coupon, Is.True);
        }
        [TestCase(200,800,.10f)] [TestCase(500,500,.25f)] [TestCase(800,200,.40f)] [TestCase(1000,0,.50f)] [TestCase(0,0,0f)]
        public void SpendingUsesFinalNetTypedInvestment(int spending, int gold, float expected)
        {
            var ledger=Prep(); ledger.RecordPurchase(spending); ledger.BeginCombat(gold,2000,300,false);
            Assert.That(ledger.ActiveSpender.ToSingle(),Is.EqualTo(expected).Within(.000001f));
            ledger.UpdateGold(9000);Assert.That(ledger.ActiveSpender.ToSingle(),Is.EqualTo(expected).Within(.000001f));
            ledger.EndCombat();Assert.That(ledger.ActiveSpender.ToSingle(),Is.Zero);
        }
        [TestCase(500,.08f)] [TestCase(2000,.20f)] [TestCase(6000,.30f)]
        public void RichBonusTracksBothGoldAndInvestment(int gold,float expected)
        {var ledger=Prep(gold,2000);Assert.That(ledger.RichBonus.ToSingle(),Is.EqualTo(expected).Within(.000001f));ledger.UpdateInvestment(0);Assert.That(ledger.RichBonus.ToSingle(),Is.EqualTo(.4f));}
        [TestCase(100,.06f)] [TestCase(300,.18f)] [TestCase(500,.30f)] [TestCase(1000,.60f)]
        public void AlchemyUsesActualPrincipalLoss(int loss,float expected)
        {
            var ledger=Prep();ledger.RecordFinalGamble(1,1000,1000-loss);ledger.RecordFinalGamble(1,1000,0);
            ledger.BeginCombat(1000-loss,0,300,false);Assert.That(ledger.ActiveAlchemy.ToSingle(),Is.EqualTo(expected).Within(.000001f));
        }
        [Test] public void SpendingDoesNotLowerB0AndProfitDoesNotClearMaximumLoss()
        {
            var ledger=Prep();ledger.RecordPurchase(800);ledger.UpdateGold(200);
            Assert.That(ledger.BeginPreparation(1,200,800,false),Is.False);
            ledger.RecordFinalGamble(1,200,190);ledger.RecordFinalGamble(2,190,690);
            ledger.BeginCombat(690,800,300,false);
            Assert.That(ledger.ActiveAlchemy.ToSingle(),Is.EqualTo(.006f).Within(.000001f));
            Assert.That(ledger.BrinkActive,Is.False);
        }
        [Test] public void BrinkUsesNetLossAndLatchesOffAfterFullOvershootReward()
        {
            var ledger=Prep();ledger.RecordFinalGamble(1,1000,200);ledger.BeginCombat(200,0,300,true);
            Assert.That(ledger.BrinkActive,Is.True);
            var mods=RuleMods.Identity();var runtime=new RuleRuntimeState{Preparation=ledger};
            new BrinkBehavior().ContributeMods(new RuleContext(new RuleDefinition{RuleId=66},runtime),ref mods);
            Assert.That(mods.KillRewardMultiplier,Is.EqualTo(3f));ledger.UpdateGold(350);Assert.That(ledger.BrinkActive,Is.False);
            ledger.UpdateGold(1);Assert.That(ledger.BrinkActive,Is.False);
            var spendOnly=Prep();spendOnly.RecordPurchase(800);spendOnly.BeginCombat(200,800,300,true);Assert.That(spendOnly.BrinkActive,Is.False);
            var net=Prep();net.RecordFinalGamble(1,1000,1500);net.RecordFinalGamble(2,1500,900);net.BeginCombat(200,0,300,true);Assert.That(net.BrinkActive,Is.False);
        }
        [Test] public void SnapshotRoundTripPreservesWaveValuesAndDoesNotConsumeReservations()
        {
            var ledger=Prep(couponOwned:true);GiveCoupon(ledger);ledger.ReserveMatching(5);ledger.ReserveStraight();
            ledger.RecordPurchase(500);ledger.RecordFinalGamble(1,1000,500);ledger.BeginCombat(500,2000,300,false);
            ledger.UpdateGold(6000);
            var restored=AugmentPreparationLedger.Restore(JsonUtility.FromJson<AugmentPreparationLedger.SaveData>(JsonUtility.ToJson(ledger.Capture())));
            Assert.That(restored.ActiveSpender.ToSingle(),Is.EqualTo(.25f).Within(.000001f));
            Assert.That(restored.ActiveAlchemy.ToSingle(),Is.EqualTo(.30f).Within(.000001f));
            Assert.That(restored.MatchingReservation,Is.EqualTo(5));Assert.That(restored.RefundReserved && restored.Coupon,Is.True);
            Assert.That(restored.Gold,Is.EqualTo((BigInteger)6000));
        }
        private static AugmentPreparationLedger RoundTrip(AugmentPreparationLedger ledger)
            => AugmentPreparationLedger.Restore(JsonUtility.FromJson<AugmentPreparationLedger.SaveData>(JsonUtility.ToJson(ledger.Capture())));

        [Test] public void EmptyTransactionRoundTripRetainsExplicitAbsence()
        {
            var ledger=Prep();var data=JsonUtility.FromJson<AugmentPreparationLedger.SaveData>(JsonUtility.ToJson(ledger.Capture()));
            Assert.That(data.Version,Is.EqualTo(2));
            Assert.That(data.HasPendingTransaction || data.HasLastCompletedTransaction,Is.False);
            var restored=AugmentPreparationLedger.Restore(data);
            Assert.That(restored.Pending,Is.Null);Assert.That(restored.LastCompleted,Is.Null);
            Assert.That(restored.RunId,Is.EqualTo(ledger.RunId));Assert.That(restored.B0,Is.EqualTo((BigInteger)1000));
            Assert.That(restored.Gold,Is.EqualTo((BigInteger)1000));
        }
        [Test] public void PaidTransactionRoundTripCanCancelOnlyWithFullRefundAndRestoresReservations()
        {
            var ledger=Prep(couponOwned:true);GiveCoupon(ledger);ledger.ReserveStraight();ledger.ReserveMatching(4);
            var original=ledger.BeginPaidUpgrade(ledger.Quote(100,false,false,true),9,false);
            var restored=RoundTrip(ledger);
            Assert.That(restored.Pending.Id,Is.EqualTo(original.Id));Assert.That(restored.Pending.Source,Is.EqualTo(UpgradePaymentSource.DirectPaidUpgrade));
            Assert.That(restored.Coupon,Is.False);Assert.That(restored.RefundReserved,Is.False);
            Assert.That(restored.AbortPaidUpgrade(69),Is.False);Assert.That(restored.Pending,Is.Not.Null);
            Assert.That(restored.AbortPaidUpgrade(70),Is.True);Assert.That(restored.AbortPaidUpgrade(70),Is.False);
            Assert.That(restored.Coupon && restored.RefundReserved,Is.True);Assert.That(restored.MatchingReservation,Is.EqualTo(4));
            Assert.That(RoundTrip(restored).Pending,Is.Null);
        }
        [TestCase(false)] [TestCase(true)]
        public void CompletedTransactionRoundTripRetainsHistoryAndCannotCommitTwice(bool gift)
        {
            var ledger=Prep();ledger.ReserveStraight();ledger.ReserveMatching(5);
            var paid=ledger.BeginPaidUpgrade(ledger.Quote(100,false,false,false),9,gift);
            ledger.CompletePaidUpgrade(30,gift);var restored=RoundTrip(ledger);
            Assert.That(restored.LastCompleted.Id,Is.EqualTo(paid.Id));Assert.That(restored.LastCompleted.Committed,Is.True);
            Assert.That(restored.LastCreditedRefund,Is.EqualTo((BigInteger)30));Assert.That(restored.Spending,Is.EqualTo((BigInteger)70));
            Assert.That(restored.MatchingReservation,Is.EqualTo(gift?5:0));
            Assert.Throws<InvalidOperationException>(()=>restored.CompletePaidUpgrade(30,gift));
            if(gift) {Assert.That(restored.FinishGift(8),Is.False);Assert.That(restored.FinishGift(9),Is.True);Assert.That(restored.FinishGift(9),Is.False);}
            var final=RoundTrip(restored);Assert.That(final.Pending,Is.Null);Assert.That(final.LastCompleted.Id,Is.EqualTo(paid.Id));
        }
        [Test] public void MixedBranchGiftRoundTripPreservesPaymentSourceAndDoesNotRepeatPaidCompletion()
        {
            var ledger=Prep();ledger.ReserveMatching(5);ledger.ReserveStraight();ledger.BeginMixedPayment();
            ledger.CompleteMixedChoice(true,true,9,55);var restored=RoundTrip(ledger);
            Assert.That(restored.Pending.Source,Is.EqualTo(UpgradePaymentSource.PaidMixedDraft));
            Assert.That(restored.Pending.Gift && restored.Pending.Committed,Is.True);
            Assert.That(restored.MatchingReservation,Is.EqualTo(5));Assert.That(restored.RefundReserved,Is.True);
            Assert.Throws<InvalidOperationException>(()=>restored.CompleteMixedChoice(true,true,9,55));
            Assert.That(restored.FinishGift(9),Is.True);Assert.That(RoundTrip(restored).Pending,Is.Null);
        }
        [TestCase(false)] [TestCase(true)]
        public void AbsentTransactionRejectsNonDefaultPayloadRatherThanSilentlyDroppingIt(bool completed)
        {
            var data=Prep().Capture();var corrupt=new UpgradeTransaction{Id=7};
            if(completed)data.LastCompleted=corrupt;else data.Pending=corrupt;
            Assert.Throws<FormatException>(()=>AugmentPreparationLedger.Restore(JsonUtility.FromJson<AugmentPreparationLedger.SaveData>(JsonUtility.ToJson(data))));
            // A payload with only a flag or amount set is not a serializer-created empty object either.
            corrupt.Id=0;corrupt.Paid="0";
            Assert.Throws<FormatException>(()=>AugmentPreparationLedger.Restore(data));
            corrupt.Paid=null;corrupt.Coupon=true;
            Assert.Throws<FormatException>(()=>AugmentPreparationLedger.Restore(data));
        }
        [TestCase(false)] [TestCase(true)]
        public void PresentTransactionRejectsMissingOrDefaultPayload(bool completed)
        {
            var data=Prep().Capture();data.HasPendingTransaction=!completed;data.HasLastCompletedTransaction=completed;
            Assert.Throws<FormatException>(()=>AugmentPreparationLedger.Restore(data));
            if(completed)data.LastCompleted=new UpgradeTransaction();else data.Pending=new UpgradeTransaction();
            Assert.Throws<FormatException>(()=>AugmentPreparationLedger.Restore(data));
        }
        [TestCase(1)] [TestCase(3)]
        public void UnsupportedTransactionPresenceVersionIsNotGuessedOrMigrated(int version)
        {
            var data=Prep().Capture();data.Version=version;
            Assert.Throws<FormatException>(()=>AugmentPreparationLedger.Restore(data));
        }
        [Test] public void ClearIsIdempotentAndPreparationResetsOnlyOnANewWave()
        {var ledger=Prep();ledger.BeginCombat(1000,2000,300,false);Assert.That(ledger.TryBeginClear(1),Is.True);Assert.That(ledger.TryBeginClear(1),Is.False);ledger.EndCombat();ledger.BeginPreparation(2,1040,2000,false);Assert.That(ledger.B0,Is.EqualTo((BigInteger)1040));}
        [Test] public void ThreeDamageBonusesMultiplyIndependentlyTo195Percent()
        {
            var ledger=Prep();ledger.RecordPurchase(500);ledger.RecordFinalGamble(1,1000,500);ledger.BeginCombat(500,500,100,false);
            var runtime=new RuleRuntimeState{Preparation=ledger};var mods=RuleMods.Identity();
            new SpenderBehavior().ContributeMods(new RuleContext(new RuleDefinition{RuleId=59},runtime),ref mods);
            new RichGuardBehavior().ContributeMods(new RuleContext(new RuleDefinition{RuleId=60},runtime),ref mods);
            new AlchemyBehavior().ContributeMods(new RuleContext(new RuleDefinition{RuleId=61},runtime),ref mods);
            Assert.That(mods.TowerDamageMultiplier,Is.EqualTo(1.95f).Within(.000001f));
        }
        [Test] public void ZeroRefundStillConsumesAndPartialCreditReducesInvestmentByActualOnly()
        {
            var ledger=Prep();ledger.ReserveStraight();ledger.BeginPaidUpgrade(ledger.Quote(1,false,false,false),1,false);
            Assert.That(ledger.RequestedRefund,Is.EqualTo(BigInteger.Zero));ledger.CompletePaidUpgrade(0,false);Assert.That(ledger.RefundReserved,Is.False);
            ledger.ReserveStraight();ledger.BeginPaidUpgrade(ledger.Quote(100,false,false,false),1,true);ledger.CompletePaidUpgrade(7,true);
            Assert.That(ledger.Spending,Is.EqualTo((BigInteger)94));Assert.That(ledger.LastCreditedRefund,Is.EqualTo((BigInteger)7));
            Assert.That(ledger.RefundInPayment,Is.False);
        }
        [Test] public void AmplifiedAlleyMUsesActualPercentagePointsAndFeedbackBaseline()
        {
            var option=new UpgradeOption{Kind=UpgradeCardKind.Pure,GainAxis=AxisKind.M};
            option.GainAmount=1f+(UpgradeTuning.CardGainRatio(AxisKind.M,false)-1f)*1.3f;
            var state=new UpgradeState();state.ApplyCardGain(option,TowerFaction.Alley);
            Assert.That(UpgradeTuning.CritChance(.1f,state),Is.EqualTo(.23f).Within(.000001f));
            Assert.That(UpgradeTuning.CritChance(.1f,state.CreateFeedbackBaseline()),Is.EqualTo(.20f).Within(.000001f));
        }
        [Test] public void All72FallbackRowsKeepThe66HandlerAndSixDataOnlyContract()
        {
            var rows=RuleDraftSystem.CreateDefaultRules();Assert.That(rows.Length,Is.EqualTo(72));
            CollectionAssert.AreEqual(Enumerable.Range(1,72),rows.Select(x=>x.RuleId).OrderBy(x=>x));
            CollectionAssert.AreEquivalent(new[]{4,5,6,40,43,63},rows.Where(x=>string.IsNullOrEmpty(x.BehaviorKey)).Select(x=>x.RuleId));
            foreach(var row in rows.Where(x=>!string.IsNullOrEmpty(x.BehaviorKey))) Assert.That(RuleBehaviorRegistry.IsImplemented(row.BehaviorKey),Is.True,row.RuleId.ToString());
            Assert.That(rows.Count(x=>x.Tier==RuleTier.Silver),Is.EqualTo(19));Assert.That(rows.Count(x=>x.Tier==RuleTier.Gold),Is.EqualTo(28));Assert.That(rows.Count(x=>x.Tier==RuleTier.Platinum),Is.EqualTo(25));
        }
        [Test] public void The31NoExtraPresentationRulesReadWithoutCombatSignalsOrStateWrites()
        {
            var ids=new[]{1,2,3,4,7,8,9,10,12,14,15,17,19,20,21,29,38,39,40,42,43,44,47,48,50,51,53,62,63,64,65};
            foreach(var id in ids) {Assert.That(AugmentPresentationPolicy.HasNoExtraPresentation(id),Is.True);Assert.That(AugmentPresentationPolicy.ShouldSuppressGenericCombatTel(id),Is.True);}
            var owner=new GameObject("NoExtraPresentationRead");owner.SetActive(false);
            var rules=owner.AddComponent<RuleDraftSystem>();var visuals=0;var tells=0;
            void Visual(RuleCombatVisualSignal signal){visuals++;}void Tell(RuleTelSignal signal){tells++;}
            RuleCombatVisuals.Applied+=Visual;RuleEffectDispatcher.OnRuleTel+=Tell;
            try
            {
                var count=rules.RuntimeState.Count;
                foreach(var row in RuleDraftSystem.CreateDefaultRules().Where(x=>ids.Contains(x.RuleId)))
                    Assert.That(RuleNumericFeedback.Read(row,rules,null,null,1000,10,20),Is.Not.Null);
                Assert.That(rules.RuntimeState.Count,Is.EqualTo(count));Assert.That(visuals,Is.Zero);Assert.That(tells,Is.Zero);
            }
            finally {RuleCombatVisuals.Applied-=Visual;RuleEffectDispatcher.OnRuleTel-=Tell;UnityEngine.Object.DestroyImmediate(owner);}
        }
    }
}
