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

                manager.ShowSpreadRipple(new Vector2(0.5f, 1.5f), 0.75f, TowerFaction.Alley);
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
