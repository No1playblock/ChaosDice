#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice.Tests
{
    public sealed class GambleIncomeRowsTests : Legacy31Fixture
    {
        private void Confirm(GambleResult result)
        {
            var loop = owner.GetComponent<GameLoopManager>() ?? owner.AddComponent<GameLoopManager>();
            Set(loop, "economy", economy);Set(loop, "rules", rules);
            Call(loop, "ApplyResolvedGambleRewards", result);
            Assert.That(result.IncomeTraceReconciled, Is.True);
            var total = result.AugmentFactors.Where(r => r.Kind != AugmentSettlementKind.Explanation)
                .Aggregate(BigInteger.Zero, (sum, r) => sum + r.Amount);
            Assert.That(result.IncomeBaseline + total, Is.EqualTo(result.ConfirmedReturnAmount));
            Assert.That(GambleReceiptFactors.IsReconciled(result), Is.True,
                "Receipt stake/baseline/contribution rows and final profit must reconcile without inference");
        }
        [TestCase(31,4)] [TestCase(36,4)] [TestCase(38,4)] [TestCase(39,4)]
        [TestCase(40,4)] [TestCase(42,4)] [TestCase(43,5)] [TestCase(44,7)]
        [TestCase(45,7)] [TestCase(46,4)] [TestCase(47,4)] [TestCase(48,5)]
        [TestCase(49,4)] [TestCase(51,4)] [TestCase(52,4)] [TestCase(53,4)]
        [TestCase(62,4)] [TestCase(64,4)] [TestCase(65,4)] [TestCase(67,4)]
        public void EveryCashProducer_UsesTypedActualCredit(int id, int rank)
        {
            Grant(id);
            if (id == 49) rules.ApplyGambleSettlement(Result(rank));
            if (id == 64) rules.ApplyGambleSettlement(Result(0));
            var result = Result(rank, 1000, 1000, 10, new[] {1,1,1,6,6});
            if (id == 31 || id == 36) rules.ApplyConfirmedDiceRoll(result, 10, 100, 600);
            // Select a deterministic successful actual roll, then let the producer consume it once.
            if (id == 46 || id == 52 || id == 67)
            {
                var threshold = id == 46 ? .1f : id == 52 ? .015f : .1f;
                for (var seed=0;seed<10000;seed++)
                { UnityEngine.Random.InitState(seed);if(UnityEngine.Random.value<threshold){UnityEngine.Random.InitState(seed);break;} }
            }
            var beforeRoll=UnityEngine.Random.state;
            var expectedRandom=beforeRoll;
            if(id==46||id==52||id==67){var ignored=UnityEngine.Random.value;expectedRandom=UnityEngine.Random.state;UnityEngine.Random.state=beforeRoll;}
            rules.ApplyGambleSettlement(result);
            Assert.That(UnityEngine.Random.state,Is.EqualTo(expectedRandom),"Observer must not add a random roll");
            Confirm(result);
            Assert.That(result.AugmentFactors.Any(r => r.RuleId == id && r.Kind != AugmentSettlementKind.Explanation), Is.True, "Typed cash row " + id);
        }
        [Test] public void ZeroIncome_IsEmpty_AndPreviewDoesNotConsumeTraceOrRandom()
        {
            Grant(40);var result=Result(1);var random=UnityEngine.Random.state;
            rules.PreviewGambleSettlement(result);Assert.That(UnityEngine.Random.state,Is.EqualTo(random));
            Assert.That(typeof(GambleResult).GetField("IncomeTrace",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(result),Is.Null);
            rules.ApplyGambleSettlement(result);Confirm(result);
            Assert.That(result.AugmentFactors.Count(r=>r.Kind!=AugmentSettlementKind.Explanation),Is.Zero);
        }
        [Test] public void BonanzaPositiveIncome_CanStillHaveNegativeNet()
        {
            Grant(36);var result=Result(0,100,1000,dice:new[]{2,3,4,5,6});
            rules.ApplyConfirmedDiceRoll(result,1,100,600);rules.ApplyGambleSettlement(result);Confirm(result);
            Assert.That(result.AugmentFactors.Single(r=>r.RuleId==36).Amount.Sign,Is.Positive);
            Assert.That(result.ConfirmedNetProfit.Sign,Is.Negative);
        }
        [Test] public void CombinedBonuses_SingleFinalRounding_AndCapReconcile()
        {
            Grant(53,62,65);var result=Result(4,1000,1000);
            rules.ApplyGambleSettlement(result);Assert.That(result.Payout,Is.EqualTo(new BigInteger(2970)));
            Confirm(result);Assert.That(result.AugmentFactors.Count(r=>r.Kind!=AugmentSettlementKind.Explanation),Is.EqualTo(3));
            var huge=Result(4);huge.Stake=BigInteger.Pow(10,40);huge.BalanceBeforeStake=huge.Stake;
            huge.Payout=GoldMath.RoundProduct(huge.Stake,1.1f);
            rules.ApplyGambleSettlement(huge);Confirm(huge);
            Assert.That(economy.Gold,Is.EqualTo(long.MaxValue));
        }
        [Test] public void NegativeRewardAndBust_AreAdjustments_NotPositiveIncome()
        {
            Grant(38,45);var result=Result(1);rules.ApplyGambleSettlement(result);Confirm(result);
            Assert.That(result.AugmentFactors.Where(r=>r.Kind!=AugmentSettlementKind.Explanation).All(r=>r.Kind==AugmentSettlementKind.Adjustment),Is.True);
            Assert.That(result.ConfirmedReturnAmount,Is.LessThanOrEqualTo(BigInteger.Zero));
        }
        [TestCase(CommanderArchetype.BetSize)] [TestCase(CommanderArchetype.Jackpot)]
        [TestCase(CommanderArchetype.Combo)] [TestCase(CommanderArchetype.Downside)]
        public void CommanderTransforms_ReconcileWithoutCommanderIncomeRows(CommanderArchetype archetype)
        {
            Grant(40,36);var abilities=owner.AddComponent<CommanderAbilitySystem>();
            abilities.Configure(new CommanderProfile{Archetype=archetype});
            if(archetype==CommanderArchetype.Combo)Set(abilities,"comboStreak",3);
            if(archetype==CommanderArchetype.BetSize){Set(abilities,"pendingPayoutMultiplierUses",1);Set(abilities,"pendingPayoutMultiplier",1.8f);}
            if(archetype==CommanderArchetype.Downside)Set(abilities,"pendingLossGuard",true);
            var result=Result(archetype==CommanderArchetype.Downside?1:4,
                dice:archetype==CommanderArchetype.Downside?new[]{2,2,3,4,6}:null);
            rules.ApplyConfirmedDiceRoll(result,1,100,600);rules.ApplyGambleSettlement(result);
            abilities.ApplySettlementModifiers(result,null,0);Confirm(result);
            Assert.That(result.AugmentFactors.Where(r=>r.Kind!=AugmentSettlementKind.Explanation).All(r=>r.RuleId==36||r.RuleId==40),Is.True);
        }
    }
}
#endif
