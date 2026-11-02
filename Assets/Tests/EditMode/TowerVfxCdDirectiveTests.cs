using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class TowerVfxCdDirectiveTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void CombatParticleInfrastructure_OwnsExactlyTenFixedSortedSystems()
        {
            var owner = new GameObject("TowerVfxCdInfrastructureTest");
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var uiRoot = new GameObject("ActiveUiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                uiRoot.SetParent(owner.transform, false);
                InvokePrivate(manager, "SetUiRootForTest", uiRoot);

                var ensure = typeof(ObjectPoolManager).GetMethod("EnsureCombatParticleSystems", PrivateInstance);
                Assert.That(ensure, Is.Not.Null);
                Assert.That(ensure.Invoke(manager, null), Is.True);

                var combatRoot = owner.transform.Find("TowerCombatVfxRoot");
                Assert.That(combatRoot, Is.Not.Null);
                Assert.That(combatRoot.childCount, Is.EqualTo(10));
                for (var i = 0; i < combatRoot.childCount; i++)
                {
                    var child = combatRoot.GetChild(i);
                    var particles = child.GetComponent<ParticleSystem>();
                    var renderer = child.GetComponent<ParticleSystemRenderer>();
                    Assert.That(particles, Is.Not.Null, child.name);
                    var expectedOrder = child.name == "CritImpactParticles"
                        ? GetPrivateConst<int>("COMBAT_PARTICLE_SORTING_ORDER") - 1
                        : GetPrivateConst<int>("COMBAT_PARTICLE_SORTING_ORDER");
                    Assert.That(renderer.sortingOrder, Is.EqualTo(expectedOrder), child.name);
                }

                var bullet = combatRoot.Find("SniperBulletParticles").GetComponent<ParticleSystem>();
                Assert.That(bullet.trails.enabled, Is.True);
                Assert.That(bullet.trails.lifetime.constant,
                    Is.EqualTo(GetPrivateConst<float>("BULLET_TRAIL_LIFETIME")).Within(0.0001f));
                Assert.That(bullet.trails.widthOverTrail.curveMultiplier,
                    Is.EqualTo(GetPrivateConst<float>("BULLET_TRAIL_WIDTH")).Within(0.0001f));
                Assert.That(bullet.trails.sizeAffectsWidth, Is.True);
                Assert.That(bullet.trails.inheritParticleColor, Is.False);
                Assert.That(bullet.trails.widthOverTrail.Evaluate(0f),
                    Is.EqualTo(GetPrivateConst<float>("BULLET_TRAIL_WIDTH")).Within(0.0001f));
                var trailMaterial = bullet.GetComponent<ParticleSystemRenderer>().trailMaterial;
                Assert.That(trailMaterial, Is.Not.Null);
                Assert.That(trailMaterial.color.r, Is.EqualTo(0x48 / 255f).Within(0.001f));
                Assert.That(trailMaterial.color.g, Is.EqualTo(0x6C / 255f).Within(0.001f));
                Assert.That(trailMaterial.color.b, Is.EqualTo(0x9C / 255f).Within(0.001f));
                Assert.That(trailMaterial.color.a, Is.EqualTo(0x80 / 255f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void AlleyMultishot_UsesOneSystemAndStaggersThreeCapturedTargets()
        {
            var owner = new GameObject("TowerVfxCdStaggerTest");
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var uiRoot = new GameObject("ActiveUiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                uiRoot.SetParent(owner.transform, false);
                InvokePrivate(manager, "SetUiRootForTest", uiRoot);
                var resolved = 0;
                manager.PlayTowerAttack(
                    TowerFaction.Alley,
                    Vector2.zero,
                    Vector2.one,
                    new List<Vector2> { new Vector2(-1f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f) },
                    0f,
                    null,
                    () => resolved++);

                var particles = (ParticleSystem)typeof(ObjectPoolManager).GetField("pebbleParticles", PrivateInstance).GetValue(manager);
                var pending = (IList)typeof(ObjectPoolManager).GetField("pendingProjectiles", PrivateInstance).GetValue(manager);
                var update = typeof(ObjectPoolManager).GetMethod("UpdatePendingCombatParticles", PrivateInstance);
                var stagger = GetPrivateConst<float>("MULTISHOT_STAGGER");
                Assert.That(resolved, Is.EqualTo(1));
                Assert.That(particles, Is.Not.Null);
                Assert.That(pending.Count, Is.EqualTo(2));

                update.Invoke(manager, new object[] { stagger + 0.001f });
                Assert.That(pending.Count, Is.EqualTo(1));
                update.Invoke(manager, new object[] { stagger + 0.001f });
                Assert.That(pending.Count, Is.Zero);
                Assert.That(owner.transform.Find("TowerCombatVfxRoot").childCount, Is.EqualTo(10));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void SpreadRipple_UsesExactCombatDiameterAtImpactPosition()
        {
            var owner = new GameObject("TowerVfxCdSpreadRippleTest");
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var uiRoot = new GameObject("ActiveUiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                uiRoot.SetParent(owner.transform, false);
                InvokePrivate(manager, "SetUiRootForTest", uiRoot);
                var hitPosition = new Vector2(1.25f, 2.5f);
                manager.ShowSpreadRipple(hitPosition, 0.75f, 1f);

                var pending = (IList)typeof(ObjectPoolManager).GetField("pendingImpacts", PrivateInstance).GetValue(manager);
                Assert.That(pending.Count, Is.EqualTo(1));
                var ripple = pending[0];
                var rippleType = ripple.GetType();
                var size = (float)rippleType.GetField("Size").GetValue(ripple);
                var position = (Vector2)rippleType.GetField("Position").GetValue(ripple);
                Assert.That(size, Is.EqualTo(1.5f).Within(0.0001f));
                Assert.That(position.x, Is.EqualTo(hitPosition.x).Within(0.0001f));
                Assert.That(position.y, Is.EqualTo(hitPosition.y).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [TestCase(1f, 0f, 0f)]
        [TestCase(0f, 1f, -90f)]
        [TestCase(0f, -1f, 90f)]
        public void ProjectileRotation_UsesClockwiseDegrees(float x, float y, float expected)
        {
            var method = typeof(ObjectPoolManager).GetMethod("GetProjectileRotationDegrees",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            var actual = (float)method.Invoke(null, new object[] { new Vector2(x, y) });
            Assert.That(actual, Is.EqualTo(expected).Within(0.001f));
        }

        [TestCase(0f, 1f, 0f)]
        [TestCase(1f, 0f, 90f)]
        [TestCase(-1f, 0f, -90f)]
        public void CardProjectileRotation_UsesUprightSprite(float x, float y, float expected)
        {
            var method = typeof(ObjectPoolManager).GetMethod("GetCardProjectileRotationDegrees",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            var actual = (float)method.Invoke(null, new object[] { new Vector2(x, y) });
            Assert.That(actual, Is.EqualTo(expected).Within(0.001f));
        }

        [Test]
        public void FixDirective_SourceKeepsVisualTimingColorAndSettingsCacheAligned()
        {
            var root = Directory.GetCurrentDirectory();
            var pool = File.ReadAllText(Path.Combine(root, "Assets/Scripts/ChaosDice/Core/ObjectPoolManager.cs"));
            var combat = TestSourceReader.CombatSources();
            var save = File.ReadAllText(Path.Combine(root, "Assets/Scripts/ChaosDice/Core/SaveManager.cs"));

            StringAssert.Contains("PROJECTILE_FLIGHT_TIME = 0.18f", pool);
            StringAssert.Contains("BULLET_FLIGHT_TIME = 0.14f", pool);
            StringAssert.Contains("var color = Color.white", pool);
            StringAssert.Contains("? 360f : 0f", pool);
            StringAssert.Contains("return pooled != null ? pooled.VfxColor : Color.white", pool);
            StringAssert.Contains("pooled != null ? pooled.FireFlashRotation : 0f", pool);
            StringAssert.Contains("ShowDamageNumber(hit.HitPosition, hit.Damage, hit.VisualDelay, hit.CritStacks)", combat);
            StringAssert.Contains("BULLET_FLIGHT_TIME * distanceRatio", combat);
            StringAssert.Contains("PROJECTILE_FLIGHT_TIME + shot", combat);
            StringAssert.Contains("VisualDelay = primary.VisualDelay", combat);
            StringAssert.Contains("if (hasCachedReducedMotion)", save);
            StringAssert.Contains("cachedReducedMotion = value", save);
        }

        [Test]
        public void PendingHit_DelaysDamageOnceAndClearsWhenWaveStops()
        {
            var owner = new GameObject("TowerVfxFix2PendingHitTest");
            try
            {
                var wave = owner.AddComponent<WaveSystem>();
                var combat = owner.AddComponent<TowerCombat>();
                typeof(TowerCombat).GetField("wave", PrivateInstance)?.SetValue(combat, wave);
                typeof(WaveSystem).GetField("running", PrivateInstance)?.SetValue(wave, true);

                var enemies = (IList)typeof(WaveSystem).GetField("enemies", PrivateInstance)?.GetValue(wave);
                Assert.That(enemies, Is.Not.Null);
                var enemy = new EnemyRuntime { Id = 501, Hp = 100f, Position = Vector2.one };
                enemies.Add(enemy);

                var hitType = typeof(TowerCombat).GetNestedType("AttackHit", BindingFlags.NonPublic);
                Assert.That(hitType, Is.Not.Null);
                var hitsType = typeof(List<>).MakeGenericType(hitType);
                var hits = (IList)System.Activator.CreateInstance(hitsType);
                var hit = System.Activator.CreateInstance(hitType);
                hitType.GetField("Enemy")?.SetValue(hit, enemy);
                hitType.GetField("Damage")?.SetValue(hit, (BigDyadic)25f);
                hitType.GetField("HitPosition")?.SetValue(hit, enemy.Position);
                hitType.GetField("VisualDelay")?.SetValue(hit, 0.15f);
                hits.Add(hit);

                var apply = typeof(TowerCombat).GetMethod("ApplyAttackHits", PrivateInstance);
                var update = typeof(TowerCombat).GetMethod("UpdatePendingHits", PrivateInstance);
                var pendingField = typeof(TowerCombat).GetField("pendingHits", PrivateInstance);
                Assert.That(apply, Is.Not.Null);
                Assert.That(update, Is.Not.Null);
                Assert.That(pendingField, Is.Not.Null);

                apply.Invoke(combat, new object[] { hits });
                var pending = (IList)pendingField.GetValue(combat);
                Assert.That(enemy.Hp.ToSingle(), Is.EqualTo(100f));
                Assert.That(pending.Count, Is.EqualTo(1));
                var scheduled = pending[0];
                var scheduledHit = scheduled.GetType().GetField("Hit")?.GetValue(scheduled);
                Assert.That(scheduledHit, Is.Not.Null);
                Assert.That((float)hitType.GetField("VisualDelay")?.GetValue(scheduledHit), Is.Zero);

                update.Invoke(combat, new object[] { 0.14f });
                Assert.That(enemy.Hp.ToSingle(), Is.EqualTo(100f));
                Assert.That(pending.Count, Is.EqualTo(1));
                update.Invoke(combat, new object[] { 0.02f });
                Assert.That(enemy.Hp.ToSingle(), Is.EqualTo(75f));
                Assert.That(pending.Count, Is.Zero);

                hits.Clear();
                hits.Add(hit);
                apply.Invoke(combat, new object[] { hits });
                Assert.That(pending.Count, Is.EqualTo(1));
                typeof(WaveSystem).GetField("running", PrivateInstance)?.SetValue(wave, false);
                update.Invoke(combat, new object[] { 1f });
                Assert.That(pending.Count, Is.Zero);
                Assert.That(enemy.Hp.ToSingle(), Is.EqualTo(75f));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void MuzzleAnchor_UsesTowerLocalCoordinatesAndKeepsFactionFallback()
        {
            var owner = new GameObject("TowerVfxFix2MuzzleAnchorTest", typeof(RectTransform));
            try
            {
                var towerRect = owner.GetComponent<RectTransform>();
                towerRect.position = new Vector3(300f, 500f, 0f);
                towerRect.localScale = new Vector3(0.65f, 0.65f, 1f);
                var cat = new GameObject("Cat", typeof(RectTransform)).GetComponent<RectTransform>();
                cat.SetParent(towerRect, false);
                cat.localPosition = new Vector3(12f, 34f, 0f);
                var anchor = new GameObject("MuzzleAnchor", typeof(RectTransform)).GetComponent<RectTransform>();
                anchor.SetParent(cat, false);
                anchor.localPosition = new Vector3(-7f, 46f, 0f);

                var prefabView = owner.AddComponent<FactionTowerPrefabView>();
                prefabView.MuzzleAnchor = anchor;
                prefabView.FireFlashRotation = -90f;
                prefabView.VfxColor = new Color32(0x48, 0x6C, 0x9C, 0xFF);
                var pooled = prefabView.BindRuntime();
                Assert.That(pooled.MuzzleAnchor, Is.SameAs(anchor));
                Assert.That(pooled.FireFlashRotation, Is.EqualTo(-90f));
                Assert.That(pooled.VfxColor, Is.EqualTo(prefabView.VfxColor));

                var method = typeof(ObjectPoolManager).GetMethod("GetFireFlashUiPosition",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That(method, Is.Not.Null);
                var worldPosition = new Vector2(1.5f, -0.5f);
                var expected = ObjectPoolManager.WorldToUiPosition(worldPosition)
                    + (Vector2)towerRect.InverseTransformPoint(anchor.position);
                var actual = (Vector2)method.Invoke(null, new object[] { worldPosition, pooled });
                Assert.That(actual.x, Is.EqualTo(expected.x).Within(0.0001f));
                Assert.That(actual.y, Is.EqualTo(expected.y).Within(0.0001f));

                var fallback = (Vector2)method.Invoke(null, new object[] { worldPosition, null });
                Assert.That(fallback, Is.EqualTo(ObjectPoolManager.WorldToUiPosition(worldPosition)));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void Fix2Directive_SourceWiresBothProjectilePathsAndSingleDelayClock()
        {
            var root = Directory.GetCurrentDirectory();
            var pool = File.ReadAllText(Path.Combine(root, "Assets/Scripts/ChaosDice/Core/ObjectPoolManager.cs"));
            var combat = TestSourceReader.CombatSources();

            Assert.That(System.Text.RegularExpressions.Regex.Matches(pool,
                @"PlayFactionProjectiles\(faction, fromWorld, projectileTargets, continuePastTargets, towerView\)").Count,
                Is.EqualTo(2));
            StringAssert.DoesNotContain("case CueKind.TowerFire:", pool);
            StringAssert.Contains("EmitFireFlash(fromWorld, towerView)", pool);
            StringAssert.Contains("towerRect.InverseTransformPoint(anchor.position)", pool);
            StringAssert.Contains("var startUi = GetFireFlashUiPosition(fromWorld, pooled)", pool);
            StringAssert.Contains("hit.VisualDelay = 0f", combat);
            StringAssert.Contains("UpdatePendingHits(Time.deltaTime)", combat);
            StringAssert.Contains("pendingHits.Clear()", combat);
        }

        [Test]
        public void SourceRegression_RemovesPlaceholderBeamAndPreservesCapturedCombatEndpoints()
        {
            var root = Directory.GetCurrentDirectory();
            var pool = File.ReadAllText(Path.Combine(root, "Assets/Scripts/ChaosDice/Core/ObjectPoolManager.cs"));
            var combat = TestSourceReader.CombatSources();

            StringAssert.DoesNotContain("private void PlayBeam", pool);
            StringAssert.DoesNotContain("private void PlayProjectile", pool);
            StringAssert.DoesNotContain("SniperLaserBeam", pool);
            StringAssert.Contains("projectileTargets.Add(candidates[hitsThisLine - 1].Position)", combat);
            StringAssert.Contains("projectileTargets.Add(shotTarget.Position)", combat);
            StringAssert.Contains("IsSpreadSecondary = true", combat);
            StringAssert.Contains("ShowSpreadRipple(hit.HitPosition, UpgradeTuning.SpreadHitRadius", combat);
            StringAssert.Contains("var radius = UpgradeTuning.SpreadHitRadius;", combat);
        }

        private static object InvokePrivate(ObjectPoolManager manager, string methodName, params object[] args)
        {
            var method = typeof(ObjectPoolManager).GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            return method.Invoke(manager, args);
        }

        private static T GetPrivateConst<T>(string fieldName)
        {
            var field = typeof(ObjectPoolManager).GetField(fieldName,
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(field, Is.Not.Null, fieldName);
            return (T)field.GetRawConstantValue();
        }
    }
}
