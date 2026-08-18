using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class RangeSemicircleDirectiveTests
    {
        private const float BoundaryY = 0f;
        private const float LaneHalfWidth = 2.75f;
        private const float LaneLength = 7.13f;
        private const float Epsilon = 0.02f;

        [TestCase(0f, 3.42f, true)]
        [TestCase(0f, 3.43f, false)]
        [TestCase(2.75f, 2.00f, true)]
        [TestCase(2.75f, 2.07f, false)]
        [TestCase(2.75f, 3.42f, false)]
        [TestCase(0f, -0.01f, false)]
        public void reach_uses_shared_origin_semicircle(float x, float y, bool expected)
        {
            var go = new GameObject("TowerCombatTest");
            try
            {
                var combat = go.AddComponent<TowerCombat>();
                var method = typeof(TowerCombat).GetMethod("IsWithinReach", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(method, Is.Not.Null);
                var result = (bool)method.Invoke(combat, new object[] { new Vector2(x, y), 3.42f });
                Assert.That(result, Is.EqualTo(expected));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void reach_depends_on_horizontal_position()
        {
            var go = new GameObject("TowerCombatTest");
            try
            {
                var combat = go.AddComponent<TowerCombat>();
                var method = typeof(TowerCombat).GetMethod("IsWithinReach", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That((bool)method.Invoke(combat, new object[] { new Vector2(0f, 3f), 3.42f }), Is.True);
                Assert.That((bool)method.Invoke(combat, new object[] { new Vector2(2.5f, 3f), 3.42f }), Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [TestCase(3.42f)]
        [TestCase(5.785f)]
        [TestCase(8.32f)]
        public void rendered_disc_is_square_and_uses_unclamped_range(float range)
        {
            var rootObject = new GameObject("UiRoot", typeof(RectTransform));
            var poolObject = new GameObject("Pool");
            try
            {
                var root = rootObject.GetComponent<RectTransform>();
                root.sizeDelta = new Vector2(1080f, 1920f);
                var pool = poolObject.AddComponent<ObjectPoolManager>();
                SetUiRoot(pool, root);

                pool.ShowTowerRangeSemicircle(BoundaryY, range, LaneHalfWidth, LaneLength);

                var mask = root.Find("TowerRangeMask") as RectTransform;
                var disc = mask != null ? mask.Find("TowerRangeDisc") as RectTransform : null;
                Assert.That(mask, Is.Not.Null);
                Assert.That(mask.GetComponent<RectMask2D>(), Is.Not.Null);
                Assert.That(disc, Is.Not.Null);

                var expectedDiameter = 2f * range * ObjectPoolManager.PixelsPerWorldUnit;
                Assert.That(disc.sizeDelta.x, Is.EqualTo(expectedDiameter).Within(Epsilon));
                Assert.That(disc.sizeDelta.y, Is.EqualTo(expectedDiameter).Within(Epsilon));
                Assert.That(disc.sizeDelta.x, Is.EqualTo(disc.sizeDelta.y).Within(Epsilon));
                Assert.That(mask.sizeDelta.x, Is.GreaterThanOrEqualTo(expectedDiameter - Epsilon),
                    "The mask may clip below the boundary, but must not clip either side of the semicircle.");

                var centerInRoot = mask.anchoredPosition + disc.anchoredPosition;
                Assert.That(centerInRoot.x, Is.EqualTo(0f).Within(Epsilon));
                Assert.That(centerInRoot.y, Is.EqualTo(BoundaryY * ObjectPoolManager.PixelsPerWorldUnit).Within(Epsilon));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(poolObject);
                UnityEngine.Object.DestroyImmediate(rootObject);
            }
        }

        [Test]
        public void one_indicator_is_reused_and_drag_preview_cancels_transition()
        {
            var rootObject = new GameObject("UiRoot", typeof(RectTransform));
            var poolObject = new GameObject("Pool");
            try
            {
                var root = rootObject.GetComponent<RectTransform>();
                var pool = poolObject.AddComponent<ObjectPoolManager>();
                SetUiRoot(pool, root);

                pool.PlayTowerRangeTransition(BoundaryY, 3.42f, 5.785f, LaneHalfWidth, LaneLength);
                pool.ShowTowerRangeSemicircle(BoundaryY, 8.32f, LaneHalfWidth, LaneLength);
                InvokeUpdate(pool, 1f);

                var masks = root.Cast<Transform>().Count(child => child.name == "TowerRangeMask" && child.gameObject.activeSelf);
                Assert.That(masks, Is.EqualTo(1));
                var disc = root.Find("TowerRangeMask/TowerRangeDisc") as RectTransform;
                Assert.That(disc.sizeDelta.x, Is.EqualTo(2f * 8.32f * ObjectPoolManager.PixelsPerWorldUnit).Within(Epsilon));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(poolObject);
                UnityEngine.Object.DestroyImmediate(rootObject);
            }
        }

        [Test]
        public void transition_grows_or_shrinks_then_hides()
        {
            AssertTransition(3.42f, 5.785f);
            AssertTransition(5.785f, 4.917f);
        }

        [Test]
        public void all_factions_share_342_base_range()
        {
            var path = Path.Combine(Application.streamingAssetsPath, "Balance", "tower_database.csv");
            var ranges = File.ReadAllLines(path)
                .Skip(1)
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(line => float.Parse(line.Split(',')[5], System.Globalization.CultureInfo.InvariantCulture))
                .ToArray();

            Assert.That(ranges, Has.Length.EqualTo(3));
            Assert.That(ranges.All(value => Mathf.Approximately(value, 3.42f)), Is.True);
        }

        [Test]
        public void upgrade_transition_uses_range_captured_before_axis_commit()
        {
            var rootObject = new GameObject("UiRoot", typeof(RectTransform));
            var poolObject = new GameObject("Pool");
            var boardObject = new GameObject("Board");
            try
            {
                var root = rootObject.GetComponent<RectTransform>();
                var pool = poolObject.AddComponent<ObjectPoolManager>();
                SetUiRoot(pool, root);
                var board = boardObject.AddComponent<BoardSystem>();
                board.Configure(new[]
                {
                    new TowerDefinition { Faction = TowerFaction.Alley, Range = 3.42f },
                    new TowerDefinition { Faction = TowerFaction.Sniper, Range = 3.42f },
                    new TowerDefinition { Faction = TowerFaction.Witch, Range = 3.42f }
                }, pool);

                Assert.That(board.RollRandomTower(), Is.True);
                var tower = board.Towers[0];
                Assert.That(board.TryBeginUpgrade(tower.Slot), Is.True);
                tower.Upgrade.AddGain(AxisKind.R, UpgradeTuning.TierScale);
                board.EndUpgrade(tower.Slot, true, 0);

                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var from = (float)typeof(ObjectPoolManager).GetField("rangeTransitionFrom", flags).GetValue(pool);
                var to = (float)typeof(ObjectPoolManager).GetField("rangeTransitionTo", flags).GetValue(pool);
                var active = (bool)typeof(ObjectPoolManager).GetField("rangeTransitionActive", flags).GetValue(pool);
                Assert.That(from, Is.EqualTo(3.42f).Within(Epsilon));
                Assert.That(to, Is.EqualTo(UpgradeTuning.TowerRange(3.42f, tower.Upgrade)).Within(Epsilon));
                Assert.That(to, Is.Not.EqualTo(from).Within(Epsilon));
                Assert.That(active, Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(boardObject);
                UnityEngine.Object.DestroyImmediate(poolObject);
                UnityEngine.Object.DestroyImmediate(rootObject);
            }
        }


        private static void AssertTransition(float from, float to)
        {
            var rootObject = new GameObject("UiRoot", typeof(RectTransform));
            var poolObject = new GameObject("Pool");
            try
            {
                var root = rootObject.GetComponent<RectTransform>();
                var pool = poolObject.AddComponent<ObjectPoolManager>();
                SetUiRoot(pool, root);

                pool.PlayTowerRangeTransition(BoundaryY, from, to, LaneHalfWidth, LaneLength, 0.35f);
                InvokeUpdate(pool, 0.175f);

                var mask = root.Find("TowerRangeMask");
                var disc = root.Find("TowerRangeMask/TowerRangeDisc") as RectTransform;
                var expectedMid = Mathf.Lerp(from, to, 0.5f) * 2f * ObjectPoolManager.PixelsPerWorldUnit;
                Assert.That(disc.sizeDelta.x, Is.EqualTo(expectedMid).Within(Epsilon));
                Assert.That(mask.gameObject.activeSelf, Is.True);

                InvokeUpdate(pool, 0.175f);
                Assert.That(mask.gameObject.activeSelf, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(poolObject);
                UnityEngine.Object.DestroyImmediate(rootObject);
            }
        }

        private static void SetUiRoot(ObjectPoolManager pool, RectTransform root)
        {
            var method = typeof(ObjectPoolManager).GetMethod("SetUiRootForTest", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(pool, new object[] { root });
        }

        private static void InvokeUpdate(ObjectPoolManager pool, float delta)
        {
            var method = typeof(ObjectPoolManager).GetMethod("UpdateTowerRangeTransition", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(pool, new object[] { delta });
        }
    }
}
