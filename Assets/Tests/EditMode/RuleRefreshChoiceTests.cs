using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class RuleRefreshChoiceTests
    {
        [Test]
        public void RefreshChoice_ExcludesCurrentRuleAndKeepsVisibleChoicesUnique()
        {
            var owner = new GameObject("RuleRefreshChoiceTests");
            var previousRandomState = Random.state;
            try
            {
                Random.InitState(20260814);
                var draft = owner.AddComponent<RuleDraftSystem>();
                typeof(RuleDraftSystem)
                    .GetField("allRules", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(draft, CreateRules());

                for (var iteration = 0; iteration < 100; iteration++)
                {
                    draft.OpenDraft(iteration);
                    for (var slot = 0; slot < 3; slot++)
                    {
                        var previousRule = draft.GetDraftChoice(slot);
                        Assert.That(previousRule, Is.Not.Null);
                        Assert.That(draft.RefreshChoice(slot), Is.True,
                            $"Refresh should find an alternative at iteration {iteration}, slot {slot}.");

                        var replacement = draft.GetDraftChoice(slot);
                        Assert.That(replacement, Is.Not.Null);
                        Assert.That(replacement.RuleId, Is.Not.EqualTo(previousRule.RuleId),
                            $"Refresh repeated rule {previousRule.RuleId} at iteration {iteration}, slot {slot}.");
                        Assert.That(draft.IsRefreshUsed(slot), Is.True);

                        var visibleIds = new HashSet<int>();
                        for (var card = 0; card < 3; card++)
                        {
                            var visibleRule = draft.GetDraftChoice(card);
                            Assert.That(visibleRule, Is.Not.Null);
                            Assert.That(visibleIds.Add(visibleRule.RuleId), Is.True,
                                $"Duplicate visible rule {visibleRule.RuleId} at iteration {iteration}.");
                        }
                    }
                }
            }
            finally
            {
                Random.state = previousRandomState;
                Object.DestroyImmediate(owner);
            }
        }

        private static RuleDefinition[] CreateRules()
        {
            var rules = new List<RuleDefinition>();
            var nextId = 1;
            for (var tier = 0; tier < 3; tier++)
            {
                for (var index = 0; index < 5; index++)
                {
                    rules.Add(new RuleDefinition
                    {
                        RuleId = nextId,
                        RuleName = $"Rule {nextId}",
                        Tier = (RuleTier)tier
                    });
                    nextId++;
                }
            }

            return rules.ToArray();
        }
    }
}
