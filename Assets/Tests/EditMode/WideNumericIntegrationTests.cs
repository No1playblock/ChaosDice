using System;
using System.Numerics;
using System.Reflection;
using ChaosDice;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class WideNumericIntegrationTests
{
    private const BindingFlags StaticInternal = BindingFlags.Static | BindingFlags.NonPublic;
    [Test] public void LegacyRollCounterDoesNotGrantAnUpgradeCoupon()
    {
        var state = new RuleRuntimeState();
        var count = BigInteger.One << 100;
        typeof(RuleRuntimeState).GetField("<WavesWithoutTowerRoll>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(state, count);
        var mods = RuleMods.Identity();
        new FireSaleBehavior().ContributeMods(new RuleContext(new RuleDefinition { RuleId = 55, EffectValue = .4f, EffectParam = .2f }, state), ref mods);
        Assert.That(mods.TowerRollCostMultiplier, Is.EqualTo(1f));
        Assert.That(state.Preparation.Coupon, Is.False);
        Assert.That(state.WavesWithoutTowerRoll == count, Is.True);
        state.EndWave();
        Assert.That(state.WavesWithoutTowerRoll == count + 1, Is.True);
    }
    [Test] public void ExtendedCompositionMatchesIndependentRationalGolden()
    {
        // Independently calculated with Python Fraction from the original float32 bits,
        // budget 6 * 1.12f^768, shares .50f/.30f/.20f, costs 1f/.6f/4f.
        var plan = ChaosDiceDefaults.CreateWave(769).SpawnPlan;
        Assert.That(plan.MobCount == BigInteger.Parse("396993485741256636731437738080000659529"), Is.True);
        var getCount = typeof(WavePlan).GetMethod("CountAt", BindingFlags.Instance | BindingFlags.NonPublic);
        var expected = new[] { "189044516885503978494782262187629648344", "189044516885503978494782262187629648344", "18904451970248679741873213704741362841" };
        for (int i = 0; i < expected.Length; i++)
            Assert.That((BigInteger)getCount.Invoke(plan, new object[] { i }) == BigInteger.Parse(expected[i]), Is.True);
        var cue = new GameCueSignal(CueKind.WaveStart, UnityEngine.Vector2.zero, BigInteger.One << 100);
        Assert.That(cue.WaveNumber == (BigInteger.One << 100), Is.True);
    }

    [TestCase(false)] [TestCase(true)]
    public void CurrentDraftRoundTripsLargeDecimalsAndLegacyModelBlocksWithoutDebiting(bool legacy)
    {
        const string key = "ChaosDice.Run.PendingTowerUpgrade";
        bool existed = PlayerPrefs.HasKey(key); string backup = PlayerPrefs.GetString(key);
        var random = UnityEngine.Random.state;
        var go = new GameObject("WidePendingDraftTest"); go.SetActive(false);
        try
        {
            PlayerPrefs.DeleteKey(key);
            var economy = go.AddComponent<EconomySystem>(); economy.ResetRun(); economy.AddGold(long.MaxValue);
            var board = go.AddComponent<BoardSystem>();
            board.Configure(new[] { new TowerDefinition { Faction = TowerFaction.Alley }, new TowerDefinition { Faction = TowerFaction.Sniper }, new TowerDefinition { Faction = TowerFaction.Witch } }, null, null, economy);
            board.ResetRun();
            var upgrades = go.AddComponent<TowerUpgradeSystem>(); upgrades.Configure(board, economy, null);
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var count = legacy ? BigInteger.Zero : BigInteger.One << 58;
            var wave = legacy ? BigInteger.One : BigInteger.One << 100;
            typeof(TowerUpgradeSystem).GetField("draftCount", flags).SetValue(upgrades, count);
            Assert.That(upgrades.BeginDraft(wave), Is.True);
            var paid = 14 + 10 * count;
            var gold = economy.Gold;
            if (legacy)
            {
                var json = PlayerPrefs.GetString(key);
                foreach (var field in new[] { "PaidCost", "DraftWave", "DraftCount" })
                    json = json.Replace("\"" + field + "\":0,", "");
                json = json.Replace("\"PaidCostDecimal\":\"14\"", "\"PaidCost\":14")
                    .Replace("\"DraftWaveDecimal\":\"1\"", "\"DraftWave\":1")
                    .Replace("\"DraftCountDecimal\":\"1\"", "\"DraftCount\":1");
                json = json.Replace("\"ReworkVersion\":2", "\"ReworkVersion\":0");
                PlayerPrefs.SetString(key, json);
            }
            if (legacy) UnityEngine.TestTools.LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("Pending upgrade restore blocked"));
            var preserved = PlayerPrefs.GetString(key);
            var restored = go.AddComponent<TowerUpgradeSystem>(); restored.Configure(board, economy, null);
            if (legacy)
            {
                Assert.That(restored.PendingRestoreBlocked,Is.True);Assert.That(restored.Phase,Is.EqualTo(UpgradePhase.Idle));
                Assert.That(PlayerPrefs.GetString(key),Is.EqualTo(preserved));Assert.That(economy.Gold,Is.EqualTo(gold));return;
            }
            Assert.That(restored.Phase, Is.EqualTo(UpgradePhase.DraftPresenting));
            Assert.That(restored.PaidCost == paid && restored.DraftCount == count + 1, Is.True);
            Assert.That((BigInteger)typeof(TowerUpgradeSystem).GetField("draftWave", flags).GetValue(restored) == wave, Is.True);
            Assert.That(economy.Gold, Is.EqualTo(gold), "Restoring must not charge twice.");
        }
        finally
        {
            Object.DestroyImmediate(go); UnityEngine.Random.state = random;
            if (existed) PlayerPrefs.SetString(key, backup); else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }

    [Test] public void SettlementSumsRewardsBeforeApplyingTheBalanceCap()
    {
        var go = new GameObject("WideSettlementCreditTest"); go.SetActive(false);
        try
        {
            var economy = go.AddComponent<EconomySystem>(); economy.ResetRun(); economy.TrySpendGold(economy.Gold);
            var manager = go.AddComponent<GameLoopManager>();
            typeof(GameLoopManager).GetField("economy", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(manager, economy);
            typeof(GameLoopManager).GetMethod("ApplyResolvedGambleRewards", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(manager, new object[] { new GambleResult { Payout = (BigInteger)long.MaxValue * 2, RuleGoldReward = -(BigInteger)long.MaxValue } });
            Assert.That(economy.Gold, Is.EqualTo(long.MaxValue));
        }
        finally { Object.DestroyImmediate(go); }
    }
    [Test] public void WaveIdentityAndRoundArithmeticCrossLongBoundary()
    {
        var wave = (BigInteger.One << 100) * 10;
        var boss = typeof(ChaosDiceDefaults).GetMethod("IsBossWave", StaticInternal);
        var spike = typeof(ChaosDiceDefaults).GetMethod("IsSpikeWave", StaticInternal);
        Assert.That((bool)boss.Invoke(null, new object[] { wave }), Is.True);
        Assert.That((bool)spike.Invoke(null, new object[] { wave + 5 }), Is.True);
        Assert.That(WaveSystem.RoundIndex(wave + 1) == wave / 5 + 1, Is.True);
        Assert.That(WaveSystem.IsRoundBoundary(wave + 1), Is.True);
        Assert.That(WaveSystem.IsRuleDraftWave(wave), Is.False);
        var hp = typeof(ChaosDiceDefaults).GetMethod("ScaleHp", StaticInternal);
        Assert.That((int)hp.Invoke(null, new object[] { 10f, wave }), Is.EqualTo(int.MaxValue));
        var bounty = typeof(ChaosDiceDefaults).GetMethod("ScaleBounty", StaticInternal);
        Assert.That((long)bounty.Invoke(null, new object[] { 60L, wave }), Is.EqualTo(long.MaxValue));
    }

    [TestCase(175)] [TestCase(769)]
    public void LargeWaveUsesCompactPositiveSpawnCountsWithoutNonfiniteState(int index)
    {
        var definition = ChaosDiceDefaults.CreateWave(index);
        Assert.That(definition.SpawnPlan.Count > int.MaxValue, Is.True);
        Assert.That(float.IsNaN(definition.RequiredPower) || float.IsInfinity(definition.RequiredPower), Is.False);
        var cursor = definition.SpawnPlan.CreateCursor();
        for (int i = 0; i < 30; i++)
        {
            Assert.That(cursor.TryNext(out var enemy), Is.True);
            Assert.That(enemy.ExactMaxHp > 0 && enemy.ExactMaxHp <= int.MaxValue, Is.True);
            Assert.That(enemy.GoldReward >= 0, Is.True);
        }
    }

    [Test] public void EconomyRejectsUnpayableOriginalCostsAndCreditsLargeRewardsExactly()
    {
        var go = new GameObject("WideEconomyTest"); go.SetActive(false);
        try
        {
            var economy = go.AddComponent<EconomySystem>(); economy.ResetRun();
            economy.AddGold((BigInteger)long.MaxValue - economy.Gold - 1);
            Assert.That(economy.Gold, Is.EqualTo(long.MaxValue - 1));
            economy.AddGold(BigInteger.One << 200);
            Assert.That(economy.Gold, Is.EqualTo(long.MaxValue));
            var wave = BigInteger.One << 100;
            var cost = economy.GetTowerRollCost(wave);
            Assert.That(cost == wave + 19, Is.True);
            Assert.That(economy.GetDraftCost(wave, wave) == 14 + 10 * (wave - 1), Is.True);
            Assert.That(economy.TrySpendGold(cost), Is.False);
            Assert.That(economy.Gold, Is.EqualTo(long.MaxValue));
            Assert.That(economy.TrySpendGold((BigInteger)long.MaxValue - 7), Is.True);
            Assert.That(economy.Gold, Is.EqualTo(7));
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test] public void PayoutIsNotCappedBeforeFinalCreditAndMoneyFeedbackKeepsAllDigits()
    {
        var stake = (BigInteger)long.MaxValue;
        var payout = YahtzeeGambleSystem.CalculatePayout(stake, YahtzeeRank.Yahtzee);
        Assert.That(payout == stake * 4, Is.True);
        Assert.That(GoldMath.Credit(0, payout), Is.EqualTo(long.MaxValue));
        var feedback = new ResultContribution(ResultResource.Gold, 0, UnityEngine.Vector2.zero, stake, payout);
        Assert.That(feedback.Format(), Does.Contain(stake.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        Assert.That(feedback.ExactTotal.Value == (BigDyadic)payout, Is.True);
        Assert.That(GoldMath.FloorProduct(BigInteger.One << 100, .5f) == (BigInteger.One << 99), Is.True);
    }
    [Test] public void DamageTextPreservesExactHpCapAndRoundsAfterCombiningFractions()
    {
        var damage = new ResultContribution(ResultResource.Damage, 1, UnityEngine.Vector2.zero, (BigDyadic)int.MaxValue, (BigDyadic)int.MaxValue);
        var formatter = typeof(ObjectPoolManager).GetMethod("FormatDamageContribution", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.That((string)formatter.Invoke(null, new object[] { damage }), Does.Contain("2147483647"));
        var fractional = new ResultContribution(ResultResource.Damage, 1, UnityEngine.Vector2.zero, (BigDyadic).4f, (BigDyadic).4f);
        var sum = ResultContribution.Sum(fractional, fractional);
        Assert.That(sum.ExactTotal.Value.RoundToEven() == 1, Is.True);
    }
}
