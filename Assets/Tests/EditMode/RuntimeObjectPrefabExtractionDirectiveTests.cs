using System.IO;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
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
            "Combat/WitchPersistentField",
            "Combat/EnemyView",
            "Combat/TowerRangeIndicator",
            "Combat/RangeDismissSurface",
            "Combat/EnemyOverlayCanvas",
            "UI/Rows/LeaderboardRankRow",
            "UI/Rows/FriendRequestRow"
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
            Assert.That(damageText.fontSize, Is.GreaterThan(0f));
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
            var enemyView = Resources.Load<GameObject>("Combat/EnemyView");
            var enemyPooledView = enemyView.GetComponent<PooledView>();
            var enemyImage = enemyView.GetComponent<Image>();
            Assert.That(enemyPooledView, Is.Not.Null);
            Assert.That(enemyPooledView.Kind, Is.EqualTo(PooledViewKind.Enemy));
            Assert.That(enemyPooledView.RectTransform, Is.SameAs(enemyView.transform));
            Assert.That(enemyPooledView.UiImage, Is.SameAs(enemyImage));
            Assert.That(enemyImage.raycastTarget, Is.False);
            Assert.That(enemyImage.preserveAspect, Is.True);
            Assert.That(enemyView.GetComponentInChildren<TMP_Text>(true), Is.Null);

            var rangeIndicator = Resources.Load<GameObject>("Combat/TowerRangeIndicator");
            Assert.That(rangeIndicator.activeSelf, Is.False);
            Assert.That(rangeIndicator.GetComponent<RectMask2D>(), Is.Not.Null);
            var rangeDisc = rangeIndicator.transform.Find("TowerRangeDisc");
            Assert.That(rangeDisc, Is.Not.Null);
            var rangeImage = rangeDisc.GetComponent<Image>();
            Assert.That(rangeImage.sprite, Is.Not.Null);
            Assert.That(rangeImage.color, Is.EqualTo(new Color(0.2f, 0.75f, 1f, 0.22f)));
            Assert.That(rangeImage.raycastTarget, Is.False);
            Assert.That(rangeImage.preserveAspect, Is.False);

            var dismiss = Resources.Load<GameObject>("Combat/RangeDismissSurface");
            var dismissImage = dismiss.GetComponent<Image>();
            Assert.That(dismiss.GetComponent<RangeDismissSurface>(), Is.Not.Null);
            Assert.That(dismissImage.sprite, Is.Null);
            Assert.That(dismissImage.color, Is.EqualTo(Color.clear));
            Assert.That(dismissImage.raycastTarget, Is.True);

            var overlay = Resources.Load<GameObject>("Combat/EnemyOverlayCanvas");
            var overlayRect = overlay.GetComponent<RectTransform>();
            var overlayCanvas = overlay.GetComponent<Canvas>();
            Assert.That(overlayRect.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(overlayRect.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(overlayRect.offsetMin, Is.EqualTo(Vector2.zero));
            Assert.That(overlayRect.offsetMax, Is.EqualTo(Vector2.zero));
            Assert.That(overlayCanvas.overrideSorting, Is.False);
        }

        [Test]
        public void DamageNumberPool_ReappliesEveryDynamicValueAfterCriticalUse()
        {
            var owner = new GameObject("RuntimeObjectPrefabPoolTest");
            var authoredBaseFontSize = Resources.Load<GameObject>("Combat/CombatDamageText")
                .GetComponent<TextMeshProUGUI>().fontSize;
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var root = new GameObject("UiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(owner.transform, false);
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(ObjectPoolManager).GetMethod("SetUiRootForTest", flags).Invoke(manager, new object[] { root });

                manager.ShowDamageNumber(Vector2.zero, 100f, 0f, 2);
                var first = root.GetComponentInChildren<TextMeshProUGUI>(true);
                Assert.That(first.fontSize, Is.EqualTo(authoredBaseFontSize * 2.4f).Within(0.01f));
                typeof(ObjectPoolManager).GetMethod("TickCombatVfxForTest", flags).Invoke(manager, new object[] { 10f });

                manager.ShowDamageNumber(Vector2.zero, 25f, 0f, 0);
                var reused = root.GetComponentInChildren<TextMeshProUGUI>(true);
                Assert.That(reused, Is.SameAs(first));
                Assert.That(reused.fontSize, Is.EqualTo(authoredBaseFontSize).Within(0.01f));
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
            StringAssert.DoesNotContain("CreatePooledView", source);
            StringAssert.DoesNotContain("new GameObject(\"TowerRangeMask\"", source);
            StringAssert.DoesNotContain("new GameObject(RangeDismissSurfaceName", source);
            StringAssert.DoesNotContain("new GameObject(\"EnemyOverlayCanvas\"", source);
            StringAssert.Contains("EnemyViewPrefabResourcePath", source);
            StringAssert.Contains("TowerRangeIndicatorPrefabResourcePath", source);
            StringAssert.Contains("RangeDismissSurfacePrefabResourcePath", source);
            StringAssert.Contains("EnemyOverlayCanvasPrefabResourcePath", source);

            var boardSource = File.ReadAllText("Assets/Scripts/ChaosDice/Core/BoardSystem.cs");
            StringAssert.DoesNotContain("new GameObject($\"Tower_", boardSource);
            StringAssert.DoesNotContain("new GameObject(\"TierBadge\")", boardSource);
            var waveSource = File.ReadAllText("Assets/Scripts/ChaosDice/Core/WaveAndCombat.cs");
            StringAssert.DoesNotContain("new GameObject($\"Enemy_", waveSource);

            var uiSource = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.cs");
            StringAssert.DoesNotContain("CreateRuleBranchPanel", uiSource);
            var feedbackSource = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.RuleFeedback.cs");
            StringAssert.DoesNotContain("CreateRuleFeedbackText", feedbackSource);
            StringAssert.DoesNotContain("ruleFeedbackTextPool", feedbackSource);
        }

        [Test]
        public void MissingRequiredCombatPrefab_LogsErrorAndReturnsNull()
        {
            var owner = new GameObject("MissingPrefabOwner");
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var load = typeof(ObjectPoolManager).GetMethod("LoadRequiredCombatPrefab", flags);
                Assert.That(load, Is.Not.Null);
                LogAssert.Expect(
                    LogType.Error,
                    "[ObjectPoolManager] Missing combat prefab at Resources/Combat/DefinitelyMissing.prefab");
                var arguments = new object[] { null, "Combat/DefinitelyMissing" };
                var result = load.Invoke(manager, arguments);
                Assert.That(result, Is.Null);
                Assert.That(arguments[0], Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void TowerRangeIndicator_UsesPrefabOwnedColorAtRuntimeConstruction()
        {
            var owner = new GameObject("BatchARangeOwner");
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var root = new GameObject("UiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(owner.transform, false);
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(ObjectPoolManager).GetMethod("SetUiRootForTest", flags).Invoke(manager, new object[] { root });
                typeof(ObjectPoolManager).GetMethod("EnsureRangeIndicator", flags).Invoke(manager, null);

                var mask = root.Find("TowerRangeMask");
                Assert.That(mask, Is.Not.Null);
                var image = mask.Find("TowerRangeDisc").GetComponent<Image>();
                var prefabImage = Resources.Load<GameObject>("Combat/TowerRangeIndicator")
                    .transform.Find("TowerRangeDisc").GetComponent<Image>();
                Assert.That(image.color, Is.EqualTo(prefabImage.color));
                Assert.That(image.color, Is.EqualTo(new Color(0.2f, 0.75f, 1f, 0.22f)));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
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
