using BigInteger = System.Numerics.BigInteger;
using TMPro;
using ChaosDice.UI;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    // Presentation is owned by the persistent runtime UI host, never by DiceOverlay's activation.
    internal sealed partial class DiceGambleScreen
    {
        // Presentation-only capacity. Authored pool and confirmed net determine the actual plan.
        internal const int SettlementCoinPoolCapacity = GambleSettlementView.CoinPoolLimit;
        private const float SettlementCoinFlightDuration = .32f;
        private const float SettlementCardDuration = 2.38f;
        private const float SettlementCardIntroDuration = .32f;
        private const float SettlementCardExitDuration = .24f;
        private readonly Image[] settlementPileCoins = new Image[SettlementCoinPoolCapacity];
        private readonly Image[] settlementFlyingCoins = new Image[SettlementCoinPoolCapacity];
        // 0 waiting, 3 receipt pop/fall, 4 profit pile, 1 flying, 5 loss on floor, 2 finished.
        private readonly byte[] settlementCoinStates = new byte[SettlementCoinPoolCapacity];
        private readonly float[] settlementLossLandedAt = new float[SettlementCoinPoolCapacity];
        private readonly Vector2[] settlementLossLandingSizes = new Vector2[SettlementCoinPoolCapacity];
        private readonly Vector2[] settlementCoinStarts = new Vector2[SettlementCoinPoolCapacity];
        private Vector2 settlementPopOrigin;
        private int settlementPoppedCoins, settlementLandedCoins;
        private float settlementProfitCollectionAt = -1;
        private RectTransform settlementPile;
        private int settlementLaunchedCoins;
        private int settlementArrivedCoins;
        private int settlementActiveCoins;
        private float lastSettlementCoinArrival = -100f;
        private bool lastArrivalWasFinal;

        private int settlementPoolCapacity, settlementPlannedCoins;
        private long settlementCoinSeed;
        private float settlementDuration;
        private float CurrentCoinDuration => settlementLoss
            ? settlementView.LossSpillDuration + settlementView.LossLandingHold + settlementView.LossFadeDuration
            : SettlementCoinFlightDuration;
        private float ProfitCollectionStart => settlementView.ProfitPopStart + ProfitPopSpan(settlementPlannedCoins)
            + settlementView.ProfitFallDuration + settlementView.ProfitLandingPause;
        private float CurrentLaunchTime(int index) => GetSettlementCoinLaunchTime(index, settlementPlannedCoins)
            + (settlementLoss ? 0
                : (settlementProfitCollectionAt < 0 ? ProfitCollectionStart : settlementProfitCollectionAt) - .56f);

        internal static float ProfitPopSpan(int count) => count <= 1 ? 0 : .12f;

        // Two or three compact bursts, independent of global Random and settlement value.
        internal static float ProfitPopDelay(int index, int count)
        {
            if (count <= 1) return 0;
            var groups = Mathf.Min(3, count);
            return (index % groups) * (.12f / (groups - 1));
        }

        internal static void EvaluateProfitPop(float progress, int index, long seed, Vector2 source, Vector2 landing,
            float height, float bounceHeight, out Vector2 position, out float rotation)
        {
            var u = Mathf.Clamp01(progress);
            var h = unchecked((uint)seed ^ ((uint)index + 1) * 747796405u);
            h = unchecked((h ^ (h >> 16)) * 2246822519u);
            var variation = (h & 65535) / 65535f;
            var side = (index & 1) == 0 ? -1f : 1f;
            if (u < .72f)
            {
                var fall = u / .72f;
                position = Vector2.Lerp(source, landing, fall);
                position += new Vector2(side * Mathf.Lerp(10, 32, variation), height * Mathf.Lerp(.8f, 1.1f, variation))
                    * (4 * fall * (1 - fall));
            }
            else
            {
                // Two contacts with rapidly decaying height, ending exactly at the authored slot.
                var b = (u - .72f) / .28f;
                var first = b < .65f;
                var phase = first ? b / .65f : (b - .65f) / .35f;
                position = landing + Vector2.up * Mathf.Sin(phase * Mathf.PI) * bounceHeight
                    * (first ? 1 : .28f) * Mathf.Lerp(.8f, 1.1f, variation);
            }
            rotation = side * 24 * Mathf.Sin(u * Mathf.PI) * (1 - u);
        }

        internal static int CalculateSettlementCoinCount(BigInteger net, int goldPerCoin, int maximum, int capacity)
        {
            var limit = Mathf.Clamp(Mathf.Min(maximum, capacity), 0, SettlementCoinPoolCapacity);
            if (net.IsZero || limit == 0) return 0;
            var unit = new BigInteger(Mathf.Max(1, goldPerCoin));
            var count = (BigInteger.Abs(net) + unit - 1) / unit;
            return (int)BigInteger.Min(limit, count); // Clamp while still BigInteger.
        }

        internal static float GetSettlementCoinLaunchTime(int index, int count)
        {
            if(count <= 1) return .56f;
            var u = Mathf.Clamp01(index / (float)(count-1));
            var span = Mathf.Min(.835f, .16f*(count-1));
            return .56f + span*(.34f*u + .66f*Mathf.Sqrt(u));
        }

        internal static void EvaluateLocalLossSpill(float progress, int index, long seed, float drop, float spread,
            out Vector2 offset, out float rotation, out float alpha)
        {
            var u=Mathf.Clamp01(progress);
            var h=unchecked((uint)seed ^ (uint)(seed>>32) ^ ((uint)index+1)*747796405u);
            h=unchecked((h^(h>>16))*2246822519u); h^=h>>13;
            var variation=(h&65535)/65535f;
            var direction=(index&1)==0 ? -1f : 1f;
            var landingX=direction*Mathf.Lerp(15,Mathf.Clamp(spread,15,45),variation);
            var landingY=-Mathf.Clamp(drop,100,160)*Mathf.Lerp(.88f,1,variation);
            var fall=Mathf.Clamp01(u/.64f);
            offset=new Vector2(Mathf.Lerp(direction*3,landingX,fall), landingY*fall*fall);
            if(u>.64f)
            {
                var bounce=Mathf.Clamp01((u-.64f)/.20f);
                offset.x=landingX+direction*8*Mathf.Clamp01((u-.64f)/.36f);
                offset.y=landingY+Mathf.Sin(bounce*Mathf.PI)*Mathf.Lerp(7,12,variation);
            }
            rotation=direction*Mathf.Lerp(0,38,Mathf.Clamp01((u-.55f)/.45f));
            alpha=1; // Landing remains opaque; its independent hold/fade follows the fall.
        }

        internal static float LossLandingAlpha(float secondsSinceLanding, float hold, float fade) =>
            1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((secondsSinceLanding - hold) / Mathf.Max(.001f, fade)));

        private bool settlementRequestInFlight;
        private long settlementRequestSequence;
        private long latestDisplayedSettlementId;
        private long lastAnimatedSettlementId;
        private GameLoopManager settlementManager;
        private bool settlementSuspended;
        private int successPresentationToken;
        private int showingToken;
        private bool settlementShowing;
        private bool settlementReady;
        private bool settlementError;
        private bool settlementMotion;
        private bool settlementCardMotion;
        private bool settlementClosing;
        private float settlementExitElapsed;
        private bool routeCaptured;
        private bool coinArrived;
        private float settlementElapsed;
        private Vector2Int settlementScreenSize;
        private Rect settlementSafeArea;
        private Vector2 routeStart, routeEnd;
        private GameObject settlementLayer;
        private RectTransform settlementCard;
        private RectTransform settlementArt;
        private CanvasGroup settlementGroup;
        private TMP_Text settlementAmount;
        private TMP_Text settlementNet;
        private Button settlementClose;
        private Image fixedResultCoin;
        private Image flyingResultCoin;
        private RectTransform successHudIcon;
        private Vector3 successHudRestScale;
        private bool hudScaleTemporarilyChanged;

        internal static bool ShouldCelebrateConfirmedResult(GambleResult result, long consumedId) =>
            result != null && result.SettlementId > 0 && result.ConfirmedNetProfit > 0
            && result.SettlementId > consumedId;

        internal static bool DidDiceChange(int[] before, int[] after)
        {
            if (before == null || after == null || before.Length != after.Length) return false;
            for (var i = 0; i < before.Length; i++) if (before[i] != after[i]) return true;
            return false;
        }

        private void AcceptSettlementRequest(long request)
        {
            if (request != settlementRequestSequence) return;
            CancelSettlementVisual(true);
            overlayRollStarted = false;
            // This is NOT CloseDiceOverlay: it must not cancel/refund the accepted entry.
            if (diceOverlayPanel != null) diceOverlayPanel.SetActive(false);
        }

        private void PresentConfirmedOverlayResult(GambleResult result, int[] unusedDice)
        {
            if (result == null || result.SettlementId <= 0) return;
            if (settlementManager != manager)
            {
                CancelSuccessPresentation();
                settlementManager = manager;
                latestDisplayedSettlementId = lastAnimatedSettlementId = 0;
            }
            // Guard before touching any UI, including a closed/reopened modal.
            if (result.SettlementId <= latestDisplayedSettlementId) return;
            CancelSettlementVisual(true);
            latestDisplayedSettlementId = result.SettlementId;
            var celebrate = ShouldCelebrateConfirmedResult(result, lastAnimatedSettlementId);
            lastAnimatedSettlementId = result.SettlementId; // Consume even if suspended or assets are absent.
            if (settlementSuspended || !BindSettlementView()) { ReleaseSettlementGold(); return; }
            CaptureSettlementRestPose();
            if(settlementView.ReceiptFactors!=null)settlementView.ReceiptFactors.Show(result);
            settlementGold.Confirm(manager != null ? manager.Economy : null, result,
                manager != null && manager.Economy != null ? manager.Economy.Gold : 0);
            settlementAmount.text = $"정산액    {result.ConfirmedReturnAmount:N0}";
            settlementNet.text = $"순손익    {FormatSigned(result.ConfirmedNetProfit)}";
            settlementNet.color = SettlementNetColor(result.ConfirmedNetProfit, netRestColor,
                settlementView.ProfitColor, settlementView.LossColor);
            settlementError = false;
            settlementLoss = result.ConfirmedNetProfit < 0;
            settlementPlannedCoins = CalculateSettlementCoinCount(result.ConfirmedNetProfit, settlementView.GoldPerVisualCoin,
                settlementView.MaxVisualCoins, settlementPoolCapacity);
            settlementCoinSeed=result.SettlementId;
            settlementProfitCollectionAt = -1;
            settlementDuration=Mathf.Max(SettlementCardDuration, settlementPlannedCoins==0 ? 0 :
                CurrentLaunchTime(settlementPlannedCoins-1)+CurrentCoinDuration
                + settlementView.HudFeedbackDuration + SettlementCardExitDuration + .08f);
            settlementMotion = settlementPlannedCoins > 0 && (celebrate || settlementLoss) && !SaveManager.LoadReducedMotion();
            if (!settlementMotion) ReleaseSettlementGold();
            settlementCardMotion = settlementMotion;
            settlementShowing = true;
            showingToken = ++successPresentationToken;
            settlementReady = false;
            settlementElapsed = 0;
            settlementCard.gameObject.SetActive(true);
            settlementGroup.alpha = 0; // No visible result until modal AND layout are ready.
            if (settlementClose != null) settlementClose.interactable = false;
            routeCaptured = coinArrived = false;
            settlementLaunchedCoins = settlementArrivedCoins = settlementActiveCoins = 0;
            settlementPoppedCoins = settlementLandedCoins = 0;
            for (var i = 0; i < settlementPoolCapacity; i++)
            {
                settlementCoinStates[i] = 0;
                settlementLossLandedAt[i] = -1;
            }
            BindSettlementHud();
        }

        private void ShowSettlementFailure()
        {
            if (settlementSuspended || !BindSettlementView()) { ReleaseSettlementGold(); return; }
            CancelSuccessPresentation();
            CaptureSettlementRestPose();
            settlementAmount.text = "정산을 완료하지 못했습니다";
            settlementNet.text = "도박 버튼에서 다시 확인해 주세요";
            settlementError = true;
            settlementMotion = false;
            settlementShowing = true;
            showingToken = ++successPresentationToken;
            settlementReady = false;
            settlementElapsed = 0;
            settlementDuration = SettlementCardDuration;
            settlementCard.gameObject.SetActive(true);
            settlementGroup.alpha = 0;
            if (settlementClose != null) settlementClose.interactable = false;
            if (fixedResultCoin != null) fixedResultCoin.enabled = false;
        }

        internal void SuspendSettlementPresentation()
        {
            settlementSuspended = true;
            CancelSuccessPresentation();
        }

        internal void ResumeSettlementPresentation() => settlementSuspended = false;

        internal void UpdateSettlementPresentation(float deltaTime)
        {
            UpdateHudNumberFeedback(deltaTime);
            if (settlementGold.Active)
            {
                if (manager == null || manager.Economy == null || settlementSuspended || SaveManager.LoadReducedMotion()
                    || settlementView == null || !settlementView.IsComplete || !settlementView.isActiveAndEnabled
                    || !IsHudVisible() || manager.State != GameState.PrepPhase && manager.State != GameState.WaveCombat
                    || !settlementShowing && (diceOverlayPanel == null || !diceOverlayPanel.activeInHierarchy))
                    ReleaseSettlementGold();
                RefreshPresentedGold();
            }
            if (!settlementShowing) return;
            if (showingToken != successPresentationToken || settlementSuspended || settlementCard == null
                || settlementView == null || !settlementView.IsComplete
                || settlementLayer == null || !settlementLayer.activeInHierarchy
                || (manager != null && (manager != settlementManager && !settlementError
                    || manager.IsPaused || manager.Rules != null && manager.Rules.IsPanelOpen
                    || manager.State != GameState.PrepPhase && manager.State != GameState.WaveCombat)))
            {
                CancelSuccessPresentation();
                return;
            }
            if (!settlementReady)
            {
                if (diceOverlayPanel != null && diceOverlayPanel.activeInHierarchy) return;
                Canvas.ForceUpdateCanvases(); // Once per result, never per animation frame.
                settlementScreenSize = new Vector2Int(Screen.width, Screen.height);
                settlementSafeArea = Screen.safeArea;
                settlementReady = true;
                settlementGroup.alpha = groupRestAlpha;
                if (fixedResultCoin != null) fixedResultCoin.enabled = !settlementError && fixedResultCoin.sprite != null;
                if (!IsHudVisible() || !settlementLoss && !settlementView.HasProfitCoinReferences(settlementPlannedCoins))
                    StopSettlementMotion();
                for (var i = 0; i < settlementPoolCapacity; i++)
                    if (settlementPileCoins[i] != null) settlementPileCoins[i].enabled = false;
                if (settlementCardMotion) ApplySettlementCardIntro(0);
                return; // t=0 begins after valid layout, independent of result arrival order.
            }
            if (SaveManager.LoadReducedMotion() || Screen.width != settlementScreenSize.x
                || Screen.height != settlementScreenSize.y || Screen.safeArea != settlementSafeArea)
            {
                StopSettlementMotion();
                if (Screen.width != settlementScreenSize.x || Screen.height != settlementScreenSize.y
                    || Screen.safeArea != settlementSafeArea)
                {
                    settlementScreenSize = new Vector2Int(Screen.width, Screen.height);
                    settlementSafeArea = Screen.safeArea;
                }
            }
            if (settlementClosing)
            {
                if (!settlementCardMotion || SaveManager.LoadReducedMotion()) { CancelSuccessPresentation(); return; }
                settlementExitElapsed += Mathf.Max(0, deltaTime);
                ApplySettlementCardExit(settlementExitElapsed);
                if (settlementExitElapsed >= SettlementCardExitDuration) CancelSuccessPresentation();
                return;
            }
            settlementElapsed += Mathf.Max(0, deltaTime);
            var t = settlementElapsed;
            if (settlementClose != null) settlementClose.interactable = t >= 1f;
            if (settlementCardMotion) ApplySettlementCardIntro(t);
            if (settlementMotion && !coinArrived)
            {
                if (t >= (settlementLoss ? CurrentLaunchTime(0) : settlementView.ProfitPopStart))
                {
                    if (!TryGetCoinRoute(out var start, out var end)) StopSettlementMotion();
                    else if (routeCaptured && (Vector2.Distance(start, routeStart) > 1f
                        || Vector2.Distance(end, routeEnd) > 1f)) StopSettlementMotion();
                    else if (!routeCaptured)
                    {
                        routeStart = start; routeEnd = end;
                        routeCaptured = true;
                        var layer = (RectTransform)settlementLayer.transform;
                        if (!settlementLoss && !TryCenterInLayer(fixedResultCoin.rectTransform, layer, out settlementPopOrigin))
                            StopSettlementMotion();
                        if(!settlementLoss)
                        for (var i = 0; i < settlementPlannedCoins; i++)
                            if (!TryCenterInLayer(settlementPileCoins[settlementPlannedCoins - 1 - i].rectTransform,
                                layer, out settlementCoinStarts[i])) { StopSettlementMotion(); break; }
                    }
                    if (settlementMotion) AnimateSettlementCoins(t);
                }
            }
            else if (settlementMotion && coinArrived)
            {
                if (IsHudVisible()) AnimateSettlementHud(t);
                else RestoreSettlementHud();
            }
            if(settlementView.ReceiptFactors!=null && settlementView.ReceiptFactors.KeepReading)
                settlementDuration=Mathf.Max(settlementDuration,t+SettlementCardExitDuration+.05f);
            if (!settlementError && settlementCardMotion && t >= settlementDuration - SettlementCardExitDuration)
            {
                BeginSettlementCardExit();
                return;
            }
            // Errors stay accessible until explicitly closed; no automatic retry/payment.
            if (t >= settlementDuration && !settlementError) CancelSuccessPresentation();
        }

        private GambleSettlementView settlementView;
        private readonly SettlementGoldDisplay settlementGold = new SettlementGoldDisplay();
        private TMP_Text presentedGoldLabel;
        private bool settlementLoss, restPoseCaptured;
        private Vector2 artRestPosition;
        private Vector3 artRestScale;
        private Quaternion artRestRotation;
        private float groupRestAlpha;
        private readonly Vector2[] flyingRestPositions = new Vector2[SettlementCoinPoolCapacity];
        private readonly Vector2[] flyingRestSizes = new Vector2[SettlementCoinPoolCapacity];
        private readonly Color[] flyingRestColors = new Color[SettlementCoinPoolCapacity];
        private readonly Quaternion[] flyingRestRotations = new Quaternion[SettlementCoinPoolCapacity];
        private Color netRestColor, hudNumberRestColor;
        private Vector3 hudNumberRestScale;
        private TMP_Text feedbackGoldLabel;
        private bool hudNumberPoseCaptured, hudNumberFeedbackActive;
        private float hudNumberFeedbackAge, hudNumberStrength, hudNumberStartStrength;
        private BigInteger hudFeedbackLedger;

        private bool BindSettlementView()
        {
            var view = settlementViewAccessor();
            if (view == null || !view.IsComplete) return false;
            if (settlementView != view)
            {
                if (settlementView != null)
                {
                    settlementView.Interrupted -= CancelSuccessPresentation;
                    if (settlementClose != null) settlementClose.onClick.RemoveListener(CloseSettlementResult);
                }
                settlementView = view;
                settlementLayer = view.gameObject;
                settlementCard = view.Card; settlementArt = view.Art; settlementGroup = view.Group;
                settlementAmount = view.Amount; settlementNet = view.Net; settlementClose = view.Close;
                fixedResultCoin = view.SourceCoin; settlementPile = view.Pile;
                settlementPoolCapacity=Mathf.Min(SettlementCoinPoolCapacity,view.FlyingCoins.Length);
                for (var i = 0; i < settlementPoolCapacity; i++)
                {
                    settlementPileCoins[i] = view.PileCoins != null && i<view.PileCoins.Length ? view.PileCoins[i] : null;
                    settlementFlyingCoins[i] = view.FlyingCoins[i];
                }
                flyingResultCoin = settlementFlyingCoins[0];
                if (settlementClose != null) settlementClose.onClick.AddListener(CloseSettlementResult);
                view.Interrupted += CancelSuccessPresentation;
            }
            return true;
        }

        private void CaptureSettlementRestPose()
        {
            artRestPosition = settlementArt.anchoredPosition;
            artRestScale = settlementArt.localScale;
            artRestRotation = settlementArt.localRotation;
            groupRestAlpha = settlementGroup.alpha;
            netRestColor = settlementNet.color;
            feedbackGoldLabel = settlementView.HudGold;
            hudNumberPoseCaptured = feedbackGoldLabel != null;
            hudFeedbackLedger = manager != null && manager.Economy != null ? manager.Economy.Gold : 0;
            if (hudNumberPoseCaptured)
            {
                hudNumberRestColor = feedbackGoldLabel.color;
                hudNumberRestScale = feedbackGoldLabel.rectTransform.localScale;
            }
            for (var i = 0; i < settlementPoolCapacity; i++)
            {
                flyingRestPositions[i] = settlementFlyingCoins[i].rectTransform.anchoredPosition;
                flyingRestSizes[i] = settlementFlyingCoins[i].rectTransform.sizeDelta;
                flyingRestColors[i] = settlementFlyingCoins[i].color;
                flyingRestRotations[i] = settlementFlyingCoins[i].rectTransform.localRotation;
            }
            restPoseCaptured = true;
        }

        private void RestoreSettlementPose()
        {
            if (!restPoseCaptured || settlementArt == null) return;
            settlementArt.anchoredPosition = artRestPosition;
            settlementArt.localScale = artRestScale;
            settlementArt.localRotation = artRestRotation;
            settlementGroup.alpha = groupRestAlpha;
            for (var i = 0; i < settlementPoolCapacity; i++)
            {
                if (settlementFlyingCoins[i] == null) continue;
                settlementFlyingCoins[i].rectTransform.anchoredPosition = flyingRestPositions[i];
                settlementFlyingCoins[i].rectTransform.sizeDelta = flyingRestSizes[i];
                settlementFlyingCoins[i].color = flyingRestColors[i];
                settlementFlyingCoins[i].rectTransform.localRotation = flyingRestRotations[i];
            }
        }

        internal void RefreshGoldDisplay(TMP_Text label)
        {
            if (label != null) presentedGoldLabel = label;
            if (manager == null || manager.Economy == null) return;
            if (hudNumberFeedbackActive && manager.Economy.Gold != hudFeedbackLedger) RestoreHudNumberFeedback();
            var wasActive = settlementGold.Active;
            settlementGold.Observe(manager.Economy, manager.Economy.Gold);
            if (wasActive && !settlementGold.Active) StopSettlementMotion();
            if (presentedGoldLabel != null)
                presentedGoldLabel.text = HudAmountText.Format(settlementGold.Read(manager.Economy, manager.Economy.Gold));
        }

        private void RefreshPresentedGold() => RefreshGoldDisplay(settlementView != null ? settlementView.HudGold : null);

        private void ReleaseSettlementGold() { settlementGold.Clear(); RefreshPresentedGold(); }

        private void ReserveSettlementGold(BigInteger before, BigInteger stake)
        {
            CancelSuccessPresentation();
            if (!BindSettlementView() || settlementSuspended || SaveManager.LoadReducedMotion()) return;
            BindSettlementHud();
            if (!IsHudVisible() || settlementView.HudGold == null || !settlementView.HudGold.gameObject.activeInHierarchy) return;
            if (settlementManager != manager) latestDisplayedSettlementId = lastAnimatedSettlementId = 0;
            settlementManager = manager;
            settlementGold.Reserve(manager.Economy, before, stake);
        }

        private void BindSettlementHud()
        {
            RestoreSettlementHud();
            successHudIcon = settlementView != null ? settlementView.HudIcon : null;
        }

        private bool IsHudVisible()
        {
            if (settlementView == null || settlementView.HudGold == null || !settlementView.HudGold.isActiveAndEnabled) return false;
            // Visibility is independent of the authored pivot. Routes already use TransformPoint(rect.center).
            if (successHudIcon == null || !successHudIcon.gameObject.activeInHierarchy) return false;
            var image = successHudIcon.GetComponent<Image>();
            return image != null && image.enabled && image.sprite != null && image.color.a > 0
                && !image.canvasRenderer.cull && image.canvasRenderer.GetInheritedAlpha() > .01f;
        }

        private bool TryGetCoinRoute(out Vector2 start, out Vector2 end)
        {
            start=end=Vector2.zero;
            if(flyingResultCoin==null || flyingResultCoin.sprite==null || !IsHudVisible() || settlementLayer==null) return false;
            var layer=(RectTransform)settlementLayer.transform;
            if(settlementLoss)
            {
                // A left-pivot HUD pulse moves its rendered center, but is not a layout change.
                if(!TryCenterInLayer(successHudIcon,layer,out start,
                    hudScaleTemporarilyChanged ? (Vector3?)successHudRestScale : null)) return false;
                end=start+new Vector2(0,-settlementView.LossSpillDrop);
                return true; // A loss never depends on the receipt coin/pile or crosses the screen.
            }
            return settlementView.HasProfitCoinReferences(settlementPlannedCoins)
                && TryCenterInLayer(settlementPile,layer,out start)
                && TryCenterInLayer(successHudIcon,layer,out end);
        }

        private static bool TryCenterInLayer(RectTransform target, RectTransform layer, out Vector2 point, Vector3? restScale = null)
        {
            point = Vector2.zero;
            if (target == null || layer == null || !target.gameObject.activeInHierarchy || target.rect.width <= 0) return false;
            var sourceCanvas = target.GetComponentInParent<Canvas>()?.rootCanvas;
            var layerCanvas = layer.GetComponentInParent<Canvas>()?.rootCanvas;
            var sourceCamera = sourceCanvas == null || sourceCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : sourceCanvas.worldCamera;
            var layerCamera = layerCanvas == null || layerCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : layerCanvas.worldCamera;
            var worldCenter = restScale.HasValue && target.parent != null
                ? target.parent.TransformPoint(target.localPosition + target.localRotation
                    * Vector3.Scale((Vector3)target.rect.center, restScale.Value))
                : target.TransformPoint(target.rect.center);
            var screen = RectTransformUtility.WorldToScreenPoint(sourceCamera, worldCenter);
            return screen.x >= 0 && screen.x <= Screen.width && screen.y >= 0 && screen.y <= Screen.height
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, layerCamera, out point);
        }

        private void AnimateSettlementCoins(float t)
        {
            var cueIndex=-1;
            var numberChanged=false;
            settlementActiveCoins=0;
            var duration=CurrentCoinDuration;
            if (!settlementLoss && (settlementLandedCoins < settlementPlannedCoins || t < settlementProfitCollectionAt))
            {
                for (var i = 0; i < settlementPlannedCoins; i++)
                {
                    AnimateProfitLanding(t, i);
                    if (!settlementMotion) return;
                }
                if (settlementLandedCoins == settlementPlannedCoins && settlementProfitCollectionAt < 0)
                {
                    // Pause starts after the last observed landing, including at a low frame rate.
                    settlementProfitCollectionAt = Mathf.Max(ProfitCollectionStart, t + settlementView.ProfitLandingPause);
                    settlementDuration = Mathf.Max(SettlementCardDuration,
                        CurrentLaunchTime(settlementPlannedCoins - 1) + duration + settlementView.HudFeedbackDuration
                        + SettlementCardExitDuration + .08f);
                }
                return;
            }
            for(var i=0;i<settlementPlannedCoins;i++)
            {
                var age=t-CurrentLaunchTime(i);
                if(age<0 || settlementCoinStates[i]==2)continue;
                if(settlementCoinStates[i]==0 || settlementCoinStates[i]==4)
                {
                    if(age>=duration){StopSettlementMotion();return;} // No invisible backlog after a hitch.
                    settlementCoinStates[i]=1;settlementLaunchedCoins++;
                    if(!settlementLoss) settlementPileCoins[settlementPlannedCoins-1-i].enabled=false;
                    else
                    {
                        numberChanged |= AdvanceSettlementGold(settlementLaunchedCoins);
                        lastSettlementCoinArrival=t;lastArrivalWasFinal=settlementLaunchedCoins==settlementPlannedCoins;
                    }
                }
                var image=settlementFlyingCoins[i];
                if(image==null || image.sprite==null){StopSettlementMotion();return;}
                if(settlementLoss && settlementCoinStates[i]==1 && age>=settlementView.LossSpillDuration)
                {
                    settlementCoinStates[i]=5;
                    settlementLossLandedAt[i]=t; // Real observed contact, not a planned time before a slow frame.
                    settlementLossLandingSizes[i]=image.rectTransform.sizeDelta;
                    settlementLandedCoins++;
                    cueIndex=i; // Keep the loss contact cue at landing, not at the end of the fade.
                    settlementDuration=Mathf.Max(settlementDuration,t+settlementView.LossLandingHold
                        +settlementView.LossFadeDuration+SettlementCardExitDuration+.08f);
                }
                var lossOnFloor=settlementLoss && settlementCoinStates[i]==5;
                var landingAge=lossOnFloor ? t-settlementLossLandedAt[i] : 0;
                if(settlementLoss ? lossOnFloor && landingAge>=settlementView.LossLandingHold+settlementView.LossFadeDuration : age>=duration)
                {
                    image.enabled=false;settlementCoinStates[i]=2;settlementArrivedCoins++;
                    if(!settlementLoss)
                    {
                        numberChanged |= AdvanceSettlementGold(settlementArrivedCoins);
                        lastSettlementCoinArrival=t;lastArrivalWasFinal=settlementArrivedCoins==settlementPlannedCoins;
                    }
                    if(!settlementLoss) cueIndex=i;
                    continue; // Existing cue, at most one audible tick per frame.
                }
                settlementActiveCoins++;
                var rect=image.rectTransform;
                var color=flyingRestColors[i];
                var layerScale=Mathf.Max(.001f,settlementLayer.transform.lossyScale.x);
                var hudWidth=successHudIcon.rect.width*successHudIcon.lossyScale.x/layerScale;
                if(settlementLoss)
                {
                    EvaluateLocalLossSpill(lossOnFloor ? 1 : age/settlementView.LossSpillDuration,i,settlementCoinSeed,settlementView.LossSpillDrop,
                        settlementView.LossSpillSpread,out var offset,out var rotation,out var alpha);
                    rect.anchoredPosition=routeStart+offset;
                    rect.sizeDelta=lossOnFloor ? settlementLossLandingSizes[i]
                        : Vector2.one*Mathf.Min(flyingRestSizes[i].x,hudWidth*.75f);
                    rect.localRotation=flyingRestRotations[i]*Quaternion.Euler(0,0,rotation);
                    color.a*=alpha*(lossOnFloor ? LossLandingAlpha(landingAge,
                        settlementView.LossLandingHold,settlementView.LossFadeDuration) : 1);
                }
                else
                {
                    var u=EaseInOutCubic(age/duration);var start=settlementCoinStarts[i];var end=routeEnd;
                    var control=start+(end-start)*.40f+new Vector2(32,28);
                    rect.anchoredPosition=(1-u)*(1-u)*start+2*(1-u)*u*control+u*u*end;
                    var width=flyingRestSizes[i].x*settlementCard.lossyScale.x/layerScale;
                    rect.sizeDelta=Vector2.one*Mathf.Lerp(width,Mathf.Min(width*.72f,hudWidth*.90f),EaseOutQuad(age/duration));
                    color.a*=1-EaseOutQuad((age-duration+.025f)/.025f);
                }
                image.color=color;image.enabled=true;
            }
            coinArrived=settlementArrivedCoins==settlementPlannedCoins;
            if(numberChanged)TriggerHudNumberFeedback();
            AnimateSettlementHud(t);
            if(cueIndex>=0)GameCueBus.Emit(CueKind.PayoutTick,Vector2.zero,magnitude:lastArrivalWasFinal?1f:.65f,variant:cueIndex);
        }

        private void AnimateProfitLanding(float t, int index)
        {
            var age = t - settlementView.ProfitPopStart - ProfitPopDelay(index, settlementPlannedCoins);
            if (age < 0 || settlementCoinStates[index] == 4) return;
            var image = settlementFlyingCoins[index];
            var pile = settlementPileCoins[settlementPlannedCoins - 1 - index];
            if (image == null || image.sprite == null || pile == null) { StopSettlementMotion(); return; }
            if (settlementCoinStates[index] == 0)
            {
                if (age >= settlementView.ProfitFallDuration) { StopSettlementMotion(); return; }
                settlementCoinStates[index] = 3;
                settlementPoppedCoins++;
            }
            if (age >= settlementView.ProfitFallDuration)
            {
                image.enabled = false;
                pile.enabled = true; // Same coin changes representation, never two copies at once.
                settlementCoinStates[index] = 4;
                settlementLandedCoins++;
                return;
            }
            EvaluateProfitPop(age / settlementView.ProfitFallDuration, index, settlementCoinSeed,
                settlementPopOrigin, settlementCoinStarts[index], settlementView.ProfitPopHeight,
                settlementView.ProfitBounceHeight, out var position, out var rotation);
            var rect = image.rectTransform;
            rect.anchoredPosition = position;
            var layerScale = Mathf.Max(.001f, settlementLayer.transform.lossyScale.x);
            var slot = pile.rectTransform;
            rect.sizeDelta = slot.rect.size * (slot.lossyScale.x / layerScale);
            rect.localRotation = flyingRestRotations[index] * Quaternion.Euler(0, 0, rotation);
            image.color = flyingRestColors[index];
            image.enabled = true;
            settlementActiveCoins++;
        }

        internal static Color SettlementNetColor(BigInteger net, Color neutral, Color profit, Color loss)
        {
            if (net.IsZero) return neutral;
            var color = net.Sign > 0 ? profit : loss;
            color.a *= neutral.a;
            return color;
        }

        private bool AdvanceSettlementGold(int completed)
        {
            if (manager == null || manager.Economy == null) return false;
            var before = settlementGold.Read(manager.Economy, manager.Economy.Gold);
            settlementGold.Advance(completed, settlementPlannedCoins);
            RefreshPresentedGold();
            return before != settlementGold.Read(manager.Economy, manager.Economy.Gold);
        }

        private void TriggerHudNumberFeedback()
        {
            if (!hudNumberPoseCaptured || SaveManager.LoadReducedMotion() || !IsHudVisible()) return;
            // Retrigger from the current envelope, never from a multiplied transform or repeated neutral tint.
            hudNumberStartStrength = Mathf.Max(.25f, hudNumberStrength);
            hudNumberFeedbackAge = 0;
            hudNumberFeedbackActive = true;
            ApplyHudNumberFeedback(hudNumberStartStrength);
        }

        private void UpdateHudNumberFeedback(float deltaTime)
        {
            if (!hudNumberFeedbackActive) return;
            if (!settlementShowing || settlementView == null || !IsHudVisible() || SaveManager.LoadReducedMotion()
                || manager == null || manager.Economy == null || manager.Economy.Gold != hudFeedbackLedger)
            { RestoreHudNumberFeedback(); return; }
            var duration = Mathf.Clamp(settlementView.HudFeedbackDuration, .08f, .3f);
            hudNumberFeedbackAge += Mathf.Max(0, deltaTime);
            if (hudNumberFeedbackAge >= duration) { RestoreHudNumberFeedback(); return; }
            var u = hudNumberFeedbackAge / duration;
            var strength = u < .25f ? Mathf.Lerp(hudNumberStartStrength, 1, EaseOutQuad(u / .25f))
                : 1 - EaseOutQuad((u - .25f) / .75f);
            // TMP skips near-equal Color assignments. Snap before the tail enters that tolerance,
            // so restoring the authored color cannot leave a tiny interpolated remainder.
            if (u >= .25f && strength <= .002f) { RestoreHudNumberFeedback(); return; }
            ApplyHudNumberFeedback(strength);
        }

        private void ApplyHudNumberFeedback(float strength)
        {
            if (feedbackGoldLabel == null) return;
            hudNumberStrength = Mathf.Clamp01(strength);
            if (settlementLoss)
            {
                var red = settlementView.LossColor;
                red.a = hudNumberRestColor.a; // A reaction never changes the author's opacity.
                feedbackGoldLabel.color = Color.Lerp(hudNumberRestColor, red, hudNumberStrength);
            }
            else
                feedbackGoldLabel.rectTransform.localScale = hudNumberRestScale
                    * Mathf.Lerp(1, Mathf.Clamp(settlementView.HudProfitBounceScale, 1, 1.15f), hudNumberStrength);
        }

        private void RestoreHudNumberFeedback()
        {
            if (hudNumberPoseCaptured && feedbackGoldLabel != null)
            {
                // TMP's approximate equality can otherwise reject the exact authored value.
                // Both assignments complete synchronously before the Canvas renders.
                if (!feedbackGoldLabel.color.Equals(hudNumberRestColor) && feedbackGoldLabel.color == hudNumberRestColor)
                {
                    var distinct = hudNumberRestColor;
                    distinct.r += .01f;
                    feedbackGoldLabel.color = distinct;
                }
                feedbackGoldLabel.color = hudNumberRestColor;
                feedbackGoldLabel.rectTransform.localScale = hudNumberRestScale;
            }
            hudNumberFeedbackActive = false;
            hudNumberStrength = hudNumberFeedbackAge = 0;
        }

        private void AnimateSettlementHud(float t)
        {
            var age = t - lastSettlementCoinArrival;
            var duration = lastArrivalWasFinal ? .12f : .085f;
            if (age < 0 || age >= duration) { RestoreSettlementHud(); return; }
            if (!hudScaleTemporarilyChanged) successHudRestScale = successHudIcon.localScale;
            var depth = lastArrivalWasFinal ? .065f : .035f;
            var u = age / duration;
            var scale = u < .4f ? Mathf.Lerp(1, 1 - depth, EaseOutQuad(u / .4f))
                : Mathf.Lerp(1 - depth, 1, EaseOutCubic((u - .4f) / .6f));
            successHudIcon.localScale = successHudRestScale * scale;
            hudScaleTemporarilyChanged = true;
        }

        private void CloseSettlementResult()
        {
            if (!settlementShowing || settlementClosing || settlementElapsed < 1) return;
            if (settlementLoss && settlementMotion && !coinArrived)
            {
                // Coins are siblings in the persistent settlement layer, not children of the receipt.
                // Closing the receipt never cancels their floor hold, and never blocks the next input.
                settlementCardMotion=false;
                settlementCard.gameObject.SetActive(false);
                return;
            }
            BeginSettlementCardExit();
        }

        private void BeginSettlementCardExit()
        {
            if (!settlementCardMotion || settlementError || SaveManager.LoadReducedMotion())
            {
                CancelSuccessPresentation();
                return;
            }
            // Stop coins/audio immediately; only the independent card's drawing finishes its exit.
            StopSettlementMotion();
            settlementCardMotion = true;
            settlementClosing = true;
            settlementExitElapsed = 0;
            if (settlementClose != null) settlementClose.interactable = false;
            if (settlementClose != null) settlementClose.gameObject.SetActive(false);
            ApplySettlementCardExit(0);
        }

        internal static void EvaluateSettlementCardIntro(float seconds, out Vector2 offset,
            out Vector2 scale, out float rotation, out float alpha)
        {
            alpha = EaseOutQuad(seconds / .11f);
            if (seconds < .18f)
            {
                var u = EaseOutCubic(seconds / .18f);
                offset = new Vector2(0, Mathf.Lerp(-26, 4, u));
                scale = Vector2.Lerp(new Vector2(.86f, .90f), new Vector2(1.035f, 1.025f), u);
                rotation = Mathf.Lerp(-2, .6f, u);
            }
            else
            {
                var u = EaseOutCubic((seconds - .18f) / (SettlementCardIntroDuration - .18f));
                offset = new Vector2(0, Mathf.Lerp(4, 0, u));
                scale = Vector2.Lerp(new Vector2(1.035f, 1.025f), Vector2.one, u);
                rotation = Mathf.Lerp(.6f, 0, u);
            }
        }

        internal static void EvaluateSettlementCardExit(float seconds, out Vector2 offset,
            out Vector2 scale, out float rotation, out float alpha)
        {
            if (seconds < .06f)
            {
                var u = EaseOutQuad(seconds / .06f);
                offset = new Vector2(0, Mathf.Lerp(0, 3, u));
                scale = Vector2.Lerp(Vector2.one, new Vector2(1.025f, .975f), u);
                rotation = 0;
                alpha = 1;
            }
            else
            {
                var u = Mathf.Clamp01((seconds - .06f) / (SettlementCardExitDuration - .06f));
                var eased = u * u * u;
                offset = new Vector2(0, Mathf.Lerp(3, -22, eased));
                scale = Vector2.Lerp(new Vector2(1.025f, .975f), new Vector2(.88f, .84f), eased);
                rotation = 1.5f * eased;
                alpha = 1 - u * u;
            }
        }

        private void ApplySettlementCardIntro(float seconds)
        {
            EvaluateSettlementCardIntro(seconds, out var offset, out var scale, out var rotation, out var alpha);
            ApplySettlementCardPose(offset, scale, rotation, alpha);
            if (settlementClose != null) settlementClose.gameObject.SetActive(seconds >= SettlementCardIntroDuration);
        }

        private void ApplySettlementCardExit(float seconds)
        {
            EvaluateSettlementCardExit(seconds, out var offset, out var scale, out var rotation, out var alpha);
            ApplySettlementCardPose(offset, scale, rotation, alpha);
        }

        private void ApplySettlementCardPose(Vector2 offset, Vector2 scale, float rotation, float alpha)
        {
            // The hit/layout root never moves. Intro settles before any coin captures its route.
            settlementArt.anchoredPosition = artRestPosition + offset;
            settlementArt.localScale = Vector3.Scale(artRestScale, new Vector3(scale.x, scale.y, 1));
            settlementArt.localRotation = artRestRotation * Quaternion.Euler(0, 0, rotation);
            settlementGroup.alpha = groupRestAlpha * alpha;
        }

        private void RestoreSettlementHud()
        {
            if (hudScaleTemporarilyChanged && successHudIcon != null) successHudIcon.localScale = successHudRestScale;
            hudScaleTemporarilyChanged = false;
        }

        private void StopSettlementMotion()
        {
            RestoreHudNumberFeedback();
            settlementMotion = false;
            settlementCardMotion = false;
            for (var i = 0; i < settlementPoolCapacity; i++)
            {
                if (settlementFlyingCoins[i] != null) settlementFlyingCoins[i].enabled = false;
                if (settlementPileCoins[i] != null) settlementPileCoins[i].enabled = false;
            }
            settlementActiveCoins = 0;
            lastSettlementCoinArrival = -100;
            RestoreSettlementHud();
            RestoreSettlementPose();
            if (settlementClose != null) settlementClose.gameObject.SetActive(true);
            ReleaseSettlementGold();
        }

        internal void CancelSuccessPresentation() => CancelSettlementVisual(false);

        private void CancelSettlementVisual(bool keepGold)
        {
            // Accepted -> Confirmed is synchronous; preserve the approved stake reservation across it.
            successPresentationToken++;
            settlementShowing = settlementReady = settlementClosing = false;
            if (keepGold)
            {
                settlementMotion = settlementCardMotion = false;
                RestoreSettlementPose(); RestoreSettlementHud();
                for (var i = 0; i < settlementPoolCapacity; i++)
                {
                    if (settlementFlyingCoins[i] != null) settlementFlyingCoins[i].enabled = false;
                    if (settlementPileCoins[i] != null) settlementPileCoins[i].enabled = false;
                }
            }
            else StopSettlementMotion();
            RestoreHudNumberFeedback();
            hudNumberPoseCaptured = false;
            if (restPoseCaptured && settlementNet != null) settlementNet.color = netRestColor;
            restPoseCaptured = false;
            if (settlementCard != null) settlementCard.gameObject.SetActive(false);
            if (settlementView!=null && settlementView.ReceiptFactors!=null)settlementView.ReceiptFactors.RestoreLayout();
        }

        private static float EaseOutCubic(float t) => 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3);
        private static float EaseOutQuad(float t) => 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 2);
        private static float EaseInOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t < .5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2;
        }
    }
}
