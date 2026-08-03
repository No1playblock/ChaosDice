using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using ChaosDice.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class UiSpecDriftTests
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        [Test]
        public void D1_VisibleImagesAreOpaqueExceptWhitelistedDimAndScrim()
        {
            WithScene(scene =>
            {
                var canvas = FindRuntime(scene).GetComponentInChildren<Canvas>(true);
                Assert.That(canvas, Is.Not.Null);

                var offenders = canvas.GetComponentsInChildren<Image>(true)
                    .Where(image => image.enabled)
                    .Where(image => image.color.a > 0.001f && image.color.a < 0.999f)
                    .Where(image => !IsDimOrScrim(image))
                    .Select(image => PathOf(image.transform, canvas.transform))
                    .OrderBy(path => path)
                    .ToArray();

                Assert.That(offenders, Is.Empty, string.Join("\n", offenders));
            });
        }

[Test]
        public void D2_LeaderboardSelectedBottomTabUsesHighlightColor()
        {
            WithScene(scene =>
            {
                var runtime = FindRuntime(scene);
                var leaderboard = Find(runtime.transform, "Leaderboard");
                var nav = FindOptional(leaderboard.transform, "NavBottomBar")
                          ?? Find(leaderboard.transform, "BottomNav");
                var tabs = new[] { "COMMANDERS", "LOBBY", "RANK" }
                    .Select(name => Find(nav.transform, name).GetComponent<Button>())
                    .ToArray();
                var selected = Find(nav.transform, "SelectedTab").GetComponent<Image>();

                Assert.That(tabs.All(tab => tab != null), Is.True);
                Assert.That(selected, Is.Not.Null);
                Assert.That(selected.color, Is.EqualTo(ChaosDiceUiPalette.HighlightSelect));
                Assert.That(selected.color, Is.Not.EqualTo(ChaosDiceUiPalette.BtnPrimaryCta));
            });
        }

        [Test]
        public void D3_RunInfoTabLabelsUseBodyTextColor()
        {
            WithScene(scene =>
            {
                var runtime = FindRuntime(scene);
                foreach (var tabName in new[] { "RUN INFO AUGMENT", "RUN INFO COMMANDER", "RUN INFO HANDS" })
                {
                    var label = Find(runtime.transform, tabName)
                        .GetComponentsInChildren<TextMeshProUGUI>(true)
                        .FirstOrDefault();
                    Assert.That(label, Is.Not.Null, tabName);
                    Assert.That(label.color, Is.EqualTo(ChaosDiceUiPalette.TextBody), tabName);
                }
            });
        }

        [Test]
        public void D4_HandRecordBarsUseAtMostFourCanonicalRankColors()
        {
            WithScene(scene =>
            {
                var runtime = FindRuntime(scene);
                var hands = Find(runtime.transform, "HandRecordContent");
                var colors = hands.GetComponentsInChildren<Image>(true)
                    .Where(image => image.name == "BarFill")
                    .Select(image => image.color)
                    .Distinct()
                    .ToArray();
                var allowed = new[]
                {
                    ChaosDiceUiPalette.RankNone,
                    ChaosDiceUiPalette.RankLow,
                    ChaosDiceUiPalette.RankMid,
                    ChaosDiceUiPalette.RankYahtzee
                };

                Assert.That(colors, Is.Not.Empty);
                Assert.That(colors.Length, Is.LessThanOrEqualTo(4));
                Assert.That(colors.All(allowed.Contains), Is.True,
                    string.Join(", ", colors.Select(color => color.ToString())));
            });
        }

        [Test]
        public void D5_UltimateRingFillUsesGreenGaugeToken()
        {
            WithScene(scene =>
            {
                var runtime = FindRuntime(scene);
                var fill = Find(runtime.transform, "UltimateRingFill").GetComponent<Image>();
                Assert.That(fill, Is.Not.Null);
                Assert.That(fill.color, Is.EqualTo(ChaosDiceUiPalette.UltGaugeFill));
            });
        }

        [Test]
        public void D6_UltimateReadyGlowIsAbsent()
        {
            WithScene(scene =>
            {
                var runtime = FindRuntime(scene);
                Assert.That(FindOptional(runtime.transform, "UltimateReadyGlow"), Is.Null);
            });
        }

        [Test]
        public void R1_CacheGeneratedReferencesPreservesAuthoredPositionAndColor()
        {
            WithScene(scene =>
            {
                var runtime = FindRuntime(scene);
                SetCanvas(runtime);
                var sheet = Find(runtime.transform, "RunInfoSheet");
                var rect = sheet.GetComponent<RectTransform>();
                var image = sheet.GetComponent<Image>();
                var expectedPosition = new Vector2(137f, -219f);
                var expectedColor = new Color(0.17f, 0.29f, 0.43f, 1f);
                rect.anchoredPosition = expectedPosition;
                image.color = expectedColor;

                InvokeRuntime(runtime, "CacheGeneratedReferences");

                Assert.That(rect.anchoredPosition, Is.EqualTo(expectedPosition));
                Assert.That(image.color, Is.EqualTo(expectedColor));
            });
        }

        [Test]
        public void R2_EnsureExistingProfileOverlayIsReadOnlyOnRepeatedCalls()
        {
            WithScene(scene =>
            {
                var runtime = FindRuntime(scene);
                SetCanvas(runtime);
                InvokeRuntime(runtime, "EnsureInGameProfileOverlay");
                var sheet = Find(runtime.transform, "RunInfoSheet");
                var rect = sheet.GetComponent<RectTransform>();
                var image = sheet.GetComponent<Image>();
                var expectedPosition = new Vector2(-83f, 166f);
                var expectedColor = new Color(0.61f, 0.22f, 0.31f, 1f);
                rect.anchoredPosition = expectedPosition;
                image.color = expectedColor;

                InvokeRuntime(runtime, "EnsureInGameProfileOverlay");

                Assert.That(rect.anchoredPosition, Is.EqualTo(expectedPosition));
                Assert.That(image.color, Is.EqualTo(expectedColor));
            });
        }

        [Test]
        public void R3_FreshBuildStillAppliesVisualSpecification()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("Runtime");
                SceneManager.MoveGameObjectToScene(root, scene);
                root.SetActive(false);
                var runtime = root.AddComponent<ChaosDiceRuntimeUI>();

                InvokeRuntime(runtime, "Build");

                var fill = Find(runtime.transform, "UltimateRingFill").GetComponent<Image>();
                Assert.That(fill.color, Is.EqualTo(ChaosDiceUiPalette.UltGaugeFill));
                Assert.That(FindOptional(runtime.transform, "UltimateReadyGlow"), Is.Null);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void R4_TopLevelRetrofitsHaveOnlyBuildAndEditorEntryCallers()
        {
            var runtimeSource = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.cs");
            var entrySource = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.UiSpec.cs");
            var profileSource = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.InGameProfileOverlay.cs");
            var ingameSource = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.IngameVisuals.cs");
            var editorSource = File.ReadAllText("Assets/Editor/ChaosDiceUiSpecApply.cs");

            Assert.That(CountCalls(runtimeSource + entrySource, "RetrofitIngameVisuals"), Is.EqualTo(2));
            Assert.That(CountCalls(runtimeSource + entrySource, "RetrofitSocialVisuals"), Is.EqualTo(2));
            Assert.That(CountCalls(runtimeSource + profileSource + entrySource, "ApplyInGameProfileTypography"), Is.EqualTo(2));
            Assert.That(CountCalls(ingameSource + entrySource, "ApplyRunInfoLayoutV2"), Is.EqualTo(2));
            Assert.That(editorSource, Does.Contain("Undo.RegisterFullObjectHierarchyUndo"));
            Assert.That(editorSource, Does.Contain("EditorSceneManager.MarkSceneDirty"));
            Assert.That(editorSource, Does.Not.Contain("SaveScene("));
        }

        [Test]
        public void R5_EditorCommandRejectsPlayMode()
        {
            LogAssert.Expect(LogType.Warning,
                "UI \uC2A4\uD399 \uC801\uC6A9\uC740 Edit Mode\uC5D0\uC11C\uB9CC \uC2E4\uD589\uD560 \uC218 \uC788\uC2B5\uB2C8\uB2E4.");
            Assert.That(InvokeEditorApply(default(Scene), true), Is.False);

            var source = File.ReadAllText("Assets/Editor/ChaosDiceUiSpecApply.cs");
            Assert.That(source, Does.Contain("EditorApplication.isPlaying"));
        }

        [Test]
        public void R6_EditorCommandRegistersFullHierarchyUndo()
        {
            WithScene(scene =>
            {
                var runtime = FindRuntime(scene);
                var sheet = Find(runtime.transform, "RunInfoSheet");
                var image = sheet.GetComponent<Image>();
                image.color = Color.magenta;

                Assert.That(InvokeEditorApply(scene, false), Is.True);
                Assert.That(image.color, Is.Not.EqualTo(Color.magenta));

                Undo.PerformUndo();
                Assert.That(image.color, Is.EqualTo(Color.magenta));
            });
        }

        [Test]
        public void R7_CacheGeneratedReferencesPreservesAuthoredTopResourceBar()
        {
            WithScene(scene =>
            {
                var runtime = FindRuntime(scene);
                SetCanvas(runtime);
                var topBar = Find(runtime.transform, "TopResourceBar");
                var rect = topBar.GetComponent<RectTransform>();
                var image = topBar.GetComponent<Image>() ?? topBar.AddComponent<Image>();
                var expectedPosition = new Vector2(17f, -31f);
                var expectedSize = new Vector2(973f, 143f);
                var expectedColor = new Color(0.19f, 0.37f, 0.53f, 1f);
                var expectedSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UIAssets/Main/icon_nav_lobby.png");
                Assert.That(expectedSprite, Is.Not.Null);
                rect.anchoredPosition = expectedPosition;
                rect.sizeDelta = expectedSize;
                image.color = expectedColor;
                image.sprite = expectedSprite;

                InvokeRuntime(runtime, "CacheGeneratedReferences");

                Assert.That(rect.anchoredPosition, Is.EqualTo(expectedPosition));
                Assert.That(rect.sizeDelta, Is.EqualTo(expectedSize));
                Assert.That(image.color, Is.EqualTo(expectedColor));
                Assert.That(image.sprite, Is.SameAs(expectedSprite));
            });
        }

        [Test]
        public void R8_BottomNavButtonWithoutGraphicGetsTransparentHitTarget()
        {
            var nav = new GameObject("NavBottomBar", typeof(RectTransform));
            try
            {
                var tab = new GameObject("LOBBY", typeof(RectTransform), typeof(CanvasRenderer), typeof(Button), typeof(UiCommandTag));
                tab.transform.SetParent(nav.transform, false);
                var button = tab.GetComponent<Button>();
                var tag = tab.GetComponent<UiCommandTag>();
                tag.Command = UiCommand.ReturnToLobby;
                Assert.That(button.targetGraphic, Is.Null);

                var method = typeof(ChaosDiceRuntimeUI).GetMethod("EnsureBottomNavHitTarget", PrivateStatic);
                Assert.That(method, Is.Not.Null);
                method.Invoke(null, new object[] { tag, button });

                var hitTarget = tab.GetComponent<Image>();
                Assert.That(hitTarget, Is.Not.Null);
                Assert.That(hitTarget.color, Is.EqualTo(Color.clear));
                Assert.That(hitTarget.raycastTarget, Is.True);
                Assert.That(button.targetGraphic, Is.SameAs(hitTarget));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(nav);
            }
        }

        [Test]
        public void R9_UltimateLeaderboardNavAndSettingsControlsHaveHitTargets()
        {
            WithScene(scene =>
            {
                var runtime = FindRuntime(scene);
                SetCanvas(runtime);
                InvokeRuntime(runtime, "CacheGeneratedReferences");
                InvokeRuntime(runtime, "BindButtonActions");

                var ultimate = Find(runtime.transform, "ULTIMATE");
                AssertHitTarget(ultimate.GetComponent<Button>(), "ULTIMATE");

                var leaderboard = Find(runtime.transform, "Leaderboard");
                var nav = Find(leaderboard.transform, "NavBottomBar");
                var navButtons = nav.GetComponentsInChildren<Button>(true);
                Assert.That(navButtons, Has.Length.EqualTo(3));
                foreach (var button in navButtons)
                {
                    AssertHitTarget(button, "Leaderboard/NavBottomBar/" + button.name);
                }

                var settings = Find(runtime.transform, "SettingsOverlay");
                var settingsButtons = settings.GetComponentsInChildren<Button>(true);
                Assert.That(settingsButtons, Is.Not.Empty);
                foreach (var button in settingsButtons)
                {
                    AssertHitTarget(button, "SettingsOverlay/" + button.name);
                }

                var settingsSliders = settings.GetComponentsInChildren<Slider>(true);
                Assert.That(settingsSliders, Has.Length.EqualTo(2));
                foreach (var slider in settingsSliders)
                {
                    AssertHitTarget(slider, "SettingsOverlay/" + slider.name);
                    var ownGraphic = slider.GetComponent<Graphic>();
                    Assert.That(ownGraphic, Is.Not.Null, slider.name + " own Graphic");
                    Assert.That(ownGraphic.raycastTarget, Is.True, slider.name + " own raycast target");
                }
            });
        }



        private static void WithScene(Action<Scene> assertion)
        {
            var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                assertion(scene);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static ChaosDiceRuntimeUI FindRuntime(Scene scene)
        {
            var runtime = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ChaosDiceRuntimeUI>(true))
                .SingleOrDefault();
            Assert.That(runtime, Is.Not.Null);
            return runtime;
        }

        private static void SetCanvas(ChaosDiceRuntimeUI runtime)
        {
            var field = typeof(ChaosDiceRuntimeUI).GetField("canvas", PrivateInstance);
            Assert.That(field, Is.Not.Null);
            field.SetValue(runtime, runtime.GetComponentInChildren<Canvas>(true));
        }

        private static void InvokeRuntime(ChaosDiceRuntimeUI runtime, string methodName)
        {
            var method = typeof(ChaosDiceRuntimeUI).GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(runtime, null);
        }

        private static bool InvokeEditorApply(Scene scene, bool isPlaying)
        {
            var editorType = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("ChaosDice.EditorTools.ChaosDiceUiSpecApply"))
                .FirstOrDefault(type => type != null);
            Assert.That(editorType, Is.Not.Null);
            var method = editorType.GetMethod("ApplyToScene", PrivateStatic);
            Assert.That(method, Is.Not.Null);
            return (bool)method.Invoke(null, new object[] { scene, isPlaying });
        }

        private static int CountCalls(string source, string methodName)
        {
            return Regex.Matches(source, @"\b" + methodName + @"\s*\(\s*\)\s*;").Count;
        }

        private static bool IsDimOrScrim(Image image)
        {
            var path = PathOf(image.transform, null).ToUpperInvariant();
            return path.Contains("DIM")
                   || path.Contains("SCRIM")
                   || Approximately(image.color, ChaosDiceUiPalette.Scrim);
        }

        private static bool Approximately(Color left, Color right)
        {
            return Mathf.Abs(left.r - right.r) < 0.002f
                   && Mathf.Abs(left.g - right.g) < 0.002f
                   && Mathf.Abs(left.b - right.b) < 0.002f
                   && Mathf.Abs(left.a - right.a) < 0.002f;
        }

        private static void AssertHitTarget(Selectable selectable, string context)
        {
            Assert.That(selectable, Is.Not.Null, context + " Selectable");
            Assert.That(selectable.interactable, Is.True, context + " interactable");
            Assert.That(selectable.targetGraphic, Is.Not.Null, context + " targetGraphic");
            Assert.That(selectable.targetGraphic.raycastTarget, Is.True, context + " raycastTarget");
            var tag = selectable.GetComponent<UiCommandTag>();
            Assert.That(selectable is Slider || tag != null && tag.Command != UiCommand.None, Is.True, context + " command");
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
            var current = target.parent;
            while (current != null && current != root)
            {
                path = current.name + "/" + path;
                current = current.parent;
            }

            return path;
        }
    }
}
