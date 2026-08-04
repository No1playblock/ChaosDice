using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class TowerUpgradeUxDirectiveTests
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        [Test]
        public void T1_ZeroUpgradeAxesUseDefinitionValues()
        {
            var method = typeof(ChaosDiceRuntimeUI).GetMethod("AxisValues", PrivateStatic);
            Assert.That(method, Is.Not.Null);
            foreach (var data in Definitions())
            {
                var tower = new TowerInstance { Faction = data.Faction, Upgrade = new UpgradeState() };
                var values = (float[])method.Invoke(null, new object[] { tower, data, tower.Upgrade });
                Assert.That(values[(int)AxisKind.D], Is.EqualTo(data.AttackType == TowerAttackType.AreaDoT ? data.DotTickDamage : data.Damage).Within(0.001f));
                var interval = data.AttackType == TowerAttackType.AreaDoT ? data.RedeployInterval : data.FireInterval;
                Assert.That(values[(int)AxisKind.S], Is.EqualTo(1f / interval).Within(0.001f));
                Assert.That(values[(int)AxisKind.R], Is.EqualTo(data.Range).Within(0.001f));
                var expectedX = data.Faction == TowerFaction.Alley ? data.CritChance
                    : data.Faction == TowerFaction.Sniper ? data.BeamPathMult : data.DotDuration;
                Assert.That(values[(int)AxisKind.M], Is.EqualTo(expectedX).Within(0.001f));
            }
        }

        [Test]
        public void T2_FactionAxisLabelsAreDistinct()
        {
            var method = typeof(ChaosDiceRuntimeUI).GetMethod("AxisName", PrivateStatic);
            Assert.That(method, Is.Not.Null);
            Assert.That(method.Invoke(null, new object[] { AxisKind.M, TowerFaction.Alley }), Is.EqualTo("치명타"));
            Assert.That(method.Invoke(null, new object[] { AxisKind.M, TowerFaction.Sniper }), Is.EqualTo("반사"));
            Assert.That(method.Invoke(null, new object[] { AxisKind.M, TowerFaction.Witch }), Is.EqualTo("지속시간"));
        }

[TestCase(0.10f, 10f, 1.90f, 0.05f)]
        [TestCase(1.11f, 10f, 19.60f, 0.50f)]
        public void T3_StackedCriticalMatchesF8Average(float chance, float multiplier, float expected, float tolerance)
        {
            var sum = 0f;
            const int shots = 10000;
            for (var i = 0; i < shots; i++)
            {
                var stratifiedRandom = (i + 0.5f) / shots;
                sum += UpgradeTuning.CriticalDamageMultiplier(chance, multiplier, stratifiedRandom);
            }
            Assert.That(sum / shots, Is.EqualTo(expected).Within(tolerance));
        }

        [Test]
        public void T4_BeamSegmentsPermitSingleTargetRehits()
        {
            var state = new UpgradeState { MGain = 4.02f };
            var segments = UpgradeTuning.BeamSegmentCount(1f, state);
            Assert.That(segments, Is.EqualTo(6));
            Assert.That(segments * 1, Is.GreaterThan(1), "한 명뿐이어도 구간별 독립 피격으로 재명중해야 합니다.");
        }

        [Test]
        public void T5_WitchDurationIncreasesConcurrentFieldsWithoutCap()
        {
            var doubled = new UpgradeState { MGain = 1f };
            Assert.That(UpgradeTuning.WitchDuration(3f, doubled), Is.EqualTo(6f).Within(0.001f));
            Assert.That(UpgradeTuning.WitchConcurrentFieldCount(3f, 2.5f, doubled), Is.EqualTo(3));
            var veryLong = new UpgradeState { MGain = 100f };
            Assert.That(UpgradeTuning.WitchConcurrentFieldCount(3f, 2.5f, veryLong), Is.GreaterThan(32));
        }

        [Test]
        public void T6_T7_T9_T10_RetrofitBuildsGuardedSixCellHierarchy()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var overlay = Find(runtime.transform, "TowerUpgradeOverlay");
            var sheet = Find(overlay.transform, "TowerUpgradeSheet").GetComponent<RectTransform>();
            Assert.That(sheet.sizeDelta, Is.EqualTo(new Vector2(1080f, 834f)));
            Assert.That(sheet.anchoredPosition.y, Is.EqualTo(-543f).Within(0.01f));
            Assert.That(FindOptional(overlay.transform, "TowerUpgradeUx_2026_08_04_v4"), Is.Not.Null);
            Assert.That(overlay.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("UpgradeCard_", StringComparison.Ordinal)), Is.Zero);

            var quoting = Find(sheet, "Quoting");
            var cells = Enumerable.Range(0, 6).Select(i => Find(quoting.transform, "RailCell_" + i)).ToArray();
            Assert.That(cells.Length, Is.EqualTo(6));
            foreach (var cell in cells)
            {
                Assert.That(FindOptional(cell.transform, "Portrait"), Is.Not.Null);
                Assert.That(FindOptional(cell.transform, "Tier"), Is.Not.Null);
                Assert.That(FindOptional(cell.transform, "Price"), Is.Not.Null);
                Assert.That(FindOptional(cell.transform, "SlotLabel"), Is.Null);
                Assert.That(cell.GetComponent<Button>(), Is.Null);
                Assert.That(cell.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget), Is.True);
            }

            var railY = cells[0].GetComponent<RectTransform>().anchoredPosition.y;
            var ctaY = Find(quoting.transform, "UPGRADE_PAY").GetComponent<RectTransform>().anchoredPosition.y;
            Assert.That(ctaY, Is.LessThan(railY));

            foreach (var stateName in new[] { "BranchSelecting", "Presenting" })
            {
                var state = Find(sheet, stateName);
                Assert.That(FindOptional(state.transform, "UPGRADE_CLOSE"), Is.Null);
                Assert.That(FindOptional(state.transform, "Close"), Is.Null);
            }
        }

        [Test]
        public void T6b_FiveDigitPriceUsesOverflowGuard()
        {
            Assert.That(UpgradeTuning.BaseUpgradeCost, Is.EqualTo(96));
            Assert.That(UpgradeTuning.UpgradeCost(7), Is.GreaterThanOrEqualTo(10000));
            var source = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.TowerUpgradeOverlay.cs");
            StringAssert.Contains("nextPrice >= 10000", source);
            StringAssert.Contains("hideCoinForOverflow", source);
        }

        [Test]
        public void T8_CardCopyUsesOnlyFixedPercentVocabulary()
        {
            var method = typeof(ChaosDiceRuntimeUI).GetMethod("FormatUpgradeOption", PrivateStatic);
            Assert.That(method, Is.Not.Null);
            var tower = new TowerInstance { Faction = TowerFaction.Sniper, Upgrade = new UpgradeState() };
            var definition = Definitions().Single(item => item.Faction == TowerFaction.Sniper);
            for (var tier = 0; tier <= 5; tier++)
            {
                tower.Tier = tier;
                var pure = new UpgradeOption { GainAxis = AxisKind.D, LossAxis = AxisKind.None, GainAmount = 1.2f };
                var trade = new UpgradeOption { GainAxis = AxisKind.S, LossAxis = AxisKind.D, GainAmount = 1.49f };
                var pureText = (string)method.Invoke(null, new object[] { pure, tower, definition });
                var tradeText = (string)method.Invoke(null, new object[] { trade, tower, definition });
                StringAssert.Contains("+120%", pureText);
                StringAssert.DoesNotContain("+149%", pureText);
                StringAssert.Contains("+149%", tradeText);
                StringAssert.Contains("-15%", tradeText);
            }
        }

        private static TowerDefinition[] Definitions()
        {
            return new[]
            {
                new TowerDefinition { Faction = TowerFaction.Alley, Damage = 6f, FireInterval = 1f, Range = 3f, AttackType = TowerAttackType.Single, CritChance = 0.10f, CritMult = 10f, BeamPathMult = 1f },
                new TowerDefinition { Faction = TowerFaction.Sniper, Damage = 11f, FireInterval = 2.5f, Range = 3f, AttackType = TowerAttackType.PierceLine, BasePierceCount = 2, BeamPathMult = 1f },
                new TowerDefinition { Faction = TowerFaction.Witch, DotTickDamage = 3f, DotDuration = 3f, RedeployInterval = 2.5f, Range = 3f, AttackType = TowerAttackType.AreaDoT, BeamPathMult = 1f }
            };
        }

        private static ChaosDiceRuntimeUI OpenRuntime()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ChaosDiceRuntimeUI>(true))
                .Single();
        }

        private static void Invoke(ChaosDiceRuntimeUI runtime, string methodName)
        {
            var method = typeof(ChaosDiceRuntimeUI).GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(runtime, null);
        }

        private static GameObject Find(Transform root, string name)
        {
            var result = FindOptional(root, name);
            Assert.That(result, Is.Not.Null, name);
            return result;
        }

        private static GameObject FindOptional(Transform root, string name)
        {
            return root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name == name)
                ?.gameObject;
        }
    }
}