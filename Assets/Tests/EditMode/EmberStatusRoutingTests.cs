#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class EmberStatusRoutingTests : Legacy31Fixture
    {
        private List<RuleDotState> Dots => (List<RuleDotState>)typeof(RuleRuntimeState)
            .GetField("dots", Private).GetValue(rules.RuntimeState);

        private EnemyRuntime PrepareWitch(int rule)
        {
            Grant(rule);
            definition.Faction = tower.Faction = TowerFaction.Witch;
            definition.AttackType = TowerAttackType.AreaDoT;
            definition.DotTickDamage = 10; definition.DotDuration = 2;
            definition.DotTickInterval = .5f; definition.SplashRadius = 1;
            definition.CritChance = 0;
            ((List<TowerInstance>)typeof(BoardSystem).GetField("towers", Private).GetValue(board)).Add(tower);
            if (rule == 30)
            {
                var roll = Result(0, dice: new[] { 6, 6, 2, 3, 4 });
                rules.ApplyConfirmedDiceRoll(roll, 1, 100, 600);
                rules.BeginWaveRuntime(board.CurrentNetInvestment, economy.Gold);
            }
            var target = Enemy(1, 1000, 1000); target.Position = Vector2.up;
            Call(combat, "Fire", tower, definition, target);
            Assert.That(combat.ActiveAreaDotFields.Count, Is.EqualTo(1));
            return target;
        }

        [TestCase(15)] [TestCase(30)]
        public void NormalWitchAttack_PreservesActualBurnSource_AndRefreshesOneDot(int rule)
        {
            var target = PrepareWitch(rule);
            Call(combat, "UpdateAreaDotFields", .5f);
            Assert.That(target.Hp, Is.EqualTo((BigDyadic)990));
            Assert.That(Dots.Count, Is.EqualTo(1));
            var dot = Dots.Single();
            Assert.That(dot.RuleId, Is.EqualTo(rule));
            Assert.That(dot.SourceTowerId, Is.EqualTo(tower.Id));
            Assert.That(dot.TickInterval, Is.EqualTo(UpgradeTuning.RuleDotTickInterval));
            Assert.That(rules.RuntimeState.GetDotSourceRemaining(target.Id, rule), Is.GreaterThan(0));
            var damage = dot.TickDamage; var duration = dot.RemainingDuration;
            Call(combat, "UpdateAreaDotFields", .5f);
            Assert.That(target.Hp, Is.EqualTo((BigDyadic)980));
            Assert.That(Dots.Count, Is.EqualTo(1), "same field/tower refreshes, does not stack a second burn");
            Assert.That(Dots.Single().TickDamage, Is.EqualTo(damage));
            Assert.That(Dots.Single().RemainingDuration, Is.EqualTo(duration));
            Assert.That(Dots.Any(d => d.RuleId == 0), Is.False);
        }

        private sealed class Observer : IRuleDotProcessor
        {
            public bool ProcessRuleDotTick(in RuleDotState dot) => true;
        }

        [Test]
        public void GenericMix_ExpiryAndVisualReuse_DoNotInferBurnFromOwnershipOrZeroSource()
        {
            var target = PrepareWitch(15);
            rules.ApplyOrRefreshRuleDot(new RuleDotState { RuleId = 0, SourceTowerId = 99,
                TargetId = target.Id, TickDamage = 2, RemainingDuration = 10, TickInterval = 1, TimeUntilTick = 1 });
            var visual = new GameObject("IsolatedEmberStatus", typeof(RectTransform)).AddComponent<EnemyStatusVisual>();
            try
            {
                // Merely owning Ember must not turn an existing unknown/generic source into fire.
                visual.SetActualRuleStates(0, false, false); visual.Render(StatusKind.Dot, false);
                var layer = visual.transform.Find("EnemyStatusLayer");
                Assert.That(layer.Find("DotSquare").gameObject.activeSelf, Is.True);
                Assert.That(layer.Find("Burn").gameObject.activeSelf, Is.False);
                Call(combat, "UpdateAreaDotFields", .5f);
                Assert.That(Dots.Select(d => d.RuleId), Is.EquivalentTo(new[] { 0, 15 }));
                visual.SetActualRuleStates(rules.RuntimeState.GetDotSourceRemaining(target.Id, 15), false, false);
                visual.Render(StatusKind.Dot, false);
                Assert.That(layer.Find("Burn").gameObject.activeSelf, Is.True);
                Assert.That(layer.Find("DotSquare").gameObject.activeSelf, Is.False);
                rules.AdvanceRuleDots(3.1f, new Observer());
                Assert.That(rules.RuntimeState.GetDotSourceRemaining(target.Id, 15), Is.Zero);
                Assert.That(Dots.Single().RuleId, Is.Zero, "never migrate an unknown existing source");
                visual.gameObject.SetActive(false); visual.gameObject.SetActive(true);
                visual.SetActualRuleStates(0, false, false); visual.Render(StatusKind.Dot, false);
                Assert.That(layer.Find("Burn").gameObject.activeSelf, Is.False);
                Assert.That(layer.Find("DotSquare").gameObject.activeSelf, Is.True);
                Assert.That(visual.GetComponentsInChildren<Canvas>(true).Count(c => c.name == "EnemyStatusLayer"), Is.EqualTo(1));
            }
            finally { UnityEngine.Object.DestroyImmediate(visual.gameObject); }
        }
    }
}
#endif
