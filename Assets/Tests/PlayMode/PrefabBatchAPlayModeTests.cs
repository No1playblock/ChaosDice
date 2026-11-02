using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class PrefabBatchAPlayModeTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator EnemyPoolClearsBossVisualsAndTowerLabelStillRenders()
        {
            var owner = new GameObject("PrefabBatchAPlayModeTest");
            owner.SetActive(false);
            var manager = owner.AddComponent<ObjectPoolManager>();
            typeof(ObjectPoolManager).GetField("initialEnemyCapacity", PrivateInstance).SetValue(manager, 0);
            typeof(ObjectPoolManager).GetField("initialTowerCapacity", PrivateInstance).SetValue(manager, 0);
            owner.SetActive(true);

            var uiRoot = new GameObject("ActiveUiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
            uiRoot.SetParent(owner.transform, false);
            manager.SetUiRoot(uiRoot);
            yield return null;

            try
            {
                var bossSprite = Resources.Load<Sprite>("EnemyWalk/coyote/enemy_coyote_walk_f01");
                var gruntSprite = Resources.Load<Sprite>("EnemyWalk/pigeon/enemy_pigeon_walk_f01");
                Assert.That(bossSprite, Is.Not.Null);
                Assert.That(gruntSprite, Is.Not.Null);

                var boss = manager.GetEnemyView(owner.transform, "BossEnemy");
                Assert.That(boss, Is.Not.Null);
                manager.ApplyView(boss, bossSprite, Color.red, string.Empty, Vector2.zero, 2.392f, 2.2f, 10);
                var bossImage = boss.GetComponent<Image>();
                Assert.That(bossImage.sprite, Is.SameAs(bossSprite));
                Assert.That(bossImage.color, Is.EqualTo(Color.red));
                var bossVisual = boss.transform.Find("HitReactionVisual").GetComponent<Image>();
                Assert.That(bossImage.enabled, Is.False, "The enemy root must not render a duplicate sprite.");
                Assert.That(bossVisual.sprite, Is.SameAs(bossSprite));
                Assert.That(bossVisual.color, Is.EqualTo(Color.red));
                var bossWidth = boss.GetComponent<RectTransform>().sizeDelta.x;
                var uiLabelField = typeof(PooledView).GetField("UiLabel", BindingFlags.Instance | BindingFlags.Public);
                Assert.That(uiLabelField.GetValue(boss.GetComponent<PooledView>()), Is.Null);
                manager.ReleaseView(boss);

                var grunt = manager.GetEnemyView(owner.transform, "GruntEnemy");
                Assert.That(grunt, Is.SameAs(boss), "The zero-prewarm pool should immediately reuse the released boss view.");
                manager.ApplyView(grunt, gruntSprite, Color.green, string.Empty, Vector2.one, 0.92f, 2.2f, 10);
                var gruntImage = grunt.GetComponent<Image>();
                Assert.That(gruntImage.sprite, Is.SameAs(gruntSprite));
                Assert.That(gruntImage.color, Is.EqualTo(Color.green));
                Assert.That(grunt.transform.Find("HitReactionVisual").GetComponent<Image>().sprite, Is.SameAs(gruntSprite));
                Assert.That(grunt.GetComponent<RectTransform>().sizeDelta.x, Is.LessThan(bossWidth));

                var tower = manager.GetTowerView(owner.transform, "AlleyTower", TowerFaction.Alley);
                Assert.That(tower, Is.Not.Null);
                manager.ApplyView(tower, null, Color.white, "Lv2", Vector2.zero, 0.9f, 3.2f, 20);
                var towerLabel = uiLabelField.GetValue(tower.GetComponent<PooledView>()) as Component;
                Assert.That(towerLabel, Is.Not.Null);
                Assert.That(towerLabel.gameObject.activeSelf, Is.True);
                var textValue = towerLabel.GetType().GetProperty("text").GetValue(towerLabel) as string;
                Assert.That(textValue, Is.EqualTo("Lv2"));
            }
            finally
            {
                Object.Destroy(owner);
            }

            yield return null;
        }
    }
}
