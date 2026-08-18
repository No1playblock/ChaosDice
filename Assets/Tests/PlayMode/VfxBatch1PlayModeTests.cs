using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class VfxBatch1PlayModeTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject owner;
        private ObjectPoolManager manager;
        private Transform combatRoot;
        private bool originalReducedMotion;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            originalReducedMotion = SaveManager.LoadReducedMotion();
            SaveManager.SaveReducedMotion(false);
            owner = new GameObject("VfxBatch1PlayModeTest");
            manager = owner.AddComponent<ObjectPoolManager>();
            var uiRoot = new GameObject("ActiveUiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
            uiRoot.SetParent(owner.transform, false);
            Invoke("SetUiRootForTest", uiRoot);
            yield return null;
            combatRoot = owner.transform.Find("TowerCombatVfxRoot");
            Assert.That(combatRoot, Is.Not.Null);
            Assert.That(combatRoot.childCount, Is.EqualTo(9));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveManager.SaveReducedMotion(originalReducedMotion);
            if (owner != null) UnityEngine.Object.Destroy(owner);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TowerUpgrade_EmitsBurstThenDelayedGlow()
        {
            var burst = Particles("UpgradeBurstParticles");
            GameCueBus.Emit(CueKind.TowerUpgrade, Vector2.zero, 1f, (int)TowerFaction.Alley);
            Assert.That(burst.particleCount, Is.EqualTo(1));

            manager.enabled = false;
            Invoke("UpdatePendingCombatParticles", FloatConstant("UPGRADE_GLOW_DELAY") + 0.01f);
            Assert.That(burst.particleCount, Is.EqualTo(2));
            manager.enabled = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TowerSpawn_EmitsCommonPopWithoutAlleyPebbleAndOtherFactionSignatures()
        {
            ClearAllParticles();
            var pop = Particles("SpawnPopParticles");
            var alleyPebble = Particles("AlleyPebbleParticles");

            GameCueBus.Emit(CueKind.TowerSpawn, Vector2.zero, 1f, (int)TowerFaction.Alley);
            Assert.That(pop.particleCount, Is.EqualTo(1));
            Assert.That(alleyPebble.particleCount, Is.Zero);

            Invoke("UpdatePendingCombatParticles", FloatConstant("UPGRADE_GLOW_DELAY") + 0.01f);
            Assert.That(alleyPebble.particleCount, Is.Zero, "Alley spawn must not reuse its projectile VFX.");

            foreach (var faction in new[] { TowerFaction.Sniper, TowerFaction.Witch })
            {
                ClearAllParticles();
                pop = Particles("SpawnPopParticles");
                var signature = faction == TowerFaction.Sniper
                    ? Particles("SniperBulletParticles")
                    : Particles("ImpactSplashParticles");

                GameCueBus.Emit(CueKind.TowerSpawn, Vector2.zero, 1f, (int)faction);
                Assert.That(pop.particleCount, Is.EqualTo(1), faction.ToString());
                Assert.That(signature.particleCount, Is.Zero, faction + " signature must keep its authored delay.");

                Invoke("UpdatePendingCombatParticles", FloatConstant("UPGRADE_GLOW_DELAY") + 0.01f);
                Assert.That(signature.particleCount, Is.EqualTo(1), faction.ToString());
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator GachaRollAndBranchPick_DoNotEmitVisualParticles()
        {
            ClearAllParticles();
            GameCueBus.Emit(CueKind.GachaRoll, Vector2.zero, 1f, (int)TowerFaction.Alley);
            GameCueBus.Emit(CueKind.BranchPick, Vector2.zero, 1f, 0);
            Invoke("UpdatePendingCombatParticles", FloatConstant("UPGRADE_GLOW_DELAY") + 0.01f);

            var total = 0;
            for (var i = 0; i < combatRoot.childCount; i++)
            {
                var particles = combatRoot.GetChild(i).GetComponent<ParticleSystem>();
                if (particles != null) total += particles.particleCount;
            }
            Assert.That(total, Is.Zero);
            yield return null;
        }

        private ParticleSystem Particles(string name)
        {
            var child = combatRoot.Find(name);
            Assert.That(child, Is.Not.Null, name);
            return child.GetComponent<ParticleSystem>();
        }

        private void ClearAllParticles()
        {
            for (var i = 0; i < combatRoot.childCount; i++)
            {
                var particles = combatRoot.GetChild(i).GetComponent<ParticleSystem>();
                if (particles != null) particles.Clear(true);
            }
            Invoke("UpdatePendingCombatParticles", 10f);
            for (var i = 0; i < combatRoot.childCount; i++)
            {
                var particles = combatRoot.GetChild(i).GetComponent<ParticleSystem>();
                if (particles != null) particles.Clear(true);
            }
        }

        private static float FloatConstant(string name)
        {
            var field = typeof(ObjectPoolManager).GetField(name,
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            return (float)field.GetRawConstantValue();
        }

        private object Invoke(string methodName, params object[] args)
        {
            var method = typeof(ObjectPoolManager).GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            return method.Invoke(manager, args);
        }
    

        [UnityTest]
        public IEnumerator ReducedMotion_KeepsPrimaryBurstAndSkipsSecondaryChannels()
        {
            SaveManager.SaveReducedMotion(true);
            ClearAllParticles();

            var upgrade = Particles("UpgradeBurstParticles");
            GameCueBus.Emit(CueKind.TowerUpgrade, Vector2.zero, 1f, (int)TowerFaction.Alley);
            Invoke("UpdatePendingCombatParticles", FloatConstant("UPGRADE_GLOW_DELAY") + 0.01f);
            Assert.That(upgrade.particleCount, Is.EqualTo(1));

            ClearAllParticles();
            var pop = Particles("SpawnPopParticles");
            var signature = Particles("AlleyPebbleParticles");
            GameCueBus.Emit(CueKind.TowerSpawn, Vector2.zero, 1f, (int)TowerFaction.Alley);
            Invoke("UpdatePendingCombatParticles", FloatConstant("UPGRADE_GLOW_DELAY") + 0.01f);
            Assert.That(pop.particleCount, Is.EqualTo(1));
            Assert.That(signature.particleCount, Is.Zero);
            yield return null;
        }
}
}
