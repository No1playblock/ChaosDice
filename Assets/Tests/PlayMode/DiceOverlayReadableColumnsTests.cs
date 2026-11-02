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
    public sealed class DiceOverlayReadableColumnsTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator ActualOverlay_ColumnsStayAligned_TypographySurvivesRollHoldConfirmAndReopen()
        {
            var preload = typeof(GameLoopManager).Assembly.GetType("ChaosDice.BalanceDatabaseBootstrap");
            yield return (IEnumerator)preload.GetMethod("PreloadAsync", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, null);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/SampleScene.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var loop = UnityEngine.Object.FindFirstObjectByType<GameLoopManager>();
            var deadline = Time.realtimeSinceStartup + 30;
            while (!loop.IsBootReady && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(loop.IsBootReady, Is.True);
            var uiType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("ChaosDice.ChaosDiceRuntimeUI")).First(t => t != null);
            var ui = Resources.FindObjectsOfTypeAll(uiType).Cast<MonoBehaviour>().First(t => t.gameObject.activeInHierarchy);
            uiType.GetMethod("OnApplicationFocus", Private).Invoke(ui, new object[] { true });
            var screen = uiType.GetProperty("DiceGamble", Private).GetValue(ui);
            var type = screen.GetType();
            var output = Path.GetFullPath("Temp/DiceOverlayColumns-20261031/captures");
            Directory.CreateDirectory(output);
            var randomState = UnityEngine.Random.state;
            var stakes = new[] { new BigInteger(10), new BigInteger(28), new BigInteger(999), BigInteger.Parse("1000000000000000") };
            var faces = new[] { new[] {1,2,3,4,6}, new[] {1,1,2,2,5}, new[] {1,2,3,4,5}, new[] {4,4,4,4,4} };
            try
            {
                for (var scenario = 0; scenario < stakes.Length; scenario++)
                {
                    loop.StartRun(0); yield return null;
                    if (loop.Rules.IsPanelOpen) loop.ApplyRuleChoice(0);
                    foreach (var rule in loop.Rules.ActiveRules.ToArray()) loop.Rules.DebugRevokeRuleById(rule.RuleId);
                    loop.Economy.AddGold(BigInteger.Max(1000, stakes[scenario] * 100));
                    yield return null;
                    yield return null;
                    Click(ui, "OpenGamble"); yield return null;
                    type.GetMethod("SetDiceStake", Private).Invoke(screen, new object[] { stakes[scenario], 0 });
                    var panel = (GameObject)type.GetProperty("DiceOverlayPanel", Private).GetValue(screen);
                    var children = panel.GetComponentsInChildren<Transform>(true).Count(t => t.GetComponent<TMP_SubMeshUI>() == null);
                    Assert.That(panel.GetComponentsInChildren<Transform>(true).Any(t => t.name == "DicePayoutHeader" && t.gameObject.activeSelf), Is.False);
                    Click(ui, "DiceRoll"); yield return new WaitForSecondsRealtime(.85f);
                    deadline = Time.realtimeSinceStartup + 4;
                    while (type.GetField("diceRollPresentationCoroutine", Private).GetValue(screen) != null && Time.realtimeSinceStartup < deadline) yield return null;
                    Assert.That(type.GetField("diceRollPresentationCoroutine", Private).GetValue(screen), Is.Null);
                    var dice = (int[])typeof(YahtzeeGambleSystem).GetField("dice", Private).GetValue(loop.Gamble);
                    Array.Copy(faces[scenario], dice, 5);
                    type.GetMethod("RefreshDiceOverlay", Private).Invoke(screen, null);
                    var formulas = (TextMeshProUGUI[])type.GetField("overlayPayoutTexts", Private).GetValue(screen);
                    var equals = (TextMeshProUGUI[])type.GetField("overlayPayoutEqualsTexts", Private).GetValue(screen);
                    var amounts = (TextMeshProUGUI[])type.GetField("overlayPayoutAmountTexts", Private).GetValue(screen);
                    var ranks = (YahtzeeRank[])type.GetField("OverlayPayoutRankOrder", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                    for (var i = 0; i < 8; i++)
                    {
                        var preview = (GambleResult)type.GetMethod("PreviewOverlaySettlement", Private).Invoke(screen, new object[] { ranks[i], dice });
                        var expected = (string)type.GetMethod("FormatOverlayAmount", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { preview.ReturnAmount });
                        Assert.That(amounts[i].text, Is.EqualTo(expected));
                        Assert.That(formulas[i].text, Does.Not.Contain("="));
                        Assert.That(equals[i].text, Is.EqualTo("="));
                        Assert.That(equals[i].transform.parent.localPosition.x, Is.EqualTo(equals[0].transform.parent.localPosition.x));
                        Assert.That(amounts[i].alignment, Is.EqualTo(TextAlignmentOptions.Right));
                        Assert.That(amounts[i].transform.parent.localPosition.x, Is.EqualTo(amounts[0].transform.parent.localPosition.x));
                        foreach (var label in new TMP_Text[] { formulas[i], equals[i], amounts[i] })
                        {
                            label.ForceMeshUpdate();
                            Assert.That(label.isTextOverflowing, Is.False, label.text);
                        }
                    }
                    var bottom = panel.GetComponentsInChildren<Transform>(true).First(t => t.name == "ExpectedPayoutSection");
                    var labels = bottom.GetComponentsInChildren<TMP_Text>(true);
                    Assert.That(labels.Select(t => t.fontSize).Distinct().Count(), Is.EqualTo(1));
                    Assert.That(labels.All(t => !t.enableAutoSizing && t.fontStyle == FontStyles.Normal), Is.True);
                    var payout = labels.Single(t => t.transform.parent.name == "DicePayoutResult");
                    Assert.That(ColorUtility.ToHtmlStringRGB(payout.color), Is.EqualTo("181818"));
                    Assert.That(payout.text, Does.Not.Contain("<color"));
                    foreach (var label in labels) { label.ForceMeshUpdate(); Assert.That(label.isTextOverflowing, Is.False, label.text); }
                    yield return null;
                    ScreenCapture.CaptureScreenshot(Path.Combine(output, "after-" + scenario + ".png"));
                    yield return null;
                    var held = (bool[])type.GetField("overlayHeldDice", Private).GetValue(screen);
                    var die = panel.GetComponentsInChildren<Button>(true).First(b => b.name == "DICE_0");
                    die.onClick.Invoke(); Assert.That(held[0], Is.True); die.onClick.Invoke(); Assert.That(held[0], Is.False);
                    var previewBeforeConfirm = (GambleResult)type.GetMethod("PreviewOverlaySettlement", Private).Invoke(screen, new object[] { YahtzeeGambleSystem.EvaluateRank(dice), dice });
                    var beforeConfirm = loop.Economy.Gold;
                    Click(ui, "DiceConfirm");
                    Assert.That(new BigInteger(loop.Economy.Gold), Is.EqualTo(beforeConfirm + previewBeforeConfirm.ReturnAmount + previewBeforeConfirm.RuleGoldReward));
                    type.GetMethod("CancelSuccessPresentation", Private).Invoke(screen, null);
                    // This fixture grants the next normal wave allowance solely to exercise reopening.
                    loop.Gamble.GrantWaveGambles();
                    yield return null;
                    Click(ui, "OpenGamble"); yield return null;
                    Assert.That(panel.GetComponentsInChildren<Transform>(true).Count(t => t.GetComponent<TMP_SubMeshUI>() == null), Is.EqualTo(children), "reopen must not regenerate columns/header (TMP glyph renderers excluded)");
                    Assert.That(panel.GetComponentsInChildren<Transform>(true).Any(t => t.name == "DicePayoutHeader" && t.gameObject.activeSelf), Is.False);
                    TestContext.WriteLine("case=" + scenario + "; stake=" + stakes[scenario] + "; render=" + Screen.width + "x" + Screen.height);
                }
            }
            finally { UnityEngine.Random.state = randomState; type.GetMethod("CancelSuccessPresentation", Private).Invoke(screen, null); }
        }

        private static void Click(Component ui, string command)
        {
            var tagType = ui.GetType().Assembly.GetType("ChaosDice.UiCommandTag");
            var tag = ui.GetComponentsInChildren(tagType, true).Cast<Component>().First(t => tagType.GetField("Command").GetValue(t).ToString() == command && t.gameObject.activeInHierarchy && t.GetComponent<Button>() != null);
            var button = tag.GetComponent<Button>(); Assert.That(button.interactable, Is.True, command); button.onClick.Invoke();
        }
    }
}
#endif
