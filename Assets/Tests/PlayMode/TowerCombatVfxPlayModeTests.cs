using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class TowerCombatVfxPlayModeTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator OrdinaryImpact_UsesEightFramesAndReusesContactLightAndGlow()
        {
            var owner = new GameObject("AnimatedImpactPlayModeTest");
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var uiRoot = new GameObject("ActiveUiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                uiRoot.SetParent(owner.transform, false);
                InvokePrivate(manager, "SetUiRootForTest", uiRoot);
                yield return null;

                var root = owner.transform.Find("TowerCombatVfxRoot");
                var initialChildCount = root.childCount;
                foreach (var name in new[] { "ImpactShardParticles", "ImpactPierceParticles" })
                {
                    var particles = root.Find(name).GetComponent<ParticleSystem>();
                    var sheet = particles.textureSheetAnimation;
                    Assert.That(sheet.enabled, Is.True, name);
                    Assert.That(sheet.numTilesX, Is.EqualTo(4), name);
                    Assert.That(sheet.numTilesY, Is.EqualTo(2), name);
                    Assert.That(sheet.animation, Is.EqualTo(ParticleSystemAnimationType.WholeSheet), name);
                    Assert.That(particles.GetComponent<ParticleSystemRenderer>().sharedMaterial.mainTexture.name,
                        Is.EqualTo("vfx_impact_animated_4x2"), name);
                    Assert.That(particles.GetComponent<ParticleSystemRenderer>().sortingOrder,
                        Is.EqualTo(19), name);
                    Assert.That(particles.GetComponent<ParticleSystemRenderer>().enabled,
                        Is.False, "The uGUI frames are the sole visible ordinary impact.");
                }

                var impactType = typeof(ObjectPoolManager).Assembly.GetType("ChaosDice.TowerImpactVfxKind");
                var emit = typeof(ObjectPoolManager).GetMethod("ShowTowerHitImpact", PrivateInstance);
                Assert.That(impactType, Is.Not.Null);
                Assert.That(emit, Is.Not.Null);
                emit.Invoke(manager, new object[] { Vector2.zero, System.Enum.Parse(impactType, "Shard"), 0f, 0, null });

                var shard = root.Find("ImpactShardParticles").GetComponent<ParticleSystem>();
                var buffer = new ParticleSystem.Particle[1];
                Assert.That(shard.GetParticles(buffer), Is.EqualTo(1));
                Assert.That(buffer[0].startColor, Is.EqualTo((Color32)Color.white));
                var frames = uiRoot.Find("OrdinaryImpactFrames");
                Assert.That(frames, Is.Not.Null);
                Assert.That(frames.childCount, Is.EqualTo(32));
                var frame0 = frames.Find("OrdinaryImpactFrame0").GetComponent<UnityEngine.UI.RawImage>();
                var glow0 = frames.Find("OrdinaryImpactGlow0").GetComponent<UnityEngine.UI.RawImage>();
                Assert.That(frame0.gameObject.activeSelf, Is.True);
                Assert.That(glow0.gameObject.activeSelf, Is.True);
                Assert.That(frame0.uvRect, Is.EqualTo(new Rect(0f, 0.5f, 0.25f, 0.5f)));
                manager.enabled = false;
                for (var frame = 1; frame < 8; frame++)
                {
                    InvokePrivate(manager, "UpdateImpactUiFrames", 0.0188f);
                    var expectedUv = new Rect((frame % 4) * 0.25f,
                        0.5f - (frame / 4) * 0.5f, 0.25f, 0.5f);
                    Assert.That(frame0.uvRect, Is.EqualTo(expectedUv), "Frame " + frame);
                }
                var light = root.Find("ImpactContactLight0");
                Assert.That(light, Is.Not.Null);
                Assert.That(System.Array.Exists(light.GetComponents<Component>(), c => c.GetType().Name == "Light2D"),
                    Is.True);

                for (var i = 0; i < 8; i++)
                    emit.Invoke(manager, new object[] { Vector2.zero, System.Enum.Parse(impactType, "Pierce"), 0f, 0, null });
                Assert.That(root.childCount, Is.EqualTo(initialChildCount + 4),
                    "The contact effects must reuse four lights.");
                manager.ClearBattleVisuals();
                Assert.That(frame0.gameObject.activeSelf, Is.False);
                Assert.That(glow0.gameObject.activeSelf, Is.False);
            }
            finally
            {
                Object.Destroy(owner);
            }
        }

        [UnityTest]
        public IEnumerator ProjectilesMuzzleAndRipple_EmitFromNineFixedSystemsAtRuntime()
        {
            var owner = new GameObject("TowerCombatVfxPlayModeTest");
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var uiRoot = new GameObject("ActiveUiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                uiRoot.SetParent(owner.transform, false);
                InvokePrivate(manager, "SetUiRootForTest", uiRoot);
                yield return null;

                var combatRoot = owner.transform.Find("TowerCombatVfxRoot");
                Assert.That(combatRoot, Is.Not.Null);
                Assert.That(combatRoot.childCount, Is.EqualTo(9));

                manager.PlayTowerAttack(
                    TowerFaction.Alley,
                    Vector2.zero,
                    Vector2.one,
                    new List<Vector2> { new Vector2(-1f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f) },
                    0f,
                    null,
                    null);
                var pebble = combatRoot.Find("AlleyPebbleParticles").GetComponent<ParticleSystem>();
                manager.enabled = false;
                var update = typeof(ObjectPoolManager).GetMethod("UpdatePendingCombatParticles", PrivateInstance);
                Assert.That(pebble.particleCount, Is.EqualTo(1));
                var projectileBuffer = new ParticleSystem.Particle[3];
                Assert.That(pebble.GetParticles(projectileBuffer), Is.EqualTo(1));
                Assert.That(projectileBuffer[0].startColor, Is.EqualTo((Color32)Color.white));
                Assert.That(Mathf.Abs(projectileBuffer[0].angularVelocity), Is.EqualTo(360f).Within(0.001f));
                update.Invoke(manager, new object[] { 0.031f });
                Assert.That(pebble.particleCount, Is.EqualTo(2));
                update.Invoke(manager, new object[] { 0.031f });
                Assert.That(pebble.particleCount, Is.EqualTo(3));
                manager.enabled = true;

                manager.PlayTowerAttack(
                    TowerFaction.Sniper,
                    Vector2.zero,
                    new Vector2(0f, 2f),
                    new List<Vector2> { new Vector2(0f, 2f) },
                    0f,
                    null,
                    null);
                var bullet = combatRoot.Find("SniperBulletParticles").GetComponent<ParticleSystem>();
                Assert.That(bullet.particleCount, Is.EqualTo(1));
                Assert.That(bullet.trails.enabled, Is.True);
                Assert.That(bullet.GetParticles(projectileBuffer), Is.EqualTo(1));
                Assert.That(projectileBuffer[0].startColor, Is.EqualTo((Color32)Color.white));

                var muzzle = combatRoot.Find("TowerMuzzleParticles").GetComponent<ParticleSystem>();
                Assert.That(muzzle.particleCount, Is.EqualTo(2));
                var muzzleBuffer = new ParticleSystem.Particle[3];
                Assert.That(muzzle.GetParticles(muzzleBuffer), Is.EqualTo(2));
                Assert.That(muzzleBuffer[1].rotation, Is.EqualTo(-90f).Within(0.001f),
                    "The authored +X muzzle sprite must stay fixed at 12 o'clock for Sniper.");
                GameCueBus.Emit(CueKind.TowerFire, Vector2.zero, variant: (int)TowerFaction.Alley);
                Assert.That(muzzle.particleCount, Is.EqualTo(2), "Projectile factions emit muzzle from their shared launch path only.");
                GameCueBus.Emit(CueKind.TowerFire, Vector2.zero, variant: (int)TowerFaction.Witch);
                Assert.That(muzzle.particleCount, Is.EqualTo(3), "Witch still emits muzzle without a projectile.");

                manager.ShowSpreadRipple(new Vector2(0.5f, 1.5f), 0.75f);
                var ripple = combatRoot.Find("ImpactSplashParticles").GetComponent<ParticleSystem>();
                var buffer = new ParticleSystem.Particle[1];
                Assert.That(ripple.GetParticles(buffer), Is.EqualTo(1));
                Assert.That(buffer[0].startSize, Is.EqualTo(1.5f).Within(0.0001f));
                Assert.That(ripple.GetComponent<ParticleSystemRenderer>().sortingOrder, Is.EqualTo(25));

                var allocationTargets = new List<Vector2> { Vector2.one };
                manager.PlayTowerAttack(TowerFaction.Alley, Vector2.zero, Vector2.one,
                    allocationTargets, 0f, null, null);
                System.GC.GetAllocatedBytesForCurrentThread();
                var allocatedBefore = System.GC.GetAllocatedBytesForCurrentThread();
                manager.PlayTowerAttack(TowerFaction.Alley, Vector2.zero, Vector2.one,
                    allocationTargets, 0f, null, null);
                var allocatedAfter = System.GC.GetAllocatedBytesForCurrentThread();
                Assert.That(allocatedAfter - allocatedBefore, Is.Zero,
                    "A warmed projectile/muzzle emission must not allocate managed memory.");
            }
            finally
            {
                Object.Destroy(owner);
            }
        }

        private static object InvokePrivate(ObjectPoolManager manager, string methodName, params object[] args)
        {
            var method = typeof(ObjectPoolManager).GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            return method.Invoke(manager, args);
        }
    

[UnityTest]
        public IEnumerator SniperProjectile_ContinuesPastHitToScreenEdgeUntilPierceBudgetIsSpent()
        {
            var owner = new GameObject("SniperPierceProjectilePersistenceTest");
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var uiRoot = new GameObject("ActiveUiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                uiRoot.SetParent(owner.transform, false);
                uiRoot.sizeDelta = new Vector2(1920f, 1080f);
                InvokePrivate(manager, "SetUiRootForTest", uiRoot);
                yield return null;

                var targets = new List<Vector2> { new Vector2(0f, 2f) };
                var flightTime = (float)typeof(ObjectPoolManager)
                    .GetField("PROJECTILE_FLIGHT_TIME", BindingFlags.Static | BindingFlags.NonPublic)
                    .GetRawConstantValue();
                manager.PlayTowerAttack(
                    TowerFaction.Sniper,
                    Vector2.zero,
                    targets[0],
                    targets,
                    new List<bool> { true },
                    0f,
                    null,
                    null);

                var bullet = owner.transform.Find("TowerCombatVfxRoot/SniperBulletParticles").GetComponent<ParticleSystem>();
                var buffer = new ParticleSystem.Particle[1];
                Assert.That(bullet.GetParticles(buffer), Is.EqualTo(1));
                Assert.That(buffer[0].startLifetime, Is.GreaterThan(flightTime));
                var continuedEndUi = ObjectPoolManager.WorldToUiPosition(
                    (Vector2)buffer[0].position + (Vector2)buffer[0].velocity * buffer[0].startLifetime);
                Assert.That(continuedEndUi.y, Is.GreaterThan(uiRoot.rect.yMax));

                bullet.Clear(true);
                manager.PlayTowerAttack(
                    TowerFaction.Sniper,
                    Vector2.zero,
                    targets[0],
                    targets,
                    new List<bool> { false },
                    0f,
                    null,
                    null);
                Assert.That(bullet.GetParticles(buffer), Is.EqualTo(1));
                Assert.That(buffer[0].startLifetime, Is.EqualTo(flightTime).Within(0.001f));
            }
            finally
            {
                Object.Destroy(owner);
            }
        }
}
}
