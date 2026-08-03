using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChaosDice.Tests
{
    public sealed class HudZoneALayoutTests
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private static readonly string[] ElementNames =
        {
            "GoldPanel", "WavePanel", "BellPanel", "HUD_SPEED", "PAUSE"
        };

        [Test]
        public void TestZoneAHasExactlyFiveElements()
        {
            var strip = OpenStrip();
            var descendants = strip.GetComponentsInChildren<Transform>(true);

            foreach (var elementName in ElementNames)
            {
                Assert.That(descendants.Count(item => item.name == elementName), Is.EqualTo(1), elementName);
            }

            Assert.That(descendants.Count(item => item.name == "ScorePanel"), Is.Zero);
            Assert.That(descendants.Count(item => item.name == "RequiredGoldPanel"), Is.Zero);
            Assert.That(descendants.Count(item => item.name == "NextWavePanel"), Is.Zero);
        }

        [Test]
        public void TestZoneAElementsDoNotOverlap()
        {
            var rects = GetElementRects(OpenStrip())
                .OrderBy(rect => rect.anchoredPosition.x)
                .ToArray();

            for (var i = 1; i < rects.Length; i++)
            {
                var previousRight = rects[i - 1].anchoredPosition.x + rects[i - 1].rect.width * 0.5f;
                var currentLeft = rects[i].anchoredPosition.x - rects[i].rect.width * 0.5f;
                Assert.That(currentLeft - previousRight, Is.GreaterThanOrEqualTo(16f),
                    rects[i - 1].name + " -> " + rects[i].name);
            }
        }

        [Test]
        public void TestZoneAElementsWithinBarBounds()
        {
            var strip = OpenStrip();
            var halfWidth = strip.rect.width * 0.5f;
            foreach (var rect in GetElementRects(strip))
            {
                Assert.That(rect.anchoredPosition.x - rect.rect.width * 0.5f, Is.GreaterThanOrEqualTo(-halfWidth), rect.name);
                Assert.That(rect.anchoredPosition.x + rect.rect.width * 0.5f, Is.LessThanOrEqualTo(halfWidth), rect.name);
            }
        }

        [Test]
        public void TestWaveBlockIsScreenCentered()
        {
            var wave = FindElement(OpenStrip(), "WavePanel");
            Assert.That(wave.anchoredPosition.x, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void TestGoldIsLeftOfWave()
        {
            var strip = OpenStrip();
            Assert.That(FindElement(strip, "GoldPanel").anchoredPosition.x,
                Is.LessThan(FindElement(strip, "WavePanel").anchoredPosition.x));
        }

        [Test]
        public void TestGoldCounterFontDoesNotShrinkBelowSpec()
        {
            var goldCard = FindElement(OpenStrip(), "GoldPanel").Find("GoldCard");
            Assert.That(goldCard, Is.Not.Null);
            var label = goldCard.GetComponentsInChildren<Component>(true)
                .Single(component => component.GetType().Name == "TextMeshProUGUI");
            var minimumSize = (float)label.GetType().GetProperty("fontSizeMin").GetValue(label);
            Assert.That(minimumSize, Is.GreaterThanOrEqualTo(24f));
        }

        [Test]
        public void TestNextWaveBadgeSymbolsDiffer()
        {
            var getBadge = GetRuntimeMethod("GetNextWaveBadge");
            var getSymbol = GetRuntimeMethod("GetNextWaveBadgeSymbol");
            var spike = getBadge.Invoke(null, new object[] { 5 });
            var boss = getBadge.Invoke(null, new object[] { 10 });
            var spikeSymbol = (string)getSymbol.Invoke(null, new[] { spike });
            var bossSymbol = (string)getSymbol.Invoke(null, new[] { boss });

            Assert.That(spikeSymbol, Is.Not.Empty);
            Assert.That(bossSymbol, Is.Not.Empty);
            Assert.That(bossSymbol, Is.Not.EqualTo(spikeSymbol));
        }

        [Test]
        public void TestNextWaveBadgeMatchesCoreWaveKind()
        {
            var getBadge = GetRuntimeMethod("GetNextWaveBadge");
            for (var wave = 1; wave <= 40; wave++)
            {
                var actual = getBadge.Invoke(null, new object[] { wave }).ToString();
                var expected = ChaosDiceDefaults.IsBossWave(wave)
                    ? "Boss"
                    : ChaosDiceDefaults.IsSpikeWave(wave) ? "Spike" : "None";
                Assert.That(actual, Is.EqualTo(expected), "W" + wave);
            }
        }

        private static RectTransform OpenStrip()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var uiRoot = scene.GetRootGameObjects().Single(root => root.name == "ChaosDiceUI");
            var strip = uiRoot.transform.Find("ChaosDiceCanvas/Root/MainHUD/TopResourceBar") as RectTransform;
            Assert.That(strip, Is.Not.Null);
            return strip;
        }

        private static RectTransform[] GetElementRects(RectTransform strip)
        {
            return ElementNames.Select(name => FindElement(strip, name)).ToArray();
        }

        private static RectTransform FindElement(RectTransform strip, string name)
        {
            var element = strip.Find(name) as RectTransform;
            Assert.That(element, Is.Not.Null, name);
            return element;
        }

        private static MethodInfo GetRuntimeMethod(string name)
        {
            var method = typeof(ChaosDiceRuntimeUI).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, name);
            return method;
        }
    }
}
