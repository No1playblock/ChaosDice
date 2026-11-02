using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class SceneOwnedUiValueTests
    {
        [Test]
        public void EditModeLifecycle_DoesNotCreateCanvas()
        {
            var host = new GameObject("SceneOwnedUiValueTests_Host");
            try
            {
                host.AddComponent<ChaosDiceRuntimeUI>();

                Assert.That(host.transform.Find("ChaosDiceCanvas"), Is.Null,
                    "ExecuteAlways lifecycle must not author UI in Edit Mode.");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void EditModeLifecycle_DoesNotRewriteExistingCanvasValues()
        {
            var host = new GameObject("SceneOwnedUiValueTests_Host");
            var canvasObject = new GameObject("ChaosDiceCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(host.transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.sortingOrder = 713;

            var first = new GameObject("First", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            first.transform.SetParent(canvasObject.transform, false);
            var firstRect = first.GetComponent<RectTransform>();
            firstRect.anchoredPosition = new Vector2(123.5f, -87.25f);
            firstRect.sizeDelta = new Vector2(456.75f, 321.5f);
            var firstImage = first.GetComponent<Image>();
            firstImage.color = new Color(0.13f, 0.27f, 0.61f, 0.73f);

            var second = new GameObject("Second", typeof(RectTransform));
            second.transform.SetParent(canvasObject.transform, false);

            try
            {
                host.AddComponent<ChaosDiceRuntimeUI>();

                Assert.That(canvas.sortingOrder, Is.EqualTo(713));
                Assert.That(firstRect.anchoredPosition, Is.EqualTo(new Vector2(123.5f, -87.25f)));
                Assert.That(firstRect.sizeDelta, Is.EqualTo(new Vector2(456.75f, 321.5f)));
                Assert.That(firstImage.color, Is.EqualTo(new Color(0.13f, 0.27f, 0.61f, 0.73f)));
                Assert.That(first.transform.GetSiblingIndex(), Is.EqualTo(0));
                Assert.That(second.transform.GetSiblingIndex(), Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

[Test]
        public void RuntimeRefresh_UpdatesGambleCountOnlyDuringPrepPhase()
        {
            var source = TestSourceReader.Ui("Root");

            StringAssert.Contains("if (manager.State == GameState.PrepPhase && gamble != null)", source);
            StringAssert.Contains("SetButtonLabel(\"GAMBLE 40\", $\"도박 {gamble.GamblesAvailable}회\");", source);
            StringAssert.DoesNotContain("SetButtonLabel(\"GAMBLE 40\", \"\\uB3C4\\uBC15\")", TestSourceReader.AllUi());
        }

    

        [Test]
        public void RuleBoardMarker_SeparatesGraphicsAndReusesPooledObject()
        {
            const BindingFlags privateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
            var owner = new GameObject("RuleBoardMarkerPoolTest");
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var uiRoot = new GameObject("ActiveUiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                uiRoot.SetParent(owner.transform, false);

                var rootField = typeof(ObjectPoolManager).GetField("activeUiRoot", privateInstance);
                var getMarker = typeof(ObjectPoolManager).GetMethod("GetRuleMarkerView", privateInstance);
                Assert.That(rootField, Is.Not.Null);
                Assert.That(getMarker, Is.Not.Null);
                rootField.SetValue(manager, uiRoot);

                var first = (GameObject)getMarker.Invoke(manager, new object[] { 0, "RuleAreaRing" });
                var reused = (GameObject)getMarker.Invoke(manager, new object[] { 0, "RuleDotAura" });

                Assert.That(reused, Is.SameAs(first));
                Assert.That(uiRoot.childCount, Is.EqualTo(1));
                Assert.That(first.GetComponent<Image>(), Is.Not.Null);
                Assert.That(first.GetComponent<TextMeshProUGUI>(), Is.Null);
                Assert.That(first.GetComponentInChildren<TextMeshProUGUI>(true), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void TowerUpgradeQuote_CanSwitchToAnotherOccupiedRailSlot()
        {
            var owner = new GameObject("TowerUpgradeQuoteSwitchTest");
            try
            {
                var board = owner.AddComponent<BoardSystem>();
                var upgrades = owner.AddComponent<TowerUpgradeSystem>();
                board.Configure(new[]
                {
                    new TowerDefinition { Faction = TowerFaction.Alley },
                    new TowerDefinition { Faction = TowerFaction.Sniper },
                    new TowerDefinition { Faction = TowerFaction.Witch }
                }, null);
                Assert.That(board.RollRandomTower(), Is.True);
                Assert.That(board.RollRandomTower(), Is.True);
                upgrades.Configure(board, null, null);

                Assert.That(upgrades.BeginUpgrade(0), Is.True);
                Assert.That(upgrades.Phase, Is.EqualTo(UpgradePhase.Quoting));
                Assert.That(upgrades.SelectedSlot, Is.EqualTo(0));

                Assert.That(upgrades.BeginUpgrade(1), Is.True);
                Assert.That(upgrades.Phase, Is.EqualTo(UpgradePhase.Quoting));
                Assert.That(upgrades.SelectedSlot, Is.EqualTo(1));
                Assert.That(board.UpgradingSlot, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }


private static int CountActiveMarkers(System.Collections.Generic.List<GameObject> markers)
        {
            var count = 0;
            for (var i = 0; i < markers.Count; i++)
            {
                if (markers[i] != null && markers[i].activeSelf)
                {
                    count++;
                }
            }

            return count;
        }


private static System.Collections.Generic.List<T> GetPrivateList<T>(object target, string fieldName)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing field {fieldName}.");
            return (System.Collections.Generic.List<T>)field.GetValue(target);
        }


private static void SetRuleMarkerAutoProperty(object target, string propertyName, float value)
        {
            var field = target.GetType().GetField(
                $"<{propertyName}>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing backing field for {propertyName}.");
            field.SetValue(target, value);
        }


private static void AddRuleMarkerTower(BoardSystem board, TowerFaction faction, int slot)
        {
            typeof(BoardSystem)
                .GetMethod("AddTower", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(board, new object[] { faction, slot, System.Numerics.BigInteger.Zero });
        }


private static RuleDefinition CreateMarkerRule(int id, RuleVisualMarker marker)
        {
            return new RuleDefinition
            {
                RuleId = id,
                HasBoardMarker = true,
                VisualMarker = marker
            };
        }


private static void SetActiveMarkerRules(RuleDraftSystem rules, params RuleDefinition[] definitions)
        {
            var activeRules = GetPrivateList<RuleDefinition>(rules, "activeRules");
            activeRules.Clear();
            activeRules.AddRange(definitions);
        }


private static RectTransform CreateRuleMarkerUiRoot(Transform owner)
        {
            var root = new GameObject("ActiveUiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(owner, false);
            typeof(ObjectPoolManager)
                .GetField("activeUiRoot", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(owner.GetComponent<ObjectPoolManager>(), root);
            return root;
        }


[Test]
        public void RuleBoardMarker_AreaRingsStayRetiredForWideRadiusAndSpread()
        {
            var owner = new GameObject("RuleBoardMarkerAreaGatingTests");
            try
            {
                var pool = owner.AddComponent<ObjectPoolManager>();
                var rules = owner.AddComponent<RuleDraftSystem>();
                var board = owner.AddComponent<BoardSystem>();
                var combat = owner.AddComponent<TowerCombat>();
                CreateRuleMarkerUiRoot(owner.transform);
                board.Configure(new[]
                {
                    new TowerDefinition { Faction = TowerFaction.Alley, SplashRadius = 0f },
                    new TowerDefinition { Faction = TowerFaction.Sniper, SplashRadius = 0f },
                    new TowerDefinition { Faction = TowerFaction.Witch, SplashRadius = 0.8f }
                }, null, rules);
                combat.Configure(board, null, null, rules, pool);
                AddRuleMarkerTower(board, TowerFaction.Alley, 0);
                AddRuleMarkerTower(board, TowerFaction.Sniper, 1);
                AddRuleMarkerTower(board, TowerFaction.Witch, 2);
                SetActiveMarkerRules(rules, CreateMarkerRule(16, RuleVisualMarker.AreaRing));
                SetRuleMarkerAutoProperty(rules, "TowerAreaMultiplier", 0.5f);

                // Seed an old pooled ring too: a refresh must hide it, not merely stop new creation.
                var oldRing=(GameObject)typeof(ObjectPoolManager).GetMethod("GetRuleMarkerView",BindingFlags.Instance|BindingFlags.NonPublic)
                    .Invoke(pool,new object[]{0,"RuleAreaRing"});
                oldRing.SetActive(true);
                pool.RefreshRuleBoardMarkers(rules, board, null);

                var markers = GetPrivateList<GameObject>(pool, "ruleMarkerViews");
                Assert.That(CountActiveMarkers(markers), Is.Zero);
                Assert.That(rules.TowerAreaMultiplier, Is.EqualTo(0.5f));

                SetActiveMarkerRules(rules, CreateMarkerRule(18, RuleVisualMarker.AreaRing));
                SetRuleMarkerAutoProperty(rules, "SpreadDamageRatio", 0.05f);
                // Seed an old pooled ring too: a refresh must hide it, not merely stop new creation.
                oldRing=(GameObject)typeof(ObjectPoolManager).GetMethod("GetRuleMarkerView",BindingFlags.Instance|BindingFlags.NonPublic)
                    .Invoke(pool,new object[]{0,"RuleAreaRing"});
                oldRing.SetActive(true);
                pool.RefreshRuleBoardMarkers(rules, board, null);

                Assert.That(CountActiveMarkers(markers), Is.Zero);
                Assert.That(rules.TowerAreaMultiplier, Is.EqualTo(0.5f));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }


[Test]
        public void RuleBoardMarker_EnemyMarkersOnlyShowForEnemiesWithRuleDots()
        {
            var owner = new GameObject("RuleBoardMarkerEnemyGatingTests");
            try
            {
                var pool = owner.AddComponent<ObjectPoolManager>();
                var rules = owner.AddComponent<RuleDraftSystem>();
                var wave = owner.AddComponent<WaveSystem>();
                var uiRoot = CreateRuleMarkerUiRoot(owner.transform);
                SetActiveMarkerRules(
                    rules,
                    CreateMarkerRule(15, RuleVisualMarker.DotAura),
                    CreateMarkerRule(20, RuleVisualMarker.Curse));

                var enemies = GetPrivateList<EnemyRuntime>(wave, "enemies");
                enemies.Add(new EnemyRuntime { Id = 101, Position = new Vector2(-1f, 2f) });
                enemies.Add(null);
                enemies.Add(new EnemyRuntime { Id = 102, Position = new Vector2(1f, 2f) });
                rules.ApplyOrRefreshRuleDot(new RuleDotState
                {
                    RuleId = 15,
                    TargetId = 102,
                    RemainingDuration = 3f,
                    TickInterval = 1f,
                    TimeUntilTick = 1f
                });

                pool.RefreshRuleBoardMarkers(rules, null, wave);

                var markers = GetPrivateList<GameObject>(pool, "ruleMarkerViews");
                Assert.That(CountActiveMarkers(markers), Is.EqualTo(2));
                Assert.That(markers[0].GetComponent<Image>().color.a, Is.EqualTo(0.35f).Within(0.0001f));

                rules.RemoveEnemyRuntime(102);
                pool.RefreshRuleBoardMarkers(rules, null, wave);

                Assert.That(CountActiveMarkers(markers), Is.Zero);
                Assert.That(uiRoot.childCount, Is.EqualTo(2));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }
}
}
