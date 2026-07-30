using System;
using System.IO;
using System.Linq;
using System.Reflection;
using ChaosDice.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class IngameVisualDirectiveTests
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        [Test]
        public void V1_PaletteFieldsNeverUseMagentaFallback()
        {
            var colors = typeof(ChaosDiceUiPalette)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.FieldType == typeof(Color))
                .Select(field => new { field.Name, Color = (Color)field.GetValue(null) })
                .ToArray();

            Assert.That(colors, Is.Not.Empty);
            foreach (var item in colors)
            {
                Assert.That(item.Color, Is.Not.EqualTo(Color.magenta), item.Name);
            }
        }

        [Test]
        public void V2_DiceOverlayVisualImagesAreOpaqueExceptDimRoot()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitDiceOverlayVisuals");
            var overlay = Find(runtime.transform, "DiceOverlay");
            var rootImage = overlay.GetComponent<Image>();
            var translucent = overlay.GetComponentsInChildren<Image>(true)
                .Where(image => image != rootImage && !Mathf.Approximately(image.color.a, 1f))
                .Select(image => PathOf(image.transform, overlay.transform))
                .ToArray();

            Assert.That(translucent, Is.Empty, string.Join(", ", translucent));
        }

        [Test]
        public void V3_DicePresetsNeverUsePrimaryCtaOrange()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitDiceOverlayVisuals");
            for (var i = 0; i < 3; i++)
            {
                var image = Find(runtime.transform, "DICE_PRESET_" + i).GetComponent<Image>();
                Assert.That(image.color, Is.Not.EqualTo(ChaosDiceUiPalette.BtnPrimaryCta), "preset " + i);
            }
        }

        [Test]
        public void V4_HandBarsUseOnlyFourCanonicalRankColors()
        {
            var method = GetMethod("HandBarColor", PrivateStatic, typeof(HandRank));
            var actual = Enum.GetValues(typeof(HandRank))
                .Cast<HandRank>()
                .Select(rank => (Color)method.Invoke(null, new object[] { rank }))
                .Distinct()
                .ToArray();
            var allowed = new[]
            {
                ChaosDiceUiPalette.RankNone,
                ChaosDiceUiPalette.RankLow,
                ChaosDiceUiPalette.RankMid,
                ChaosDiceUiPalette.RankYahtzee
            };

            Assert.That(actual.Length, Is.LessThanOrEqualTo(4));
            Assert.That(actual.All(allowed.Contains), Is.True);
        }

        [Test]
        public void V5_HandBarColorBranchesOnHandRank()
        {
            var method = GetMethod("HandBarColor", PrivateStatic, typeof(HandRank));
            Assert.That(method.GetParameters().Single().ParameterType, Is.EqualTo(typeof(HandRank)));
            Assert.That(GetMethod("HandBarColor", PrivateStatic, typeof(int)), Is.Null);
        }

        [Test]
        public void V6_AllRunInfoTabLabelsUseBodyText()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitRunInfoVisuals");
            foreach (var name in new[] { "RUN INFO AUGMENT", "RUN INFO COMMANDER", "RUN INFO HANDS" })
            {
                var label = Find(runtime.transform, name).GetComponentsInChildren<TextMeshProUGUI>(true).First();
                Assert.That(label.color, Is.EqualTo(ChaosDiceUiPalette.TextBody), name);
            }
        }

        [Test]
        public void V7_UltimateReadyGlowIsAbsent()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitUltimateRingVisuals");
            Assert.That(FindOptional(runtime.transform, "UltimateReadyGlow"), Is.Null);
        }

        [Test]
        public void V8_RunInfoUltimateProgressUsesGreenToken()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitRunInfoVisuals");
            var segment = Find(runtime.transform, "UltSegment_0").GetComponent<Image>();
            Assert.That(segment.color, Is.EqualTo(ChaosDiceUiPalette.UltGaugeFill));
        }

        [Test]
        public void V9_RetrofitMethodsAreIdempotent()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitDiceOverlayVisuals");
            Invoke(runtime, "RetrofitRunInfoVisuals");
            var before = runtime.GetComponentsInChildren<Transform>(true).Length;

            Invoke(runtime, "RetrofitDiceOverlayVisuals");
            Invoke(runtime, "RetrofitRunInfoVisuals");
            var after = runtime.GetComponentsInChildren<Transform>(true).Length;

            Assert.That(after, Is.EqualTo(before));
        }

        [Test]
        public void V10_BakedSceneReceivesCoreRetrofitColors()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitIngameVisuals");

            var overlay = Find(runtime.transform, "DiceOverlay");
            var rootImage = overlay.GetComponent<Image>();
            Assert.That(overlay.GetComponentsInChildren<Image>(true)
                .Where(image => image != rootImage)
                .All(image => Mathf.Approximately(image.color.a, 1f)), Is.True);

            Assert.That(Find(runtime.transform, "UltSegment_0").GetComponent<Image>().color,
                Is.EqualTo(ChaosDiceUiPalette.UltGaugeFill));
        }

        [Test]
        public void V11_HandDisplayOrderContainsEveryRankExactlyOnce()
        {
            var field = typeof(ChaosDiceRuntimeUI).GetField("HandRecordDisplayOrder", PrivateStatic);
            Assert.That(field, Is.Not.Null);
            var order = (HandRank[])field.GetValue(null);

            Assert.That(order.Length, Is.EqualTo(RunHandLog.RankCount));
            Assert.That(order.Distinct().Count(), Is.EqualTo(RunHandLog.RankCount));
            Assert.That(order[0], Is.EqualTo(HandRank.Yacht));
            Assert.That(order[order.Length - 1], Is.EqualTo(HandRank.None));
        }

        [Test]
        public void V12_PayoutRowsAreMultiplierDescending()
        {
            var field = typeof(ChaosDiceRuntimeUI).GetField("OverlayPayoutRankOrder", PrivateStatic);
            Assert.That(field, Is.Not.Null);
            var order = (YahtzeeRank[])field.GetValue(null);
            var multipliers = order
                .Select(rank => YahtzeeGambleSystem.CalculateMultiplier(100, rank, null))
                .ToArray();

            for (var i = 0; i < multipliers.Length - 1; i++)
            {
                Assert.That(multipliers[i], Is.GreaterThanOrEqualTo(multipliers[i + 1]),
                    order[i] + " -> " + order[i + 1]);
            }
        }

        [Test]
        public void V13_BuilderAndRuntimeShareOnePayoutOrder()
        {
            var builder = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.SizedScreens.cs");
            var runtime = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.cs");

            Assert.That(builder, Does.Contain("OverlayPayoutRankOrder.Length"));
            Assert.That(builder, Does.Contain("GetRankDisplayName(OverlayPayoutRankOrder[i])"));
            Assert.That(runtime, Does.Contain("var ranks = OverlayPayoutRankOrder;"));
            Assert.That(builder, Does.Not.Contain("var rankNames = new[]"));
        }

        [Test]
        public void V14_HandRowsKeepPositionNamesButDisplayDescendingRanks()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitRunInfoVisuals");
            var order = (HandRank[])typeof(ChaosDiceRuntimeUI)
                .GetField("HandRecordDisplayOrder", PrivateStatic)
                .GetValue(null);
            var displayName = GetMethod("HandRankDisplayName", PrivateStatic, typeof(int));

            for (var position = 0; position < order.Length; position++)
            {
                var row = Find(runtime.transform, "HandRow" + position);
                var actual = Find(row.transform, "Name").GetComponentsInChildren<TextMeshProUGUI>(true).First().text;
                var expected = (string)displayName.Invoke(null, new object[] { (int)order[position] });
                Assert.That(actual, Is.EqualTo(expected), "HandRow" + position);
            }

            var source = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.InGameProfileOverlay.cs");
            Assert.That(source, Does.Contain("counts[rankIndex]"));
            Assert.That(source, Does.Contain("var rank = HandRecordDisplayOrder[i]"));
        }

        private static ChaosDiceRuntimeUI OpenRuntime()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var runtime = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ChaosDiceRuntimeUI>(true))
                .Single();
            Invoke(runtime, "EnsureInGameProfileOverlay");
            return runtime;
        }

        private static void Invoke(ChaosDiceRuntimeUI runtime, string methodName)
        {
            var method = GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(runtime, null);
        }

        private static MethodInfo GetMethod(string name, BindingFlags flags, params Type[] parameters)
        {
            return typeof(ChaosDiceRuntimeUI).GetMethod(name, flags, null, parameters, null);
        }

        private static GameObject Find(Transform root, string name)
        {
            var result = FindOptional(root, name);
            Assert.That(result, Is.Not.Null, name);
            return result;
        }

        private static GameObject FindOptional(Transform root, string name)
        {
            return root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name == name)
                ?.gameObject;
        }

        private static string PathOf(Transform target, Transform root)
        {
            var path = target.name;
            while (target.parent != null && target.parent != root)
            {
                target = target.parent;
                path = target.name + "/" + path;
            }
            return path;
        }
    }
}
