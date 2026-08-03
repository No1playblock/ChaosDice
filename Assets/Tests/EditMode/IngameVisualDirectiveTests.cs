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
            var beforeTransforms = runtime.GetComponentsInChildren<Transform>(true);
            var before = beforeTransforms.Length;
            var beforeIds = beforeTransforms.Select(item => item.GetInstanceID()).ToHashSet();


            Invoke(runtime, "RetrofitDiceOverlayVisuals");
            Invoke(runtime, "RetrofitRunInfoVisuals");
            var afterTransforms = runtime.GetComponentsInChildren<Transform>(true);
            var after = afterTransforms.Length;
            var added = afterTransforms
                .Where(item => !beforeIds.Contains(item.GetInstanceID()))
                .Select(item => item.name + " <- " + (item.parent != null ? item.parent.name : "root"))
                .ToArray();


            Assert.That(after, Is.EqualTo(before), string.Join(", ", added));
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
        public void V15_DiceOverlaySelectablesHaveRaycastTargets()
        {
            var runtime = OpenRuntime();
            var overlay = Find(runtime.transform, "DiceOverlay");
            var buttons = overlay.GetComponentsInChildren<Button>(true);
            Assert.That(buttons, Is.Not.Empty);
            foreach (var button in buttons)
            {
                Assert.That(button.targetGraphic, Is.Not.Null, button.name + " targetGraphic");
                Assert.That(button.targetGraphic.raycastTarget, Is.True, button.name + " raycastTarget");
                Assert.That(button.GetComponent<UiCommandTag>(), Is.Not.Null, button.name + " UiCommandTag");
            }

            var slider = Find(runtime.transform, "DiceStakeSlider").GetComponent<Slider>();
            Assert.That(slider, Is.Not.Null);
            Assert.That(slider.targetGraphic, Is.Not.Null);
            Assert.That(slider.targetGraphic.raycastTarget, Is.True, "slider handle raycastTarget");
            Assert.That(slider.GetComponentsInChildren<Graphic>(true).Any(graphic => graphic.raycastTarget), Is.True,
                "slider requires at least one raycastable graphic");
        }


        [Test]
        public void V13_BuilderAndRuntimeShareOnePayoutOrder()
        {
            var builder = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.SizedScreens.cs");
            var runtime = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.cs");

            Assert.That(builder, Does.Contain("OverlayPayoutRankOrder.Length"));
            Assert.That(builder, Does.Contain("var rank = OverlayPayoutRankOrder[i]"));
            Assert.That(builder, Does.Contain("GetRankDisplayName(rank)"));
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

        [Test]
        public void V16_DicePayoutRowsShowCurrentImageAndPersistentOutlines()
        {
            var runtime = OpenRuntime();
            var payoutRows = (Image[])typeof(ChaosDiceRuntimeUI)
                .GetField("overlayPayoutRows", PrivateInstance)
                .GetValue(runtime);
            var payoutOutlines = (Outline[])typeof(ChaosDiceRuntimeUI)
                .GetField("overlayPayoutOutlines", PrivateInstance)
                .GetValue(runtime);
            for (var rowIndex = 0; rowIndex < payoutRows.Length; rowIndex++)
            {
                var row = Find(runtime.transform, "DICE_PAYOUT_ROW_" + rowIndex);
                payoutRows[rowIndex] = row.GetComponent<Image>();
                payoutOutlines[rowIndex] = row.GetComponent<Outline>();
            }
            typeof(ChaosDiceRuntimeUI).GetField("overlayRollStarted", PrivateInstance).SetValue(runtime, true);
            var refresh = GetMethod("RefreshOverlayPayoutTable", PrivateInstance, typeof(YahtzeeRank));
            Assert.That(refresh, Is.Not.Null);
            refresh.Invoke(runtime, new object[] { YahtzeeRank.FourOfAKind });

            for (var i = 0; i < 8; i++)
            {
                var row = Find(runtime.transform, "DICE_PAYOUT_ROW_" + i);
                var outline = row.GetComponent<Outline>();
                var name = row.transform.Find("Name");
                var value = row.transform.Find("Value");
                Assert.That(row.transform.Find("RowSeparatorOutline"), Is.Null, row.name + " separator removed");
                Assert.That(outline, Is.Not.Null, row.name + " direct Outline");
                Assert.That(outline.enabled, Is.True, row.name + " persistent Outline visibility");
                Assert.That(outline.effectColor.r, Is.EqualTo(0f).Within(0.001f), row.name + " Outline color R");
                Assert.That(outline.effectColor.g, Is.EqualTo(1f).Within(0.001f), row.name + " Outline color G");
                Assert.That(outline.effectColor.b, Is.EqualTo(0.139f).Within(0.001f), row.name + " Outline color B");
                Assert.That(outline.effectColor.a, Is.EqualTo(1f).Within(0.001f), row.name + " Outline color A");
                Assert.That(outline.effectDistance, Is.EqualTo(new Vector2(5f, 5f)), row.name + " Outline distance");
                Assert.That(outline.useGraphicAlpha, Is.False, row.name + " Outline alpha mode");
                Assert.That(name, Is.Not.Null, row.name + " Name");
                Assert.That(value, Is.Not.Null, row.name + " Value");
                Assert.That(row.transform.Find("Text"), Is.Null, row.name + " legacy Text");
                Assert.That(name.GetComponent<RectTransform>().anchoredPosition.x,
                    Is.LessThan(value.GetComponent<RectTransform>().anchoredPosition.x), row.name + " left name");

                var combined = name.GetComponentInChildren<TextMeshProUGUI>(true).text
                    + value.GetComponentInChildren<TextMeshProUGUI>(true).text;
                Assert.That(combined, Does.Not.Contain("▲"));
                Assert.That(combined, Does.Not.Contain("▼"));
                Assert.That(combined, Does.Not.Contain("✕"));

                var rowImage = row.GetComponent<Image>();
                Assert.That(rowImage.enabled, Is.EqualTo(i == 2), row.name + " current background visibility");
                Assert.That(rowImage.color, Is.EqualTo(Color.white), row.name + " current background color");
                Assert.That(UnityEditor.AssetDatabase.GetAssetPath(rowImage.sprite), Does.EndWith("panel_multiplier_table_row.png"), row.name + " current background sprite");
            }

            var order = (YahtzeeRank[])typeof(ChaosDiceRuntimeUI)
                .GetField("OverlayPayoutRankOrder", PrivateStatic)
                .GetValue(null);
            for (var currentIndex = 0; currentIndex < order.Length; currentIndex++)
            {
                refresh.Invoke(runtime, new object[] { order[currentIndex] });
                for (var rowIndex = 0; rowIndex < order.Length; rowIndex++)
                {
                    var row = Find(runtime.transform, "DICE_PAYOUT_ROW_" + rowIndex);
                    Assert.That(row.GetComponent<Image>().enabled, Is.EqualTo(rowIndex == currentIndex),
                        row.name + " switched Image visibility");
                    Assert.That(row.GetComponent<Outline>().enabled, Is.True,
                        row.name + " persistent Outline visibility");
                }
            }

            refresh.Invoke(runtime, new object[] { YahtzeeRank.FourOfAKind });
        }

[Test]
        public void V17_DiceOverlayHoldLabelsNetAndStakeInputAreWired()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "CacheGeneratedReferences");

            var stakeAmount = Find(runtime.transform, "DiceStakeAmount");
            var input = stakeAmount.GetComponent<TMP_InputField>();
            Assert.That(input, Is.Not.Null);
            Assert.That(input.textComponent, Is.Not.Null);
            Assert.That(input.contentType, Is.EqualTo(TMP_InputField.ContentType.IntegerNumber));
            Assert.That(input.characterValidation, Is.EqualTo(TMP_InputField.CharacterValidation.Integer));
            Assert.That(input.targetGraphic, Is.EqualTo(input.textComponent));
            Assert.That(input.textComponent.raycastTarget, Is.True);

            var labels = (GameObject[])typeof(ChaosDiceRuntimeUI)
                .GetField("overlayHoldLabels", PrivateInstance)
                .GetValue(runtime);
            var held = (bool[])typeof(ChaosDiceRuntimeUI)
                .GetField("overlayHeldDice", PrivateInstance)
                .GetValue(runtime);
            typeof(ChaosDiceRuntimeUI).GetField("overlayRollStarted", PrivateInstance).SetValue(runtime, true);
            held[0] = true;
            var refreshDice = GetMethod("RefreshOverlayDiceSprites", PrivateInstance, typeof(int[]), typeof(YahtzeeRank));
            refreshDice.Invoke(runtime, new object[] { new[] { 4, 6, 4, 4, 4 }, YahtzeeRank.FourOfAKind });
            Assert.That(labels.All(label => label != null), Is.True);
            Assert.That(labels[0].activeSelf, Is.True);
            Assert.That(labels[0].GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("고정"));
            Assert.That(labels[1].activeSelf, Is.False);
            held[0] = false;
            typeof(ChaosDiceRuntimeUI).GetField("overlayRollStarted", PrivateInstance).SetValue(runtime, false);
            labels[0].SetActive(false);

            var source = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.cs");
            Assert.That(source, Does.Contain("diceOverlayNetText.text = overlayRollStarted ? FormatSigned(net)"));
            Assert.That(source, Does.Contain("diceStakeInput.onEndEdit.AddListener(CommitDiceStakeInput)"));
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


[Test]
        public void V18_RuntimeCacheAndDiceRefreshPreserveAuthoredVisuals()
        {
            var runtime = OpenRuntime();
            var roll = Find(runtime.transform, "DICE_ROLL");
            var confirm = Find(runtime.transform, "DICE_CONFIRM");
            var rollImage = roll.GetComponent<Image>();
            var confirmImage = confirm.GetComponent<Image>();
            var rollRect = roll.GetComponent<RectTransform>();
            var confirmRect = confirm.GetComponent<RectTransform>();
            var authoredRollColor = new Color(0.73f, 0.41f, 0.19f, 0.91f);
            var authoredConfirmColor = new Color(0.21f, 0.62f, 0.77f, 0.88f);
            var originalRollColor = rollImage.color;
            var originalConfirmColor = confirmImage.color;
            var rollSprite = rollImage.sprite;
            var confirmSprite = confirmImage.sprite;
            var rollPosition = rollRect.anchoredPosition;
            var confirmPosition = confirmRect.anchoredPosition;
            var rollSize = rollRect.sizeDelta;
            var confirmSize = confirmRect.sizeDelta;
            var transformCount = runtime.GetComponentsInChildren<Transform>(true).Length;

            try
            {
                rollImage.color = authoredRollColor;
                confirmImage.color = authoredConfirmColor;

                Invoke(runtime, "CacheGeneratedReferences");
                Invoke(runtime, "RefreshDiceOverlay");

                Assert.That(rollImage.color, Is.EqualTo(authoredRollColor), "roll authored color");
                Assert.That(confirmImage.color, Is.EqualTo(authoredConfirmColor), "confirm authored color");
                Assert.That(rollImage.sprite, Is.EqualTo(rollSprite), "roll authored sprite");
                Assert.That(confirmImage.sprite, Is.EqualTo(confirmSprite), "confirm authored sprite");
                Assert.That(rollRect.anchoredPosition, Is.EqualTo(rollPosition), "roll authored position");
                Assert.That(confirmRect.anchoredPosition, Is.EqualTo(confirmPosition), "confirm authored position");
                Assert.That(rollRect.sizeDelta, Is.EqualTo(rollSize), "roll authored size");
                Assert.That(confirmRect.sizeDelta, Is.EqualTo(confirmSize), "confirm authored size");
                Assert.That(runtime.GetComponentsInChildren<Transform>(true).Length, Is.EqualTo(transformCount),
                    "runtime cache/refresh must not create or delete authored UI objects");
            }
            finally
            {
                rollImage.color = originalRollColor;
                confirmImage.color = originalConfirmColor;
            }


            var visualSource = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.IngameVisuals.cs");
            var source = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.cs");
            Assert.That(source, Does.Not.Contain("RefreshOverlayActionButtonVisuals(canRoll, canConfirm)"));

            Assert.That(visualSource, Does.Not.Contain("ConfigureOverlayActionButton("),
                "Dice action buttons must preserve their authored Hierarchy visuals.");
            Assert.That(visualSource, Does.Not.Contain("RefreshOverlayActionButtonVisuals("),
                "Dice action button state refresh must not repaint authored visuals.");
            Assert.That(source, Does.Contain("CacheBoardUpgradeUiReferences();"));
        }

        [Test]
        public void V19_DicePresetSpritesAndActionButtonPressFeedbackMatchDirective()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "CacheGeneratedReferences");

            var refreshPresets = GetMethod("RefreshDiceStakePresets", PrivateInstance, typeof(int));
            Assert.That(refreshPresets, Is.Not.Null);
            refreshPresets.Invoke(runtime, new object[] { 1 });

            for (var i = 0; i < 3; i++)
            {
                var image = Find(runtime.transform, "DICE_PRESET_" + i).GetComponent<Image>();
                Assert.That(image, Is.Not.Null, "preset " + i);
                Assert.That(image.sprite, Is.Not.Null, "preset sprite " + i);
                Assert.That(image.sprite.name, Is.EqualTo(i == 1
                    ? "button_minimum_selected_9slice"
                    : "button_minimum_9slice"), "preset sprite " + i);
                Assert.That(image.color, Is.EqualTo(Color.white), "preset tint " + i);
            }

            foreach (var name in new[] { "DICE_ROLL", "DICE_CONFIRM" })
            {
                var button = Find(runtime.transform, name).GetComponent<Button>();
                Assert.That(button.transition, Is.EqualTo(Selectable.Transition.ColorTint), name + " transition");
                Assert.That(button.colors.pressedColor.r, Is.LessThan(button.colors.normalColor.r), name + " pressed red");
                Assert.That(button.colors.pressedColor.g, Is.LessThan(button.colors.normalColor.g), name + " pressed green");
                Assert.That(button.colors.pressedColor.b, Is.LessThan(button.colors.normalColor.b), name + " pressed blue");
                Assert.That(button.colors.disabledColor, Is.EqualTo(Color.white), name + " disabled appearance");
            }
        }

}
}
