using System.IO;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
        public void BaseHpPunch_TargetsGaugeAndLeavesFillScaleUntouched()
        {
            var previousReducedMotion = SaveManager.LoadReducedMotion();
            var root = new GameObject("BaseHpPunchTest", typeof(RectTransform));
            try
            {
                SaveManager.SaveReducedMotion(false);
                var gauge = new GameObject("BaseHpGauge", typeof(RectTransform)).GetComponent<RectTransform>();
                gauge.SetParent(root.transform, false);
                var fill = new GameObject("BaseHpFill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                fill.rectTransform.SetParent(gauge, false);

                var screenVfx = CreateScreenVfx(fill);
                var signal = new GameCueSignal(CueKind.LeakDamage, Vector2.zero, 0.01f, 1);
                screenVfx.ForwardScreenVfxCue(in signal);

                Assert.That(gauge.localScale, Is.EqualTo(Vector3.one * 1.12f));
                Assert.That(fill.rectTransform.localScale, Is.EqualTo(Vector3.one));
            }
            finally
            {
                SaveManager.SaveReducedMotion(previousReducedMotion);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void BaseHpPunch_ReducedMotionLeavesGaugeAtOne()
        {
            var previousReducedMotion = SaveManager.LoadReducedMotion();
            var root = new GameObject("ReducedMotionBaseHpPunchTest", typeof(RectTransform));
            try
            {
                SaveManager.SaveReducedMotion(true);
                var gauge = new GameObject("BaseHpGauge", typeof(RectTransform)).GetComponent<RectTransform>();
                gauge.SetParent(root.transform, false);
                var fill = new GameObject("BaseHpFill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                fill.rectTransform.SetParent(gauge, false);

                var screenVfx = CreateScreenVfx(fill);
                var signal = new GameCueSignal(CueKind.LeakDamage, Vector2.zero, 0.01f, 1);
                screenVfx.ForwardScreenVfxCue(in signal);

                Assert.That(gauge.localScale, Is.EqualTo(Vector3.one));
                Assert.That(fill.rectTransform.localScale, Is.EqualTo(Vector3.one));
            }
            finally
            {
                SaveManager.SaveReducedMotion(previousReducedMotion);
                Object.DestroyImmediate(root);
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
            var screen = File.ReadAllText(Path.Combine(root,
                "Assets/Scripts/ChaosDice/UI/CombatScreenVfx.cs"));

            StringAssert.Contains("new Vector2(enemy.Position.x, GetBaseBoundaryY())", wave);
            StringAssert.Contains("variant: leakDamage", wave);
            StringAssert.DoesNotContain("magnitude * maxHp", pool);
            StringAssert.Contains("PlayBaseHitImpact(signal.WorldPos, signal.Magnitude, signal.Variant)", pool);
            StringAssert.Contains("GetImpactParticles(TowerImpactVfxKind.Splash)", pool);
            StringAssert.Contains("ReadableDuration(HIT_IMPACT_DURATION, MIN_READABLE_FLASH", pool);
            StringAssert.Contains("ReadableDuration(DAMAGE_NUM_DURATION, MIN_READABLE_TEXT", pool);
            StringAssert.Contains("Count = reducedMotion ? 1 : 2", pool);

            StringAssert.Contains("case CueKind.LeakDamage:", screen);
            StringAssert.Contains("baseHpFill.rectTransform.parent as RectTransform", screen);
            StringAssert.Contains("HP_BAR_PUNCH_SCALE = 1.12f", screen);
            StringAssert.Contains("HP_BAR_PUNCH_DURATION = 0.18f", screen);
            StringAssert.Contains("HP_BAR_PUNCH_DURATION, ObjectPoolManager.MIN_READABLE_FLASH", screen);
            StringAssert.Contains("gauge.localScale = Vector3.one * HP_BAR_PUNCH_SCALE", screen);
            StringAssert.Contains("StopBaseHpPunch();", screen);
            StringAssert.Contains("SaveManager.LoadReducedMotion()", screen);
            StringAssert.DoesNotContain("baseHpFill.rectTransform.localScale", screen);
        }

        private static CombatScreenVfx CreateScreenVfx(Image fill)
        {
            return new CombatScreenVfx(
                () => null,
                () => null,
                () => null,
                () => null,
                () => fill,
                _ => null,
                _ => { });
        }
    }
}
