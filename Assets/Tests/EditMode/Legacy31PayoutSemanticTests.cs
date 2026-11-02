#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice.Tests
{
    public sealed class Legacy31PayoutSemanticTests : Legacy31Fixture
    {
        [TestCase(38,4,1100,8)] [TestCase(38,0,0,0)]
        [TestCase(40,4,1760,0)] [TestCase(40,5,1500,0)]
        [TestCase(42,3,428,0)] [TestCase(42,7,5400,0)] [TestCase(42,2,200,0)]
        [TestCase(43,5,2550,0)] [TestCase(43,4,1100,0)]
        [TestCase(44,7,12000,600)] [TestCase(44,6,2200,0)]
        [TestCase(48,5,2025,0)] [TestCase(48,7,5400,0)] [TestCase(48,4,1100,0)]
        public void Rules38_40_42_43_44_48_Thresholds_IndependentPayoutAndActualCredit(
            int id, int rank, int payout, int extra)
        {
            Grant(id); var result = Result(rank);
            rules.ApplyGambleSettlement(result);
            CreditAndAssert(result, payout, extra);
        }

        [TestCase(false,1100)] [TestCase(true,1210)]
        public void Rule39_SixLover_NoSixVsTwoSixes_ActualCredit(bool sixes, int payout)
        {
            Grant(39);
            var result = Result(4, dice: sixes ? new[] {6,6,2,2,2} : new[] {2,2,2,3,3});
            rules.ApplyGambleSettlement(result); CreditAndAssert(result, payout);
        }

        [TestCase(9,1100)] [TestCase(10,1650)] [TestCase(11,1100)]
        public void Rule47_BossWaveOnly_AdjacentWavesHaveNoBonus(int waveIndex, int payout)
        {
            Grant(47); var result = Result(4, waveIndex: waveIndex);
            rules.ApplyGambleSettlement(result); CreditAndAssert(result, payout);
        }

        [TestCase(53,500,1000,688)] [TestCase(53,1000,2000,1375)]
        [TestCase(62,499,1000,549)] [TestCase(62,500,1000,660)]
        [TestCase(65,999,1000,1099)] [TestCase(65,1000,1000,2200)]
        public void Rules53_62_65_IndividualBoundary_IndependentPayoutAndActualCredit(
            int id, int stake, int balance, int expected)
        {
            Grant(id); var result = Result(4, stake, balance);
            rules.ApplyGambleSettlement(result); CreditAndAssert(result, expected);
        }

        [TestCase(38)] [TestCase(39)] [TestCase(40)] [TestCase(42)] [TestCase(43)]
        [TestCase(44)] [TestCase(47)] [TestCase(48)] [TestCase(51)] [TestCase(53)]
        [TestCase(62)] [TestCase(64)] [TestCase(65)]
        public void LegacyPayoutPreview_PreservesRandomLedgerRuntimeAndActivationFeedback(int id)
        {
            Grant(id);
            var beforeRandom = UnityEngine.Random.state;
            var beforeGold = economy.Gold;
            var beforeCount = rules.RuntimeState.Count;
            var entry = rules.RuntimeState.Get(id);
            var feedback = 0;
            Action<RuleTelSignal> listener = _ => feedback++;
            RuleEffectDispatcher.OnRuleTel += listener;
            try
            {
                var first = Result(4); var second = Result(4);
                rules.PreviewGambleSettlement(first); rules.PreviewGambleSettlement(second);
                Assert.That(first.Payout, Is.EqualTo(second.Payout));
                Assert.That(UnityEngine.Random.state, Is.EqualTo(beforeRandom));
                Assert.That(economy.Gold, Is.EqualTo(beforeGold));
                Assert.That(rules.RuntimeState.Count, Is.EqualTo(beforeCount));
                var after = rules.RuntimeState.Get(id);
                Assert.That(after.StackCount, Is.EqualTo(entry.StackCount));
                Assert.That(after.Counter, Is.EqualTo(entry.Counter)); Assert.That(after.Flag, Is.EqualTo(entry.Flag));
                Assert.That(feedback, Is.Zero, "Viewing the table is not an activation.");
            }
            finally { RuleEffectDispatcher.OnRuleTel -= listener; }
        }

        [Test] public void Rule51_FirstCommitPerFiveWaveBlock_PreviewDoesNotConsume_NextBlockRearms()
        {
            Grant(51);
            var preview = Result(4, waveIndex: 1); rules.PreviewGambleSettlement(preview);
            Assert.That(preview.Payout, Is.EqualTo(new BigInteger(1650)));
            Assert.That(rules.RuntimeState.Get(51).Flag, Is.False);
            var first = Result(4, waveIndex: 1); rules.ApplyGambleSettlement(first); CreditAndAssert(first, 1650);
            var sameBlock = Result(4, waveIndex: 5); rules.ApplyGambleSettlement(sameBlock); CreditAndAssert(sameBlock, 1100);
            var nextBlockPreview = Result(4, waveIndex: 6); rules.PreviewGambleSettlement(nextBlockPreview);
            Assert.That(nextBlockPreview.Payout, Is.EqualTo(new BigInteger(1650)));
            var nextBlock = Result(4, waveIndex: 6); rules.ApplyGambleSettlement(nextBlock); CreditAndAssert(nextBlock, 1650);
            var again = Result(4, waveIndex: 6); rules.ApplyGambleSettlement(again); CreditAndAssert(again, 1100);
        }

        [Test] public void Rule64_ThreeLossCap_PreviewDoesNotAccumulateOrConsume_WinResets()
        {
            Grant(64);
            for (var i = 1; i <= 4; i++)
            {
                var lossPreview = Result(0); rules.PreviewGambleSettlement(lossPreview);
                Assert.That(rules.RuntimeState.Get(64).StackCount, Is.EqualTo(Math.Min(i - 1, 3)));
                var loss = Result(0); rules.ApplyGambleSettlement(loss);
                Assert.That(loss.Payout, Is.EqualTo(BigInteger.Zero));
                Assert.That(rules.RuntimeState.Get(64).StackCount, Is.EqualTo(Math.Min(i, 3)));
            }
            var winPreview = Result(4); rules.PreviewGambleSettlement(winPreview);
            Assert.That(winPreview.Payout, Is.EqualTo(new BigInteger(1760)));
            Assert.That(rules.RuntimeState.Get(64).StackCount, Is.EqualTo(3));
            var win = Result(4); rules.ApplyGambleSettlement(win); CreditAndAssert(win, 1760);
            Assert.That(rules.RuntimeState.Get(64).StackCount, Is.Zero);
            var fresh = Result(4); rules.ApplyGambleSettlement(fresh); CreditAndAssert(fresh, 1100);
        }

        [TestCase(1000,50)] [TestCase(2000,65)] [TestCase(0,0)]
        public void Rule50_Interest_CurrentCashAndExisting65Cap_ActualClearCredit(int cash, int expected)
        {
            Grant(50);
            if (economy.Gold < cash) economy.AddGold(cash - economy.Gold);
            else Assert.That(economy.TrySpendGold(economy.Gold - cash), Is.True);
            Assert.That(rules.GetWaveClearInterest(cash), Is.EqualTo(new BigInteger(expected)));
            var score = owner.AddComponent<ScoreSystem>(); score.ResetRun();
            var before = economy.Gold;
            typeof(WaveSystem).Assembly.GetType("ChaosDice.RunSettlement")
                .GetMethod("Clear", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { new WaveDefinition { WaveNumber = 1, ClearReward = 0 },
                    economy, score, hp, rules, wave, null });
            Assert.That(economy.Gold - before, Is.EqualTo((long)expected));
        }

        [Test] public void LegalThreeStakeAugments_CommitMatchesIndependent2970_NoPreviewSideEffects()
        {
            Grant(53,62,65);
            var preview = Result(4, 1000, 1000); var random = UnityEngine.Random.state;
            rules.PreviewGambleSettlement(preview);
            Assert.That(preview.Payout, Is.EqualTo(new BigInteger(2970)));
            Assert.That(UnityEngine.Random.state, Is.EqualTo(random));
            var result = Result(4, 1000, 1000); rules.ApplyGambleSettlement(result);
            CreditAndAssert(result, 2970);
        }
    }
}
#endif
