using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class RunInfoLayoutDirectiveTests
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void AuthoredSheetIsPreservedAndSelectedTabUsesTheCurrentAugmentTemplate()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "ApplyRunInfoLayoutV2");

            var sheet = Find(runtime.transform, "RunInfoSheet");
            AssertRect(sheet, 0f, -205f, 1080f, 1510f);
            AssertRect(Find(sheet.transform, "Title"), 0f, 623f, 380f, 92f);
            AssertRect(Find(sheet.transform, "RUN INFO CLOSE"), 402f, 600f, 104f, 104f);

            var handle = Find(sheet.transform, "GrabHandle");
            AssertRect(handle, 0f, 708.8f, 140f, 12f);
            Assert.That(handle.GetComponent<Image>().raycastTarget, Is.False);
            Assert.That(sheet.GetComponentsInChildren<Transform>(true).Count(item => item.name == "GrabHandle"), Is.EqualTo(1));

            AssertSelectedTab(sheet.transform, "RUN INFO AUGMENT", -302f);
            AssertInactiveTab(sheet.transform, "RUN INFO COMMANDER", 0f);
            AssertInactiveTab(sheet.transform, "RUN INFO HANDS", 302f);

            AssertRect(Find(sheet.transform, "AugmentContent"), 0f, -163.52441f, 900f, 1132.9512f);
            AssertRect(Find(sheet.transform, "CommanderContent"), 0f, -163.52f, 900f, 1133f);
            AssertRect(Find(sheet.transform, "HandRecordContent"), 0f, -163.52f, 900f, 1133f);

            SetPrivateField(runtime, "inGameProfileTab", 1);
            InvokeTabRefresh(runtime, "RUN INFO AUGMENT", 0);
            InvokeTabRefresh(runtime, "RUN INFO COMMANDER", 1);
            AssertInactiveTab(sheet.transform, "RUN INFO AUGMENT", -302f);
            AssertSelectedTab(sheet.transform, "RUN INFO COMMANDER", 0f);

            SetPrivateField(runtime, "inGameProfileTab", 0);
            InvokeTabRefresh(runtime, "RUN INFO AUGMENT", 0);
            InvokeTabRefresh(runtime, "RUN INFO COMMANDER", 1);
            AssertSelectedTab(sheet.transform, "RUN INFO AUGMENT", -302f);
            AssertInactiveTab(sheet.transform, "RUN INFO COMMANDER", 0f);
        }

        [Test]
        public void L6_AugmentSlotCountAndPositionsFollowRuleDraftWaves()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "ApplyRunInfoLayoutV2");
            var root = Find(runtime.transform, "AugmentContent");
            var slots = root.transform.Cast<Transform>()
                .Where(item => item.name.StartsWith("AugmentSlot"))
                .ToArray();

            Assert.That(slots.Length, Is.EqualTo(WaveSystem.RuleDraftWaves.Count));
            var slotCount = WaveSystem.RuleDraftWaves.Count;
            var slotSpacing = slotCount > 1 ? (383.91052f - -355.01367f) / (slotCount - 1) : 0f;
            for (var i = 0; i < slotCount; i++)
            {
                var slot = Find(root.transform, "AugmentSlot" + i);
                AssertRect(slot, 0f, 383.91052f - i * slotSpacing, 850f, 214.5617f);
                AssertRect(Find(slot.transform, "Icon"), -315f, 0f, 132f, 132f);
                AssertRect(Find(slot.transform, "Name"), -17f, 49f, 430f, 56f);
                AssertRect(Find(slot.transform, "Description"), 16.5f, -36f, 497f, 74f);
                AssertRect(Find(slot.transform, "RarityChip"), 176f, 52f, 112f, 44f);
                AssertRect(Find(slot.transform, "BranchChip"), 316f, 52f, 132f, 44f);
                AssertRect(Find(slot.transform, "NextWaveChip"), 280f, -52f, 190f, 48f);
            }

            var templateName = Find(Find(root.transform, "AugmentSlot0").transform, "Name").GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            for (var i = 1; i < slotCount; i++)
                Assert.That(Find(Find(root.transform, "AugmentSlot" + i).transform, "Name").GetComponentInChildren<TMPro.TextMeshProUGUI>(true).fontSharedMaterial,
                    Is.EqualTo(templateName.fontSharedMaterial));
        }

        [Test]
        public void L7_SegmentCountSupportsSixThenRestoresUltimateChargeMax()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "ApplyRunInfoLayoutV2");
            var ultimate = Find(runtime.transform, "UltimateBlock");
            var method = typeof(ChaosDiceRuntimeUI).GetMethod(
                "EnsureUltimateChargeSegments",
                PrivateInstance,
                null,
                new[] { typeof(Transform), typeof(int) },
                null);
            Assert.That(method, Is.Not.Null);

            method.Invoke(runtime, new object[] { ultimate.transform, 6 });
            AssertSegments(ultimate.transform, 6);

            method.Invoke(runtime, new object[] { ultimate.transform, CommanderAbilitySystem.UltimateChargeMax });
            AssertSegments(ultimate.transform, CommanderAbilitySystem.UltimateChargeMax);
        }

        [Test]
        public void L8_ReadyStateAndProgressTextAreMutuallyExclusive()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "ApplyRunInfoLayoutV2");
            var ultimate = Find(runtime.transform, "UltimateBlock");
            var progress = Find(ultimate.transform, "ProgressText");
            var ready = Find(ultimate.transform, "ReadyState");

            Assert.That(Find(ultimate.transform, "ProgressEmpty").activeSelf, Is.True);
            AssertRect(progress, 265f, -92f, 130f, 52f);
            AssertRect(ready, 289.5f, -92f, 170f, 64f);
            Assert.That(progress.activeSelf && ready.activeSelf, Is.False);
        }

        [Test]
        public void L9_LifetimeSummaryUsesThreeCardsAndPromotesRunWave()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "ApplyRunInfoLayoutV2");
            var hands = Find(runtime.transform, "HandRecordContent");
            var summary = Find(hands.transform, "LifetimeSummary");
            var cards = new[]
            {
                new { Name = "LifetimeCardYacht", Value = "Yacht", X = -287f },
                new { Name = "LifetimeCardHighest", Value = "Highest", X = 0f },
                new { Name = "LifetimeCardTotal", Value = "Total", X = 287f }
            };

            foreach (var item in cards)
            {
                var card = Find(summary.transform, item.Name);
                Assert.That(card.transform.parent, Is.EqualTo(summary.transform));
                AssertRect(card, item.X, -360f, 276f, 150f);
                AssertRect(Find(card.transform, "Header"), 0f, 53f, 276f, 44f);
                AssertRect(Find(card.transform, item.Value), 0f, -22f, 240f, 62f);
            }

            var runWave = Find(hands.transform, "RunWave");
            Assert.That(runWave.transform.parent, Is.EqualTo(hands.transform));
            AssertRect(runWave, 0f, -470f, 430f, 42f);
        }

        [Test]
        public void L10_And_L11_HardcodedTwelveIsGoneAndLayoutIsIdempotent()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "ApplyRunInfoLayoutV2");
            var overlay = Find(runtime.transform, "InGameProfileOverlay");
            var canvas = Find(runtime.transform, "ChaosDiceCanvas");
            var beforeChildren = overlay.GetComponentsInChildren<Transform>(true).Length;
            var beforeCanvasId = canvas.GetInstanceID();

            Invoke(runtime, "ApplyRunInfoLayoutV2");

            Assert.That(overlay.GetComponentsInChildren<Transform>(true).Length, Is.EqualTo(beforeChildren));
            Assert.That(canvas.GetInstanceID(), Is.EqualTo(beforeCanvasId));
            Assert.That(Find(runtime.transform, "_RunInfoLayoutV2"), Is.Not.Null);
            var staleProgress = "\"" + "0/" + "12" + "\"";
            var staleChargeHint = "12" + "회로 충전";
            Assert.That(File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.InGameProfileOverlay.cs"),
                Does.Not.Contain(staleProgress).And.Not.Contain(staleChargeHint));
            Assert.That(File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.SizedScreens.cs"),
                Does.Not.Contain(staleProgress));
        }

        [Test]
        public void L12_LayoutRunsBeforeColorRetrofit()
        {
            var source = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.IngameVisuals.cs");
            var layout = source.IndexOf("ApplyRunInfoLayoutV2();");
            var colors = source.IndexOf("SetImageFallback(root, \"RunInfoSheet\"");

            Assert.That(layout, Is.GreaterThanOrEqualTo(0));
            Assert.That(colors, Is.GreaterThan(layout));
        }

        [Test]
        [Order(1000)]
        public void L13_ActiveSceneSavesClean()
        {
            var runtime = OpenRuntime();
            var scene = runtime.gameObject.scene;

            Assert.That(scene.path, Is.EqualTo(ScenePath));
            Assert.That(EditorSceneManager.SaveScene(scene), Is.True);
            Assert.That(scene.isDirty, Is.False);
        }

        private static void AssertSegments(Transform ultimate, int count)
        {
            var segments = ultimate.Cast<Transform>()
                .Where(item => item.name.StartsWith("UltSegment_"))
                .OrderBy(item => item.GetSiblingIndex())
                .ToArray();
            Assert.That(segments.Length, Is.EqualTo(count));

            const float gap = 8f;
            var width = (504f - gap * (count - 1)) / count;
            for (var i = 0; i < count; i++)
            {
                var x = -55f - 252f + width * 0.5f + i * (width + gap);
                AssertRect(Find(ultimate, "UltSegment_" + i), x, -92f, width, 48f);
            }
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
            var method = typeof(ChaosDiceRuntimeUI).GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(runtime, null);
        }

        private static void InvokeTabRefresh(ChaosDiceRuntimeUI runtime, string name, int tab)
        {
            var method = typeof(ChaosDiceRuntimeUI).GetMethod("RefreshInGameProfileTabButton", PrivateInstance);
            Assert.That(method, Is.Not.Null);
            method.Invoke(runtime, new object[] { name, tab });
        }

        private static void SetPrivateField(ChaosDiceRuntimeUI runtime, string fieldName, int value)
        {
            var field = typeof(ChaosDiceRuntimeUI).GetField(fieldName, PrivateInstance);
            Assert.That(field, Is.Not.Null);
            field.SetValue(runtime, value);
        }

        private static void AssertSelectedTab(Transform sheet, string name, float x)
        {
            var tab = Find(sheet, name);
            AssertRect(tab, x, 480f, 292f, 124f);
            AssertRect(Find(tab.transform, "Label"), 0f, 11.1384f, 240f, 90.3108f);
            var underline = Find(sheet, name + " SelectedUnderline");
            AssertRect(underline, x - 2f, 456.4f, 255.5991f, 8f);
            Assert.That(underline.activeSelf, Is.True);
            AssertRect(Find(sheet, name + " SelectedPointer"), x, 400f, 40f, 24f);
        }

        private static void AssertInactiveTab(Transform sheet, string name, float x)
        {
            var tab = Find(sheet, name);
            AssertRect(tab, x, 489.4319f, 292f, 105.1361f);
            AssertRect(Find(tab.transform, "Label"), 0f, 3f, 240f, 62f);
            var underline = Find(sheet, name + " SelectedUnderline");
            AssertRect(underline, x - 2f, 456.4f, 255.5991f, 8f);
            Assert.That(underline.activeSelf, Is.False);
            AssertRect(Find(sheet, name + " SelectedPointer"), x, 400f, 40f, 24f);
        }

        private static GameObject Find(Transform root, string name)
        {
            var result = root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name == name)
                ?.gameObject;
            Assert.That(result, Is.Not.Null, name);
            return result;
        }

        private static void AssertRect(GameObject target, float x, float y, float width, float height)
        {
            var rect = target.GetComponent<RectTransform>();
            Assert.That(rect, Is.Not.Null, target.name);
            Assert.That(rect.anchoredPosition.x, Is.EqualTo(x).Within(0.01f), target.name + " x");
            Assert.That(rect.anchoredPosition.y, Is.EqualTo(y).Within(0.01f), target.name + " y");
            Assert.That(rect.rect.width, Is.EqualTo(width).Within(0.01f), target.name + " width");
            Assert.That(rect.rect.height, Is.EqualTo(height).Within(0.01f), target.name + " height");
        }
    }
}
