using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using BigInteger = System.Numerics.BigInteger;
using Object = UnityEngine.Object;

namespace ChaosDice.Tests
{
    public sealed class GambleTableUiTests
    {
        [TestCase("0", "0")]
        [TestCase("8", "8")]
        [TestCase("114", "114")]
        [TestCase("99999", "99,999")]
        [TestCase("100000", "1e5")]
        [TestCase("123456789012345", "1.23e14")]
        [TestCase("-123456789012345", "-1.23e14")]
        public void WideAmount_DisplayDoesNotRoundThroughFloat(string input, string expected)
        {
            var type = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "ChaosDice.UI").GetType("ChaosDice.DiceGambleScreen", true);
            var actual = type.GetMethod("FormatOverlayAmount", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { BigInteger.Parse(input) });
            Assert.That(actual, Is.EqualTo(expected));
        }

        [Test]
        public void ActualTable_79_80_81_UsesQuoteAndCurrentBankroll()
        {
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var owner = new GameObject("GambleTableUiFixture");
            var loopOwner = new GameObject("InactiveTableManager");
            loopOwner.SetActive(false);
            try
            {
                var economy = owner.AddComponent<EconomySystem>();
                typeof(EconomySystem).GetField("baseStartingGold", flags).SetValue(economy, 1000);
                economy.ResetRun();
                var rules = owner.AddComponent<RuleDraftSystem>();
                rules.DebugClearRules();
                rules.UpdateCurrentGold(1000);
                var defaults = (RuleDefinition[])typeof(RuleDraftSystem).GetMethod("CreateDefaultRules", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                var parser = typeof(RuleDraftSystem).Assembly.GetType("ChaosDice.RuleDatabaseCsv").GetMethod("ParseOrDefault", BindingFlags.Static | BindingFlags.NonPublic);
                var definitions = (RuleDefinition[])parser.Invoke(null, new object[] {System.IO.File.ReadAllText("Assets/StreamingAssets/Balance/rule_database.csv"), defaults});
                typeof(RuleDraftSystem).GetField("allRules", flags).SetValue(rules, definitions);
                Assert.That(rules.DebugGrantRuleById(53), Is.True);
                var ability = owner.AddComponent<CommanderAbilitySystem>();
                ability.Configure(null);
                var loop = loopOwner.AddComponent<GameLoopManager>();
                typeof(GameLoopManager).GetField("economy", flags).SetValue(loop, economy);
                typeof(GameLoopManager).GetField("rules", flags).SetValue(loop, rules);
                typeof(GameLoopManager).GetField("commanderAbility", flags).SetValue(loop, ability);
                var uiAssembly = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "ChaosDice.UI");
                var type = uiAssembly.GetType("ChaosDice.DiceGambleScreen", true);
                var constructor = type.GetConstructors(flags).Single();
                var args = constructor.GetParameters().Select(parameter =>
                {
                    var invoke = parameter.ParameterType.GetMethod("Invoke");
                    var parameters = invoke.GetParameters().Select(p => Expression.Parameter(p.ParameterType)).ToArray();
                    Expression body = invoke.ReturnType == typeof(GameLoopManager)
                        ? (Expression)Expression.Constant(loop) : Expression.Default(invoke.ReturnType);
                    return (object)Expression.Lambda(parameter.ParameterType, body, parameters).Compile();
                }).ToArray();
                var screen = constructor.Invoke(args);
                var labels = (TextMeshProUGUI[])type.GetField("overlayPayoutTexts", flags).GetValue(screen);
                var amounts = (TextMeshProUGUI[])type.GetField("overlayPayoutAmountTexts", flags).GetValue(screen);
                var equals = (TextMeshProUGUI[])type.GetField("overlayPayoutEqualsTexts", flags).GetValue(screen);
                for (var i = 0; i < labels.Length; i++)
                {
                    labels[i] = new GameObject("PayoutRow" + i, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                    labels[i].transform.SetParent(owner.transform, false);
                    amounts[i] = Object.Instantiate(labels[i], owner.transform);
                    equals[i] = Object.Instantiate(labels[i], owner.transform);
                }
                foreach (var stake in new[] {79, 80, 81})
                {
                    type.GetField("overlayStake", flags).SetValue(screen, new BigInteger(stake));
                    type.GetMethod("RefreshOverlayPayoutTable", flags).Invoke(screen, new object[] {YahtzeeRank.FullHouse});
                    var preview = (GambleResult)type.GetMethod("PreviewOverlaySettlement", flags).Invoke(screen, new object[] {YahtzeeRank.FullHouse, null});
                    var expectedRate = 1.1f * (1f + .5f * stake / 1000f);
                    Assert.That(preview.QuotedMultiplier.Value, Is.EqualTo(expectedRate).Within(.00001f));
                    var row = $"{stake:N0} x {expectedRate:0.##}";
                    Assert.That(labels[3].text, Is.EqualTo(row), "Actual formula must use the quote, not payout/stake.");
                    Assert.That(equals[3].text, Is.EqualTo("="));
                    Assert.That(amounts[3].text, Is.EqualTo(preview.ReturnAmount.ToString("N0")));
                    Assert.That(labels[3].text, Does.Not.Contain("="));
                    TestContext.WriteLine(row + " = " + amounts[3].text);
                }
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(loopOwner);
            }
        }
    }
}
