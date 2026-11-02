using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class ResultContributionFeedbackTests
    {
        private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject host;
        private readonly List<ResultContribution> observed = new List<ResultContribution>();
        [SetUp] public void SetUp() { host = new GameObject("ContributionTest"); observed.Clear(); ResultFeedback.Applied += Observe; }
        [TearDown] public void TearDown() { ResultFeedback.Applied -= Observe; UnityEngine.Object.DestroyImmediate(host); }
        private void Observe(ResultContribution result) => observed.Add(result);
        private static void Set(object target, string name, object value) => target.GetType().GetField(name, Flags).SetValue(target, value);
        private RuleDraftSystem Rules(params int[] ids)
        {
            var rules = host.AddComponent<RuleDraftSystem>();
            Set(rules, "allRules", RuleDraftSystem.CreateDefaultRules());
            foreach (var id in ids) Assert.That(rules.DebugGrantRuleById(id), Is.True);
            return rules;
        }

        [Test] public void Display_SignedContributionsSumToRoundedTotal_ZeroAndUnknownAreHonest()
        {
            var gold = new ResultContribution(ResultResource.Gold, 0, Vector2.zero, 250, 275);
            Assert.That(gold.Augment, Is.EqualTo(25));
            Assert.That(gold.Format(), Does.Contain("+250</color>").And.Contain("+25</color>").And.Not.Contain("275"));
            Assert.That(new ResultContribution(ResultResource.Gold, 0, Vector2.zero, 250, 0).Format(), Does.Contain("F27970").And.Contain("-250"));
            Assert.That(new ResultContribution(ResultResource.Gold, 0, Vector2.zero, 0, 0).Format(), Does.Contain("+0</color>"));
            Assert.That(new ResultContribution(ResultResource.Damage, 1, Vector2.zero, 20, 27, false).Format(), Does.Contain("27</color>").And.Not.Contain("20").And.Not.Contain("41D9A6"));
            Assert.That(new ResultContribution(ResultResource.Damage, 1, Vector2.zero, 10.6f, 15.4f).Format(), Does.Contain("11</color>").And.Contain("+4</color>"));
        }

        [Test] public void RepeatedHits_MergeSameTargetOnly_KeepZero_AndDoNotExtendWindow()
        {
            var window = new ContributionWindow(); var shown = new List<ResultContribution>();
            window.Add(new ResultContribution(ResultResource.Damage, 1, Vector2.zero, 10, 15), 0);
            window.Add(new ResultContribution(ResultResource.Damage, 1, Vector2.one, 20, 30), 0f);
            window.Add(new ResultContribution(ResultResource.Damage, 2, Vector2.zero, 10, 12), 0);
            window.Add(new ResultContribution(ResultResource.Gold, 1, Vector2.zero, 0, 0), 0);
            window.Flush(0f, shown.Add); Assert.That(shown.Count, Is.EqualTo(2));
            window.Flush(0.19f, shown.Add); Assert.That(shown.Count, Is.EqualTo(3));
            var hit = shown.Single(v => v.Resource == ResultResource.Damage && v.TargetId == 1);
            Assert.That(hit.Base, Is.EqualTo(30)); Assert.That(hit.Total, Is.EqualTo(45)); Assert.That(hit.Position, Is.EqualTo(Vector2.one));
            Assert.That(shown.Single(v => v.Resource == ResultResource.Gold).Total, Is.Zero);
            Assert.That(window.Count, Is.Zero); window.Flush(1, shown.Add); Assert.That(shown.Count, Is.EqualTo(3));
        }

        [TestCase(250, 250, 25, 275)] [TestCase(250, 300, 40, 340)] [TestCase(250, 0, 0, 0)]
        public void ActualSettlement_CreditsOnce_AndPublishesExactlyTheBalanceDelta(int baseline, int payout, int reward, int expected)
        {
            // Inactive host avoids starting a live run; invoke the existing reward path only.
            host.SetActive(false);
            var economy = host.AddComponent<EconomySystem>(); economy.ResetRun();
            var loop = host.AddComponent<GameLoopManager>(); Set(loop, "economy", economy);
            var before = economy.Gold;
            var result = new GambleResult { Payout = payout, RuleGoldReward = reward, FeedbackBaseReturn = baseline, HasFeedbackBaseReturn = true };
            typeof(GameLoopManager).GetMethod("ApplyResolvedGambleRewards", Flags).Invoke(loop, new object[] { result });
            Assert.That(economy.Gold - before, Is.EqualTo(checked((long)expected)));
            Assert.That(observed.Count, Is.EqualTo(1)); Assert.That(observed[0].Base, Is.EqualTo(baseline)); Assert.That(observed[0].Total, Is.EqualTo((float)expected));
            Assert.That(observed[0].Base + observed[0].Augment, Is.EqualTo(expected));
        }

        [Test] public void PayoutPreview_WithoutBaselineDoesNotInventContribution_OrCreditOrEmitActualResults()
        {
            var rules = Rules(45);
            var economy = host.AddComponent<EconomySystem>(); economy.ResetRun(); var before = economy.Gold;
            var result = new GambleResult { Stake = 100, Payout = 250, Rank = YahtzeeRank.Yahtzee };
            rules.PreviewGambleSettlement(result);
            Assert.That(result.HasFeedbackBaseReturn, Is.False);
            Assert.That(result.ReturnAmount, Is.GreaterThan((System.Numerics.BigInteger)(250))); Assert.That(economy.Gold, Is.EqualTo(before)); Assert.That(observed, Is.Empty);
        }

        [TestCase(100f, 10f, 15f, 10f, 15f)] [TestCase(12f, 10f, 15f, 10f, 12f)]
        public void ActualHit_PublishesHealthAppliedSplit_ExpiredTargetDoesNotPublish(float hp, float baseline, float damage, float shownBase, float shownTotal)
        {
            var wave = host.AddComponent<WaveSystem>();
            var enemy = new EnemyRuntime { Id = 77, Hp = hp, Definition = new EnemyDefinition { MaxHp = hp }, Position = Vector2.one };
            var enemies = (List<EnemyRuntime>) typeof(WaveSystem).GetField("enemies", Flags).GetValue(wave); enemies.Add(enemy);
            var combat = host.AddComponent<TowerCombat>(); combat.Configure(null, wave, null, null);
            var type = typeof(TowerCombat).GetNestedType("AttackHit", BindingFlags.NonPublic); var hit = Activator.CreateInstance(type);
            type.GetField("Enemy").SetValue(hit, enemy); type.GetField("Damage").SetValue(hit, (BigDyadic)damage);
            type.GetField("FeedbackBaseDamage").SetValue(hit, baseline); type.GetField("HasFeedbackBase").SetValue(hit, true);
            type.GetField("HitPosition").SetValue(hit, Vector2.zero); // Earlier aim position; enemy moved before impact.
            var apply = typeof(TowerCombat).GetMethod("ApplyDamageNow", Flags);
            Assert.That(observed, Is.Empty);
            Assert.That(apply.Invoke(combat, new[] { hit }), Is.EqualTo(true));
            Assert.That(enemy.Hp.ToSingle(), Is.EqualTo(hp - damage), "Existing damage application remains unchanged, including overkill.");
            Assert.That(observed.Count, Is.EqualTo(1)); Assert.That(observed[0].Base, Is.EqualTo(shownBase)); Assert.That(observed[0].Total, Is.EqualTo(shownTotal));
            Assert.That(observed[0].Position, Is.EqualTo(Vector2.one), "Feedback uses the target position at successful damage application.");
            enemies.Clear(); Assert.That(apply.Invoke(combat, new[] { hit }), Is.EqualTo(false)); Assert.That(observed.Count, Is.EqualTo(1));
        }

        [Test] public void DamageCalculation_PassiveAugmentsMatchExistingDamage_AndFeedbackDoesNotRerollCrit()
        {
            var rules = Rules(8, 9);
            var board = host.AddComponent<BoardSystem>();
            var definition = new TowerDefinition { Faction = TowerFaction.Sniper, Damage = 20, FireInterval = 2, Range = 3, CritChance = 0, CritMult = 2, AttackType = TowerAttackType.PierceLine, BasePierceCount = 2 };
            board.Configure(new[] { definition }, null, rules, null);
            var combat = host.AddComponent<TowerCombat>(); combat.Configure(board, null, null, rules);
            var tower = new TowerInstance { Id = 4, Faction = TowerFaction.Sniper, Slot = 0 };
            var enemy = new EnemyRuntime { Id = 1, Hp = 100, Definition = new EnemyDefinition { MaxHp = 100 } };
            var saved = UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.InitState(3281); var before = UnityEngine.Random.state;
                var first = UnityEngine.Random.value; var expectedNext = UnityEngine.Random.value; UnityEngine.Random.state = before;
                var args = new object[] { tower, definition, enemy, 0, 1, true, false, 0f, 0f, 0, -1f };
                var actual = ((BigDyadic) typeof(TowerCombat).GetMethod("CalculateDamage", Flags).Invoke(combat, args)).ToSingle();
                Assert.That(actual, Is.EqualTo(20 * rules.TowerDamageMultiplier).Within(0.001f));
                Assert.That((float)typeof(TowerCombat).GetField("lastCalculatedBaseDamage", Flags).GetValue(combat), Is.EqualTo(20));
                Assert.That(UnityEngine.Random.value, Is.EqualTo(expectedNext), "Feedback must reuse the existing crit roll.");
                Assert.That(observed, Is.Empty, "Calculating damage alone must not display an applied hit.");
            }
            finally { UnityEngine.Random.state = saved; }
        }

        [Test] public void TowerStats_MultiplePassiveAugmentsMatchExistingRuntimeMultipliers_WithoutMutation()
        {
            var rules = Rules(8, 9, 14);
            var tower = new TowerInstance { Id = 4, Faction = TowerFaction.Sniper };
            tower.Upgrade.AddGain(AxisKind.D, 1.5f);
            var definition = new TowerDefinition { Damage = 20, FireInterval = 2, Range = 3, AttackType = TowerAttackType.PierceLine, BasePierceCount = 2, CritMult = 2 };
            var before = JsonUtility.ToJson(tower.Upgrade);
            var result = TowerStatFeedback.Read(tower, definition, rules, Time.time);
            Assert.That(result.Damage.Base, Is.EqualTo(30).Within(0.001f));
            Assert.That(result.Damage.Total, Is.EqualTo(30 * rules.TowerDamageMultiplier).Within(0.001f));
            Assert.That(result.Speed.Total, Is.EqualTo(result.Speed.Base / rules.TowerAttackIntervalMultiplier).Within(0.001f));
            Assert.That(result.Range.Total, Is.EqualTo(result.Range.Base * rules.TowerRangeMultiplier).Within(0.001f));
            Assert.That(result.Damage.Format(), Does.Not.Contain(" = ").And.Contain("4DA3FF"));
            Assert.That(JsonUtility.ToJson(tower.Upgrade), Is.EqualTo(before)); Assert.That(observed, Is.Empty);
        }

        [Test] public void TowerStats_AreaDamageUsesTickDamage_UpgradeMetadataIsObservationOnly()
        {
            var tower = new TowerInstance { Id = 3, Faction = TowerFaction.Witch };
            tower.Upgrade.AddGain(AxisKind.D, 1.5f); tower.Upgrade.AddGain(AxisKind.D, 1.1f); tower.Upgrade.FeedbackAugmentDGain = 0.1f;
            tower.Upgrade.RecordSuppressedCut(AxisKind.D);
            var definition = new TowerDefinition { Damage = 999, DotTickDamage = 5, AttackType = TowerAttackType.AreaDoT, RedeployInterval = 2.5f, DotDuration = 3 };
            var before = JsonUtility.ToJson(tower.Upgrade); var result = TowerStatFeedback.Read(tower, definition, null, 0);
            Assert.That(result.Damage.Total, Is.EqualTo(5 * tower.Upgrade.DMult).Within(0.001f));
            Assert.That(result.Damage.Base, Is.EqualTo(5 * tower.Upgrade.CreateFeedbackBaseline().DMult).Within(0.001f));
            Assert.That(JsonUtility.ToJson(tower.Upgrade), Is.EqualTo(before));
        }

        [Test] public void NumericState_OptionalCurrentStateDoesNotRepeatFixedTuning_OrPublishResultOrTell()
        {
            var rules = Rules(); var tells = 0; Action<RuleTelSignal> listen = _ => tells++;
            RuleEffectDispatcher.OnRuleTel += listen;
            try
            {
                var definitions = RuleDraftSystem.CreateDefaultRules(); Assert.That(definitions.Length, Is.EqualTo(72));
                foreach (var rule in definitions) Assert.That(RuleNumericFeedback.Read(rule, rules, null, null, 150, 100, 100), Is.Not.Null, "Rule " + rule.RuleId);
                Assert.That(RuleNumericFeedback.Read(System.Array.Find(definitions,r=>r.RuleId==4),rules,null,null,150,100,100),Is.Empty);
                StringAssert.Contains("연패",RuleNumericFeedback.Read(System.Array.Find(definitions,r=>r.RuleId==64),rules,null,null,150,100,100));
                Assert.That(tells, Is.Zero); Assert.That(observed, Is.Empty);
            }
            finally { RuleEffectDispatcher.OnRuleTel -= listen; }
        }

        [Test] public void ActualFreeTowers_FullBoardDefersWithoutSuccessSignal_OnlyDeliveredTowersPublish()
        {
            host.SetActive(false);
            var board = host.AddComponent<BoardSystem>(); board.Configure(new[] { new TowerDefinition { Faction = TowerFaction.Sniper } }, null);
            var loop = host.AddComponent<GameLoopManager>(); Set(loop, "board", board);
            for (var i = 0; i < SlotLayout.Count; i++) Assert.That(board.TryAddTower(TowerFaction.Sniper), Is.True);
            typeof(GameLoopManager).GetMethod("QueueFreeTowers", Flags).Invoke(loop, new object[] { 2 });
            Assert.That(observed, Is.Empty);
            Assert.That((int)typeof(GameLoopManager).GetField("deferredFreeTowerCount", Flags).GetValue(loop), Is.EqualTo(2));
            Assert.That(board.TrySellTower(board.Towers[0].Id), Is.True);
            typeof(GameLoopManager).GetMethod("TryDeliverDeferredFreeTowers", Flags).Invoke(loop, null);
            Assert.That(observed.Count, Is.EqualTo(1)); Assert.That(observed[0].Resource, Is.EqualTo(ResultResource.TowerCount));
            Assert.That(observed[0].Base, Is.Zero); Assert.That(observed[0].Total, Is.EqualTo(1));
            Assert.That(board.Count, Is.EqualTo(SlotLayout.Count));
            Assert.That((int)typeof(GameLoopManager).GetField("deferredFreeTowerCount", Flags).GetValue(loop), Is.EqualTo(1));
        }

        [Test] public void ActualSale_ObservesNativeRefundAndExtra_WithoutDoubleCredit()
        {
            var rules = Rules(23); var economy = host.AddComponent<EconomySystem>(); economy.Configure(rules); economy.ResetRun();
            var board = host.AddComponent<BoardSystem>(); board.Configure(new[] { new TowerDefinition { Faction = TowerFaction.Sniper } }, null, rules, economy);
            Assert.That(board.TryAddTower(TowerFaction.Sniper, 100), Is.True);
            var tower = board.Towers[0];
            Set(rules, "<SellRefundRateAdd>k__BackingField", 0.1f);
            var native = Mathf.FloorToInt(100 * UpgradeTuning.SellRefundRate); var expected = board.GetSellRefund(tower); var before = economy.Gold;
            Assert.That(board.TrySellTower(tower.Id), Is.True);
            Assert.That(economy.Gold - before, Is.EqualTo(checked((long)expected))); Assert.That(observed.Count, Is.EqualTo(1));
            Assert.That(observed[0].Base, Is.EqualTo(native)); Assert.That(observed[0].Total, Is.EqualTo((float)expected));
            Assert.That(board.TrySellTower(tower.Id), Is.False); Assert.That(observed.Count, Is.EqualTo(1));
        }

        [Test] public void AddedAreaTarget_ActualInsideAndOutsideDamageHaveSeparateBaseline()
        {
            var rules = Rules(13); var board = host.AddComponent<BoardSystem>();
            var definition = new TowerDefinition { Faction = TowerFaction.Witch, AttackType = TowerAttackType.AreaDoT, DotTickDamage = 10, SplashRadius = 1, Range = 5, RedeployInterval = 2.5f, DotDuration = 2, DotTickInterval = 0.5f };
            board.Configure(new[] { definition }, null, rules, null);
            var wave = host.AddComponent<WaveSystem>(); Set(wave, "running", true);
            var enemies = (List<EnemyRuntime>)typeof(WaveSystem).GetField("enemies", Flags).GetValue(wave);
            enemies.Add(new EnemyRuntime { Id = 1, Hp = 100, Definition = new EnemyDefinition { MaxHp = 100 }, Position = new Vector2(0.5f, 0) });
            enemies.Add(new EnemyRuntime { Id = 2, Hp = 100, Definition = new EnemyDefinition { MaxHp = 100 }, Position = new Vector2(2, 0) });
            var combat = host.AddComponent<TowerCombat>(); combat.Configure(board, wave, null, rules);
            var type = typeof(TowerCombat).GetNestedType("AreaDotField", BindingFlags.NonPublic); var field = Activator.CreateInstance(type);
            type.GetField("Definition").SetValue(field, definition); type.GetField("SourceTower").SetValue(field, new TowerInstance { Id = 3, Faction = TowerFaction.Witch });
            type.GetField("SourceTowerId").SetValue(field, 3); type.GetField("DamageScale").SetValue(field, 1f);
            type.GetField("Radius").SetValue(field, 1f); type.GetField("FeedbackBaseRadius").SetValue(field, 1f);
            typeof(TowerCombat).GetMethod("ApplyAreaDotTick", Flags).Invoke(combat, new[] { field });
            Assert.That(observed.Count, Is.EqualTo(2));
            var inside = observed.Single(v => v.TargetId == 1); var outside = observed.Single(v => v.TargetId == 2);
            Assert.That(inside.Base, Is.EqualTo(10)); Assert.That(inside.SplitKnown, Is.True);
            Assert.That(outside.Base, Is.Zero); Assert.That(outside.SplitKnown, Is.True); Assert.That(outside.Total, Is.EqualTo(100 - enemies[1].Hp.ToSingle()));
        }

        [Test] public void NativePreview_PreservesPayoutBaseline_WithoutActualCredit()
        {
            var rules = Rules(45); var abilities = host.AddComponent<CommanderAbilitySystem>();
            var preview = abilities.PreviewSettlement(100, YahtzeeRank.Yahtzee, rules);
            Assert.That(preview.HasFeedbackBaseReturn, Is.True);
            Assert.That(preview.FeedbackBaseReturn, Is.EqualTo(YahtzeeGambleSystem.CalculatePayout(100, YahtzeeRank.Yahtzee)));
            Assert.That(preview.ReturnAmount, Is.GreaterThan((System.Numerics.BigInteger)(preview.FeedbackBaseReturn))); Assert.That(observed, Is.Empty);
        }

        [Test] public void StatusReaders_SeparateFreezeStunDurations_AndCategorySlow_WithoutChangingState()
        {
            var status = host.AddComponent<EnemyStatusSystem>();
            status.ApplyStatus(1, StatusKind.Slow, 0.25f, 3, StatusCategory.Branch, 8);
            status.ApplyStatus(1, StatusKind.Slow, 0.5f, 2, StatusCategory.Augment, 34);
            status.ApplyStatus(1, StatusKind.Stop, 0, 2, StatusCategory.Augment, 34);
            status.ApplyStatus(1, StatusKind.Stop, 0, 1.5f, StatusCategory.Augment, 71);
            Assert.That(status.GetSlowReduction(1), Is.EqualTo(0.625f)); Assert.That(status.GetSpeedMultiplier(1), Is.Zero);
            Assert.That(status.GetCategoryMagnitude(1, StatusKind.Slow, StatusCategory.Branch), Is.EqualTo(0.25f));
            Assert.That(status.GetCategoryRemaining(1, StatusKind.Stop, StatusCategory.Branch), Is.Zero);
            Assert.That(status.GetCategoryRemaining(1, StatusKind.Stop, StatusCategory.Augment), Is.EqualTo(2));
            Assert.That(status.GetStopRemaining(1, 34), Is.EqualTo(2)); Assert.That(status.GetStopRemaining(1, 34, true), Is.EqualTo(1.5f));
            status.Tick(1.6f); Assert.That(status.GetStopRemaining(1, 34, true), Is.Zero); Assert.That(status.GetStopRemaining(1, 34), Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(observed, Is.Empty);
        }
    }
}
