using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class AugmentVfxDirectiveTests
    {
        [Test]
        public void VisualMarkerAuthorityMatchesCsvAndFallback()
        {
            var fallback = RuleDraftSystem.CreateDefaultRules();
            var csvPath = Path.Combine(Application.dataPath, "StreamingAssets/Balance/rule_database.csv");
            var parse = typeof(RuleDatabaseCsv).GetMethod("ParseOrDefault", BindingFlags.Static | BindingFlags.NonPublic);
            var csv = (RuleDefinition[])parse.Invoke(
                null,
                new object[] { File.ReadAllText(csvPath, Encoding.UTF8), fallback });

            for (var ruleId = 1; ruleId <= 72; ruleId++)
            {
                var expectedMarker = ExpectedMarker(ruleId);
                var expectedBoardMarker = IsBoardMarkerRule(ruleId);
                var fallbackRule = FindRule(fallback, ruleId);
                var csvRule = FindRule(csv, ruleId);

                Assert.That(fallbackRule.VisualMarker, Is.EqualTo(expectedMarker), "fallback RuleId " + ruleId);
                Assert.That(fallbackRule.HasBoardMarker, Is.EqualTo(expectedBoardMarker), "fallback RuleId " + ruleId);
                Assert.That(csvRule.VisualMarker, Is.EqualTo(expectedMarker), "CSV RuleId " + ruleId);
                Assert.That(csvRule.HasBoardMarker, Is.EqualTo(expectedBoardMarker), "CSV RuleId " + ruleId);
            }
        }

        [Test]
        public void BaseHpConditionalToastUsesFiftyToFiftyTwoPercentHysteresis()
        {
            var go = new GameObject("AugmentHysteresisTest");
            var rules = go.AddComponent<RuleDraftSystem>();
            var events = new List<bool>();
            Action<RuleDefinition, bool> listener = (rule, active) =>
            {
                if (rule.RuleId == 63)
                {
                    events.Add(active);
                }
            };

            RuleDraftSystem.RuleActivationChanged += listener;
            try
            {
                SetActiveRules(rules, FindRule(RuleDraftSystem.CreateDefaultRules(), 63));
                rules.RefreshActivationFeedback(0, 51, 100, false);
                rules.RefreshActivationFeedback(0, 50, 100, false);
                rules.RefreshActivationFeedback(0, 51, 100, false);
                rules.RefreshActivationFeedback(0, 50, 100, false);
                rules.RefreshActivationFeedback(0, 52, 100, false);
                rules.RefreshActivationFeedback(0, 51, 100, false);
                rules.RefreshActivationFeedback(0, 50, 100, false);

                Assert.That(events, Is.EqualTo(new[] { true, false, true }));
            }
            finally
            {
                RuleDraftSystem.RuleActivationChanged -= listener;
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ScriptedConditionalToastIsNotResetByThresholdPolling()
        {
            var go = new GameObject("AugmentScriptedToastTest");
            var rules = go.AddComponent<RuleDraftSystem>();
            var events = new List<bool>();
            Action<RuleDefinition, bool> listener = (rule, active) =>
            {
                if (rule.RuleId == 49)
                {
                    events.Add(active);
                }
            };

            RuleDraftSystem.RuleActivationChanged += listener;
            try
            {
                SetActiveRules(rules, FindRule(RuleDraftSystem.CreateDefaultRules(), 49));
                typeof(RuleDraftSystem)
                    .GetMethod("SetScriptedActivation", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(rules, new object[] { 49, true });
                rules.RefreshActivationFeedback(0, 1, 100, false);

                Assert.That(events, Is.EqualTo(new[] { true }));
            }
            finally
            {
                RuleDraftSystem.RuleActivationChanged -= listener;
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AugmentVfxPrefabsProvideNineTelFamiliesThreeDraftTiersAndToastLayers()
        {
            var telNames = new[] { "Strike", "Burst", "Status", "Chain", "Gold", "Payout", "Spawn", "Empower", "Guard" };
            var telFamilies = new[]
            {
                RuleFeedbackVfxFamily.TelStrike, RuleFeedbackVfxFamily.TelBurst,
                RuleFeedbackVfxFamily.TelStatus, RuleFeedbackVfxFamily.TelChain,
                RuleFeedbackVfxFamily.TelGold, RuleFeedbackVfxFamily.TelPayout,
                RuleFeedbackVfxFamily.TelSpawn, RuleFeedbackVfxFamily.TelEmpower,
                RuleFeedbackVfxFamily.TelGuard
            };

            for (var i = 0; i < telNames.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Resources/AugmentVFX/Tel/" + telNames[i] + "Vfx.prefab");
                Assert.That(prefab, Is.Not.Null, telNames[i]);
                Assert.That(prefab.GetComponent<RuleFeedbackVfxView>().Family, Is.EqualTo(telFamilies[i]));
                Assert.That(prefab.GetComponentsInChildren<Image>(true).Length, Is.GreaterThanOrEqualTo(5));
                Assert.That(CountComponents(prefab, "TMPro.TextMeshProUGUI"), Is.Zero, telNames[i] + " must not be a placeholder label");
            }

            AssertDraft("RuleDraftSilverVfx", RuleFeedbackVfxFamily.DraftSilver, 20);
            AssertDraft("RuleDraftGoldVfx", RuleFeedbackVfxFamily.DraftGold, 40);
            AssertDraft("RuleDraftPlatinumVfx", RuleFeedbackVfxFamily.DraftPlatinum, 80);

            var toast = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/AugmentVFX/RuleActivationToastVfx.prefab");
            Assert.That(toast, Is.Not.Null);
            Assert.That(toast.GetComponent<RuleFeedbackVfxView>().Family, Is.EqualTo(RuleFeedbackVfxFamily.ActivationToast));
            Assert.That(toast.transform.Find("IconGlowCircle"), Is.Not.Null);
            Assert.That(toast.transform.Find("TierMedalCircle"), Is.Not.Null);
            Assert.That(toast.transform.Find("IconCoreCircle"), Is.Not.Null);
            Assert.That(CountComponents(toast.transform.Find("IconLabel").gameObject, "TMPro.TextMeshProUGUI"), Is.EqualTo(1));
            Assert.That(CountComponents(toast.transform.Find("MessageLabel").gameObject, "TMPro.TextMeshProUGUI"), Is.EqualTo(1));
        }

        private static int CountComponents(GameObject root, string fullTypeName)
        {
            var count = 0;
            var components = root.GetComponentsInChildren<Component>(true);
            for (var i = 0; i < components.Length; i++)
            {
                if (components[i] != null && components[i].GetType().FullName == fullTypeName)
                {
                    count++;
                }
            }

            return count;
        }

        private static void AssertDraft(string name, RuleFeedbackVfxFamily family, int expectedParticles)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Resources/AugmentVFX/Draft/" + name + ".prefab");
            Assert.That(prefab, Is.Not.Null, name);
            Assert.That(prefab.GetComponent<RuleFeedbackVfxView>().Family, Is.EqualTo(family));
            var particles = 0;
            var transforms = prefab.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name.StartsWith("Particle_", StringComparison.Ordinal))
                {
                    particles++;
                }
            }

            Assert.That(particles, Is.EqualTo(expectedParticles));
        }

        private static void SetActiveRules(RuleDraftSystem rules, params RuleDefinition[] definitions)
        {
            var field = typeof(RuleDraftSystem).GetField("activeRules", BindingFlags.Instance | BindingFlags.NonPublic);
            var activeRules = (List<RuleDefinition>)field.GetValue(rules);
            activeRules.Clear();
            activeRules.AddRange(definitions);
        }

        private static RuleDefinition FindRule(IReadOnlyList<RuleDefinition> rules, int ruleId)
        {
            for (var i = 0; i < rules.Count; i++)
            {
                if (rules[i].RuleId == ruleId)
                {
                    return rules[i];
                }
            }

            throw new AssertionException("Missing RuleId " + ruleId);
        }

        private static RuleVisualMarker ExpectedMarker(int ruleId)
        {
            switch (ruleId)
            {
                case 15:
                case 17:
                case 21:
                case 22:
                    return RuleVisualMarker.DotAura;
                case 16:
                case 18:
                    return RuleVisualMarker.AreaRing;
                case 20:
                    return RuleVisualMarker.Curse;
                case 49:
                case 58:
                case 60:
                case 63:
                case 66:
                    return RuleVisualMarker.ConditionalToast;
                default:
                    return RuleVisualMarker.None;
            }
        }

        private static bool IsBoardMarkerRule(int ruleId)
        {
            return ruleId == 15 || ruleId == 16 || ruleId == 17 || ruleId == 18
                || ruleId == 20 || ruleId == 21 || ruleId == 22;
        }
    }
}
