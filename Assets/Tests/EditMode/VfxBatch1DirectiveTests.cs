using System.IO;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class VfxBatch1DirectiveTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private bool originalReducedMotion;

        [SetUp]
        public void SetUp()
        {
            originalReducedMotion = SaveManager.LoadReducedMotion();
            SaveManager.SaveReducedMotion(false);
        }

        [TearDown]
        public void TearDown()
        {
            SaveManager.SaveReducedMotion(originalReducedMotion);
        }

        [Test]
        public void TierBadgePulse_ReturnsToOneWhenViewIsReleased()
        {
            var owner = new GameObject("TierBadgePulseTest");
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var uiRoot = new GameObject("ActiveUiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                uiRoot.SetParent(owner.transform, false);
                Invoke(manager, "SetUiRootForTest", uiRoot);

                var view = new GameObject("TowerView", typeof(RectTransform), typeof(PooledView));
                view.transform.SetParent(uiRoot, false);
                var label = new GameObject("TierBadge", typeof(RectTransform), typeof(TextMeshProUGUI))
                    .GetComponent<TextMeshProUGUI>();
                label.transform.SetParent(view.transform, false);
                var pooled = view.GetComponent<PooledView>();
                pooled.Kind = PooledViewKind.Tower;
                pooled.RectTransform = view.GetComponent<RectTransform>();
                pooled.UiLabel = label;

                manager.PlayTierBadgePulse(view);
                Invoke(manager, "UpdateTierBadgePulses", FloatConstant("BADGE_PULSE_DURATION") * 0.5f);
                Assert.That(label.transform.localScale.x,
                    Is.EqualTo(FloatConstant("BADGE_PULSE_SCALE")).Within(0.0001f));

                manager.ReleaseView(view);
                Assert.That(label.transform.localScale, Is.EqualTo(Vector3.one));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void CurseMarkerSpriteAndFallback_UseChaosAuraPaletteColor()
        {
            var curseSprite = Resources.Load<Sprite>("VFX/Tower/vfx_curse_mark");
            Assert.That(curseSprite, Is.Not.Null);
            var marker = new GameObject("RuleCurseMarker", typeof(RectTransform), typeof(Image));
            try
            {
                var text = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI))
                    .GetComponent<TextMeshProUGUI>();
                text.transform.SetParent(marker.transform, false);
                var color = (Color)typeof(ObjectPoolManager)
                    .GetField("CurseMarkColor", PrivateStatic).GetValue(null);
                var apply = typeof(ObjectPoolManager).GetMethod("ApplyRuleTextMarker", PrivateStatic);
                Assert.That(apply, Is.Not.Null);
                apply.Invoke(null, new object[] { marker, Vector2.zero, "X", color });

                var expected = new Color32(0x6B, 0x3F, 0xA0, 0xEB);
                var imageColor = marker.GetComponent<Image>().color;
                AssertColorRgb(imageColor, expected);
                AssertColorRgb(text.color, expected);

                var source = File.ReadAllText("Assets/Scripts/ChaosDice/Core/ObjectPoolManager.cs");
                StringAssert.Contains("LoadCurseMarkSprite()", source);
                StringAssert.Contains("ApplyRuleTextMarker(marker, anchor, \"X\", CurseMarkColor)", source);
                StringAssert.DoesNotContain("new Color(0.84f, 0.36f, 1f, 0.92f)", source);
            }
            finally
            {
                Object.DestroyImmediate(marker);
            }
        }

        [TestCase("UpgradeBurstParticles", "UpgradeBurstMaterial", "vfx_upgrade_burst")]
        [TestCase("SpawnPopParticles", "SpawnPopMaterial", "vfx_spawn_pop")]
        public void NewParticlePrefabs_KeepSourceConfigurationAndConnectedTexture(
            string prefabName, string materialName, string textureName)
        {
            var sourcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Resources/Combat/ImpactShardParticles.prefab");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Resources/Combat/" + prefabName + ".prefab");
            var material = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Resources/Combat/Materials/" + materialName + ".mat");

            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.name, Is.EqualTo(prefabName));
            Assert.That(material, Is.Not.Null);
            Assert.That(material.shader.name, Is.EqualTo("Sprites/Default"));
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Resources/VFX/Tower/" + textureName + ".png");
            Assert.That(texture, Is.Not.Null);
            Assert.That(material.GetTexture("_MainTex"), Is.EqualTo(texture));

            var sourceParticles = sourcePrefab.GetComponent<ParticleSystem>();
            var particles = prefab.GetComponent<ParticleSystem>();
            var sourceMain = sourceParticles.main;
            var main = particles.main;
            Assert.That(main.maxParticles, Is.EqualTo(16));
            Assert.That(main.scalingMode, Is.EqualTo(sourceMain.scalingMode));
            Assert.That(main.loop, Is.EqualTo(sourceMain.loop));
            Assert.That(main.playOnAwake, Is.EqualTo(sourceMain.playOnAwake));
            Assert.That(particles.emission.enabled, Is.EqualTo(sourceParticles.emission.enabled));
            Assert.That(particles.emission.rateOverTime.constant,
                Is.EqualTo(sourceParticles.emission.rateOverTime.constant));

            var renderer = prefab.GetComponent<ParticleSystemRenderer>();
            Assert.That(renderer.sortingOrder, Is.EqualTo(IntConstant("COMBAT_PARTICLE_SORTING_ORDER")));
            Assert.That(renderer.sharedMaterial, Is.EqualTo(material));
        }

        private static float FloatConstant(string name)
        {
            return (float)Constant(name);
        }

        private static int IntConstant(string name)
        {
            return (int)Constant(name);
        }

        private static object Constant(string name)
        {
            var field = typeof(ObjectPoolManager).GetField(name,
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            return field.GetRawConstantValue();
        }

        private static object Invoke(ObjectPoolManager manager, string methodName, params object[] args)
        {
            var method = typeof(ObjectPoolManager).GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            return method.Invoke(manager, args);
        }

        private static void AssertColorRgb(Color actual, Color expected)
        {
            const float tolerance = 1f / 255f;
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(tolerance));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(tolerance));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(tolerance));
        }
    }
}
