using System.Numerics;
using System.Reflection;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class GambleSuccessPresentationTests
    {
        private static readonly BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void ConfirmedSettlement_UsesCreditedGoldIncludingRuleReward()
        {
            var host = new GameObject("ConfirmedSettlementTest");
            host.SetActive(false);
            try
            {
                var economy = host.AddComponent<EconomySystem>();
                economy.ResetRun();
                Assert.That(economy.TrySpendGold(100), Is.True);
                var manager = host.AddComponent<GameLoopManager>();
                typeof(GameLoopManager).GetField("economy", InstancePrivate).SetValue(manager, economy);
                var result = new GambleResult { Stake = 100, Payout = 80, RuleGoldReward = 30 };

                typeof(GameLoopManager).GetMethod("ApplyResolvedGambleRewards", InstancePrivate)
                    .Invoke(manager, new object[] { result });

                Assert.That(result.SettlementId, Is.GreaterThan(0));
                Assert.That(result.ConfirmedReturnAmount, Is.EqualTo(new BigInteger(110)));
                Assert.That(result.ConfirmedNetProfit, Is.EqualTo(new BigInteger(10)));
                Assert.That(result.ConfirmedGoldBalance, Is.EqualTo(new BigInteger(economy.Gold)));
                Assert.That(DiceGambleScreen.ShouldCelebrateConfirmedResult(result, 0), Is.True);
                Assert.That(DiceGambleScreen.ShouldCelebrateConfirmedResult(result, result.SettlementId), Is.False);
                Assert.That(DiceGambleScreen.ShouldCelebrateConfirmedResult(result, result.SettlementId + 1), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void ZeroOrNegativeNet_NeverStartsSuccessPresentation(int net)
        {
            var result = new GambleResult { SettlementId = 7, ConfirmedNetProfit = net };
            Assert.That(DiceGambleScreen.ShouldCelebrateConfirmedResult(result, 0), Is.False);
        }

        [Test]
        public void PreviewWithoutConfirmation_NeverStartsSuccessPresentation()
        {
            var preview = new GambleResult { Stake = 100, Payout = 500 };
            Assert.That(DiceGambleScreen.ShouldCelebrateConfirmedResult(preview, 0), Is.False);
        }

        [Test]
        public void ConfirmedResult_KeepsDiceInTheirVisibleSlots()
        {
            var host = new GameObject("DiceSlotOrderTest");
            host.SetActive(false);
            try
            {
                var gamble = host.AddComponent<YahtzeeGambleSystem>();
                gamble.ResetRun();
                gamble.BeginManualRoll();
                var visibleDice = new[] { 4, 1, 4, 2, 4 };
                var liveDice = (int[])typeof(YahtzeeGambleSystem).GetField("dice", InstancePrivate).GetValue(gamble);
                System.Array.Copy(visibleDice, liveDice, visibleDice.Length);

                var result = gamble.ResolveManual(100, null);

                Assert.That(result.Rank, Is.EqualTo(YahtzeeRank.Triple));
                Assert.That(result.RolledRank, Is.EqualTo(YahtzeeRank.Triple));
                Assert.That(result.DiceInSlotOrder, Is.EqualTo(visibleDice));
                Assert.That(result.Dice, Is.EqualTo(visibleDice.OrderBy(value => value).ToArray()));
                Assert.That(DiceGambleScreen.DidDiceChange(visibleDice, result.DiceInSlotOrder), Is.False);
                Assert.That(DiceGambleScreen.DidDiceChange(visibleDice, result.Dice), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        private GameObject root;

        [TestCase("1234")]
        [TestCase("11000000000000060")]
        [TestCase("9223372036854775807")]
        [TestCase("-9223372036854775807")]
        [TestCase("0")]
        [TestCase("999999999999999999999999999999")]
        public void ReceiptNet_PreservesEveryDigitAtReadableRoleSize(string number)
        {
            BuildView();
            var view=root.GetComponentInChildren<GambleSettlementView>();
            view.Net.rectTransform.sizeDelta=new UnityEngine.Vector2(304,300);
            view.Net.fontSizeMax=44;view.Net.enableAutoSizing=false;
            view.Net.textWrappingMode=TextWrappingModes.NoWrap;
            typeof(GambleSettlementView).GetField("moneySignColumn",InstancePrivate).SetValue(view,138.05f);
            typeof(GambleSettlementView).GetField("moneyDigitsColumn",InstancePrivate).SetValue(view,164.05f);
            var value=BigInteger.Parse(number);
            view.Net.text=view.FormatNet(value);view.Net.ForceMeshUpdate();
            var plain=string.Concat(view.Net.GetParsedText().Where(c=>!char.IsWhiteSpace(c)));
            Assert.That(plain,Is.EqualTo("이번손익"+(value.Sign<0?"-":value.Sign>0?"+":"")
                +BigInteger.Abs(value).ToString("N0",System.Globalization.CultureInfo.InvariantCulture)));
            var chars=view.Net.textInfo.characterInfo.Take(view.Net.textInfo.characterCount).Where(c=>c.isVisible).ToArray();
            Assert.That(chars.Where(c=>char.IsDigit(c.character)).Min(c=>c.pointSize),Is.GreaterThanOrEqualTo(34));
            Assert.That(chars.Min(c=>c.bottomLeft.x),Is.GreaterThanOrEqualTo(view.Net.rectTransform.rect.xMin-.5f));
            Assert.That(chars.Max(c=>c.topRight.x),Is.LessThanOrEqualTo(view.Net.rectTransform.rect.xMax+.5f));
            Assert.That(view.Net.isTextTruncated,Is.False);
        }
        private GameObject modal;
        private DiceGambleScreen screen;

        private void BuildView()
        {
            root = new GameObject("SettlementFixture", typeof(RectTransform), typeof(Canvas));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            modal = new GameObject("DiceOverlay", typeof(RectTransform));
            modal.transform.SetParent(root.transform, false);
            // Explicit authored fixture; the production presenter is never allowed to construct UI.
            var layer = new GameObject("GambleSettlementLayer", typeof(RectTransform), typeof(GambleSettlementView));
            layer.transform.SetParent(root.transform, false);
            var view = layer.GetComponent<GambleSettlementView>();
            SetReference(view, "card", (RectTransform)new GameObject("Card", typeof(RectTransform)).transform);
            view.Card.SetParent(layer.transform, false);
            SetReference(view, "group", view.Card.gameObject.AddComponent<CanvasGroup>());
            SetReference(view, "art", (RectTransform)new GameObject("Art", typeof(RectTransform)).transform);
            view.Art.SetParent(view.Card, false);
            SetReference(view, "amount", new GameObject("Amount", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>());
            view.Amount.transform.SetParent(view.Art, false);
            SetReference(view, "net", new GameObject("Net", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>());
            view.Net.transform.SetParent(view.Art, false);
            SetReference(view, "close", new GameObject("Close", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(Button)).GetComponent<Button>());
            view.Close.transform.SetParent(view.Card, false);
            SetReference(view, "sourceCoin", new GameObject("Source", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>());
            view.SourceCoin.transform.SetParent(view.Art, false);
            SetReference(view, "pile", (RectTransform)new GameObject("Pile", typeof(RectTransform)).transform);
            view.Pile.SetParent(view.Art, false);
            for (var i = 0; i < GambleSettlementView.CoinPoolLimit; i++)
            {
                view.PileCoins[i] = new GameObject("PileCoin" + i, typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
                view.PileCoins[i].transform.SetParent(view.Pile, false);
                view.FlyingCoins[i] = new GameObject("FlyingCoin" + i, typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
                view.FlyingCoins[i].transform.SetParent(layer.transform, false);
            }
            foreach (var graphic in layer.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            view.Close.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            screen = new DiceGambleScreen(() => null, () => null, () => null,
                () => root.GetComponent<Canvas>(), () => 0, _ => { },
                _ => null, _ => { }, (_, __) => { }, rank => rank.ToString(), (_, __) => { }, _ => { }, () => view);
            screen.DiceOverlayPanel = modal;
        }

        private static void SetReference(GambleSettlementView view, string name, Object value)
        {
            var serialized = new UnityEditor.SerializedObject(view);
            serialized.FindProperty(name).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void CleanupView()
        {
            if (root != null) Object.DestroyImmediate(root);
        }

        private static GambleResult Result(long id, int net = 30) => new GambleResult
        {
            SettlementId = id, ConfirmedReturnAmount = 130, ConfirmedNetProfit = net,
            DiceInSlotOrder = new[] { 4, 1, 4, 2, 4 }
        };

        private T Field<T>(string name) => (T)typeof(DiceGambleScreen).GetField(name, InstancePrivate).GetValue(screen);

        [TestCase(30)]
        [TestCase(-30)]
        [TestCase(0)]
        public void SettlementNetTint_UsesProfitSignAndPreservesAuthoredAlpha(int net)
        {
            var neutral = new Color(.3f, .2f, .1f, .65f);
            var gain = new Color(.1f, .5f, .2f, .8f);
            var loss = new Color(.7f, .1f, .05f, .7f);
            var expected = net == 0 ? neutral : net > 0 ? gain : loss;
            if (net != 0) expected.a *= neutral.a;
            Assert.That(DiceGambleScreen.SettlementNetColor(net, neutral, gain, loss), Is.EqualTo(expected));
        }

        [Test]
        public void HudFeedback_RestoresExactColorEvenInsideTmpApproximateEqualityTolerance()
        {
            BuildView();
            var label = new GameObject("HudFeedbackFixture", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            label.transform.SetParent(root.transform, false);
            var rest = new Color(.12f, .18f, .22f, .7f);
            var near = rest; near.r += .000001f;
            label.color = near;
            Assert.That(label.color.Equals(rest), Is.False);
            typeof(DiceGambleScreen).GetField("feedbackGoldLabel", InstancePrivate).SetValue(screen, label);
            typeof(DiceGambleScreen).GetField("hudNumberRestColor", InstancePrivate).SetValue(screen, rest);
            typeof(DiceGambleScreen).GetField("hudNumberRestScale", InstancePrivate).SetValue(screen, UnityEngine.Vector3.one);
            typeof(DiceGambleScreen).GetField("hudNumberPoseCaptured", InstancePrivate).SetValue(screen, true);
            typeof(DiceGambleScreen).GetMethod("RestoreHudNumberFeedback", InstancePrivate).Invoke(screen, null);
            Assert.That(label.color.Equals(rest), Is.True);
        }

        [TestCase(70, 120)]
        [TestCase(405, 455)]
        [TestCase(0, 50)]
        [TestCase(100, 150)]
        public void HudReservation_UsesPreStakeBalanceAndExactIntegerSteps(int returned, int final)
        {
            var display = new SettlementGoldDisplay(); var owner = new object();
            display.Reserve(owner, 150, 100);
            Assert.That(display.Read(owner, 50), Is.EqualTo(new BigInteger(150)));
            display.BeginResolve(owner, 50);
            display.Observe(owner, final);
            Assert.That(display.Read(owner, final), Is.EqualTo(new BigInteger(150)), "no result-time back jump");
            Assert.That(display.Confirm(owner, new GambleResult { ConfirmedReturnAmount = returned,
                ConfirmedNetProfit = returned - 100, ConfirmedGoldBalance = final }, final), Is.True);
            BigInteger previous = 150;
            var count=DiceGambleScreen.CalculateSettlementCoinCount(returned-100,10,60,60);
            if(count==0)display.Clear();
            for (var i = 1; i <= count; i++)
            {
                display.Advance(i, count);
                var value = display.Read(owner, final);
                Assert.That(value, Is.EqualTo(150 + new BigInteger(final - 150) * i / count));
                Assert.That(value >= 0, Is.True);
                Assert.That(final >= 150 ? value >= previous : value <= previous, Is.True);
                previous = value;
            }
            Assert.That(display.Active, Is.False);
        }

        [Test]
        public void HudReservation_ExternalMoneyAndManagerChangesInvalidateOldDisplay()
        {
            var display = new SettlementGoldDisplay(); var owner = new object();
            display.Reserve(owner, 150, 100); display.Observe(owner, 57);
            Assert.That(display.Active, Is.False);
            Assert.That(display.Read(owner, 57), Is.EqualTo(new BigInteger(57)));
            display.Reserve(owner, 150, 100); display.Observe(new object(), 50);
            Assert.That(display.Active, Is.False);
            display.Reserve(owner, 150, 100); display.BeginResolve(owner, 50); display.EndResolve();
            Assert.That(display.Active, Is.False, "failed/unconfirmed resolution releases the reservation");
        }

        private void Accept()
        {
            typeof(DiceGambleScreen).GetMethod("AcceptSettlementRequest", InstancePrivate)
                .Invoke(screen, new object[] { 0L });
        }

        [Test]
        public void AcceptedModalClose_DoesNotEndIndependentResult()
        {
            BuildView();
            Accept();
            screen.DisplayResolvedGambleResult(Result(9), null);
            screen.UpdateSettlementPresentation(0);
            var card = Field<RectTransform>("settlementCard");
            Assert.That(modal.activeSelf, Is.False);
            Assert.That(card.IsChildOf(modal.transform), Is.False);
            Assert.That(card.gameObject.activeInHierarchy, Is.True);
            Object.DestroyImmediate(modal);
            screen.UpdateSettlementPresentation(.2f);
            Assert.That(card.gameObject.activeInHierarchy, Is.True);
            StringAssert.Contains("받은 골드",Field<TMP_Text>("settlementAmount").text);
            StringAssert.Contains(">130<",Field<TMP_Text>("settlementAmount").text);
            StringAssert.Contains("이번 손익",Field<TMP_Text>("settlementNet").text);
            StringAssert.Contains(">30<",Field<TMP_Text>("settlementNet").text);
        }

        [Test]
        public void EarlyResult_WaitsForModalClose_ThenStartsClockOnce()
        {
            BuildView();
            screen.DisplayResolvedGambleResult(Result(9), null);
            screen.UpdateSettlementPresentation(10);
            Assert.That(Field<bool>("settlementReady"), Is.False);
            Assert.That(Field<CanvasGroup>("settlementGroup").alpha, Is.Zero);
            modal.SetActive(false);
            screen.UpdateSettlementPresentation(10);
            Assert.That(Field<float>("settlementElapsed"), Is.Zero);
            screen.UpdateSettlementPresentation(.4f);
            screen.DisplayResolvedGambleResult(Result(9), null);
            Assert.That(Field<float>("settlementElapsed"), Is.EqualTo(.4f));
        }

        [Test]
        public void DuplicateAndOlderSettlement_DoNotReplaceOrRestartResult()
        {
            BuildView(); Accept();
            screen.DisplayResolvedGambleResult(Result(12), null);
            screen.UpdateSettlementPresentation(0);
            screen.UpdateSettlementPresentation(.4f);
            for (var i = 0; i < 10; i++) screen.DisplayResolvedGambleResult(Result(12, 999), null);
            screen.DisplayResolvedGambleResult(Result(11, 888), null);
            StringAssert.Contains("이번 손익",Field<TMP_Text>("settlementNet").text);
            StringAssert.Contains(">30<",Field<TMP_Text>("settlementNet").text);
            Assert.That(Field<float>("settlementElapsed"), Is.EqualTo(.4f));
            screen.CancelSuccessPresentation();
            screen.DisplayResolvedGambleResult(Result(12), null);
            Assert.That(Field<bool>("settlementShowing"), Is.False);
        }

        [TestCase(0)]
        [TestCase(-30)]
        public void NeutralResult_HasNoMotionAndAutoCloses(int net)
        {
            BuildView(); Accept();
            screen.DisplayResolvedGambleResult(Result(1, net), null);
            screen.UpdateSettlementPresentation(0);
            Assert.That(Field<bool>("settlementMotion"), Is.False);
            screen.UpdateSettlementPresentation(Field<float>("settlementDuration") + .1f);
            screen.UpdateSettlementPresentation(.5f); // Card outro remains independent of the retired coin pile.
            Assert.That(Field<bool>("settlementShowing"), Is.False);
        }

        [Test]
        public void RepeatedResults_ReuseFiniteCoinPoolAndOnlyCloseButtonTakesInput()
        {
            BuildView(); Accept();
            screen.DisplayResolvedGambleResult(Result(1), null);
            screen.UpdateSettlementPresentation(0);
            var card = Field<RectTransform>("settlementCard");
            var coin = Field<Image>("flyingResultCoin");
            screen.CancelSuccessPresentation();
            screen.DisplayResolvedGambleResult(Result(2), null);
            Assert.That(Field<Image>("flyingResultCoin"), Is.SameAs(coin));
            Assert.That(Field<Image[]>("settlementFlyingCoins").Length, Is.EqualTo(DiceGambleScreen.SettlementCoinPoolCapacity));
            Assert.That(Field<Image[]>("settlementPileCoins").Length, Is.EqualTo(DiceGambleScreen.SettlementCoinPoolCapacity));
            var graphics = Field<GameObject>("settlementLayer").GetComponentsInChildren<Graphic>(true);
            var closeTarget = Field<Button>("settlementClose");
            Assert.That(graphics.Where(g => g.raycastTarget).All(g => g.GetComponentInParent<Button>() == closeTarget),
                Is.True, string.Join(",", graphics.Where(g => g.raycastTarget).Select(g => g.name)));
            Assert.That(coin.raycastTarget, Is.False);
            var close = Field<Button>("settlementClose");
            Assert.That(close.interactable, Is.False);
            screen.UpdateSettlementPresentation(0);
            screen.UpdateSettlementPresentation(1.01f);
            Assert.That(close.interactable, Is.True);
            close.onClick.Invoke();
            screen.UpdateSettlementPresentation(.5f);
            Assert.That(card.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void ReducedMotion_KeepsFinalValuesStatic_AndDoesNotReplayWhenDisabled()
        {
            var original = SaveManager.LoadReducedMotion();
            try
            {
                SaveManager.SaveReducedMotion(true);
                BuildView(); Accept();
                screen.DisplayResolvedGambleResult(Result(1), null);
                screen.UpdateSettlementPresentation(0);
                screen.UpdateSettlementPresentation(.7f);
                Assert.That(Field<bool>("settlementMotion"), Is.False);
                Assert.That(Field<CanvasGroup>("settlementGroup").alpha, Is.EqualTo(1));
                Assert.That(Field<Image>("flyingResultCoin").enabled, Is.False);
                SaveManager.SaveReducedMotion(false);
                screen.DisplayResolvedGambleResult(Result(1), null);
                Assert.That(Field<float>("settlementElapsed"), Is.EqualTo(.7f));
                Assert.That(Field<bool>("settlementMotion"), Is.False);
            }
            finally { SaveManager.SaveReducedMotion(original); }
        }

        [Test]
        public void SuspendAndLateResult_NeverReplayAfterResume()
        {
            BuildView(); Accept();
            screen.DisplayResolvedGambleResult(Result(1), null);
            screen.SuspendSettlementPresentation();
            screen.DisplayResolvedGambleResult(Result(2), null);
            screen.ResumeSettlementPresentation();
            screen.DisplayResolvedGambleResult(Result(2), null);
            Assert.That(Field<bool>("settlementShowing"), Is.False);
            screen.DisplayResolvedGambleResult(Result(3, 0), null);
            Assert.That(Field<bool>("settlementShowing"), Is.True);
        }


        [TestCase(0,0)][TestCase(1,1)][TestCase(-1,1)][TestCase(30,3)][TestCase(-30,3)]
        [TestCase(100,10)][TestCase(-100,10)][TestCase(305,31)][TestCase(-305,31)]
        [TestCase(600,60)][TestCase(-600,60)][TestCase(9999,60)]
        public void CoinCount_LinearFromConfirmedNet_WithSafeCap(int net,int expected)
        {
            Assert.That(DiceGambleScreen.CalculateSettlementCoinCount(net,10,60,60),Is.EqualTo(expected));
        }

        [Test] public void CoinCount_HugeIntegerAndInspectorLimits_AreClampedBeforeIntConversion()
        {
            var huge=BigInteger.Pow(10,200);
            Assert.That(DiceGambleScreen.CalculateSettlementCoinCount(huge,10,60,60),Is.EqualTo(60));
            Assert.That(DiceGambleScreen.CalculateSettlementCoinCount(-huge,10,60,60),Is.EqualTo(60));
            Assert.That(DiceGambleScreen.CalculateSettlementCoinCount(huge,10,60,12),Is.EqualTo(12));
            Assert.That(DiceGambleScreen.CalculateSettlementCoinCount(100,25,7,60),Is.EqualTo(4));
            Assert.That(DiceGambleScreen.CalculateSettlementCoinCount(100,0,7,60),Is.EqualTo(7));
        }

        [TestCase(1)][TestCase(3)][TestCase(10)][TestCase(31)][TestCase(60)]
        public void PlannedCount_NumberDistribution_IsExactAndMonotonic_ForBothSigns(int count)
        {
            foreach(var direction in new[]{-1,1})
            {
                var before=BigInteger.Pow(10,100);var target=before+direction*305;
                var owner=new object();var display=new SettlementGoldDisplay();
                display.Reserve(owner,before,1000);display.BeginResolve(owner,before-1000);
                Assert.That(display.Confirm(owner,new GambleResult{ConfirmedNetProfit=direction*305,ConfirmedGoldBalance=target},target),Is.True);
                var previous=before;
                for(var i=1;i<=count;i++)
                {
                    display.Advance(i,count);var value=display.Read(owner,target);
                    Assert.That(value,Is.EqualTo(before+(target-before)*i/count));
                    Assert.That(direction>0 ? value>=previous : value<=previous,Is.True);previous=value;
                }
                Assert.That(display.Active,Is.False);Assert.That(previous,Is.EqualTo(target));
            }
        }

        [TestCase(1)][TestCase(3)][TestCase(31)][TestCase(60)]
        public void ProfitPop_BurstsLandWithTwoDampedBounces_WithoutRandomWrites(int count)
        {
            var random = Random.state;
            var source = new UnityEngine.Vector2(40, 50);
            var landing = new UnityEngine.Vector2(-30, -10);
            for (var i = 0; i < count; i++)
            {
                Assert.That(DiceGambleScreen.ProfitPopDelay(i, count), Is.InRange(0, .12001f));
                DiceGambleScreen.EvaluateProfitPop(0, i, 91, source, landing, 100, 16, out var start, out var r0);
                DiceGambleScreen.EvaluateProfitPop(1, i, 91, source, landing, 100, 16, out var end, out var r1);
                Assert.That(start, Is.EqualTo(source));
                Assert.That(UnityEngine.Vector2.Distance(end, landing), Is.LessThan(.001f));
                Assert.That(Mathf.Abs(r0) + Mathf.Abs(r1), Is.LessThan(.001f));
                DiceGambleScreen.EvaluateProfitPop(.36f, i, 91, source, landing, 100, 16, out var peak, out _);
                Assert.That(peak.y, Is.GreaterThan(source.y + 45));
                DiceGambleScreen.EvaluateProfitPop(.811f, i, 91, source, landing, 100, 16, out var bounce1, out _);
                DiceGambleScreen.EvaluateProfitPop(.951f, i, 91, source, landing, 100, 16, out var bounce2, out _);
                Assert.That(bounce2.y, Is.GreaterThan(landing.y));
                Assert.That(bounce1.y - landing.y, Is.GreaterThan((bounce2.y - landing.y) * 3));
            }
            Assert.That(Random.state, Is.EqualTo(random));
        }

        [Test] public void LocalSpill_IsBoundedAcceleratingFall_OneBounce_OpaqueLanding_WithoutGlobalRandomWrites()
        {
            var random=Random.state;
            for(var i=0;i<60;i++)
            {
                var rises=0;var wasRising=false;var previous=0f;
                for(var step=0;step<=100;step++)
                {
                    DiceGambleScreen.EvaluateLocalLossSpill(step/100f,i,123,130,36,out var offset,out _,out var alpha);
                    Assert.That(Mathf.Abs(offset.x),Is.LessThanOrEqualTo(44.01f));Assert.That(offset.y,Is.InRange(-130.01f,.01f));
                    var rising=offset.y>previous+.001f;if(rising&&!wasRising)rises++;wasRising=rising;previous=offset.y;
                    Assert.That(alpha,Is.EqualTo(1));
                }
                Assert.That(rises,Is.EqualTo(1));
            }
            DiceGambleScreen.EvaluateLocalLossSpill(.1f,0,123,130,36,out var a,out _,out _);
            DiceGambleScreen.EvaluateLocalLossSpill(.2f,0,123,130,36,out var b,out _,out _);
            Assert.That(-b.y,Is.GreaterThan(-a.y*3));Assert.That(Random.state,Is.EqualTo(random));
        }

        [TestCase(0f,1f)][TestCase(.79f,1f)][TestCase(.8f,1f)]
        [TestCase(.925f,.5f)][TestCase(1.05f,0f)][TestCase(2f,0f)]
        public void LossFloor_HoldsEightTenthsThenFadesForQuarterSecond(float elapsed,float expected)
        {
            Assert.That(DiceGambleScreen.LossLandingAlpha(elapsed,.8f,.25f),Is.EqualTo(expected).Within(.0001f));
        }

        [Test] public void AuthoredReceiptWithoutCloseButton_AutoClosesWithoutRecreatingIt()
        {
            BuildView();var view=root.GetComponentInChildren<GambleSettlementView>(true);
            SetReference(view,"close",null);var count=root.GetComponentsInChildren<Transform>(true).Count(t=>t.GetComponent<TMP_SubMeshUI>()==null);
            Accept();screen.DisplayResolvedGambleResult(Result(1,0),null);screen.UpdateSettlementPresentation(0);screen.UpdateSettlementPresentation(3);
            Assert.That(Field<bool>("settlementShowing"),Is.False);
            Assert.That(root.GetComponentsInChildren<Transform>(true).Count(t=>t.GetComponent<TMP_SubMeshUI>()==null),Is.EqualTo(count));
        }

        [TestCase(.5f,.5f)]
        [TestCase(0f,.5f)]
        [TestCase(1f,1f)]
        public void LossRoute_DoesNotRequireAnyReceiptCoinOrPileReference(float pivotX, float pivotY)
        {
            BuildView();var view=root.GetComponentInChildren<GambleSettlementView>(true);
            SetReference(view,"sourceCoin",null);SetReference(view,"pile",null);
            var so=new UnityEditor.SerializedObject(view);so.FindProperty("pileCoins").arraySize=0;so.ApplyModifiedPropertiesWithoutUndo();
            var hud=new GameObject("HudIcon",typeof(RectTransform),typeof(Image)).GetComponent<Image>();hud.transform.SetParent(root.transform,false);
            hud.rectTransform.pivot = new UnityEngine.Vector2(pivotX,pivotY);
            hud.sprite=ChaosVisuals.SquareSprite;view.FlyingCoins[0].sprite=ChaosVisuals.SquareSprite;
            var label=new GameObject("HudLabel",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();label.transform.SetParent(root.transform,false);
            SetReference(view,"hudIcon",hud.rectTransform);SetReference(view,"hudGold",label);
            Accept();screen.DisplayResolvedGambleResult(Result(9,-30),null);Canvas.ForceUpdateCanvases();
            var args=new object[]{UnityEngine.Vector2.zero,UnityEngine.Vector2.zero};
            Assert.That(typeof(DiceGambleScreen).GetMethod("TryGetCoinRoute",InstancePrivate).Invoke(screen,args),Is.True);
            var delta=(UnityEngine.Vector2)args[1]-(UnityEngine.Vector2)args[0];
            Assert.That(delta.y,Is.LessThan(0));Assert.That(delta.magnitude,Is.InRange(100,160));
            var restingStart=(UnityEngine.Vector2)args[0];
            typeof(DiceGambleScreen).GetField("successHudRestScale",InstancePrivate).SetValue(screen,hud.transform.localScale);
            typeof(DiceGambleScreen).GetField("hudScaleTemporarilyChanged",InstancePrivate).SetValue(screen,true);
            hud.transform.localScale*=.935f;
            Assert.That(typeof(DiceGambleScreen).GetMethod("TryGetCoinRoute",InstancePrivate).Invoke(screen,args),Is.True);
            Assert.That(UnityEngine.Vector2.Distance((UnityEngine.Vector2)args[0],restingStart),Is.LessThan(.001f),
                "The presenter's pulse must not invalidate the loss route at a noncentral authored pivot.");
            Assert.That(Field<int>("settlementPlannedCoins"),Is.EqualTo(3));
        }

        [TestCase(1)][TestCase(3)][TestCase(10)][TestCase(31)][TestCase(60)]
        public void CoinCadence_AcceleratesWithinBoundedWindow(int count)
        {
            var first=DiceGambleScreen.GetSettlementCoinLaunchTime(0,count);
            var last=DiceGambleScreen.GetSettlementCoinLaunchTime(count-1,count);
            Assert.That(last-first,Is.LessThanOrEqualTo(.836f));
            for(var i=1;i<count;i++)Assert.That(DiceGambleScreen.GetSettlementCoinLaunchTime(i,count),Is.GreaterThan(DiceGambleScreen.GetSettlementCoinLaunchTime(i-1,count)));
            if(count>2)Assert.That(DiceGambleScreen.GetSettlementCoinLaunchTime(1,count)-first,
                Is.GreaterThan(last-DiceGambleScreen.GetSettlementCoinLaunchTime(count-2,count)));
        }

        [Test]
        public void CardIntro_PopsThenSettlesBeforeFirstCoinLeaves()
        {
            DiceGambleScreen.EvaluateSettlementCardIntro(0, out var start, out var small, out _, out var hidden);
            Assert.That(start.y, Is.LessThan(0));
            Assert.That(small.x, Is.LessThan(1));
            Assert.That(hidden, Is.Zero);
            DiceGambleScreen.EvaluateSettlementCardIntro(.18f, out _, out var overshoot, out _, out _);
            Assert.That(overshoot.x, Is.GreaterThan(1));
            DiceGambleScreen.EvaluateSettlementCardIntro(DiceGambleScreen.GetSettlementCoinLaunchTime(0,3),
                out var rest, out var size, out var rotation, out var visible);
            Assert.That(rest, Is.EqualTo(UnityEngine.Vector2.zero));
            Assert.That(size, Is.EqualTo(UnityEngine.Vector2.one));
            Assert.That(rotation, Is.Zero);
            Assert.That(visible, Is.EqualTo(1));
        }

        [Test]
        public void CardExit_CompressesThenShrinksAndFades()
        {
            DiceGambleScreen.EvaluateSettlementCardExit(0, out _, out var original, out _, out var opaque);
            Assert.That(original, Is.EqualTo(UnityEngine.Vector2.one));
            Assert.That(opaque, Is.EqualTo(1));
            DiceGambleScreen.EvaluateSettlementCardExit(.06f, out _, out var compressed, out _, out _);
            Assert.That(compressed.x, Is.GreaterThan(1));
            Assert.That(compressed.y, Is.LessThan(1));
            DiceGambleScreen.EvaluateSettlementCardExit(.24f, out var end, out var small, out _, out var gone);
            Assert.That(end.y, Is.LessThan(0));
            Assert.That(small.x, Is.LessThan(.9f));
            Assert.That(gone, Is.EqualTo(0).Within(.001f));
        }
        [TestCase(false)]
        [TestCase(true)]
        public void AcceptedReceipt_PrecedesEarlyEventAndActualPayout_AndScopeIsRestored(bool presentationThrows)
        {
            var owner = new GameObject("ReceiptFixture"); owner.SetActive(false);
            System.Action<YahtzeeRank, BigInteger, BigInteger, bool> onEarly = null;
            System.Action<GambleResolutionRequest> handler = null;
            try
            {
                var economy = owner.AddComponent<EconomySystem>(); economy.ResetRun();
                var gamble = owner.AddComponent<YahtzeeGambleSystem>(); gamble.ResetRun();
                var loop = owner.AddComponent<GameLoopManager>();
                typeof(GameLoopManager).GetField("economy", InstancePrivate).SetValue(loop, economy);
                typeof(GameLoopManager).GetField("gamble", InstancePrivate).SetValue(loop, gamble);
                typeof(GameLoopManager).GetField("<State>k__BackingField", InstancePrivate).SetValue(loop, GameState.PrepPhase);
                Assert.That(gamble.TryOpenGambleEntry(), Is.True);
                Assert.That(economy.TrySpendGold(100), Is.True);
                gamble.BeginManualRoll();
                var dice = (int[])typeof(YahtzeeGambleSystem).GetField("dice", InstancePrivate).GetValue(gamble);
                System.Array.Copy(new[] { 4, 1, 4, 2, 4 }, dice, 5);
                var before = economy.Gold;
                var accepted = false; var early = false;
                onEarly = (_, __, ___, ____) =>
                {
                    early = true;
                    Assert.That(accepted, Is.True);
                    Assert.That(economy.Gold, Is.EqualTo(before));
                    Assert.That(GameLoopManager.IsOpenGambleResolutionInProgress, Is.True);
                };
                YahtzeeGambleSystem.OnGambleResolved += onEarly;
                handler = request => typeof(GameLoopManager).GetMethod("HandleOpenGambleResolveRequested", InstancePrivate)
                    .Invoke(loop, new object[] { request });
                GameLoopRequestBus.OpenGambleResolveRequested += handler;
                if (presentationThrows)
                    LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("InvalidOperationException: presentation unavailable"));
                var result = GameLoopRequestBus.RequestOpenGambleResolve(100, () =>
                {
                    accepted = true;
                    Assert.That(economy.Gold, Is.EqualTo(before));
                    if (presentationThrows) throw new System.InvalidOperationException("presentation unavailable");
                });
                Assert.That(early, Is.True);
                Assert.That(result.SettlementId, Is.GreaterThan(0));
                Assert.That(new BigInteger(economy.Gold - before), Is.EqualTo(result.ConfirmedReturnAmount));
                Assert.That(GameLoopManager.IsOpenGambleResolutionInProgress, Is.False);
                var duplicate = GameLoopRequestBus.RequestOpenGambleResolve(100, () => Assert.Fail("duplicate accepted"));
                Assert.That(duplicate, Is.Null);
                Assert.That(new BigInteger(economy.Gold - before), Is.EqualTo(result.ConfirmedReturnAmount));
            }
            finally
            {
                if (onEarly != null) YahtzeeGambleSystem.OnGambleResolved -= onEarly;
                if (handler != null) GameLoopRequestBus.OpenGambleResolveRequested -= handler;
                Object.DestroyImmediate(owner);
            }
        }
    }
}
