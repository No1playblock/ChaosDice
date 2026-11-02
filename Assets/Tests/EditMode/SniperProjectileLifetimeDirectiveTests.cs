using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests.EditMode
{
    public sealed class SniperProjectileLifetimeDirectiveTests
    {
        private const BindingFlags StaticAny = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void PierceRay_UsesRenderedDiagonalInsteadOfPrimaryTargetColumn()
        {
            var method = typeof(TowerCombat).GetMethod("TryGetPierceProjection", StaticAny);
            Assert.That(method, Is.Not.Null);
            var origin = new Vector2(0f, -1f);
            var direction = new Vector2(1f, 1f).normalized;
            var onRay = new object[] { origin, direction, new Vector2(1f, 0f), 0.62f, 0f };
            var sameColumnButOffRay = new object[] { origin, direction, new Vector2(1f, 1f), 0.62f, 0f };
            Assert.That((bool)method.Invoke(null, onRay), Is.True);
            Assert.That((bool)method.Invoke(null, sameColumnButOffRay), Is.False);
            Assert.That((float)onRay[4], Is.EqualTo(new Vector2(1f, 1f).magnitude).Within(0.001f));
        }

        [Test]
        public void PierceRay_DoesNotHitBehindTheCard()
        {
            var method = typeof(TowerCombat).GetMethod("TryGetPierceProjection", StaticAny);
            Assert.That(method, Is.Not.Null);
            Assert.That((bool)method.Invoke(null, new object[] {
                Vector2.zero, Vector2.up, Vector2.down, 0.62f, 0f
            }), Is.False);
        }
    }
}
