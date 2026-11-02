using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using BigInteger = System.Numerics.BigInteger;
using Object = UnityEngine.Object;

namespace ChaosDice.Tests
{
    public sealed class GambleSettlementPlayModeTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator Daebak_CombinedAugments_QuoteResolveAndGoldLedgerAgree() => Run(true);

        [UnityTest]
        public IEnumerator NoCommander_CombinedAugments_QuoteResolveAndGoldLedgerAgree() => Run(false);

        private static IEnumerator Run(bool daebak)
        {
            var randomState = UnityEngine.Random.state;
            var owner = new GameObject("GambleSettlementLifecycleFixture");
            var loopOwner = new GameObject("InactiveSettlementOwner");
            loopOwner.SetActive(false);
            try
            {
                var rules = owner.AddComponent<RuleDraftSystem>();
                rules.DebugClearRules();
                var defaults = (RuleDefinition[])typeof(RuleDraftSystem).GetMethod("CreateDefaultRules", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                var parser = typeof(RuleDraftSystem).Assembly.GetType("ChaosDice.RuleDatabaseCsv").GetMethod("ParseOrDefault", BindingFlags.Static | BindingFlags.NonPublic);
                var definitions = (RuleDefinition[])parser.Invoke(null, new object[] {System.IO.File.ReadAllText("Assets/StreamingAssets/Balance/rule_database.csv"), defaults});
                typeof(RuleDraftSystem).GetField("allRules", Private).SetValue(rules, definitions);
                foreach (var id in new[] {53, 62, 65}) Assert.That(rules.DebugGrantRuleById(id), Is.True);
                var ability = owner.AddComponent<CommanderAbilitySystem>();
                var commander = daebak ? ChaosDiceDefaults.CreateCommanders().Single(c => c.Archetype == CommanderArchetype.BetSize) : null;
                ability.Configure(commander);
                var gamble = owner.AddComponent<YahtzeeGambleSystem>();
                gamble.ResetRun();
                var economy = owner.AddComponent<EconomySystem>();
                typeof(EconomySystem).GetField("baseStartingGold", Private).SetValue(economy, 1000);
                economy.Configure(rules);
                economy.ResetRun();
                var loop = loopOwner.AddComponent<GameLoopManager>();
                typeof(GameLoopManager).GetField("economy", Private).SetValue(loop, economy);
                typeof(GameLoopManager).GetField("rules", Private).SetValue(loop, rules);
                var fixedDice = new[] {2, 2, 2, 3, 3};
                var preview = ability.PreviewSettlement(1000, YahtzeeRank.FullHouse, rules, fixedDice, 1000);
                Assert.That(economy.TrySpendGold(1000), Is.True);
                Assert.That(gamble.TryConsumeGambleCharge(), Is.True);
                gamble.BeginManualRoll(ability);
                Array.Copy(fixedDice, (int[])typeof(YahtzeeGambleSystem).GetField("dice", Private).GetValue(gamble), 5);
                gamble.SetSettlementBalanceBeforeStake(1000);
                yield return null;
                var result = gamble.ResolveManual(1000, commander, ability, rules, 1, 20, 60);
                var expected = new BigInteger(daebak ? 3186 : 2970);
                Assert.That(result.Rank, Is.EqualTo(YahtzeeRank.FullHouse));
                Assert.That(result.Payout, Is.EqualTo(expected));
                Assert.That(preview.Payout, Is.EqualTo(result.Payout));
                Assert.That(preview.QuotedMultiplier.Value, Is.EqualTo(daebak ? 3.186f : 2.97f).Within(0.00001f));
                Assert.That(gamble.GamblesAvailable, Is.EqualTo(1));
                typeof(GameLoopManager).GetMethod("ApplyResolvedGambleRewards", Private).Invoke(loop, new object[] {result});
                Assert.That(economy.Gold, Is.EqualTo((long)expected));
                TestContext.WriteLine($"dice=2,2,2,3,3; frame={Time.frameCount}; daebak={daebak}; stake=1000; preview={preview.Payout}; resolved={result.Payout}; ledger={economy.Gold}; charges={gamble.GamblesAvailable}");
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(loopOwner);
                UnityEngine.Random.state = randomState;
            }
            yield return null;
        }
    }
}
