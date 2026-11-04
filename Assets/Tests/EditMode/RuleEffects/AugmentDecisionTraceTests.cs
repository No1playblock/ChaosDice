using NUnit.Framework;
using UnityEngine;
using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice.Tests
{
    public sealed class AugmentDecisionTraceTests
    {
        [TestCase(0,"예약 없음")]
        [TestCase(3,"다음 유료 일반 강화 증가분 예약 +30%")]
        [TestCase(4,"다음 유료 일반 강화 증가분 예약 +50%")]
        [TestCase(5,"다음 유료 일반 강화 증가분 예약 +80%")]
        public void JackpotReservationCopyFollowsConfirmedDiceWithoutMutatingTheReservation(int matching,string expected)
        {
            var owner=new GameObject("JackpotReservationCopy");owner.SetActive(false);
            try
            {
                var rules=owner.AddComponent<RuleDraftSystem>();
                typeof(RuleDraftSystem).GetField("allRules",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(rules,RuleDraftSystem.CreateDefaultRules());
                rules.BeginPreparation(1,1000,0);rules.DebugGrantRuleById(37);
                var dice=matching==5?new[]{1,1,1,1,1}:matching==4?new[]{1,1,1,1,2}:matching==3?new[]{1,1,1,2,3}:new[]{1,2,3,4,5};
                rules.ApplyConfirmedDiceRoll(new GambleResult{Dice=dice,Rank=YahtzeeGambleSystem.EvaluateRank(dice),Stake=100},1,20,0);
                var original=JsonUtility.ToJson(rules.Preparation.Capture());var random=Random.state;
                Assert.That(RuleNumericFeedback.Read(rules.GetRuleById(37),rules,null,null,1000,100,100),Is.EqualTo(expected));
                Assert.That(JsonUtility.ToJson(rules.Preparation.Capture()),Is.EqualTo(original));Assert.That(Random.state,Is.EqualTo(random));
                var lower=new[]{1,1,2,3,4};
                rules.ApplyConfirmedDiceRoll(new GambleResult{Dice=lower,Rank=YahtzeeGambleSystem.EvaluateRank(lower),Stake=100},1,20,0);
                Assert.That(rules.Preparation.MatchingReservation,Is.EqualTo(matching));
            }
            finally {Object.DestroyImmediate(owner);}
        }
        [Test] public void JackpotReservationCopyShowsNoneAfterPaidNormalCompletionAndPreservesBranchGiftReservation()
        {
            var owner=new GameObject("JackpotConsumedCopy");owner.SetActive(false);
            try
            {
                var rules=owner.AddComponent<RuleDraftSystem>();
                typeof(RuleDraftSystem).GetField("allRules",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(rules,RuleDraftSystem.CreateDefaultRules());
                rules.BeginPreparation(1,1000,0);rules.DebugGrantRuleById(37);
                rules.ApplyConfirmedDiceRoll(new GambleResult{Dice=new[]{1,1,1,1,1},Rank=YahtzeeRank.Yahtzee,Stake=100},1,20,0);
                var ledger=rules.Preparation;ledger.BeginPaidUpgrade(ledger.Quote(100,false,false,false),7,true);ledger.CompletePaidUpgrade(0,true);ledger.FinishGift(7);
                Assert.That(RuleNumericFeedback.Read(rules.GetRuleById(37),rules,null,null,1000,100,100),Does.EndWith("+80%"));
                ledger.BeginPaidUpgrade(ledger.Quote(100,false,false,false),7,false);ledger.CompletePaidUpgrade(0,false);
                Assert.That(RuleNumericFeedback.Read(rules.GetRuleById(37),rules,null,null,1000,100,100),Is.EqualTo("예약 없음"));
                Assert.That(ledger.MatchingReservation,Is.Zero);Assert.That(ledger.Gold,Is.EqualTo((BigInteger)1000));
            }
            finally {Object.DestroyImmediate(owner);}
        }
        [TestCase(46,"Jackpot",true)] [TestCase(46,"Jackpot",false)]
        [TestCase(52,"MegaJackpot",true)] [TestCase(52,"MegaJackpot",false)]
        public void ActualProcSnapshotUsesOnlyTheExistingSingleRoll(int id,string key,bool trigger)
        {
            var random=Random.state;
            try
            {
                var frame=new RulePayoutFrame();frame.Reset(false);var initial=Random.state;
                var ignored=Random.value;var expectedState=Random.state;Random.state=initial;
                var rule=new RuleDefinition{RuleId=id,EffectValue=id==46?2f:15f,EffectParam=trigger?1f:0f};
                RuleBehaviorRegistry.TryGet(key,out var behavior);behavior.OnTrigger(new RuleContext(rule,new RuleRuntimeState(),false),new RuleTriggerArgs(payoutFrame:frame,commitState:true));
                Assert.That(Random.state,Is.EqualTo(expectedState));Assert.That(frame.SpikeMultiplier,Is.EqualTo(trigger?rule.EffectValue:1f));
                var frozen=frame.FactorSnapshot();Assert.That(frozen.Length,Is.EqualTo(1));Assert.That(frozen[0].RuleId,Is.EqualTo(id));
                frame.Reset(false);Assert.That(frozen.Length,Is.EqualTo(1));Assert.That(frozen[0].Text,Is.Not.Empty);
            }
            finally {Random.state=random;}
        }
        [Test] public void PreviewProducesNoDecisionSnapshotAndNoRandomDraw()
        {
            var frame=new RulePayoutFrame();frame.Reset(true);var state=Random.state;
            new JackpotBehavior().OnTrigger(new RuleContext(new RuleDefinition{RuleId=46,EffectParam=1,EffectValue=2},new RuleRuntimeState(),false),new RuleTriggerArgs(payoutFrame:frame));
            Assert.That(frame.FactorSnapshot(),Is.Empty);Assert.That(Random.state,Is.EqualTo(state));
        }
        [Test] public void RouletteSnapshotUsesTheResolvedOutcomeAndDoesNotRerollOnRead()
        {
            var random=Random.state;
            try
            {
                var frame=new RulePayoutFrame();frame.Reset(false);var initial=Random.state;
                var draw=Random.value;var expectedState=Random.state;Random.state=initial;
                var expected=RouletteBehavior.ResolveMultiplier(.25f,2f,draw);
                new RouletteBehavior().OnTrigger(new RuleContext(new RuleDefinition{RuleId=67,EffectParam=.25f,EffectValue=2f},new RuleRuntimeState(),false),new RuleTriggerArgs(payoutFrame:frame,commitState:true));
                Assert.That(frame.SpikeMultiplier,Is.EqualTo(expected));var snapshot=frame.FactorSnapshot();
                Assert.That(snapshot.Length,Is.EqualTo(1));Assert.That(snapshot[0].RuleId,Is.EqualTo(67));
                Assert.That(Random.state,Is.EqualTo(expectedState));frame.FactorSnapshot();Assert.That(Random.state,Is.EqualTo(expectedState));
            }
            finally {Random.state=random;}
        }
        [Test] public void BustAndEchoAreRecordedAtTheActualDecision()
        {
            var frame=new RulePayoutFrame();frame.Reset(false);var runtime=new RuleRuntimeState();
            new JackpotOrBustBehavior().OnTrigger(new RuleContext(new RuleDefinition{RuleId=45,EffectValue=.55f},runtime,false),new RuleTriggerArgs(handTier:3,payoutFrame:frame,commitState:true));
            Assert.That(frame.BustMultiplier,Is.Zero);Assert.That(frame.FactorSnapshot()[0].RuleId,Is.EqualTo(45));
            frame.Reset(false);runtime.Set(49,new RuleRuntimeEntry{StackCount=5});
            new HandEchoBehavior().OnTrigger(new RuleContext(new RuleDefinition{RuleId=49,EffectValue=1},runtime,false),new RuleTriggerArgs(handTier:5,payoutFrame:frame,commitState:true));
            Assert.That(frame.PayoutBonusSum,Is.EqualTo(1f));Assert.That(frame.FactorSnapshot()[0].RuleId,Is.EqualTo(49));
        }
        [Test] public void BonanzaKeepsItsExistingRoundingAndRecordsTheCalculation()
        {
            var frame=new RuleDiceRollFrame();frame.Reset(0,5,20,0,0);
            new BonanzaBehavior().OnTrigger(new RuleContext(new RuleDefinition{RuleId=36,RuleName="노다지",EffectValue=.01f},new RuleRuntimeState(),false),new RuleTriggerArgs(dice:new[]{1,2,3,4,5},diceRollFrame:frame));
            Assert.That(frame.GoldReward,Is.EqualTo(BigInteger.One)); // Existing round-to-even of .75; deliberately not floor.
            Assert.That(frame.FactorSnapshot()[0].RuleId,Is.EqualTo(36));
        }
        [Test] public void AuthoredTuningChangesPolicyAndTheShownRates()
        {
            var parameters=AugmentReworkTuning.Create();parameters.SaleRate=new ExactRational(75,100);
            parameters.GrowthDiscount=new ExactRational(10,100);parameters.CouponDiscount=new ExactRational(20,100);
            var ledger=new AugmentPreparationLedger(parameters);ledger.BeginPreparation(1,1000,1000,true);
            ledger.BeginCombat(1000,1000,100,false);ledger.CompleteClear(true);ledger.EndCombat();ledger.BeginPreparation(2,1000,1000,true);
            Assert.That(ledger.SaleRefund(1000,true),Is.EqualTo((BigInteger)750));
            Assert.That(ledger.Quote(1000,true,true,true).Payable,Is.EqualTo((BigInteger)720));
            Assert.That(AugmentRateText.Percent(ledger.Tuning.CouponDiscount),Is.EqualTo("20%"));
        }
        [TestCase(51,1f)] [TestCase(50,1.3f)] [TestCase(49,1.3f)]
        public void CliffPassiveUsesTheInclusiveHpConditionForActualModifiers(int hp,float multiplier)
        {
            var owner=new GameObject("CliffPassive");owner.SetActive(false);
            try
            {
                var rules=owner.AddComponent<RuleDraftSystem>();
                typeof(RuleDraftSystem).GetField("allRules",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(rules,RuleDraftSystem.CreateDefaultRules());
                rules.UpdateBaseHp(hp,100);rules.DebugGrantRuleById(63);Assert.That(rules.TowerDamageMultiplier,Is.EqualTo(multiplier).Within(.000001f));
                rules.UpdateBaseHp(50,100);rules.UpdateBaseHp(51,100);Assert.That(rules.TowerDamageMultiplier,Is.EqualTo(1.3f).Within(.000001f));
                rules.UpdateBaseHp(52,100);Assert.That(rules.TowerDamageMultiplier,Is.EqualTo(1f));
                rules.UpdateBaseHp(100,100);Assert.That(rules.TowerDamageMultiplier,Is.EqualTo(1f));
            }
            finally {Object.DestroyImmediate(owner);}
        }
        [Test] public void InvalidCompletedNonGiftPendingIsRejectedWithoutChangingLiveState()
        {
            var ledger=new AugmentPreparationLedger();ledger.BeginPreparation(1,1000,0,false);ledger.ReserveStraight();
            ledger.BeginPaidUpgrade(ledger.Quote(100,false,false,false),7,false);
            var saved=ledger.Capture();saved.Pending.Committed=true;
            Assert.Throws<System.FormatException>(()=>AugmentPreparationLedger.Restore(saved));
            Assert.That(ledger.Pending.Committed,Is.False);Assert.That(ledger.Gold,Is.EqualTo((BigInteger)1000));Assert.That(ledger.Pending.Refund,Is.True);
        }
        [Test] public void MixedBranchGiftHasItsOwnPaidSourceAndDoesNotConsumeReservations()
        {
            var ledger=new AugmentPreparationLedger();ledger.BeginPreparation(1,1000,0,true);ledger.ReserveMatching(5);ledger.ReserveStraight();
            ledger.BeginMixedPayment();ledger.CompleteMixedChoice(true,true,7,100);
            Assert.That(ledger.Pending.Source,Is.EqualTo(UpgradePaymentSource.PaidMixedDraft));
            Assert.That(ledger.Pending.Committed&&ledger.Pending.Gift,Is.True);Assert.That(ledger.MatchingReservation,Is.EqualTo(5));Assert.That(ledger.RefundReserved,Is.True);
            Assert.That(ledger.FinishGift(7),Is.True);
            Assert.That(ledger.MatchingReservation,Is.EqualTo(5));Assert.That(ledger.RefundReserved,Is.True);
        }
        [TestCase(false)] [TestCase(true)] public void ClearCanWaitForAMixedChoiceWithoutInventingCouponActivity(bool upgrade)
        {
            var ledger=new AugmentPreparationLedger();ledger.BeginPreparation(1,1000,0,true);ledger.BeginCombat(1000,0,100,false);
            ledger.BeginMixedPayment();ledger.CompleteClear(true);ledger.EndCombat();ledger.CompleteMixedChoice(upgrade,false,7,100);
            Assert.That(ledger.Coupon,Is.EqualTo(!upgrade));Assert.DoesNotThrow(()=>ledger.BeginPreparation(2,1100,100,true));
            Assert.That(ledger.B0,Is.EqualTo((BigInteger)1100));
        }
    }
}
