using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests.EditMode
{
    public sealed class SniperProjectileLifetimeDirectiveTests
    {
        private const BindingFlags StaticAny = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void PierceBudget_DecidesWhetherBulletContinuesPastLastHit()
        {
            var method = typeof(TowerCombat).GetMethod("ShouldSniperProjectileContinue", StaticAny);
            Assert.That(method, Is.Not.Null);
            Assert.That((bool)method.Invoke(null, new object[] { 1, 2 }), Is.True);
            Assert.That((bool)method.Invoke(null, new object[] { 2, 2 }), Is.False);
            Assert.That((bool)method.Invoke(null, new object[] { 0, 2 }), Is.False);
        }

        [Test]
        public void ContinuedBulletEndpoint_IsOutsideScreenBoundsAlongShotDirection()
        {
            var method = typeof(ObjectPoolManager).GetMethod("ExtendProjectileToUiEdge", StaticAny);
            Assert.That(method, Is.Not.Null);
            var bounds = new Rect(-960f, -540f, 1920f, 1080f);
            var start = new Vector2(0f, -300f);
            var impact = new Vector2(0f, 100f);
            var endpoint = (Vector2)method.Invoke(null, new object[] { bounds, start, impact });
            Assert.That(endpoint.y, Is.GreaterThan(bounds.yMax));
            Assert.That(endpoint.x, Is.EqualTo(0f).Within(0.001f));
        }
    }
}