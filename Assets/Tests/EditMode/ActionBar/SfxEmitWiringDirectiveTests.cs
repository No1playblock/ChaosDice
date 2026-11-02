using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class SfxEmitWiringDirectiveTests
    {
        private const string CatalogPath = "Assets/Audio/Settings/AudioCueCatalog.asset";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        private int dangerExitCount;
        private int goldBurstCount;

        [SetUp]
        public void SetUp()
        {
            dangerExitCount = 0;
            goldBurstCount = 0;
            GameCueBus.OnGameCue += CountCue;
        }

        [TearDown]
        public void TearDown()
        {
            GameCueBus.OnGameCue -= CountCue;
        }

        [Test]
        public void CueKind_ValuesZeroThroughThirtySevenAreStable()
        {
            var expected = new[]
            {
                "None", "TowerFire", "PierceHit", "FieldDeploy", "EnemyKill",
                "WaveStart", "WaveClear", "BossSpawn", "LeakDamage", "BaseDestroyed",
                "GachaRoll", "TowerSpawn", "TowerUpgrade", "BranchPick", "DiceRoll",
                "DiceHold", "DiceLand", "UltimateReady", "UltimateActivate", "DraftOpen",
                "RuleSelect", "UiTap", "TowerCrit", "HandResolve", "BetTick",
                "BetConfirm", "DiceReroll", "GambleLocked", "PayoutTick", "SpikeWarn",
                "DangerState", "FieldLoopState", "GoldBurst", "RuleClaim", "RuleTrigger",
                "RuleTel", "UiReject", "BellGain"
            };

            Assert.That(Enum.GetNames(typeof(CueKind)), Is.EqualTo(expected));
            for (var value = 0; value < expected.Length; value++)
            {
                Assert.That((int)(CueKind)Enum.Parse(typeof(CueKind), expected[value]), Is.EqualTo(value));
            }
        }

        [Test]
        public void Catalog_HasEveryRequiredExactAndWildcardRow()
        {
            var catalog = LoadCatalog();
            AssertExactRows(catalog, CueKind.RuleSelect, 0, 1, 2);
            AssertExactRows(catalog, CueKind.UiTap, 1, 2, 3, 4);
            AssertExactRows(catalog, CueKind.RuleTel, 0, 1, 2);
            AssertExactRows(catalog, CueKind.UiReject, 0, 1);
            AssertWildcard(catalog, CueKind.TowerCrit, ThrottleGroup.EnemyDeath);
            AssertWildcard(catalog, CueKind.SpikeWarn, ThrottleGroup.None);
            AssertWildcard(catalog, CueKind.GoldBurst, ThrottleGroup.GoldBurst);
            AssertWildcard(catalog, CueKind.RuleClaim, ThrottleGroup.UI);
            AssertWildcard(catalog, CueKind.RuleTrigger, ThrottleGroup.RuleTel);
            AssertWildcard(catalog, CueKind.BellGain, ThrottleGroup.None);

            Assert.That(catalog.TryGet(CueKind.DangerState, 1, out _), Is.False);
            Assert.That(catalog.TryGet(CueKind.FieldLoopState, 1, out _), Is.False);
        }

        [TestCase(0, 0f)]
        [TestCase(1, 0.3375f)]
        [TestCase(3, 0.425f)]
        [TestCase(31, 0.6875f)]
        [TestCase(100000, 0.8f)]
        public void FieldLoopVolume_UsesGddF5(int count, float expected)
        {
            Assert.That(InvokeAudioFloat("GetFieldLoopVolume", count), Is.EqualTo(expected).Within(0.0001f));
        }

        [TestCase(0f, 0.35f)]
        [TestCase(1f, 0.47f)]
        [TestCase(10f, 1f)]
        public void RuleTelVolume_PreservesF9Curve(float magnitude, float expected)
        {
            Assert.That(InvokeAudioFloat("GetRuleTelVolume", magnitude), Is.EqualTo(expected).Within(0.0001f));
            Assert.That(typeof(AudioSystemSettings).GetField("RuleTel"), Is.Null);
        }

        [Test]
        public void DangerExit_EmitsOnceEvenWhenHideIsCalledTwice()
        {
            var owner = new GameObject("DangerEdgeAudioTest");
            var ui = owner.AddComponent<ChaosDiceRuntimeUI>();
            var combatHud = GetCombatHud(ui);
            try
            {
                SetField(combatHud, "dangerVisible", true);
                Invoke(combatHud, "HideDangerVfx");
                Invoke(combatHud, "HideDangerVfx");
                Assert.That(dangerExitCount, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void DangerEntry_SourceGuardsFalseToTrueEdge()
        {
            var source = TestSourceReader.Ui("ScreenVfx");
            var guard = source.IndexOf("if (!dangerVisible)", StringComparison.Ordinal);
            var emit = source.IndexOf("GameCueBus.Emit(CueKind.DangerState, Vector2.zero, variant: 1)", StringComparison.Ordinal);
            Assert.That(guard, Is.GreaterThanOrEqualTo(0));
            Assert.That(emit, Is.GreaterThan(guard));
        }

        [Test]
        public void CoalescedCoinDrops_EmitOneGoldBurstPerBatch()
        {
            var owner = new GameObject("GoldBurstAudioTest");
            var manager = owner.AddComponent<ObjectPoolManager>();
            var root = new GameObject("CurrencyVfxRoot", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(owner.transform, false);
            var fakeTime = 0f;

            try
            {
                Invoke(manager, "SetUiRootForTest", root);
                manager.SetCurrencyVfxRoot(root);
                manager.SetCurrencyHudAnchors(new Vector2(320f, 180f), new Vector2(-320f, 180f));
                Invoke(manager, "SetUnscaledTimeProviderForTest", (Func<float>)(() => fakeTime));

                manager.PlayCurrencyDrop(Vector2.zero, 30, false);
                fakeTime = 0.08f;
                manager.PlayCurrencyDrop(Vector2.one, 50, false);
                fakeTime = 0.17f;
                Invoke(manager, "TickCombatVfxForTest", 0f);

                Assert.That(goldBurstCount, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }

        [TestCase(UiCommand.OpenGamble, 1)]
        [TestCase(UiCommand.DiceClose, 2)]
        [TestCase(UiCommand.ProfileTab, 3)]
        [TestCase(UiCommand.SettingsMotionToggle, 4)]
        [TestCase(UiCommand.StartWave, 0)]
        public void UiTapVariant_IsCentralizedAndDefaultsToTap(UiCommand command, int expected)
        {
            Assert.That(ChaosDiceRuntimeUI.GetUiTapVariant(command), Is.EqualTo(expected));
        }

        [Test]
        public void BellGain_IsNotWiredIntoCommanderRefund()
        {
            var source = TestSourceReader.Ui("CommanderUpgradeOverlayV2");
            Assert.That(source, Does.Contain("meta.AddSilverBell(refund)"));
            Assert.That(source, Does.Not.Contain("CueKind.BellGain"));
        }

        private void CountCue(in GameCueSignal signal)
        {
            if (signal.Kind == CueKind.DangerState && signal.Variant == 0)
            {
                dangerExitCount++;
            }
            else if (signal.Kind == CueKind.GoldBurst)
            {
                goldBurstCount++;
            }
        }

        private static AudioCueCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCueCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            return catalog;
        }

        private static void AssertExactRows(AudioCueCatalog catalog, CueKind kind, params int[] variants)
        {
            for (var i = 0; i < variants.Length; i++)
            {
                Assert.That(catalog.TryGet(kind, variants[i], out var entry), Is.True, $"{kind}:{variants[i]}");
                Assert.That(entry.Variant, Is.EqualTo(variants[i]));
                Assert.That(entry.Clip, Is.Not.Null);
            }
        }

        private static void AssertWildcard(AudioCueCatalog catalog, CueKind kind, ThrottleGroup group)
        {
            Assert.That(catalog.TryGet(kind, 99, out var entry), Is.True, kind.ToString());
            Assert.That(entry.Variant, Is.EqualTo(-1));
            Assert.That(entry.Clip, Is.Not.Null);
            Assert.That(entry.ThrottleGroup, Is.EqualTo(group));
        }

        private static float InvokeAudioFloat(string methodName, object argument)
        {
            var method = typeof(AudioSystem).GetMethod(
                methodName,
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, methodName);
            return (float)method.Invoke(null, new[] { argument });
        }

        private static object GetCombatHud(ChaosDiceRuntimeUI ui)
        {
            Invoke(ui, "InitializeCombatHud");
            var field = typeof(ChaosDiceRuntimeUI).GetField("combatHud", PrivateInstance);
            Assert.That(field, Is.Not.Null, "combatHud");
            var combatHud = field.GetValue(ui);
            Assert.That(combatHud, Is.Not.Null, "combatHud");
            return combatHud;
        }

        private static object Invoke(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            return method.Invoke(target, args);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, PrivateInstance);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
