using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class DebugPanelDirectiveTests
    {
        [Test]
        public void DebugPlaceTower_UsesRequestedFactionAndStopsAtCapacity()
        {
            var owner = new GameObject("DebugPlaceTowerTests");
            try
            {
                var board = owner.AddComponent<BoardSystem>();
                board.Configure(new[]
                {
                    new TowerDefinition { Faction = TowerFaction.Alley },
                    new TowerDefinition { Faction = TowerFaction.Sniper },
                    new TowerDefinition { Faction = TowerFaction.Witch }
                }, null);
                Assert.That(board.DebugPlaceTower(TowerFaction.Witch), Is.True);
                Assert.That(board.Towers.Single().Faction, Is.EqualTo(TowerFaction.Witch));
                Assert.That(board.Towers.Single().TotalInvested, Is.Zero);

                while (!board.IsFull)
                {
                    Assert.That(board.DebugPlaceTower(TowerFaction.Witch), Is.True);
                }

                Assert.That(board.Towers.All(tower => tower.Faction == TowerFaction.Witch), Is.True);
                Assert.That(board.DebugPlaceTower(TowerFaction.Witch), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void DebugRevokeAndClearRules_KeepDispatcherReusable()
        {
            var owner = new GameObject("DebugRuleMutationTests");
            try
            {
                var rules = owner.AddComponent<RuleDraftSystem>();
                typeof(RuleDraftSystem)
                    .GetField("allRules", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(rules, new[]
                    {
                        new RuleDefinition { RuleId = 15, RuleName = "불씨" },
                        new RuleDefinition { RuleId = 20, RuleName = "저주" },
                        new RuleDefinition { RuleId = 18, RuleName = "확산", BehaviorKey = "Spread", EffectValue = 0.05f }
                    });

                Assert.That(rules.DebugGrantRuleById(15), Is.True);
                Assert.That(rules.DebugGrantRuleById(20), Is.True);
                Assert.That(rules.DebugRevokeRuleById(15), Is.True);
                Assert.That(rules.ActiveRules.Select(rule => rule.RuleId), Is.EqualTo(new[] { 20 }));

                rules.DebugClearRules();
                Assert.That(rules.ActiveRules, Is.Empty);
                Assert.That(rules.DebugGrantRuleById(15), Is.True);
                Assert.That(rules.ActiveRules.Single().RuleId, Is.EqualTo(15));

                Assert.That(rules.DebugGrantRuleById(18), Is.True);
                Assert.That(rules.SpreadDamageRatio, Is.EqualTo(0.05f).Within(0.0001f));
                Assert.That(rules.DebugRevokeRuleById(18), Is.True);
                Assert.That(rules.SpreadDamageRatio, Is.Zero);
                Assert.That(rules.DebugGrantRuleById(18), Is.True);
                Assert.That(rules.SpreadDamageRatio, Is.EqualTo(0.05f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void DebugApisAndPanel_AreGuardedAndUseUnity6Lookup()
        {
            var root = Directory.GetCurrentDirectory();
            var board = File.ReadAllText(Path.Combine(root, "Assets/Scripts/ChaosDice/Core/BoardSystem.cs"));
            var rules = File.ReadAllText(Path.Combine(root, "Assets/Scripts/ChaosDice/Core/CommanderAndRuleSystems.cs"));
            var loop = File.ReadAllText(Path.Combine(root, "Assets/Scripts/ChaosDice/Core/GameLoopManager.cs"));
            var panel = File.ReadAllText(Path.Combine(root, "Assets/Editor/ChaosDiceDebugPanel.cs"));

            StringAssert.Contains("#if UNITY_EDITOR || DEVELOPMENT_BUILD\n        public bool DebugPlaceTower", Normalize(board));
            StringAssert.Contains("#if UNITY_EDITOR || DEVELOPMENT_BUILD\n        public bool DebugGrantRuleById", Normalize(rules));
            StringAssert.Contains("#if UNITY_EDITOR || DEVELOPMENT_BUILD\n        public bool DebugGrantRule", Normalize(loop));
            StringAssert.Contains("Tools/ChaosDice/Debug/Debug Panel", panel);
            StringAssert.Contains("Object.FindFirstObjectByType<GameLoopManager>()", panel);
            StringAssert.DoesNotContain("FindObjectOfType", panel);
            StringAssert.Contains("new EditorGUI.DisabledScope(!canExecute)", panel);
        }

        [Test]
        public void D3aPreset_ClearsRulesAndPlacesOnlySniperAndAlley()
        {
            var panel = File.ReadAllText(Path.Combine(
                Directory.GetCurrentDirectory(), "Assets/Editor/ChaosDiceDebugPanel.cs"));
            var start = panel.IndexOf("D-3a 넓은반경만", System.StringComparison.Ordinal);
            var end = panel.IndexOf("D-3b 넓은반경+마녀냥", System.StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0));
            Assert.That(end, Is.GreaterThan(start));
            var block = panel.Substring(start, end - start);

            StringAssert.Contains("SetRules(loop, 16)", block);
            StringAssert.Contains("TowerFaction.Sniper", block);
            StringAssert.Contains("TowerFaction.Alley", block);
            StringAssert.DoesNotContain("TowerFaction.Witch", block);
        }

        [Test]
        public void D3cPreset_DescribesZeroRingAndKeepsSpreadAlleySetup()
        {
            var panel = File.ReadAllText(Path.Combine(
                Directory.GetCurrentDirectory(), "Assets/Editor/ChaosDiceDebugPanel.cs"));
            var start = panel.IndexOf("D-3c′ 확산 단독(링 0)", System.StringComparison.Ordinal);
            var end = panel.IndexOf("AC17 마커 무관 증강", System.StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0));
            Assert.That(end, Is.GreaterThan(start));
            var block = panel.Substring(start, end - start);

            StringAssert.Contains("SetRules(loop, 18)", block);
            StringAssert.Contains("TowerFaction.Alley", block);
        }

        private static string Normalize(string text)
        {
            return text.Replace("\r\n", "\n");
        }
    }
}
