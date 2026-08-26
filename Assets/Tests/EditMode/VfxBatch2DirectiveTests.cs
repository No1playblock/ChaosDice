using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChaosDice.Tests.EditMode
{
    public sealed class VfxBatch2DirectiveTests
    {
        private const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags StaticAny = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void ScreenLayers_AreNonBlocking_AndUseRequiredSorting()
        {
            var host = new GameObject("VfxBatch2TestHost");
            try
            {
                var ui = host.AddComponent<ChaosDiceRuntimeUI>();
                var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
                canvasObject.transform.SetParent(host.transform, false);
                var root = new GameObject("Root", typeof(RectTransform));
                root.transform.SetParent(canvasObject.transform, false);
                var run = new GameObject("Run", typeof(RectTransform));
                run.transform.SetParent(root.transform, false);
                SetField(ui, "canvas", canvasObject.GetComponent<Canvas>());
                SetField(ui, "runPanel", run);
                var combatHud = GetCombatHud(ui);

                Invoke(combatHud, "EnsureScreenVfxLayers");

                var dangerLayer = root.transform.Find("DangerVignetteLayer");
                AssertLayer(dangerLayer, 44);
                var vignette = dangerLayer.Find("DangerVignette").GetComponent<Image>();
                vignette.sprite = null;
                Invoke(combatHud, "SetDangerColor", .22f);
                Assert.That(vignette.sprite, Is.SameAs(ChaosVisuals.DangerVignetteSprite));
                AssertLayer(root.transform.Find("ScreenVfxLayer"), 54);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void SettlementProfiles_MatchDirective_AndStrengthIsMonotonic()
        {
            var method = typeof(CombatHud).GetMethod("GetSettlementVfxProfile", StaticAny);
            Assert.That(method, Is.Not.Null);
            var ranks = new[]
            {
                YahtzeeRank.None, YahtzeeRank.OnePair, YahtzeeRank.TwoPair, YahtzeeRank.Triple,
                YahtzeeRank.FullHouse, YahtzeeRank.Straight, YahtzeeRank.FourOfAKind, YahtzeeRank.Yahtzee
            };
            var expectedFlash = new[] { 0f, 0f, 0f, 0f, .08f, .10f, .18f, .35f };
            var expectedParticles = new[] { 0, 0, 0, 12, 24, 36, 80, 200 };
            var expectedDuration = new[] { .6f, .8f, .8f, 1f, 1.2f, 1.4f, 2f, 3.5f };
            var expectedCountUp = new[] { false, false, false, true, true, true, true, true };

            var previousParticles = -1;
            for (var i = 0; i < ranks.Length; i++)
            {
                var profile = method.Invoke(null, new object[] { ranks[i] });
                var type = profile.GetType();
                var flash = (float)type.GetProperty("FlashAlpha", InstancePrivate).GetValue(profile);
                var particles = (int)type.GetProperty("ParticleCount", InstancePrivate).GetValue(profile);
                var duration = (float)type.GetProperty("Duration", InstancePrivate).GetValue(profile);
                var countUp = (bool)type.GetProperty("CountUp", InstancePrivate).GetValue(profile);
                Assert.That(flash, Is.EqualTo(expectedFlash[i]).Within(.0001f), ranks[i].ToString());
                Assert.That(particles, Is.EqualTo(expectedParticles[i]), ranks[i].ToString());
                Assert.That(duration, Is.EqualTo(expectedDuration[i]).Within(.0001f), ranks[i].ToString());
                Assert.That(countUp, Is.EqualTo(expectedCountUp[i]), ranks[i].ToString());
                Assert.That(particles, Is.GreaterThanOrEqualTo(previousParticles), ranks[i].ToString());
                previousParticles = particles;
            }
        }

        [Test]
        public void ConfettiPrefab_SharesImpactMaterial_AndHasRequiredBudget()
        {
            var impact = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Combat/ImpactShardParticles.prefab");
            var confetti = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Combat/YahtzeeConfettiParticles.prefab");
            Assert.That(impact, Is.Not.Null);
            Assert.That(confetti, Is.Not.Null);

            var impactRenderer = impact.GetComponent<ParticleSystemRenderer>();
            var confettiRenderer = confetti.GetComponent<ParticleSystemRenderer>();
            var particles = confetti.GetComponent<ParticleSystem>();
            Assert.That(confettiRenderer.sharedMaterial, Is.SameAs(impactRenderer.sharedMaterial));
            Assert.That(confettiRenderer.sortingOrder, Is.EqualTo(55));
            Assert.That(particles.main.maxParticles, Is.EqualTo(200));
            Assert.That(particles.main.gravityModifier.constant, Is.GreaterThan(0f));
        }

[Test]
        public void DangerVignetteSprite_OnlyUsesLeftAndRightEdges_AtComfortableAlpha()
        {
            var texture = ChaosVisuals.DangerVignetteSprite.texture;
            Assert.That(texture.width, Is.EqualTo(64));
            Assert.That(texture.height, Is.EqualTo(64));
            Assert.That(texture.GetPixel(32, 32).a, Is.LessThan(.05f));
            Assert.That(texture.GetPixel(32, 0).a, Is.LessThan(.05f));
            Assert.That(texture.GetPixel(32, 63).a, Is.LessThan(.05f));
            Assert.That(texture.GetPixel(0, 32).a, Is.GreaterThan(.9f));
            Assert.That(texture.GetPixel(63, 32).a, Is.GreaterThan(.9f));
            var maxAlphaField = typeof(CombatHud).GetField("BASE_HP_DANGER_MAX_ALPHA", StaticAny);
            var reducedAlphaField = typeof(CombatHud).GetField("BASE_HP_DANGER_REDUCED_MOTION_ALPHA", StaticAny);
            Assert.That(maxAlphaField, Is.Not.Null);
            Assert.That(reducedAlphaField, Is.Not.Null);
            var maxAlpha = (float)maxAlphaField.GetRawConstantValue();
            var reducedAlpha = (float)reducedAlphaField.GetRawConstantValue();
            Assert.That(maxAlpha, Is.LessThanOrEqualTo(.22f));
            Assert.That(reducedAlpha, Is.LessThan(maxAlpha));
        }

        [Test]
        public void UltimateActivation_EmitsCommanderIdAsVariant()
        {
            var host = new GameObject("UltimateVariantTest");
            try
            {
                var ability = host.AddComponent<CommanderAbilitySystem>();
                var profile = new CommanderProfile { CommanderId = 37, Id = "variant_test", Archetype = CommanderArchetype.BetSize };
                ability.Configure(profile);
                SetField(ability, "ultimateCharge", (float)ability.UltimateChargeNeeded);
                var received = -1;
                void Capture(in GameCueSignal signal)
                {
                    if (signal.Kind == CueKind.UltimateActivate) received = signal.Variant;
                }

                GameCueBus.OnGameCue += Capture;
                try
                {
                    Assert.That(ability.ActivateUltimate(null, null), Is.True);
                }
                finally
                {
                    GameCueBus.OnGameCue -= Capture;
                }
                Assert.That(received, Is.EqualTo(profile.CommanderId));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        private static void AssertLayer(Transform layer, int sortingOrder)
        {
            Assert.That(layer, Is.Not.Null);
            var canvas = layer.GetComponent<Canvas>();
            var group = layer.GetComponent<CanvasGroup>();
            Assert.That(canvas, Is.Not.Null);
            Assert.That(canvas.sortingOrder, Is.EqualTo(sortingOrder));
            Assert.That(layer.GetComponent<GraphicRaycaster>(), Is.Null);
            Assert.That(group.blocksRaycasts, Is.False);
            Assert.That(group.interactable, Is.False);
            Assert.That(layer.GetComponentsInChildren<Graphic>(true).All(graphic => !graphic.raycastTarget), Is.True);
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, InstancePrivate);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }

        private static object GetCombatHud(ChaosDiceRuntimeUI ui)
        {
            Invoke(ui, "InitializeCombatHud");
            var field = typeof(ChaosDiceRuntimeUI).GetField("combatHud", InstancePrivate);
            Assert.That(field, Is.Not.Null, "combatHud");
            var combatHud = field.GetValue(ui);
            Assert.That(combatHud, Is.Not.Null, "combatHud");
            return combatHud;
        }

        private static object Invoke(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, InstancePrivate);
            Assert.That(method, Is.Not.Null, name);
            return method.Invoke(target, args);
        }
    

[Test]
        public void SettlementHandler_IsPresentationOnly_AndDoesNotBranchOnLiveOrEconomy()
        {
            var source = TestSourceReader.Ui("ScreenVfx");
            var start = source.IndexOf("private void HandleGambleSettlementVfx", StringComparison.Ordinal);
            var end = source.IndexOf("internal void StartSettlementBurst", start, StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0));
            Assert.That(end, Is.GreaterThan(start));
            var handlerBody = source.Substring(start, end - start);
            Assert.That(handlerBody, Does.Not.Contain("Economy"));
            Assert.That(handlerBody, Does.Not.Contain(".Gold"));
            Assert.That(handlerBody, Does.Not.Contain("isLive ?"));
            Assert.That(handlerBody, Does.Contain("StartSettlementBurst(rank, stake, payout)"));
        }

        [Test]
        public void ScreenVfxEvents_UnbindRemovesStaticGambleHandler()
        {
            var host = new GameObject("VfxBatch2UnsubscribeTest");
            var ui = host.AddComponent<ChaosDiceRuntimeUI>();
            var combatHud = GetCombatHud(ui);
            try
            {
                Invoke(combatHud, "BindScreenVfxEvents");
                Assert.That(CountGambleHandlersOwnedBy(combatHud), Is.EqualTo(1));
                Invoke(combatHud, "UnbindScreenVfxEvents");
                Assert.That(CountGambleHandlersOwnedBy(combatHud), Is.EqualTo(0));
            }
            finally
            {
                Invoke(combatHud, "UnbindScreenVfxEvents");
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        private static int CountGambleHandlersOwnedBy(object owner)
        {
            var eventField = typeof(YahtzeeGambleSystem).GetField("OnGambleResolved", StaticAny);
            Assert.That(eventField, Is.Not.Null);
            var handlers = eventField.GetValue(null) as Delegate;
            return handlers == null ? 0 : handlers.GetInvocationList().Count(handler => ReferenceEquals(handler.Target, owner));
        }


[Test]
        public void LosingSettlement_CountsDownStakeToPayout_InRedWithoutPlusPrefix()
        {
            var amountMethod = typeof(CombatHud).GetMethod("GetSettlementDisplayAmount", StaticAny);
            Assert.That(amountMethod, Is.Not.Null);
            var previous = 401;
            for (var i = 0; i <= 10; i++)
            {
                var amount = (int)amountMethod.Invoke(null, new object[] { 400, 80, i / 10f, false });
                Assert.That(amount, Is.LessThanOrEqualTo(previous));
                previous = amount;
            }
            Assert.That((int)amountMethod.Invoke(null, new object[] { 400, 80, 0f, false }), Is.EqualTo(400));
            Assert.That((int)amountMethod.Invoke(null, new object[] { 400, 80, 1f, false }), Is.EqualTo(80));

            var host = new GameObject("SettlementLossPresentationTest");
            try
            {
                var ui = host.AddComponent<ChaosDiceRuntimeUI>();
                var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
                canvasObject.transform.SetParent(host.transform, false);
                var root = new GameObject("Root", typeof(RectTransform));
                root.transform.SetParent(canvasObject.transform, false);
                var run = new GameObject("Run", typeof(RectTransform));
                run.transform.SetParent(root.transform, false);
                SetField(ui, "canvas", canvasObject.GetComponent<Canvas>());
                SetField(ui, "runPanel", run);
                var combatHud = GetCombatHud(ui);
                Invoke(combatHud, "EnsureScreenVfxLayers");
                Invoke(combatHud, "ConfigureSettlementLabels", YahtzeeRank.TwoPair, 400, 80);

                var amountText = (TextMeshProUGUI)typeof(CombatHud)
                    .GetField("burstAmount", InstancePrivate).GetValue(combatHud);
                Assert.That(amountText.text, Is.EqualTo("400"));
                Assert.That((Color32)amountText.color, Is.EqualTo(new Color32(0xD8, 0x20, 0x00, 0xFF)));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
}
}
