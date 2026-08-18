using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class TowerFieldVfxPlayModeTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        [UnityTest]
        public IEnumerator ActiveFields_AreMirroredOneToOneAndFadeWhenRemoved()
        {
            var owner = new GameObject("TowerFieldVfxPlayModeTest");
            try
            {
                var combat = owner.AddComponent<TowerCombat>();
                var pool = owner.AddComponent<ObjectPoolManager>();
                pool.SetAreaDotFieldSource(combat);

                var list = (IList)typeof(TowerCombat)
                    .GetField("activeAreaDotFields", PrivateInstance)
                    .GetValue(combat);
                var fieldType = typeof(TowerCombat).GetNestedType("AreaDotField", BindingFlags.NonPublic);
                Assert.That(fieldType, Is.Not.Null);

                var first = CreateField(fieldType, new Vector2(0.5f, 2f), 1.25f);
                var second = CreateField(fieldType, new Vector2(0.5f, 2f), 0.75f);
                list.Add(first);
                list.Add(second);
                yield return null;

                var root = owner.transform.Find("TowerFieldVfxRoot");
                Assert.That(root, Is.Not.Null);
                var activeParticles = ActiveFieldParticles(root);
                Assert.That(activeParticles, Has.Length.EqualTo(2));
                AssertParticle(activeParticles[0]);
                AssertParticle(activeParticles[1]);

                list.Remove(first);
                yield return new WaitForSeconds(0.2f);
                activeParticles = ActiveFieldParticles(root);
                Assert.That(activeParticles, Has.Length.EqualTo(1));

                list.Clear();
                yield return new WaitForSeconds(0.2f);
                Assert.That(ActiveFieldParticles(root), Is.Empty);
            }
            finally
            {
                Object.Destroy(owner);
            }
        }

        private static object CreateField(System.Type fieldType, Vector2 position, float radius)
        {
            var field = System.Activator.CreateInstance(fieldType);
            fieldType.GetField("Position").SetValue(field, position);
            fieldType.GetField("Radius").SetValue(field, radius);
            fieldType.GetField("Duration").SetValue(field, 3f);
            fieldType.GetField("TickInterval").SetValue(field, 0.5f);
            fieldType.GetField("Elapsed").SetValue(field, 0f);
            fieldType.GetField("NextTickAt").SetValue(field, 0.5f);
            return field;
        }

        private static ParticleSystem[] ActiveFieldParticles(Transform root)
        {
            var all = root.GetComponentsInChildren<ParticleSystem>(true);
            var active = new System.Collections.Generic.List<ParticleSystem>();
            for (var i = 0; i < all.Length; i++)
            {
                if (all[i].gameObject.activeSelf)
                {
                    active.Add(all[i]);
                }
            }
            return active.ToArray();
        }

        private static void AssertParticle(ParticleSystem particles)
        {
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            Assert.That(renderer.sortingOrder, Is.EqualTo(15));
            var buffer = new ParticleSystem.Particle[1];
            Assert.That(particles.GetParticles(buffer), Is.EqualTo(1));
            Assert.That(buffer[0].startSize, Is.GreaterThan(0f));
            Assert.That(buffer[0].startColor.a / 255f, Is.InRange(0.49f, 0.61f));
        }
    }
}
