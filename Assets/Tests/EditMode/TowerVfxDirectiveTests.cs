using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class TowerVfxDirectiveTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        [Test]
        public void BoardUiWorldRoundTrip_HasNoMeasurableDrift()
        {
            var samples = new[]
            {
                Vector2.zero,
                new Vector2(-2.75f, 0f),
                new Vector2(2.75f, 7.13f),
                new Vector2(0.3125f, 3.42f)
            };

            foreach (var sample in samples)
            {
                var ui = ObjectPoolManager.WorldToUiPosition(sample);
                var roundTrip = ObjectPoolManager.WorldToUiPosition(ObjectPoolManager.UiToWorldPosition(ui));
                Assert.That(roundTrip.x, Is.EqualTo(ui.x), "X drifted for " + sample);
                Assert.That(roundTrip.y, Is.EqualTo(ui.y), "Y drifted for " + sample);
            }
        }

[Test]
        public void FieldTexture_IsImportedAtTheRuntimeResourcePath()
        {
            var sprite = Resources.Load<Sprite>("VFX/Tower/vfx_field");
            Assert.That(sprite, Is.Not.Null);
            Assert.That(sprite.texture.width, Is.EqualTo(1024));
            Assert.That(sprite.texture.height, Is.EqualTo(1024));
        }

[Test]
        public void PersistentFieldConstants_MatchTheRenderContract()
        {
            var type = typeof(ObjectPoolManager);
            Assert.That((float)type.GetField("FIELD_BASE_ALPHA", PrivateStatic).GetRawConstantValue(), Is.EqualTo(0.55f));
            Assert.That(type.GetField("FIELD_SORTING_ORDER", PrivateStatic), Is.Null);
            Assert.That(type.GetMethod("SetFieldImage", PrivateStatic), Is.Not.Null);
            Assert.That(type.GetMethod("PlayAreaPulse", PrivateInstance), Is.Null);
        }

        [Test]
        public void LayerCanvas_UsesOverrideSortingWithoutChangingSiblingOrder()
        {
            var parent = new GameObject("Parent", typeof(RectTransform), typeof(Canvas));
            var before = new GameObject("Before");
            var target = new GameObject("Target", typeof(RectTransform));
            var after = new GameObject("After");
            before.transform.SetParent(parent.transform, false);
            target.transform.SetParent(parent.transform, false);
            after.transform.SetParent(parent.transform, false);

            try
            {
                var method = typeof(ChaosDiceUGUIHelpers).GetMethod("ConfigureLayerCanvas", PrivateStatic);
                Assert.That(method, Is.Not.Null);
                method.Invoke(null, new object[] { target, 20, true });

                var canvas = target.GetComponent<Canvas>();
                Assert.That(canvas, Is.Not.Null);
                Assert.That(canvas.overrideSorting, Is.True);
                Assert.That(canvas.sortingOrder, Is.EqualTo(20));
                Assert.That(target.GetComponent<GraphicRaycaster>(), Is.Not.Null);
                Assert.That(before.transform.GetSiblingIndex(), Is.EqualTo(0));
                Assert.That(target.transform.GetSiblingIndex(), Is.EqualTo(1));
                Assert.That(after.transform.GetSiblingIndex(), Is.EqualTo(2));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(parent);
            }
        }

        [Test]
        public void RootCanvas_RemainsBelowExplicitGameplayLayers()
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            var canvasObject = new GameObject("RootCanvas", typeof(RectTransform), typeof(Canvas));

            try
            {
                var canvas = canvasObject.GetComponent<Canvas>();
                canvas.sortingOrder = 50;

                var method = typeof(ChaosDiceRuntimeUI).GetMethod("ConfigureCanvasRenderMode", PrivateStatic);
                Assert.That(method, Is.Not.Null);
                method.Invoke(null, new object[] { canvas });

                Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceCamera));
                Assert.That(canvas.overrideSorting, Is.False);
                Assert.That(canvas.sortingOrder, Is.EqualTo(0));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasObject);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        [Test]
        public void RuleMarker_RendersBetweenEntitiesAndHud()
        {
            var owner = new GameObject("RuleMarkerSortingTest");
            try
            {
                var pool = owner.AddComponent<ObjectPoolManager>();
                var uiRoot = new GameObject("UiRoot", typeof(RectTransform), typeof(Canvas)).GetComponent<RectTransform>();
                uiRoot.SetParent(owner.transform, false);
                typeof(ObjectPoolManager).GetField("activeUiRoot", PrivateInstance).SetValue(pool, uiRoot);

                var getMarker = typeof(ObjectPoolManager).GetMethod("GetRuleMarkerView", PrivateInstance);
                var marker = (GameObject)getMarker.Invoke(pool, new object[] { 0, "RuleMarker" });
                var canvas = marker.GetComponent<Canvas>();

                Assert.That(canvas, Is.Not.Null);
                Assert.That(canvas.overrideSorting, Is.True);
                Assert.That(canvas.sortingOrder, Is.EqualTo(30));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }
    }
}
