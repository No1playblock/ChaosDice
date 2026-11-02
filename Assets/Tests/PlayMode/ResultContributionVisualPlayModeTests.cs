using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TMPro;

namespace ChaosDice.Tests
{
    public sealed class ResultContributionVisualPlayModeTests
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        private static string Text(Transform target)
        {
            var text = target.GetComponents<Component>().Single(c => c != null && c.GetType().Name == "TextMeshProUGUI");
            return (string)text.GetType().GetProperty("text").GetValue(text);
        }

        [UnityTest] public IEnumerator CombatNumbers_MergeSameEnemy_SeparateOtherEnemy_AndRetainZeroGold()
        {
            var owner = new GameObject("ContributionVisualFixture", typeof(RectTransform), typeof(Canvas));
            owner.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            try
            {
                var pool = owner.AddComponent<ObjectPoolManager>();
                var root = new GameObject("UiRoot", typeof(RectTransform)).GetComponent<RectTransform>(); root.SetParent(owner.transform, false);
                root.sizeDelta = new Vector2(1080f, 1920f);
                var sibling = new GameObject("UserOwnedSibling", typeof(RectTransform)); sibling.transform.SetParent(root, false);
                typeof(ObjectPoolManager).GetMethod("SetUiRootForTest", Flags).Invoke(pool, new object[] { root });
                var enemyView = new GameObject("EnemyFixture", typeof(RectTransform)); enemyView.transform.SetParent(root, false);
                pool.ApplyEnemyHealthBar(enemyView, Vector2.zero, 0.9f, 100f, 1f);
                var adjacentView = new GameObject("AdjacentEnemyFixture", typeof(RectTransform)); adjacentView.transform.SetParent(root, false);
                pool.ApplyEnemyHealthBar(adjacentView, Vector2.one, 0.9f, 100f, 1f);
                var queue = typeof(ObjectPoolManager).GetMethod("QueueContribution", Flags);
                queue.Invoke(pool, new object[] { new ResultContribution(ResultResource.Damage, 1, Vector2.zero, 10, 15) });
                queue.Invoke(pool, new object[] { new ResultContribution(ResultResource.Damage, 1, Vector2.zero, 20, 30) });
                queue.Invoke(pool, new object[] { new ResultContribution(ResultResource.Damage, 2, Vector2.one, 10, 12) });
                queue.Invoke(pool, new object[] { new ResultContribution(ResultResource.Gold, 0, Vector2.zero, 0, 0) });
                queue.Invoke(pool, new object[] { new ResultContribution(ResultResource.Damage, 3, new Vector2(5.5f, 9.5f), 100, 125) });
                Assert.That(root.Cast<Transform>().Count(t => t.name == "DamageContribution" && t.gameObject.activeSelf), Is.EqualTo(3), "Damage appears synchronously on the impact frame, with same-frame hits merged.");
                Assert.That(root.Cast<Transform>().Count(t => t.name == "ResultContribution" && t.gameObject.activeSelf), Is.Zero);
                yield return new WaitForSecondsRealtime(0.22f);
                var numbers = root.Cast<Transform>().Where(t => (t.name == "ResultContribution" || t.name == "DamageContribution") && t.gameObject.activeSelf).ToArray();
                Assert.That(numbers.Length, Is.EqualTo(4));
                Assert.That(numbers.Select(Text), Has.Some.Contains("30</color>\n<size=100%><color=#4DA3FF>+15</color></size>"));
                Assert.That(numbers.Select(Text), Has.Some.Contains("10</color>\n<size=100%><color=#4DA3FF>+2</color></size>"));
                Assert.That(numbers.Select(Text), Has.Some.Contains("+0</color> 골드"));
                foreach (var number in numbers)
                {
                    var label = number.GetComponent<TextMeshProUGUI>();
                    Assert.That(label.fontSize, Is.EqualTo(number.name == "DamageContribution" ? 48f : 32f));
                    if (number.name == "DamageContribution")
                    {
                        label.ForceMeshUpdate();
                        Assert.That(label.textInfo.lineCount, Is.EqualTo(2));
                        var digits = label.textInfo.characterInfo.Where(c => c.isVisible).ToArray();
                        Assert.That(digits[0].pointSize, Is.EqualTo(48f));
                        Assert.That(digits.Last().pointSize, Is.EqualTo(48f).Within(0.01f));
                        Assert.That(digits[0].color.r, Is.EqualTo(255));
                        Assert.That(digits[0].color.g, Is.EqualTo(242));
                        Assert.That(digits[0].color.b, Is.EqualTo(184));
                        Assert.That(digits.Last().color.r, Is.EqualTo(77));
                        Assert.That(digits.Last().color.g, Is.EqualTo(163));
                        Assert.That(digits.Last().color.b, Is.EqualTo(255));
                    }
                }
                Assert.That(root.GetChild(0), Is.EqualTo(sibling.transform));
                var damageRects = numbers.Where(t => t.name == "DamageContribution").Select(t => t.GetComponent<RectTransform>()).ToArray();
                var first = numbers.Single(t => Text(t).Contains("30</color>\n")).GetComponent<RectTransform>();
                var adjacent = numbers.Single(t => Text(t).Contains("10</color>\n")).GetComponent<RectTransform>();
                Assert.That(Vector2.Distance(first.anchoredPosition, ObjectPoolManager.WorldToUiPosition(Vector2.zero)), Is.LessThan(100f));
                Assert.That(Vector2.Distance(adjacent.anchoredPosition, ObjectPoolManager.WorldToUiPosition(Vector2.one)), Is.LessThan(100f));
                for (var i = 0; i < damageRects.Length; i++)
                {
                    var bounds = new Rect(damageRects[i].anchoredPosition - damageRects[i].sizeDelta * 0.5f, damageRects[i].sizeDelta);
                    Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(root.rect.xMin)); Assert.That(bounds.xMax, Is.LessThanOrEqualTo(root.rect.xMax));
                    Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(root.rect.yMin)); Assert.That(bounds.yMax, Is.LessThanOrEqualTo(root.rect.yMax));
                    var bars = (System.Collections.IDictionary)typeof(ObjectPoolManager).GetField("activeEnemyHealthBars", Flags).GetValue(pool);
                    foreach (var widget in bars.Values)
                    {
                        var bar = (RectTransform)widget.GetType().GetField("RectTransform").GetValue(widget);
                        var corners = new Vector3[4]; bar.GetWorldCorners(corners);
                        var low = root.InverseTransformPoint(corners[0]); var high = root.InverseTransformPoint(corners[2]);
                        Assert.That(bounds.Overlaps(Rect.MinMaxRect(low.x, low.y, high.x, high.y)), Is.False, "Damage text must clear active HP bars.");
                        if (Mathf.Abs(bar.anchoredPosition.x - damageRects[i].anchoredPosition.x) < 24f)
                        {
                            Assert.That(bounds.yMax, Is.LessThanOrEqualTo(low.y - 6f));
                            Assert.That(low.y - bounds.yMax, Is.LessThan(40f), "The popup should sit immediately below its target HP bar.");
                        }
                    }
                    for (var j = i + 1; j < damageRects.Length; j++)
                        Assert.That(bounds.Overlaps(new Rect(damageRects[j].anchoredPosition - damageRects[j].sizeDelta * 0.5f, damageRects[j].sizeDelta)), Is.False);
                }
                foreach (var number in numbers) Assert.That(Text(number), Does.Not.Contain("증강 발동").And.Not.Contain("275"));
                typeof(ObjectPoolManager).GetMethod("ClearCombatVfx", Flags).Invoke(pool, null);
                Assert.That(root.Cast<Transform>().Count(t => t.name == "ResultContribution" || t.name == "DamageContribution"), Is.Zero);
            }
            finally { Object.Destroy(owner); }
        }

        [UnityTest] public IEnumerator DamageWindow_FlushesImmediately_WithoutDelayingOtherResources()
        {
            var window = new ContributionWindow();
            var shown = new System.Collections.Generic.List<ResultContribution>();
            window.Add(new ResultContribution(ResultResource.Damage, 1, Vector2.zero, 10, 15), 0f);
            window.Add(new ResultContribution(ResultResource.Gold, 0, Vector2.zero, 5, 5), 0f);
            window.Add(new ResultContribution(ResultResource.Damage, 1, Vector2.one, 20, 30), 0f);
            window.Flush(0f, shown.Add);
            Assert.That(shown.Count, Is.EqualTo(1));
            Assert.That(shown[0].Base, Is.EqualTo(30));
            Assert.That(shown[0].Total, Is.EqualTo(45));
            Assert.That(shown[0].Position, Is.EqualTo(Vector2.one));
            Assert.That(window.Count, Is.EqualTo(1));
            Assert.That(ContributionWindow.DamageDuration, Is.Zero);
            window.Flush(0.181f, shown.Add);
            Assert.That(shown.Count, Is.EqualTo(2));
            Assert.That(shown[1].Resource, Is.EqualTo(ResultResource.Gold));
            yield return null;
        }

        [UnityTest] public IEnumerator ActualImpact_ShowsSynchronously_HoldsThenFadesDuringFinalQuarterSecond()
        {
            var owner = new GameObject("ImmediateImpactFixture", typeof(RectTransform), typeof(Canvas));
            owner.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            try
            {
                var pool = owner.AddComponent<ObjectPoolManager>();
                var root = new GameObject("UiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(owner.transform, false); root.sizeDelta = new Vector2(1080f, 1920f);
                typeof(ObjectPoolManager).GetMethod("SetUiRootForTest", Flags).Invoke(pool, new object[] { root });
                var wave = owner.AddComponent<WaveSystem>();
                var enemy = new EnemyRuntime { Id = 77, Hp = 100f, Position = Vector2.zero, Definition = new EnemyDefinition { MaxHp = 100f } };
                ((System.Collections.Generic.List<EnemyRuntime>)typeof(WaveSystem).GetField("enemies", Flags).GetValue(wave)).Add(enemy);
                var combat = owner.AddComponent<TowerCombat>(); combat.Configure(null, wave, null, null);
                var hitType = typeof(TowerCombat).GetNestedType("AttackHit", BindingFlags.NonPublic);
                var hit = System.Activator.CreateInstance(hitType);
                hitType.GetField("Enemy").SetValue(hit, enemy);
                hitType.GetField("Damage").SetValue(hit, 15f);
                hitType.GetField("FeedbackBaseDamage").SetValue(hit, 10f);
                hitType.GetField("HasFeedbackBase").SetValue(hit, true);
                var apply = typeof(TowerCombat).GetMethod("ApplyDamageNow", Flags);
                Assert.That(root.Cast<Transform>().Count(t => t.name == "DamageContribution"), Is.Zero);
                var impactFrame = Time.frameCount;
                Assert.That(apply.Invoke(combat, new[] { hit }), Is.EqualTo(true));
                Assert.That(enemy.Hp.ToSingle(), Is.EqualTo(85f));
                var popup = root.Cast<Transform>().Single(t => t.name == "DamageContribution" && t.gameObject.activeSelf);
                Assert.That(Time.frameCount, Is.EqualTo(impactFrame));
                Assert.That(Text(popup), Does.Contain("10</color>\n<size=100%><color=#4DA3FF>+5"));
                apply.Invoke(combat, new[] { hit });
                Assert.That(root.Cast<Transform>().Count(t => t.name == "DamageContribution" && t.gameObject.activeSelf), Is.EqualTo(1));
                Assert.That(Text(popup), Does.Contain("20</color>\n<size=100%><color=#4DA3FF>+10"));
                var items = (System.Collections.IList)typeof(ObjectPoolManager).GetField("activeCombatVfx", Flags).GetValue(pool);
                var item = items.Cast<object>().Single(i => (GameObject)i.GetType().GetField("View").GetValue(i) == popup.gameObject);
                Assert.That((float)item.GetType().GetField("Duration").GetValue(item), Is.EqualTo(1.6f));
                Assert.That((float)item.GetType().GetField("Delay").GetValue(item), Is.Zero);
                var advance = typeof(ObjectPoolManager).GetMethod("UpdateCombatVfx", Flags);
                var label = popup.GetComponent<TextMeshProUGUI>();
                advance.Invoke(pool, new object[] { 1.35f });
                Assert.That(popup.gameObject.activeSelf, Is.True); Assert.That(label.color.a, Is.EqualTo(1f).Within(0.001f));
                advance.Invoke(pool, new object[] { 0.125f });
                Assert.That(popup.gameObject.activeSelf, Is.True); Assert.That(label.color.a, Is.EqualTo(0.5f).Within(0.001f));
                advance.Invoke(pool, new object[] { 0.1f });
                Assert.That(popup.gameObject.activeSelf, Is.True); Assert.That(label.color.a, Is.InRange(0.001f, 0.05f));
                advance.Invoke(pool, new object[] { 0.026f });
                Assert.That(popup == null || !popup.gameObject.activeSelf, Is.True);
            }
            finally { Object.Destroy(owner); }
            yield return null;
        }

        [UnityTest] public IEnumerator StatusNumbers_ShowMeasuredSlowAndSeparateTimers_StayUpright_AndExpire()
        {
            var owner = new GameObject("StatusNumberFixture", typeof(RectTransform));
            try
            {
                var status = owner.AddComponent<EnemyStatusSystem>(); var visual = owner.AddComponent<EnemyStatusVisual>();
                status.ApplyStatus(1, StatusKind.Slow, 0.5f, 2, StatusCategory.Augment, 34);
                status.ApplyStatus(1, StatusKind.Stop, 0, 2, StatusCategory.Augment, 34);
                status.ApplyStatus(1, StatusKind.Stop, 0, 1.5f, StatusCategory.Augment, 71);
                visual.Render(status.GetActiveKinds(1), true, true); visual.RenderValues(status, 1);
                Assert.That(Text(owner.transform.Find("EnemyStatusLayer/SlowRing/Value")), Does.Contain("+50</color> = 50%"));
                Assert.That(Text(owner.transform.Find("EnemyStatusLayer/FrozenDiamond/Value")), Does.Contain("+2</color> = 2s"));
                Assert.That(Text(owner.transform.Find("EnemyStatusLayer/StunOrbit/Value")), Does.Contain("+1.5</color> = 1.5s"));
                yield return null;
                visual.Render(status.GetActiveKinds(1), true, true); visual.RenderValues(status, 1);
                foreach (var name in new[] { "SlowRing", "FrozenDiamond", "StunOrbit" })
                {
                    var badge = owner.transform.Find("EnemyStatusLayer/"+name); var label = badge.Find("Value");
                    Assert.That(Quaternion.Angle(label.rotation, Quaternion.identity), Is.LessThan(0.01f));
                    var labelRect=label.GetComponent<RectTransform>();var badgeRect=(RectTransform)badge;
                    Assert.That(label.position.y+labelRect.rect.height*.5f,
                        Is.LessThanOrEqualTo(badge.position.y-badgeRect.rect.height*.5f));
                }
                status.Tick(2.1f); visual.Render(status.GetActiveKinds(1), false); visual.RenderValues(status, 1);
                Assert.That(owner.transform.Cast<Transform>().All(t => !t.gameObject.activeSelf), Is.True);
                owner.SetActive(false); owner.SetActive(true); visual.Render(StatusKind.None, false);
                Assert.That(owner.transform.Find("EnemyStatusLayer").childCount, Is.EqualTo(8));
            }
            finally { Object.Destroy(owner); }
        }
    }
}
