#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class TowerBuffIconRoutingTests : Legacy31Fixture
    {
        [TestCase(2)] [TestCase(7)]
        public void ActualProducer_PoolReuseCannotShowPreviousTowersBuff(int rule)
        {
            Grant(rule);
            definition.Faction = tower.Faction = TowerFaction.Alley;
            definition.AttackType = TowerAttackType.Single;
            definition.Damage = 100; definition.Range = 10;
            definition.CritChance = rule == 7 ? 1 : 0;
            combat.Clock = () => Time.time;
            ((List<TowerInstance>)typeof(BoardSystem).GetField("towers", Private).GetValue(board)).Add(tower);
            var enemy = Enemy(1, rule == 2 ? 1 : 1000, 1000);
            enemy.Position = Vector2.up;
            Call(combat, "Fire", tower, definition, enemy);
            Call(combat, "UpdatePendingHits", 2f);
            Assert.That(rules.RuntimeState.Get(RuleRuntimeScope.Tower, rule, tower.Id).ExpiresAt, Is.GreaterThan(Time.time));
            var go = new GameObject("PooledTowerBuffRoutingFixture", typeof(RectTransform));
            try
            {
                var visual = go.AddComponent<TowerRuntimeBuffVisual>();
                visual.Render(rules, tower.Id);
                var arc = go.GetComponentInChildren<Image>(true);
                Assert.That(arc.enabled, Is.True);
                Assert.That(arc.sprite, Is.Not.Null);
                Assert.That(arc.sprite.name, Is.EqualTo("vfx_tower_buff_pedestal_arc"));
                go.SetActive(false);
                // Non-ExecuteAlways behaviours do not receive runtime lifecycle callbacks
                // in this EditMode fixture. Simulate the pool's actual disable callback.
                Call(visual, "OnDisable");
                go.SetActive(true);
                Call(visual, "UpdateState");
                Assert.That(arc.enabled, Is.False, "A pooled view has no owner until Render binds its new tower");
                visual.Render(rules, tower.Id + 1);
                Assert.That(arc.enabled, Is.False, "Another tower cannot inherit the old source's buff");
                visual.Render(rules, tower.Id);
                Assert.That(arc.enabled, Is.True, "Explicitly binding the still-active actual owner shows it again");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
#endif
