using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class RuntimeObjectPrefabExtractionDirectiveTests
    {
        private static readonly string[] RequiredPrefabPaths =
        {
            "Combat/CombatDamageText",
            "Combat/CombatVfxImage",
            "Combat/EnemyHpBar",
            "Combat/RuleBoardMarker",
            "Combat/AlleyPebbleParticles",
            "Combat/SniperBulletParticles",
            "Combat/TowerMuzzleParticles",
            "Combat/ImpactShardParticles",
            "Combat/ImpactPierceParticles",
            "Combat/ImpactSplashParticles",
            "Combat/CritImpactParticles",
            "Combat/WitchPersistentField"
        };

        [Test]
        public void RequiredPrefabs_LoadAndOwnStaticConfiguration()
        {
            foreach (var path in RequiredPrefabPaths)
            {
                Assert.That(Resources.Load<GameObject>(path), Is.Not.Null, path);
            }

            var damage = Resources.Load<GameObject>("Combat/CombatDamageText");
            var damageText = damage.GetComponent<TextMeshProUGUI>();
            var damageOutline = damage.GetComponent<Outline>();
            Assert.That(damageText.font, Is.Not.Null);
            Assert.That(damageText.fontSize, Is.EqualTo(44f).Within(0.01f));
            Assert.That(damageText.alignment, Is.EqualTo(TextAlignmentOptions.Center));
            Assert.That(damageText.raycastTarget, Is.False);
            Assert.That(damageText.overflowMode, Is.EqualTo(TextOverflowModes.Overflow));
            Assert.That(damageText.textWrappingMode, Is.EqualTo(TextWrappingModes.NoWrap));
            Assert.That(damageOutline, Is.Not.Null);

            var combatImage = Resources.Load<GameObject>("Combat/CombatVfxImage").GetComponent<Image>();
            Assert.That(combatImage.raycastTarget, Is.False);

            var hp = Resources.Load<GameObject>("Combat/EnemyHpBar");
            var hpBackground = hp.GetComponent<Image>();
            var hpFill = hp.transform.Find("Fill").GetComponent<Image>();
            Assert.That(hpBackground.sprite, Is.Not.Null);
            Assert.That(hpFill.sprite, Is.Not.Null);
            Assert.That(hpFill.type, Is.EqualTo(Image.Type.Filled));
            Assert.That(hpFill.fillMethod, Is.EqualTo(Image.FillMethod.Horizontal));

            var marker = Resources.Load<GameObject>("Combat/RuleBoardMarker");
            var markerCanvas = marker.GetComponent<Canvas>();
            var markerImage = marker.GetComponent<Image>();
            var markerText = marker.transform.Find("Text").GetComponent<TextMeshProUGUI>();
            Assert.That(markerCanvas.overrideSorting, Is.True);
            Assert.That(markerCanvas.sortingLayerName, Is.EqualTo("Default"));
            Assert.That(markerCanvas.sortingOrder, Is.EqualTo(30));
            Assert.That(markerImage.raycastTarget, Is.False);
            Assert.That(markerText.raycastTarget, Is.False);
            Assert.That(markerText.enabled, Is.False);

            AssertParticlePrefab("Combat/AlleyPebbleParticles", 25, false, false);
            AssertParticlePrefab("Combat/SniperBulletParticles", 25, true, false);
            AssertParticlePrefab("Combat/TowerMuzzleParticles", 25, false, true);
            AssertParticlePrefab("Combat/ImpactShardParticles", 25, false, true);
            AssertParticlePrefab("Combat/ImpactPierceParticles", 25, false, true);
            AssertParticlePrefab("Combat/ImpactSplashParticles", 25, false, true);
            AssertParticlePrefab("Combat/CritImpactParticles", 24, false, true);

            var field = Resources.Load<GameObject>("Combat/WitchPersistentField").GetComponent<ParticleSystem>();
            Assert.That(field.main.simulationSpace, Is.EqualTo(ParticleSystemSimulationSpace.Local));
            Assert.That(field.main.maxParticles, Is.EqualTo(1));
            Assert.That(field.main.startLifetime.constant, Is.EqualTo(3600f).Within(0.01f));
            Assert.That(field.emission.enabled, Is.False);
            Assert.That(field.shape.enabled, Is.False);
            Assert.That(field.GetComponent<ParticleSystemRenderer>().sortingOrder, Is.EqualTo(15));
            Assert.That(field.GetComponent<ParticleSystemRenderer>().sharedMaterial, Is.Not.Null);
        }

        [Test]
        public void DamageNumberPool_ReappliesEveryDynamicValueAfterCriticalUse()
        {
            var owner = new GameObject("RuntimeObjectPrefabPoolTest");
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var root = new GameObject("UiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(owner.transform, false);
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(ObjectPoolManager).GetMethod("SetUiRootForTest", flags).Invoke(manager, new object[] { root });

                manager.ShowDamageNumber(Vector2.zero, 100f, 0f, 2);
                var first = root.GetComponentInChildren<TextMeshProUGUI>(true);
                Assert.That(first.fontSize, Is.EqualTo(105.6f).Within(0.01f));
                typeof(ObjectPoolManager).GetMethod("TickCombatVfxForTest", flags).Invoke(manager, new object[] { 10f });

                manager.ShowDamageNumber(Vector2.zero, 25f, 0f, 0);
                var reused = root.GetComponentInChildren<TextMeshProUGUI>(true);
                Assert.That(reused, Is.SameAs(first));
                Assert.That(reused.fontSize, Is.EqualTo(44f).Within(0.01f));
                Assert.That(reused.color, Is.Not.EqualTo(new Color(1f, 0.72f, 0.18f, 1f)));
                var outline = reused.GetComponent<Outline>();
                Assert.That(outline.effectDistance.x, Is.EqualTo(2.5f).Within(0.01f));
                Assert.That(outline.effectDistance.y, Is.EqualTo(-2.5f).Within(0.01f));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void Source_HasNoTargetRuntimeConstructionOrRuntimeMaterialFallback()
        {
            var source = File.ReadAllText("Assets/Scripts/ChaosDice/Core/ObjectPoolManager.cs");
            StringAssert.DoesNotContain("new GameObject(\"CombatDamageText", source);
            StringAssert.DoesNotContain("new GameObject(\"CombatVfxImage", source);
            StringAssert.DoesNotContain("new GameObject(\"WitchPersistentField", source);
            StringAssert.DoesNotContain("CreateCombatParticleSystem", source);
            StringAssert.DoesNotContain("CreateCombatMaterial", source);
            StringAssert.DoesNotContain("CreateSolidTrailMaterial", source);
            StringAssert.DoesNotContain("EnsureFieldVfxMaterial", source);
            StringAssert.Contains("LoadRequiredCombatPrefab", source);
        }

        private static void AssertParticlePrefab(string path, int sortingOrder, bool trails, bool impactAnimation)
        {
            var particles = Resources.Load<GameObject>(path).GetComponent<ParticleSystem>();
            Assert.That(particles, Is.Not.Null, path);
            Assert.That(particles.main.loop, Is.False, path);
            Assert.That(particles.main.playOnAwake, Is.False, path);
            Assert.That(particles.main.simulationSpace, Is.EqualTo(ParticleSystemSimulationSpace.World), path);
            Assert.That(particles.emission.enabled, Is.False, path);
            Assert.That(particles.shape.enabled, Is.False, path);
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            Assert.That(renderer.sortingLayerName, Is.EqualTo("Default"), path);
            Assert.That(renderer.sortingOrder, Is.EqualTo(sortingOrder), path);
            Assert.That(renderer.sharedMaterial, Is.Not.Null, path);
            Assert.That(particles.trails.enabled, Is.EqualTo(trails), path);
            Assert.That(particles.sizeOverLifetime.enabled, Is.EqualTo(impactAnimation), path);
            Assert.That(particles.colorOverLifetime.enabled, Is.EqualTo(impactAnimation), path);
            if (trails)
            {
                Assert.That(particles.trails.lifetime.constant, Is.EqualTo(0.22f).Within(0.001f));
                Assert.That(particles.trails.widthOverTrail.curveMultiplier, Is.EqualTo(0.32f).Within(0.001f));
                Assert.That(renderer.trailMaterial, Is.Not.Null);
            }
        }
    }
}
