using System.IO;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class BaseHitImpactTests
    {
        private const float Tolerance = 0.0001f;
        private static readonly BindingFlags PrivateInstance =
            BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(0.01f, 1.06f)]
        [TestCase(0.02f, 1.12f)]
        [TestCase(0.05f, 1.30f)]
        public void MagnitudeGain_ScalesWithLostHpRatio(float magnitude, float expected)
        {
            Assert.That(ObjectPoolManager.GetBaseHitMagnitudeGain(magnitude),
                Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void MagnitudeGain_CapsAtTenPercent()
        {
            Assert.That(ObjectPoolManager.GetBaseHitMagnitudeGain(0.50f),
                Is.EqualTo(1.60f).Within(Tolerance));
        }

        [Test]
        public void MagnitudeGain_NegativeValueFallsBackToOne()
        {
            Assert.That(ObjectPoolManager.GetBaseHitMagnitudeGain(-1f),
                Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void ImpactSize_IsLargerThanRegularGruntImpact()
        {
            Assert.That(ObjectPoolManager.BASE_HIT_IMPACT_SIZE,
                Is.GreaterThan(ObjectPoolManager.IMPACT_SIZE));
        }

        [TestCase(1, "-1")]
        [TestCase(2, "-2")]
        [TestCase(5, "-5")]
        public void DamageLabel_UsesAbsoluteVariantValue(int leakDamage, string expected)
        {
            Assert.That(ObjectPoolManager.FormatBaseHitDamage(leakDamage), Is.EqualTo(expected));
        }

[Test]
        public void BaseHitNumber_UsesDedicatedRedNegativeLabel()
        {
            var owner = new GameObject("BaseHitNumberTest");
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var root = new GameObject("ActiveUiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(owner.transform, false);
                manager.SetUiRootForTest(root);

                typeof(ObjectPoolManager).GetMethod("ShowBaseHitNumber", PrivateInstance)
                    ?.Invoke(manager, new object[] { Vector2.zero, 2 });

                var label = root.GetComponentInChildren<TextMeshProUGUI>(true);
                Assert.That(label, Is.Not.Null);
                Assert.That(label.text, Is.EqualTo("-2"));
                var expectedColor = (Color)new Color32(0xD8, 0x20, 0x00, 0xFF);
                Assert.That(label.color.r, Is.EqualTo(expectedColor.r).Within(Tolerance));
                Assert.That(label.color.g, Is.EqualTo(expectedColor.g).Within(Tolerance));
                Assert.That(label.color.b, Is.EqualTo(expectedColor.b).Within(Tolerance));
                Assert.That(label.color.a, Is.EqualTo(expectedColor.a).Within(Tolerance));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void Source_WiresVariantAndUsesCorrectReadabilityFloors()
        {
            var root = Directory.GetCurrentDirectory();
            var wave = File.ReadAllText(Path.Combine(root,
                "Assets/Scripts/ChaosDice/Core/WaveSystem.cs"));
            var pool = File.ReadAllText(Path.Combine(root,
                "Assets/Scripts/ChaosDice/Core/ObjectPoolManager.cs"));

            StringAssert.Contains("new Vector2(enemy.Position.x, GetBaseBoundaryY())", wave);
            StringAssert.Contains("variant: leakDamage", wave);
            StringAssert.DoesNotContain("magnitude * maxHp", pool);
            StringAssert.Contains("PlayBaseHitImpact(signal.WorldPos, signal.Magnitude, signal.Variant)", pool);
            StringAssert.Contains("GetImpactParticles(TowerImpactVfxKind.Splash)", pool);
            StringAssert.Contains("ReadableDuration(HIT_IMPACT_DURATION, MIN_READABLE_FLASH", pool);
            StringAssert.Contains("ReadableDuration(DAMAGE_NUM_DURATION, MIN_READABLE_TEXT", pool);
            StringAssert.Contains("Count = reducedMotion ? 1 : 2", pool);
        }
    }
}
