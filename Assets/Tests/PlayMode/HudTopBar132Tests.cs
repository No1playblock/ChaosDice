#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice.Tests
{
    public sealed class HudTopBar132Tests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        [UnityTest]
        public IEnumerator SavedHud_VisibleGapsAndHeightSurviveWideValues_Rebind_AndButtons()
        {
            var preload = typeof(GameLoopManager).Assembly.GetType("ChaosDice.BalanceDatabaseBootstrap");
            yield return (IEnumerator)preload.GetMethod("PreloadAsync", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, null);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/SampleScene.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var loop = UnityEngine.Object.FindFirstObjectByType<GameLoopManager>();
            var deadline = Time.realtimeSinceStartup + 30;
            while (!loop.IsBootReady && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(loop.IsBootReady, Is.True);
            loop.StartRun(0); yield return null;
            if (loop.Rules.IsPanelOpen) loop.ApplyRuleChoice(0);
            foreach (var rule in loop.Rules.ActiveRules.ToArray()) loop.Rules.DebugRevokeRuleById(rule.RuleId);
            yield return null; yield return null;
            var uiType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("ChaosDice.ChaosDiceRuntimeUI")).First(t => t != null);
            var ui = Resources.FindObjectsOfTypeAll(uiType).Cast<MonoBehaviour>().First(t => t.gameObject.activeInHierarchy);
            var bar = (RectTransform)ui.transform.Find("ChaosDiceCanvas/Root/MainHUD/TopResourceBar");
            var gold = bar.Find("GoldPanel/GoldCard").GetComponentInChildren<TMP_Text>(true);
            var bell = bar.Find("BellPanel/BellCard").GetComponentInChildren<TMP_Text>(true);
            var goldIcon = bar.Find("GoldPanel/GoldIcon").GetComponent<Image>();
            var bellIcon = bar.Find("BellPanel/BellIcon").GetComponent<Image>();
            var wave = bar.Find("WavePanel/WaveCard").GetComponentInChildren<TMP_Text>(true);
            var originalSpeed = SaveManager.LoadGameSpeed();
            var output = Path.GetFullPath("Temp/Hud132-20261031/captures"); Directory.CreateDirectory(output);
            try
            {
                var values = new[] { 0L, 150L, 9999L, 10000L, long.MaxValue };
                var bells = new[] { 0, 1, 9999, 10000, int.MaxValue };
                for (var i = 0; i < values.Length; i++)
                {
                    loop.Economy.AddGold(new BigInteger(values[i]) - loop.Economy.Gold);
                    typeof(GameLoopManager).GetField("sessionSilverBellGained", Private).SetValue(loop, bells[i]);
                    uiType.GetMethod("RefreshRun", Private).Invoke(ui, null);
                    yield return null; Canvas.ForceUpdateCanvases();
                    gold.ForceMeshUpdate(); bell.ForceMeshUpdate();
                    Assert.That(bar.rect.height, Is.EqualTo(132).Within(.01));
                    Assert.That(InkStart(bar, gold) - IconRight(bar, goldIcon), Is.EqualTo(24).Within(.15), gold.text);
                    Assert.That(InkStart(bar, bell) - IconRight(bar, bellIcon), Is.EqualTo(24).Within(.15), bell.text);
                    Assert.That(bar.InverseTransformPoint(wave.rectTransform.TransformPoint(wave.rectTransform.rect.center)).x, Is.EqualTo(bar.rect.center.x).Within(.01));
                    foreach (var label in new[] { gold, bell })
                    {
                        Assert.That(label.enableWordWrapping, Is.False);
                        Assert.That(label.textBounds.size.x, Is.LessThanOrEqualTo(label.rectTransform.rect.width + .1f));
                        Assert.That(label.rectTransform.localScale.x, Is.EqualTo(label.rectTransform.localScale.y), "no horizontal font squash");
                    }
                    TestContext.WriteLine("gold=" + gold.text + "; bell=" + bell.text + "; gaps=" + (InkStart(bar,gold)-IconRight(bar,goldIcon)) + "," + (InkStart(bar,bell)-IconRight(bar,bellIcon)) + "; render=" + Screen.width + "x" + Screen.height);
                    ScreenCapture.CaptureScreenshot(Path.Combine(output, "hud-" + i + ".png")); yield return null;
                }
                var speed = bar.Find("HUD_SPEED").GetComponent<Button>();
                Assert.That(speed.interactable, Is.True); speed.onClick.Invoke(); yield return null;
                Assert.That(SaveManager.LoadGameSpeed(), Is.Not.EqualTo(originalSpeed));
                speed.onClick.Invoke(); yield return null;
                Assert.That(SaveManager.LoadGameSpeed(), Is.EqualTo(originalSpeed));
                var pause = bar.Find("PAUSE").GetComponent<Button>();
                Assert.That(pause.interactable, Is.True); pause.onClick.Invoke(); yield return null;
                Assert.That(loop.IsPaused, Is.True);
                uiType.GetMethod("ResumeFromPauseOverlay", Private).Invoke(ui, null); yield return null;
                Assert.That(loop.IsPaused, Is.False);
                uiType.GetMethod("CacheGeneratedReferences", Private).Invoke(ui, null);
                uiType.GetMethod("RefreshRun", Private).Invoke(ui, null); yield return null;
                Assert.That(bar.rect.height, Is.EqualTo(132).Within(.01));
                Assert.That(InkStart(bar,gold)-IconRight(bar,goldIcon), Is.EqualTo(24).Within(.15));
                var safe = bar.GetComponents<MonoBehaviour>().First(t => t.GetType().Name == "HudTopSafeArea");
                var world = ui.transform.Find("ChaosDiceCanvas/Root/EntityLayer");
                var worldPosition = world != null ? world.position : Vector3.zero;
                safe.GetType().GetMethod("ApplyInset", Private).Invoke(safe, new object[] { new Rect(0, 0, 1080, 1824), 1080, 1920 });
                Assert.That(bar.anchoredPosition.y, Is.EqualTo(-96 * ((RectTransform)bar.parent).rect.height / 1920).Within(.01));
                Assert.That(bar.rect.height, Is.EqualTo(132).Within(.01));
                if (world != null) Assert.That(world.position, Is.EqualTo(worldPosition));
                yield return null; // actual screen safe area is restored by the normal callback
            }
            finally { SaveManager.SaveGameSpeed(originalSpeed); Time.timeScale = 1; }
        }

        private static float InkStart(RectTransform bar, TMP_Text text)
        {
            var ch = text.textInfo.characterInfo.First(c => c.isVisible);
            var alignment = text.GetComponents<MonoBehaviour>().First(t => t.GetType().Name == "HudValueInkAlignment");
            var offset = (float)alignment.GetType().GetProperty("LastGlyphOffset").GetValue(alignment);
            var x = ch.origin + ch.textElement.glyph.metrics.horizontalBearingX * ch.scale + offset;
            return bar.InverseTransformPoint(text.rectTransform.TransformPoint(new Vector3(x, 0, 0))).x;
        }
        private static float IconRight(RectTransform bar, Image icon)
        {
            var rect = icon.rectTransform.rect;
            return bar.InverseTransformPoint(icon.rectTransform.TransformPoint(new Vector3(rect.xMax, 0, 0))).x;
        }
    }
}
#endif
