#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TMPro;
using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice.Tests
{
    public sealed class GambleSettlementOverlayPlayModeTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator AuthoredReceipt_HudTracksProfitLossAndZero_WithoutChangingLedgerOrAuthoredValues()
        {
            var bootstrap = typeof(GameLoopManager).Assembly.GetType("ChaosDice.BalanceDatabaseBootstrap");
            yield return (IEnumerator)bootstrap.GetMethod("PreloadAsync", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, null);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/SampleScene.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var loop = UnityEngine.Object.FindFirstObjectByType<GameLoopManager>();
            var deadline = Time.realtimeSinceStartup + 30;
            while (!loop.IsBootReady && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(loop.IsBootReady, Is.True);
            var uiType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("ChaosDice.ChaosDiceRuntimeUI")).First(t => t != null);
            var ui = Resources.FindObjectsOfTypeAll(uiType).Cast<MonoBehaviour>().First(u => u.gameObject.activeInHierarchy);
            uiType.GetMethod("OnApplicationFocus", Private).Invoke(ui, new object[] { true });
            var screen = uiType.GetProperty("DiceGamble", Private).GetValue(ui);
            var type = screen.GetType();
            Func<string, object> field = n => type.GetField(n, Private).GetValue(screen);
            var authoredView = (Component)uiType.GetField("gambleSettlementView", Private).GetValue(ui);
            Assert.That(authoredView, Is.Not.Null);
            Func<string, object> reference = n => authoredView.GetType().GetProperty(n).GetValue(authoredView);
            var art = (RectTransform)reference("Art");
            var card = (RectTransform)reference("Card");
            var amount = (TMP_Text)reference("Amount");
            var hud = (TMP_Text)reference("HudGold");
            var hudIcon = (RectTransform)reference("HudIcon");
            var net = (TMP_Text)reference("Net");
            hud.color = new Color(.12f, .18f, .22f, .7f);
            hud.rectTransform.localScale = new Vector3(1.03f, .97f, 1);
            net.color = new Color(.3f, .24f, .18f, .65f);
            var hudRestColor = hud.color; var hudRestScale = hud.rectTransform.localScale; var netNeutral = net.color;
            var feedbackTrace = new System.Collections.Generic.List<string>();
            var paper = art.GetComponent<Image>();
            // Inspector-equivalent edits in the test scene: no presenter may stamp default values back.
            art.anchoredPosition += new Vector2(7, -4);
            art.localScale = Vector3.Scale(art.localScale, new Vector3(.94f, 1.03f, 1));
            art.localRotation *= Quaternion.Euler(0, 0, 3);
            var restPosition = art.anchoredPosition; var restScale = art.localScale; var restRotation = art.localRotation;
            amount.enableAutoSizing = false; amount.fontSize = 37;
            amount.color = new Color(.2f, .14f, .08f, 1);
            var authoredColor = amount.color; var authoredPaper = paper.sprite; var cardSize = card.sizeDelta;
            var startingObjects = authoredView.GetComponentsInChildren<Transform>(true).Count(t => t.GetComponent<TMP_SubMeshUI>() == null);
            var table = (float[])typeof(YahtzeeGambleSystem).GetField("Multipliers", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var savedTable = (float[])table.Clone();
            var savedMotion = SaveManager.LoadReducedMotion(); var savedRandom = UnityEngine.Random.state;
            var evidence = Environment.GetEnvironmentVariable("CATSINO_SETTLEMENT_EVIDENCE");
            var trace = new System.Collections.Generic.List<string> { "case,phase,ledger,hud,launched,arrived" };
            try
            {
                SaveManager.SaveReducedMotion(false);
                // Boundary fixtures change tier data only, while buttons, spending, resolving and crediting remain production code.
                // Commander 0's production stake-ratio bonus rounds to 5 for this 100/150 fixture.
                table[(int)YahtzeeRank.OnePair] = .65f;
                table[(int)YahtzeeRank.TwoPair] = .95f;
                table[(int)YahtzeeRank.Triple] = 1.25f;
                table[(int)YahtzeeRank.FourOfAKind] = 8f;
                var names = new[] { "profit", "partial-loss", "total-loss", "zero", "small-profit", "capped-profit" };
                var expectedFinal = new[] { 455, 120, 50, 150, 180, 855 };
                var faces = new[] { new[] {4,4,4,4,4}, new[] {1,1,2,3,5}, new[] {1,2,3,4,6}, new[] {1,1,2,2,5}, new[] {3,3,3,2,5}, new[] {4,4,4,4,5} };
                for (var scenario = 0; scenario < names.Length; scenario++)
                {
                    loop.StartRun(0); yield return null;
                    if (loop.Rules.IsPanelOpen) loop.ApplyRuleChoice(0);
                    // Exclude random augment payouts from the boundary fixtures.
                    foreach (var rule in loop.Rules.ActiveRules.ToArray()) loop.Rules.DebugRevokeRuleById(rule.RuleId);
                    yield return null;
                    Click(ui, "OpenGamble"); yield return null;
                    type.GetMethod("SetDiceStake", Private).Invoke(screen, new object[] { new BigInteger(100), 0 });
                    var before = new BigInteger(loop.Economy.Gold);
                    Assert.That(before, Is.EqualTo(new BigInteger(150)));
                    Click(ui, "DiceRoll"); yield return new WaitForSecondsRealtime(.6f);
                    Assert.That(new BigInteger(loop.Economy.Gold), Is.EqualTo(new BigInteger(50)));
                    Assert.That(hud.text, Is.EqualTo("150"), "approved stake holds the original displayed balance");
                    trace.Add($"{names[scenario]},after-stake,{loop.Economy.Gold},{hud.text},0,0");
                    var dice = (int[])typeof(YahtzeeGambleSystem).GetField("dice", Private).GetValue(loop.Gamble);
                    Array.Copy(faces[scenario], dice, 5);
                    Click(ui, "DiceConfirm");
                    var target = new BigInteger(loop.Economy.Gold);
                    Assert.That(target, Is.EqualTo(new BigInteger(expectedFinal[scenario])), names[scenario]);
                    Assert.That(hud.text, Is.EqualTo("150"), "no payout-time reverse jump");
                    var netExpected = target == before ? netNeutral : (Color)reference(target > before ? "ProfitColor" : "LossColor");
                    if (target != before) netExpected.a *= netNeutral.a;
                    Assert.That(net.color, Is.EqualTo(netExpected));
                    var planned=(int)field("settlementPlannedCoins");
                    var previous = before; var samples = 0; var lastStep = -1;
                    trace.Add($"{names[scenario]},plan,{target},{before},count={planned},net={target-before}");
                    var capturedFeedbackPeak = false;
                    var capturedSpill=false;var capturedPile=false;
                    var capturedPop=false;var capturedBounce=false;var capturedCollection=false;
                    var capturedIntro=false;
                    deadline = Time.realtimeSinceStartup + 5;
                    while ((bool)field("settlementShowing") && Time.realtimeSinceStartup < deadline)
                    {
                        uiType.GetMethod("RefreshRun", Private).Invoke(ui, null); // ordinary HUD refresh must respect presentation ownership
                        var shown = BigInteger.Parse(hud.text.Replace(",", ""));
                        var launched = (int)field("settlementLaunchedCoins"); var arrived = (int)field("settlementArrivedCoins");
                        Assert.That((int)field("settlementActiveCoins"),Is.LessThanOrEqualTo(planned));
                        var elapsed=(float)field("settlementElapsed");
                        if (!capturedIntro && elapsed > 0 && elapsed < .18f)
                        {
                            if (!string.IsNullOrEmpty(evidence)) Capture(evidence, names[scenario]+"-card-intro.png");
                            capturedIntro=true;
                        }
                        if(target>before && (bool)field("settlementMotion"))
                        {
                            var popped=(int)field("settlementPoppedCoins");var landed=(int)field("settlementLandedCoins");
                            var flying=(Image[])reference("FlyingCoins");var piles=(Image[])reference("PileCoins");
                            for(var i=0;i<planned;i++)
                                Assert.That(flying[i].enabled && piles[planned-1-i].enabled,Is.False,"one representation per coin");
                            Assert.That(flying.Count(c=>c.enabled)+piles.Count(c=>c.enabled),Is.LessThanOrEqualTo(planned));
                            if(landed<planned)
                            {
                                Assert.That(launched,Is.Zero,"collection waits for every landing");
                                Assert.That(shown,Is.EqualTo(before),"pop/fall/bounce must not change HUD");
                            }
                            if(!capturedPop && popped>0 && landed==0)
                            {
                                if(!string.IsNullOrEmpty(evidence))Capture(evidence,names[scenario]+"-01-pop-fall.png");capturedPop=true;
                                trace.Add($"{names[scenario]},pop,{target},{shown},popped={popped},landed={landed}");
                            }
                            if(!capturedBounce && elapsed>.79f && elapsed<.93f)
                            {
                                if(!string.IsNullOrEmpty(evidence))Capture(evidence,names[scenario]+"-02-bounce.png");capturedBounce=true;
                                trace.Add($"{names[scenario]},bounce,{target},{shown},popped={popped},landed={landed}");
                            }
                            if(!capturedPile && landed==planned && launched==0)
                            {
                                Assert.That(piles.Count(c=>c.enabled),Is.EqualTo(planned));
                                if(!string.IsNullOrEmpty(evidence))Capture(evidence,names[scenario]+"-03-landed-"+planned+".png");capturedPile=true;
                                trace.Add($"{names[scenario]},landed,{target},{shown},popped={popped},landed={landed}");
                            }
                            if(!capturedCollection && launched>0 && arrived<planned)
                            {
                                Assert.That(landed,Is.EqualTo(planned));
                                if(!string.IsNullOrEmpty(evidence))Capture(evidence,names[scenario]+"-04-collection.png");capturedCollection=true;
                            }
                        }
                        if(target<before)
                        {
                            var origin=((RectTransform)authoredView.transform).InverseTransformPoint(hudIcon.TransformPoint(hudIcon.rect.center));
                            foreach(var coin in ((Image[])reference("FlyingCoins")).Where(c=>c.enabled))
                            {
                                var offset=coin.rectTransform.anchoredPosition-(Vector2)origin;
                                Assert.That(Mathf.Abs(offset.x),Is.LessThanOrEqualTo(45f));Assert.That(offset.y,Is.InRange(-131f,1f));
                            }
                            if(!capturedSpill && elapsed>.78f && elapsed<.90f)
                            {
                                if(!string.IsNullOrEmpty(evidence))Capture(evidence,names[scenario]+"-local-spill-mid.png");capturedSpill=true;
                            }
                        }
                        var step = target < before ? launched : arrived;
                        Assert.That(shown, Is.EqualTo(planned==0 ? target : before + (target - before) * step / planned));
                        Assert.That(target >= before ? shown >= previous : shown <= previous, Is.True, names[scenario]);
                        Assert.That(new BigInteger(loop.Economy.Gold), Is.EqualTo(target), "coin callbacks must never modify money");
                        Assert.That(hud.color.a, Is.EqualTo(hudRestColor.a));
                        if (!capturedFeedbackPeak && (float)field("hudNumberStrength") > .85f)
                        {
                            if (!string.IsNullOrEmpty(evidence)) Capture(evidence, names[scenario] + "-feedback-peak.png");
                            feedbackTrace.Add($"{names[scenario]} peak HUD={shown} color={hud.color} scale={hud.rectTransform.localScale}");
                            capturedFeedbackPeak = true;
                        }
                        if (step > 0 && step != lastStep && shown != previous)
                        {
                            if (target > before)
                            {
                                Assert.That(hud.rectTransform.localScale.x, Is.GreaterThan(hudRestScale.x));
                                Assert.That(hud.rectTransform.localScale.x, Is.LessThanOrEqualTo(hudRestScale.x * (float)reference("HudProfitBounceScale") + .0001f));
                            }
                            else
                            {
                                Assert.That(hud.color, Is.Not.EqualTo(hudRestColor));
                                Assert.That(hud.rectTransform.localScale, Is.EqualTo(hudRestScale));
                            }
                            feedbackTrace.Add($"{names[scenario]} step={step} HUD={shown} color={hud.color} scale={hud.rectTransform.localScale} net={net.color}");
                        }
                        if (step != lastStep)
                        {
                            trace.Add($"{names[scenario]},step,{target},{shown},{launched},{arrived}");
                            if (!string.IsNullOrEmpty(evidence) && (step == 0 || step == planned/2 || step == planned))
                                Capture(evidence, names[scenario] + "-step-" + step + ".png");
                            lastStep = step; samples++;
                        }
                        if (launched > 0 && arrived == 0)
                        {
                            var flying = (Image[])reference("FlyingCoins");
                            var visible = flying.FirstOrDefault(c => c.enabled);
                            if (visible != null && (float)field("settlementElapsed") < .63f)
                            {
                                var hudLocal = ((RectTransform)authoredView.transform).InverseTransformPoint(hudIcon.position);
                                var source = (Vector2[])field("settlementCoinStarts");
                                Assert.That(Vector2.Distance(visible.rectTransform.anchoredPosition,
                                    target < before ? (Vector2)hudLocal : source[0]), Is.LessThan(180), "coin starts at the correct end");
                            }
                        }
                        previous = shown;
                        yield return null;
                    }
                    Assert.That((bool)field("settlementShowing"), Is.False);
                    Assert.That(hud.text, Is.EqualTo(target.ToString("N0")));
                    Assert.That(hud.color, Is.EqualTo(hudRestColor));
                    Assert.That(hud.rectTransform.localScale, Is.EqualTo(hudRestScale));
                    Assert.That(net.color, Is.EqualTo(netNeutral));
                    if (!string.IsNullOrEmpty(evidence)) Capture(evidence, names[scenario] + "-restored.png");
                    Assert.That(samples, Is.GreaterThanOrEqualTo(planned==0?1:2),"same-frame coin events may be coalesced");
                    Assert.That((int)field("settlementLaunchedCoins"),Is.EqualTo(planned));
                    Assert.That((int)field("settlementArrivedCoins"),Is.EqualTo(planned));
                    if(target>before)
                    {
                        Assert.That((int)field("settlementLandedCoins"),Is.EqualTo(planned));
                        Assert.That(capturedPop && capturedPile && capturedCollection,Is.True,"all distinct phases actually executed");
                    }
                    Assert.That(Vector2.Distance(art.anchoredPosition, restPosition), Is.LessThan(.001f));
                    Assert.That(art.localScale, Is.EqualTo(restScale));
                    Assert.That(Quaternion.Angle(art.localRotation, restRotation), Is.LessThan(.01f));
                    Assert.That(amount.fontSize, Is.EqualTo(37)); Assert.That(amount.color, Is.EqualTo(authoredColor));
                    Assert.That(paper.sprite, Is.SameAs(authoredPaper)); Assert.That(card.sizeDelta, Is.EqualTo(cardSize));
                    Assert.That(authoredView.GetComponentsInChildren<Transform>(true).Count(t => t.GetComponent<TMP_SubMeshUI>() == null), Is.EqualTo(startingObjects));
                }
                foreach (var interruption in new[] { "external-credit", "suspend", "suspend-pop", "suspend-bounce", "view-disable", "reduced", "reduced-mid", "hidden-hud", "missing-reference", "stake-credit" })
                {
                    SaveManager.SaveReducedMotion(false);
                    yield return PrepareGambleFixture(ui, loop, type, screen);
                    var savedFlying = reference("FlyingCoins");
                    var wasHudActive = hudIcon.gameObject.activeSelf;
                    try
                    {
                        if (interruption == "hidden-hud") hudIcon.gameObject.SetActive(false);
                        if (interruption == "missing-reference")
                        {
                            authoredView.GetType().GetField("flyingCoins", Private).SetValue(authoredView, null);
                            authoredView.GetType().GetMethod("Awake", Private).Invoke(authoredView, null);
                        }
                        Click(ui, "DiceRoll"); yield return new WaitForSecondsRealtime(.6f);
                        if (interruption == "reduced") SaveManager.SaveReducedMotion(true);
                        if (interruption == "stake-credit") loop.Economy.AddGold(7);
                        yield return null;
                        var dice = (int[])typeof(YahtzeeGambleSystem).GetField("dice", Private).GetValue(loop.Gamble);
                        Array.Copy(new[] {4,4,4,4,4}, dice, 5);
                        Click(ui, "DiceConfirm");
                        if (interruption == "external-credit" || interruption.StartsWith("suspend") || interruption == "view-disable" || interruption == "reduced-mid")
                        {
                            yield return new WaitForSecondsRealtime(interruption=="suspend-pop"?.48f:interruption=="suspend-bounce"?.83f:1.10f);
                            if (interruption == "external-credit") loop.Economy.AddGold(7);
                            else if (interruption == "view-disable") authoredView.gameObject.SetActive(false);
                            else if (interruption == "reduced-mid")
                            {
                                SaveManager.SaveReducedMotion(true);
                                type.GetMethod("UpdateSettlementPresentation", Private).Invoke(screen, new object[] {0f});
                                var green = (Color)reference("ProfitColor"); green.a *= netNeutral.a;
                                Assert.That(net.color, Is.EqualTo(green), "reduced motion retains the static profit tint");
                            }
                            else type.GetMethod("SuspendSettlementPresentation", Private).Invoke(screen, null);
                        }
                        uiType.GetMethod("RefreshRun", Private).Invoke(ui, null);
                        Assert.That(hud.text, Is.EqualTo(loop.Economy.Gold.ToString("N0")), interruption);
                        Assert.That(hud.color, Is.EqualTo(hudRestColor), interruption);
                        Assert.That(hud.rectTransform.localScale, Is.EqualTo(hudRestScale), interruption);
                        var settled = loop.Economy.Gold;
                        var cleanupFrames = Mathf.CeilToInt(((float)field("settlementDuration") + .4f) / .02f);
                        for (var i = 0; i < cleanupFrames; i++) type.GetMethod("UpdateSettlementPresentation", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(screen, new object[] { .02f });
                        Assert.That(hud.text, Is.EqualTo(settled.ToString("N0")), interruption);
                        Assert.That(loop.Economy.Gold, Is.EqualTo(settled), interruption);
                        Assert.That(((Image[])savedFlying).Any(c => c.enabled), Is.False, interruption);
                        Assert.That(Vector2.Distance(art.anchoredPosition, restPosition), Is.LessThan(.001f));
                        Assert.That(art.localScale, Is.EqualTo(restScale));
                        trace.Add($"{interruption},cleanup,{settled},{hud.text},0,0");
                    }
                    finally
                    {
                        authoredView.GetType().GetField("flyingCoins", Private).SetValue(authoredView, savedFlying);
                        authoredView.gameObject.SetActive(true);
                        hudIcon.gameObject.SetActive(wasHudActive);
                        type.GetMethod("CancelSuccessPresentation", Private).Invoke(screen, null);
                        type.GetMethod("ResumeSettlementPresentation", Private).Invoke(screen, null);
                    }
                }
                TestContext.WriteLine(string.Join("\n", feedbackTrace));
                if (!string.IsNullOrEmpty(evidence)) File.WriteAllLines(Path.Combine(evidence, "feedback-trace.txt"), feedbackTrace);
                TestContext.WriteLine(string.Join("\n", trace));
                if (!string.IsNullOrEmpty(evidence)) File.WriteAllLines(Path.Combine(evidence, "hud-sequence.csv"), trace);
            }
            finally
            {
                Array.Copy(savedTable, table, table.Length); SaveManager.SaveReducedMotion(savedMotion);
                UnityEngine.Random.state = savedRandom;
                type.GetMethod("CancelSuccessPresentation", Private).Invoke(screen, null);
            }
        }

        private static IEnumerator PrepareGambleFixture(Component ui, GameLoopManager loop, Type screenType, object screen)
        {
            loop.StartRun(0); yield return null;
            if (loop.Rules.IsPanelOpen) loop.ApplyRuleChoice(0);
            foreach (var rule in loop.Rules.ActiveRules.ToArray()) loop.Rules.DebugRevokeRuleById(rule.RuleId);
            yield return null;
            Click(ui, "OpenGamble"); yield return null;
            screenType.GetMethod("SetDiceStake", Private).Invoke(screen, new object[] { new BigInteger(100), 0 });
        }

        [UnityTest]
        public IEnumerator SceneButtons_ConfirmCreditsOnce_ClosesModalAndFinishesIndependentCard()
        {
            var bootstrap = typeof(GameLoopManager).Assembly.GetType("ChaosDice.BalanceDatabaseBootstrap");
            yield return (IEnumerator)bootstrap.GetMethod("PreloadAsync", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, null);
            Assert.That((bool)bootstrap.GetProperty("IsLoaded", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(null), Is.True);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/SampleScene.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            var loop = UnityEngine.Object.FindFirstObjectByType<GameLoopManager>();
            Assert.That(loop, Is.Not.Null);
            var deadline = Time.realtimeSinceStartup + 30;
            while (!loop.IsBootReady && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(loop.IsBootReady, Is.True);
            loop.StartRun(0);
            yield return null;
            if (loop.Rules != null && loop.Rules.IsPanelOpen) loop.ApplyRuleChoice(0);
            // This regression owns settlement presentation, not randomly drawn augment outcomes.
            foreach (var rule in loop.Rules.ActiveRules.ToArray()) loop.Rules.DebugRevokeRuleById(rule.RuleId);
            yield return null;
            yield return null;
            var uiType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("ChaosDice.ChaosDiceRuntimeUI"))
                .First(t => t != null);
            var ui = Resources.FindObjectsOfTypeAll(uiType).Cast<MonoBehaviour>().First(u => u.gameObject.activeInHierarchy);
            uiType.GetMethod("OnApplicationFocus", Private).Invoke(ui, new object[] { true });
            var screen = uiType.GetProperty("DiceGamble", Private).GetValue(ui);
            var type = screen.GetType();
            Func<string, object> field = name => type.GetField(name, Private).GetValue(screen);
            var savedView=(Component)uiType.GetField("gambleSettlementView",Private).GetValue(ui);
            var savedPaper=((RectTransform)savedView.GetType().GetProperty("Art").GetValue(savedView)).GetComponent<Image>();
            var savedPaperSprite=savedPaper.sprite;var savedPaperType=savedPaper.type;var savedPaperAspect=savedPaper.preserveAspect;
            var evidence = Environment.GetEnvironmentVariable("CATSINO_SETTLEMENT_EVIDENCE");
            if (string.IsNullOrEmpty(evidence))
            {
                var arguments = Environment.GetCommandLineArgs();
                var resultIndex = Array.FindIndex(arguments, a => a.Equals("-testResults", StringComparison.OrdinalIgnoreCase));
                if (resultIndex >= 0 && resultIndex + 1 < arguments.Length)
                    evidence = Path.GetDirectoryName(arguments[resultIndex + 1]);
            }
            TestContext.WriteLine($"evidence={evidence}; renderSize={Screen.width}x{Screen.height}");
            var randomState = UnityEngine.Random.state;
            var reducedMotion = SaveManager.LoadReducedMotion();
            SaveManager.SaveReducedMotion(false);
            var payoutTicks = 0;
            var settlementGoldEvents = 0;
            Action<ResultContribution> observeSettlementGold = value =>
            {
                if (value.Resource == ResultResource.Gold && value.TargetId == 0
                    && GameLoopManager.IsOpenGambleResolutionInProgress) settlementGoldEvents++;
            };
            ResultFeedback.Applied += observeSettlementGold;
            GameCueHandler countTicks = (in GameCueSignal cue) => { if (cue.Kind == CueKind.PayoutTick) payoutTicks++; };
            GameCueBus.OnGameCue += countTicks;
            try
            {
                Click(ui, "OpenGamble");
                yield return null;
                var modal = (GameObject)type.GetProperty("DiceOverlayPanel", Private).GetValue(screen);
                Assert.That(modal.activeInHierarchy, Is.True);
                type.GetMethod("SetDiceStake", Private).Invoke(screen, new object[] { new BigInteger(100), 0 });
                var beforeStake = loop.Economy.Gold;
                Click(ui, "DiceRoll");
                yield return new WaitForSecondsRealtime(.6f);
                var dice = (int[])typeof(YahtzeeGambleSystem).GetField("dice", Private).GetValue(loop.Gamble);
                Array.Copy(new[] { 4, 4, 4, 4, 4 }, dice, 5);
                var beforePayout = loop.Economy.Gold;
                Click(ui, "DiceConfirm");
                var credited = loop.Economy.Gold;
                Assert.That(settlementGoldEvents, Is.GreaterThan(0), "settlement contribution data must still be published");
                Assert.That(credited, Is.GreaterThan(beforeStake));
                Assert.That(modal.activeSelf, Is.False);
                yield return null;
                yield return null;
                var card = (RectTransform)field("settlementCard");
                Assert.That(card, Is.Not.Null);
                TestContext.WriteLine($"cardState active={card.gameObject.activeInHierarchy}; showing={field("settlementShowing")}; ready={field("settlementReady")}; suspended={field("settlementSuspended")}; elapsed={field("settlementElapsed")}; game={loop.State}; rulePanel={loop.Rules.IsPanelOpen}; dt={Time.unscaledDeltaTime}");
                Assert.That(card.gameObject.activeInHierarchy, Is.True);
                var receipt = ((RectTransform)field("settlementArt")).GetComponent<Image>();
                Assert.That(receipt.sprite,Is.SameAs(savedPaperSprite));
                Assert.That(receipt.sprite, Is.Not.Null);
                Assert.That(receipt.type, Is.EqualTo(savedPaperType));
                Assert.That(receipt.preserveAspect, Is.EqualTo(savedPaperAspect));
                Assert.That(card.IsChildOf(modal.transform), Is.False);
                Assert.That(loop.Economy.Gold, Is.EqualTo(credited));
                yield return new WaitForSecondsRealtime(.48f);
                Assert.That(UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                    .Any(label => label.name == "ResultContribution" && label.text.Contains(" 골드")), Is.False,
                    "the delayed legacy gold popup must not duplicate the receipt after confirmation");
                var planned=(int)field("settlementPlannedCoins");
                Assert.That(((Image[])field("settlementPileCoins")).Count(c => c.enabled), Is.Zero,"no prebuilt fixed pile before pop");
                if (!string.IsNullOrEmpty(evidence))
                {
                    Directory.CreateDirectory(evidence);
                    Capture(evidence, "confirmed-card.png");
                }
                var phaseDeadline=Time.realtimeSinceStartup+3;
                while((int)field("settlementLandedCoins")<planned && Time.realtimeSinceStartup<phaseDeadline)yield return null;
                Assert.That((int)field("settlementLaunchedCoins"),Is.Zero);
                Assert.That(((Image[])field("settlementPileCoins")).Count(c=>c.enabled),Is.EqualTo(planned));
                while((int)field("settlementLaunchedCoins")<2 && Time.realtimeSinceStartup<phaseDeadline)yield return null;
                Assert.That(modal.activeSelf, Is.False);
                var coins = (Image[])field("settlementFlyingCoins");
                var pile = (Image[])field("settlementPileCoins");
                Assert.That(coins.Count(c => c.enabled), Is.GreaterThan(1), "coins must be sequential and overlap in flight");
                Assert.That(pile.Count(c => c.enabled), Is.InRange(1, planned-1), "visible pile must shrink as coins depart");
                Assert.That((int)field("settlementLaunchedCoins"), Is.GreaterThan(1));
                yield return new WaitForSecondsRealtime(.46f);
                Assert.That(coins.Count(c => c.enabled), Is.EqualTo((int)field("settlementLaunchedCoins")-(int)field("settlementArrivedCoins")), "no duplicate flight visuals");
                if (!string.IsNullOrEmpty(evidence))
                    Capture(evidence, "coin-pile-flight.png");
                var exitDeadline = Time.realtimeSinceStartup + 2;
                while (!(bool)field("settlementClosing") && (bool)field("settlementShowing")
                    && Time.realtimeSinceStartup < exitDeadline) yield return null;
                Assert.That((bool)field("settlementClosing"), Is.True);
                Assert.That((int)field("settlementArrivedCoins"), Is.EqualTo(planned), "automatic exit must follow all arrivals");
                yield return new WaitForSecondsRealtime(.17f);
                if (!string.IsNullOrEmpty(evidence)) Capture(evidence, "card-exit.png");
                yield return new WaitForSecondsRealtime(.30f);
                Assert.That(card.gameObject.activeSelf, Is.False);
                Assert.That(coins.Count(c => c.enabled), Is.Zero);
                Assert.That(pile.Count(c => c.enabled), Is.Zero);
                Assert.That((bool)field("coinArrived"), Is.True, "all coins must reach the real HUD rather than silently fall back");
                Assert.That((int)field("settlementArrivedCoins"), Is.EqualTo(planned));
                Assert.That(payoutTicks, Is.InRange(1, planned));
                Assert.That(loop.Economy.Gold, Is.EqualTo(credited));
                Assert.That(GameLoopManager.IsOpenGambleResolutionInProgress, Is.False);
                var hud = (RectTransform)field("successHudIcon");
                Assert.That(hud, Is.Not.Null);
                TestContext.WriteLine($"beforeStake={beforeStake}; beforePayout={beforePayout}; credited={credited}; arrivedCoins={planned}; payoutTicks={payoutTicks}; modal=false; cardFinished=true; hudScale={hud.localScale}");
                if (!string.IsNullOrEmpty(evidence))
                    Capture(evidence, "result-finished.png");
                yield return null;
                yield return null;

                // Additional synthetic display snapshots exercise interruption without settling again.
                Action<long> display = id =>
                {
                    var snapshot = new GambleResult();
                    typeof(GambleResult).GetProperty("SettlementId").SetValue(snapshot, id);
                    typeof(GambleResult).GetProperty("ConfirmedReturnAmount").SetValue(snapshot, new BigInteger(130));
                    typeof(GambleResult).GetProperty("ConfirmedNetProfit").SetValue(snapshot, new BigInteger(30));
                    type.GetMethod("DisplayResolvedGambleResult", Private).Invoke(screen, new object[] { snapshot, null });
                    type.GetMethod("UpdateSettlementPresentation", Private).Invoke(screen, new object[] { 0f });
                };
                Action<float> tick = dt => type.GetMethod("UpdateSettlementPresentation", Private).Invoke(screen, new object[] { dt });
                display(1000);
                // Interrupt after a real HUD arrival; the authored pop/landing phase precedes collection.
                for (var i = 0; i < 125 && (int)field("settlementArrivedCoins") == 0; i++) tick(.02f);
                Assert.That((int)field("settlementArrivedCoins"), Is.GreaterThan(0));
                type.GetMethod("SuspendSettlementPresentation", Private).Invoke(screen, null);
                var canceledTicks = payoutTicks;
                for (var i = 0; i < 100; i++) tick(.02f);
                Assert.That(payoutTicks, Is.EqualTo(canceledTicks));
                Assert.That(coins.Count(c => c.enabled), Is.Zero);
                Assert.That(pile.Count(c => c.enabled), Is.Zero);
                Assert.That(hud.localScale, Is.EqualTo(Vector3.one));
                type.GetMethod("ResumeSettlementPresentation", Private).Invoke(screen, null);
                SaveManager.SaveReducedMotion(true);
                display(1001);
                tick(1f);
                Assert.That(payoutTicks, Is.EqualTo(canceledTicks));
                Assert.That(coins.Count(c => c.enabled), Is.Zero);
                Assert.That(pile.Count(c => c.enabled), Is.Zero);
                SaveManager.SaveReducedMotion(false);
                var wasHudActive = hud.gameObject.activeSelf;
                try
                {
                    hud.gameObject.SetActive(false);
                    display(1002); tick(1f);
                    Assert.That(payoutTicks, Is.EqualTo(canceledTicks));
                    Assert.That(coins.Count(c => c.enabled), Is.Zero);
                    Assert.That(pile.Count(c => c.enabled), Is.Zero);
                }
                finally { hud.gameObject.SetActive(wasHudActive); }
                display(1003);
                for (var i = 0; i < 52; i++) tick(.02f);
                var close = (Button)field("settlementClose");
                Action closeResult=()=>{if(close!=null)close.onClick.Invoke();else type.GetMethod("CloseSettlementResult",Private).Invoke(screen,null);};
                closeResult();
                Assert.That((bool)field("settlementClosing"), Is.True, "explicit close should finish a short visual exit");
                Assert.That(coins.Count(c => c.enabled), Is.Zero, "explicit close stops the stream immediately");
                var closingTicks = payoutTicks;
                tick(.10f);
                closeResult(); // Repeated input must not restart the exit clock.
                tick(.15f);
                Assert.That(card.gameObject.activeSelf, Is.False);
                Assert.That(payoutTicks, Is.EqualTo(closingTicks));
                var art = (RectTransform)field("settlementArt");
                Assert.That(art.localScale, Is.EqualTo((Vector3)field("artRestScale")));
                Assert.That(Quaternion.Angle(art.localRotation,(Quaternion)field("artRestRotation")), Is.LessThan(.01f));
                Assert.That(loop.Economy.Gold, Is.EqualTo(credited));
                TestContext.WriteLine("cancel/reduced-motion/hidden-HUD/animated-close: remaining coins=0; late audio=0; pose restored; ledger unchanged");
                // Display-only snapshots: verify real font shaping and bounded receipt text without paying again.
                var returnAmounts = new[] { "0", "70", "999999999999999" };
                var netAmounts = new[] { "0", "-30", "-888888888888888" };
                for (var i = 0; i < returnAmounts.Length; i++)
                {
                    var snapshot = new GambleResult();
                    typeof(GambleResult).GetProperty("SettlementId").SetValue(snapshot, 2000L + i);
                    typeof(GambleResult).GetProperty("ConfirmedReturnAmount").SetValue(snapshot, BigInteger.Parse(returnAmounts[i]));
                    typeof(GambleResult).GetProperty("ConfirmedNetProfit").SetValue(snapshot, BigInteger.Parse(netAmounts[i]));
                    type.GetMethod("DisplayResolvedGambleResult", Private).Invoke(screen, new object[] { snapshot, null });
                    tick(0);
                    Canvas.ForceUpdateCanvases();
                    foreach (var text in new[] { (TMP_Text)field("settlementAmount"), (TMP_Text)field("settlementNet") })
                    {
                        text.ForceMeshUpdate();
                        Assert.That(text.isTextOverflowing, Is.False, text.text);
                        Assert.That(text.textInfo.lineCount, Is.EqualTo(1), text.text);
                        TestContext.WriteLine($"receiptText={text.text}; fontSize={text.fontSize}; overflow={text.isTextOverflowing}");
                    }
                    Assert.That(loop.Economy.Gold, Is.EqualTo(credited));
                    if (!string.IsNullOrEmpty(evidence)) Capture(evidence, "receipt-value-case-" + i + ".png");
                    yield return null;
                    yield return null;
                    type.GetMethod("CancelSuccessPresentation", Private).Invoke(screen, null);
                }
            }
            finally
            {
                UnityEngine.Random.state = randomState;
                GameCueBus.OnGameCue -= countTicks;
                ResultFeedback.Applied -= observeSettlementGold;
                SaveManager.SaveReducedMotion(reducedMotion);
                type.GetMethod("CancelSuccessPresentation", Private).Invoke(screen, null);
            }
        }

        private static void Click(Component ui, string command)
        {
            var tagType = ui.GetType().Assembly.GetType("ChaosDice.UiCommandTag");
            var tag = ui.GetComponentsInChildren(tagType, true).Cast<Component>().First(t =>
                tagType.GetField("Command").GetValue(t).ToString() == command
                && t.gameObject.activeInHierarchy && t.GetComponent<Button>() != null);
            var button = tag.GetComponent<Button>();
            Assert.That(button.interactable, Is.True, command);
            button.onClick.Invoke();
        }

        private static void Capture(string evidence, string name)
        {
            // Queue capture for the renderer; synchronous texture readback before end-of-frame
            // is invalid in a batch test. Absence of an output remains an explicit QA limitation.
            ScreenCapture.CaptureScreenshot(Path.Combine(evidence, name));
        }
    }
}
#endif
