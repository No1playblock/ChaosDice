using BigInteger = System.Numerics.BigInteger;
using ChaosDice.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;
using static ChaosDice.ChaosDiceUGUIHelpers;
using static ChaosDice.RuntimeUiDomainQueries;

namespace ChaosDice
{
    internal sealed partial class DiceGambleScreen
    {
        private readonly Func<ChaosDiceUiSkin> skinAccessor;
        private readonly Func<GambleSettlementView> settlementViewAccessor;
        private readonly Func<GameLoopManager> managerAccessor;
        private readonly Func<GameObject> runPanelAccessor;
        private readonly Func<Canvas> canvasAccessor;
        private readonly Func<int> overlayPrepRerollsAccessor;
        private readonly Action<int> overlayPrepRerollsSetter;
        private readonly Func<IEnumerator, Coroutine> startCoroutine;
        private readonly Action<Coroutine> stopCoroutine;
        private readonly Action<UiCommand, bool> setButtonInteractable;
        private readonly Func<YahtzeeRank, string> getRankDisplayName;
        private readonly Action<string, Image[]> cacheImageArray;
        private readonly Action<Button> configureDiceActionButtonPressFeedback;

        internal DiceGambleScreen(
            Func<ChaosDiceUiSkin> skinAccessor,
            Func<GameLoopManager> managerAccessor,
            Func<GameObject> runPanelAccessor,
            Func<Canvas> canvasAccessor,
            Func<int> overlayPrepRerollsAccessor,
            Action<int> overlayPrepRerollsSetter,
            Func<IEnumerator, Coroutine> startCoroutine,
            Action<Coroutine> stopCoroutine,
            Action<UiCommand, bool> setButtonInteractable,
            Func<YahtzeeRank, string> getRankDisplayName,
            Action<string, Image[]> cacheImageArray,
            Action<Button> configureDiceActionButtonPressFeedback,
            Func<GambleSettlementView> settlementViewAccessor = null)
        {
            this.skinAccessor = skinAccessor ?? throw new ArgumentNullException(nameof(skinAccessor));
            this.settlementViewAccessor = settlementViewAccessor ?? (() => null);
            this.managerAccessor = managerAccessor ?? throw new ArgumentNullException(nameof(managerAccessor));
            this.runPanelAccessor = runPanelAccessor ?? throw new ArgumentNullException(nameof(runPanelAccessor));
            this.canvasAccessor = canvasAccessor ?? throw new ArgumentNullException(nameof(canvasAccessor));
            this.overlayPrepRerollsAccessor = overlayPrepRerollsAccessor ?? throw new ArgumentNullException(nameof(overlayPrepRerollsAccessor));
            this.overlayPrepRerollsSetter = overlayPrepRerollsSetter ?? throw new ArgumentNullException(nameof(overlayPrepRerollsSetter));
            this.startCoroutine = startCoroutine ?? throw new ArgumentNullException(nameof(startCoroutine));
            this.stopCoroutine = stopCoroutine ?? throw new ArgumentNullException(nameof(stopCoroutine));
            this.setButtonInteractable = setButtonInteractable ?? throw new ArgumentNullException(nameof(setButtonInteractable));
            this.getRankDisplayName = getRankDisplayName ?? throw new ArgumentNullException(nameof(getRankDisplayName));
            this.cacheImageArray = cacheImageArray ?? throw new ArgumentNullException(nameof(cacheImageArray));
            this.configureDiceActionButtonPressFeedback = configureDiceActionButtonPressFeedback ?? throw new ArgumentNullException(nameof(configureDiceActionButtonPressFeedback));
        }

        private ChaosDiceUiSkin skin => skinAccessor();
        private GameLoopManager manager => managerAccessor();
        private GameObject runPanel => runPanelAccessor();
        private Canvas canvas => canvasAccessor();
        private int overlayPrepRerolls
        {
            get => overlayPrepRerollsAccessor();
            set => overlayPrepRerollsSetter(value);
        }

        private Coroutine StartCoroutine(IEnumerator routine) => startCoroutine(routine);
        private void StopCoroutine(Coroutine routine) => stopCoroutine(routine);
        private void SetButtonInteractable(UiCommand command, bool interactable) =>
            setButtonInteractable(command, interactable);
        private string GetRankDisplayName(YahtzeeRank rank) => getRankDisplayName(rank);
        private void CacheImageArray(string prefix, Image[] target) => cacheImageArray(prefix, target);
        private void ConfigureDiceActionButtonPressFeedback(Button button) =>
            configureDiceActionButtonPressFeedback(button);

        internal GameObject DiceOverlayPanel
        {
            get => diceOverlayPanel;
            set => diceOverlayPanel = value;
        }

        internal Image[] GambleDiceImages
        {
            get => gambleDiceImages;
            set => gambleDiceImages = value;
        }

        internal GameObject MockupDiceOverlayPanel
        {
            get => mockupDiceOverlayPanel;
            set => mockupDiceOverlayPanel = value;
        }

        internal TextMeshProUGUI GambleText
        {
            get => gambleText;
            set => gambleText = value;
        }
        // 12 authored spin frames at 48 fps form one 0.25-second loop.
        private const int DICE_SPIN_FPS = 48;
        // UX tuning knob: match the 0.60-second SFX_Dice_Roll clip (GDD F6).
        private const float DICE_ROLL_DURATION = 0.60f;
        private const float DICE_LAND_STAGGER = 0.07f;
        private const float DICE_LAND_JITTER = 0.02f;
        private const float DICE_SPIN_WIDTH = 181f;
        private const float DICE_SPIN_HEIGHT = 183f;

        private GameObject mockupDiceOverlayPanel;
        private BigInteger selectedDiceStake = 320;

        private GameObject diceOverlayPanel;
        private TextMeshProUGUI gambleText;
        private TextMeshProUGUI diceOverlayGoldText;
        private TextMeshProUGUI diceOverlayStakeText;
        private TextMeshProUGUI diceOverlayRankText;
        private TextMeshProUGUI diceOverlayPayoutFormulaText;
        private TextMeshProUGUI diceOverlayPayoutCaption;
        private TextMeshProUGUI diceOverlayPayoutText;
        private TextMeshProUGUI diceOverlayNetText;
        private TMP_InputField diceStakeInput;
        private TextMeshProUGUI diceOverlayRollText;
        private TextMeshProUGUI diceOverlayHintText;
        private Image[] gambleDiceImages = new Image[5];
        private readonly GameObject[] overlayDiceSpinObjects = new GameObject[5];
        private readonly int[] overlayDiceHighlightGroups = new int[5];
        private Slider diceStakeSlider;
        private Image diceStakeSliderFill;
        private BigInteger overlayStake = 10;
        private BigInteger overlayBalanceBeforeStake;
        private Coroutine diceRollPresentationCoroutine;

        private static readonly YahtzeeRank[] OverlayPayoutRankOrder =
        {
            YahtzeeRank.Yahtzee,
            YahtzeeRank.Straight,
            YahtzeeRank.FourOfAKind,
            YahtzeeRank.FullHouse,
            YahtzeeRank.Triple,
            YahtzeeRank.TwoPair,
            YahtzeeRank.OnePair,
            YahtzeeRank.None
        };


        private readonly Image[] overlayDiceImages = new Image[5];
        private readonly Image[] overlayDiceBorders = new Image[5];
        private readonly Image[] overlayPresetImages = new Image[3];
        private readonly Image[] overlayPayoutRows = new Image[8];
        private readonly TextMeshProUGUI[] overlayPayoutTexts = new TextMeshProUGUI[8];
        
        private readonly TextMeshProUGUI[] overlayPayoutEqualsTexts = new TextMeshProUGUI[8];
        private readonly TextMeshProUGUI[] overlayPayoutAmountTexts = new TextMeshProUGUI[8];
        private readonly TextMeshProUGUI[] overlayPayoutNameTexts = new TextMeshProUGUI[8];
        private readonly bool[] overlayHeldDice = new bool[5];
        private readonly GameObject[] overlayHoldLabels = new GameObject[5];
        private readonly GameObject[] overlayPayoutOutlineMarkers = new GameObject[8];
        private readonly Outline[] overlayPayoutOutlines = new Outline[8];
        private Image diceRankMedal;
        private int overlaySelectedPreset;
        private bool overlayRollStarted;

        internal void CacheDiceOverlayReferences()
        {
            diceOverlayPanel = FindChild(canvas.transform, "DiceOverlay");
            gambleText = FindFirstLabel(FindChild(runPanel != null ? runPanel.transform : null, "GambleResult"));
            diceOverlayGoldText = FindFirstLabel(FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, "DiceOverlayGold"));
            var stakeAmountObject = FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, "DiceStakeAmount");
            diceOverlayStakeText = FindFirstLabel(stakeAmountObject);
            diceStakeInput = stakeAmountObject != null ? stakeAmountObject.GetComponent<TMP_InputField>() : null;
            diceOverlayRankText = FindFirstLabel(FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, "DiceRankLabel"));
            diceOverlayPayoutFormulaText = FindFirstLabel(FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, "DicePayoutFormula"));
            diceOverlayPayoutCaption = FindFirstLabel(FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, "DicePayoutLabel"));
            diceOverlayPayoutText = FindFirstLabel(FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, "DicePayoutResult"));
            diceOverlayNetText = FindFirstLabel(FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, "DiceNetResult"));
            diceOverlayRollText = FindFirstLabel(FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, "DICE_ROLL"));
            diceOverlayHintText = FindFirstLabel(FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, "DiceHoldHint"));
            var sliderObject = FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, "DiceStakeSlider");
            diceStakeSlider = sliderObject != null ? sliderObject.GetComponent<Slider>() : null;
            var sliderFillObject = FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, "DiceStakeSliderFill");
            diceStakeSliderFill = sliderFillObject != null ? sliderFillObject.GetComponent<Image>() : null;
            CacheImageArray("DICE_PRESET_", overlayPresetImages);
            for (var i = 0; i < overlayDiceImages.Length; i++)
            {
                var face = FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, $"DICE_FACE_{i}");
                overlayDiceImages[i] = face != null ? face.GetComponent<Image>() : null;
                var border = FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, $"DICE_HOLD_{i}");
                overlayDiceBorders[i] = border != null ? border.GetComponent<Image>() : null;
                var holdLabel = FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, $"DICE_HOLD_LABEL_{i}");
                overlayHoldLabels[i] = holdLabel;

                var spin = FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, $"DICE_SPIN_{i}");

                overlayDiceSpinObjects[i] = spin;
            }

            
            CacheImageArray("DICE_PAYOUT_ROW_", overlayPayoutRows);
            for (var i = 0; i < overlayPayoutTexts.Length; i++)
            {
                var row = FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, $"DICE_PAYOUT_ROW_{i}");
                var name = row != null ? FindChild(row.transform, "Name") : null;
                var value = row != null ? FindChild(row.transform, "Value") : null;
                overlayPayoutNameTexts[i] = name != null ? name.GetComponentInChildren<TextMeshProUGUI>(true) : null;
                overlayPayoutTexts[i] = value != null ? value.GetComponentInChildren<TextMeshProUGUI>(true) : null;
                overlayPayoutEqualsTexts[i] = FindFirstLabel(row != null ? FindChild(row.transform, "Equals") : null);
                overlayPayoutAmountTexts[i] = FindFirstLabel(row != null ? FindChild(row.transform, "Amount") : null);
            }

            var diceRow = FindChild(runPanel != null ? runPanel.transform : null, "DiceRow");
            if (diceRow != null)
            {
                var images = diceRow.GetComponentsInChildren<Image>(true);
                for (var i = 0; i < gambleDiceImages.Length && i < images.Length; i++)
                {
                    gambleDiceImages[i] = images[i];
                }
            }
        }

        internal void BindDiceOverlayInputs()
        {
            if (diceStakeSlider != null)
            {
                diceStakeSlider.onValueChanged.RemoveAllListeners();
                diceStakeSlider.onValueChanged.AddListener(value => SetDiceStake(10 + GoldMath.RoundProduct(BigInteger.Max(0, (manager != null && manager.Economy != null ? (BigInteger)manager.Economy.Gold : 10) - 10), value), -1));
            }

            if (diceStakeInput != null)
            {
                diceStakeInput.onEndEdit.RemoveAllListeners();
                diceStakeInput.onEndEdit.AddListener(CommitDiceStakeInput);
            }
        }


        internal void ConfirmMockupDiceOverlay()
        {
            if (manager != null)
            {
                ShowGamble(GameLoopRequestBus.RequestGamble(selectedDiceStake));
            }

            SetVisible(mockupDiceOverlayPanel, false);
        }

        internal void SelectDiceStake(BigInteger stake)
        {
            var gold = GetAvailableGold(manager);
            selectedDiceStake = BigInteger.Min(BigInteger.Max(1, stake), BigInteger.Max(1, gold));
            SetFirstLabelText(canvas, "BetAmount", $"\uBCA0\uD305  {selectedDiceStake}");
            SetFirstLabelText(canvas, "Gold", $"\uBCF4\uC720 \uACE8\uB4DC: {gold:N0}");
            SetFirstLabelText(canvas, "Expected", $"\uC608\uC0C1 \uC815\uC0B0: {selectedDiceStake:N0} x 1.0 = {selectedDiceStake:N0} (+/-0)");
        }

        internal void RollDicePreview()
        {
            if (mockupDiceOverlayPanel == null || skin == null)
            {
                return;
            }

            var strip = FindChild(mockupDiceOverlayPanel.transform, "DiceStrip");
            if (strip == null)
            {
                return;
            }

            var images = strip.GetComponentsInChildren<Image>(true);
            for (var i = 0; i < images.Length; i++)
            {
                var face = Random.Range(1, 7);
                images[i].sprite = skin.GetDiceSprite(face, i == 0 || i == 3);
                images[i].color = Color.white;
                images[i].enabled = images[i].sprite != null;
            }
        }







        private void SetAllDiceSpinObjectsActive(bool active)
        {
            for (var slot = 0; slot < overlayDiceSpinObjects.Length; slot++)
            {
                SetDiceSpinObjectActive(slot, active);
            }
        }

        internal void ToggleOverlayDie(int index)
        {
            if (settlementRequestInFlight || IsDiceRollPresentationActive || !overlayRollStarted || index < 0 || index >= overlayHeldDice.Length)
            {
                return;
            }

            overlayHeldDice[index] = !overlayHeldDice[index];
            GameCueBus.Emit(CueKind.DiceHold, Vector2.zero, variant: overlayHeldDice[index] ? 0 : 1);
            RefreshDiceOverlay();
        }

        private void StartDiceRollPresentation()
        {
            CancelDiceRollPresentation();
            var rollingSlots = new int[overlayHeldDice.Length];
            var rollingCount = CollectRollingDiceSlots(overlayHeldDice, rollingSlots);
            if (rollingCount == 0)
            {
                return;
            }

            SetRollingDiceSpinObjectsActive(rollingSlots, rollingCount, true);
            diceRollPresentationCoroutine = StartCoroutine(RunDiceRollPresentation(rollingSlots, rollingCount));
        }

        private bool AreAllOverlayDiceHeld()
        {
            if (!overlayRollStarted)
            {
                return false;
            }

            for (var i = 0; i < overlayHeldDice.Length; i++)
            {
                if (!overlayHeldDice[i])
                {
                    return false;
                }
            }

            return true;
        }

        private void SetDiceSpinObjectActive(int slot, bool active)
        {
            if (slot < 0 || slot >= overlayDiceSpinObjects.Length)
            {
                return;
            }

            var spin = overlayDiceSpinObjects[slot];
            var showSpin = active && spin != null;
            if (spin != null)
            {
                spin.SetActive(showSpin);
            }

            var face = overlayDiceImages[slot];
            if (face != null)
            {
                face.gameObject.SetActive(!showSpin);
            }
        }

        internal void CloseDiceOverlay()
        {
            if (diceOverlayPanel == null)
            {
                return;
            }

            CancelDiceRollPresentation();
            if (overlayRollStarted)
            {
                if (diceOverlayHintText != null)
                {
                    diceOverlayHintText.text = "굴림 후에는 확정해야 합니다";
                }

                return;
            }

            manager?.Gamble?.CancelOpenGambleEntry();
            diceOverlayPanel.SetActive(false);
        }


        internal void ConfirmDiceOverlay()
                {
                    if (settlementRequestInFlight) return;
                    if (!overlayRollStarted && !TryStartDiceRoll()) return;

                    if (manager != null && manager.Gamble != null)
                    {
                        manager.Gamble.SetManualHolds(overlayHeldDice);
                    }

                    if (manager != null && manager.Gamble != null && overlayPrepRerolls <= 0
                        && manager.Gamble.TryReviveManual(manager.CommanderAbility))
                    {
                        overlayPrepRerolls = manager.Gamble.ManualFreeRerollsRemaining;
                        if (diceOverlayHintText != null) diceOverlayHintText.text = "재기! 주사위를 다시 굴릴 수 있습니다";
                        RefreshDiceOverlay();
                        return;
                    }

                    CancelDiceRollPresentation();
                    settlementRequestInFlight = true;
                    var request = ++settlementRequestSequence;
                    var requestManager = manager;
                    var accepted = false;
                    settlementGold.BeginResolve(manager != null ? manager.Economy : null,
                        manager != null && manager.Economy != null ? manager.Economy.Gold : 0);
                    try
                    {
                        var result = GameLoopRequestBus.RequestOpenGambleResolve(overlayStake, () =>
                        {
                            accepted = true;
                            AcceptSettlementRequest(request);
                        });
                        if (requestManager != manager || request != settlementRequestSequence) return;
                        if (result != null && result.SettlementId > 0)
                            DisplayResolvedGambleResult(result, null);
                        else if (accepted) ShowSettlementFailure();
                        else if (diceOverlayHintText != null)
                            diceOverlayHintText.text = "정산을 완료하지 못했습니다";
                    }
                    finally
                    {
                        settlementRequestInFlight = false;
                        settlementGold.EndResolve();
                        RefreshPresentedGold();
                    }
                }

        internal void DisplayResolvedGambleResult(GambleResult result, int[] visibleDiceBeforeSettlement)
        {
            if (result == null || result.SettlementId <= 0)
            {
                if (diceOverlayHintText != null) diceOverlayHintText.text = "정산을 완료하지 못했습니다";
                return;
            }
            PresentConfirmedOverlayResult(result, visibleDiceBeforeSettlement);
        }

        private void RefreshOverlayDiceSprites(int[] diceValues, YahtzeeRank rank)
        {
            var groups = BuildStableDiceHighlightGroups(diceValues, rank);
            for (var i = 0; i < overlayDiceImages.Length; i++)
            {
                if (overlayDiceImages[i] != null)
                {
                    overlayDiceImages[i].sprite = GetOverlayDiceSprite(diceValues[i], groups[i]);
                    overlayDiceImages[i].enabled = overlayDiceImages[i].sprite != null;
                }

                if (overlayDiceBorders[i] != null)
                {
                    if (overlayDiceBorders[i].sprite == null && skin != null)
                    {
                        overlayDiceBorders[i].sprite = skin.DiceBorder;
                    }

                    overlayDiceBorders[i].enabled = overlayRollStarted && overlayHeldDice[i];
                }

                if (overlayHoldLabels[i] != null)
                {
                    overlayHoldLabels[i].SetActive(overlayRollStarted && overlayHeldDice[i]);
                }
            }
        }

        private bool TryStartDiceRoll()
        {
            if (manager == null || manager.Gamble == null || manager.Economy == null)
            {
                return false;
            }

            var balanceBeforeStake = manager.Economy.Gold;
            ReserveSettlementGold(balanceBeforeStake, overlayStake);
            if (manager.Economy.Gold < overlayStake || !GameLoopRequestBus.RequestGambleStakeSpend(overlayStake))
            {
                ReleaseSettlementGold();
                if (diceOverlayHintText != null)
                {
                    diceOverlayHintText.text = "골드가 부족합니다";
                }

                RefreshDiceOverlay();
                return false;
            }

            overlayBalanceBeforeStake = balanceBeforeStake;
            RefreshPresentedGold();
            overlayRollStarted = true;
            for (var i = 0; i < overlayHeldDice.Length; i++)
            {
                overlayHeldDice[i] = false;
                overlayDiceHighlightGroups[i] = 0;
            }

            var request = GameLoopRequestBus.RequestManualGambleStart();
            overlayPrepRerolls = request.FreeRerolls;
            RefreshDiceOverlay();
            StartDiceRollPresentation();
            return true;
        }


        internal void RollDiceOverlay()
        {
            if (settlementRequestInFlight || manager == null || manager.Gamble == null)
            {
                return;
            }

            if (!overlayRollStarted)
            {
                TryStartDiceRoll();
                return;
            }

            if (AreAllOverlayDiceHeld())
            {
                if (diceOverlayHintText != null)
                {
                    diceOverlayHintText.text = "모든 주사위가 고정되어 있습니다";
                }

                RefreshDiceOverlay();
                return;
            }

            if (overlayPrepRerolls <= 0)
            {
                return;
            }

            overlayPrepRerolls--;
            GameLoopRequestBus.RequestManualGambleReroll(overlayHeldDice);
            RefreshDiceOverlay();
            StartDiceRollPresentation();
        }


        internal void OpenDiceOverlay()
        {
            if (diceOverlayPanel == null || manager == null || manager.Economy == null || manager.Gamble == null)
            {
                return;
            }

            if (diceOverlayPanel.activeSelf || !manager.IsPrepActionAvailable)
            {
                return;
            }

            if (!GameLoopRequestBus.RequestOpenGambleEntry())
            {
                return;
            }

            CancelSuccessPresentation();
            CancelDiceRollPresentation();
            overlayRollStarted = false;
            overlayPrepRerolls = 2
                + (manager.CommanderAbility != null ? manager.CommanderAbility.GetPendingFreeRerolls() : 0)
                + (manager.Rules != null ? manager.Rules.PrepRerollBonus : 0);
            overlaySelectedPreset = 0;
            for (var i = 0; i < overlayHeldDice.Length; i++)
            {
                overlayHeldDice[i] = false;
                overlayDiceHighlightGroups[i] = 0;
            }

            SetDiceStake(BigInteger.Min(BigInteger.Max(10, overlayStake), BigInteger.Max(10, manager.Economy.Gold)), 0);
            if (diceOverlayHintText != null)
            {
                diceOverlayHintText.text = "고정할 주사위를 클릭하세요";
            }
            if (diceOverlayPayoutCaption != null)
                diceOverlayPayoutCaption.text = "예상 정산";

            diceOverlayPanel.SetActive(true);
            RefreshDiceOverlay();
        }

        private void RefreshOverlayPayoutTable(YahtzeeRank currentRank)
        {
            var previewDice = overlayRollStarted ? GetOverlayDiceValues() : null;
            var ranks = OverlayPayoutRankOrder;

            if (diceRankMedal != null)
            {
                diceRankMedal.color = RankColor(currentRank);
            }

            for (var i = 0; i < ranks.Length; i++)
            {
                var rank = ranks[i];
                var preview = PreviewOverlaySettlement(rank, previewDice);
                var rowMultiplier = preview.QuotedMultiplier ?? preview.Multiplier;
                var rowPayout = preview.ReturnAmount;
                if (overlayPayoutNameTexts[i] != null)
                {
                    overlayPayoutNameTexts[i].text = GetRankDisplayName(rank);
                    overlayPayoutNameTexts[i].color = rank == YahtzeeRank.None ? ChaosDiceUiPalette.Red : ChaosDiceUiPalette.TextBody;
                }

                if (overlayPayoutTexts[i] != null)
                {
                    overlayPayoutTexts[i].text = FormatPayoutFormula(overlayStake, rowMultiplier);
                    overlayPayoutTexts[i].color = rank == YahtzeeRank.None ? ChaosDiceUiPalette.Red : ChaosDiceUiPalette.TextBody;
                }
                if (overlayPayoutEqualsTexts[i] != null)
                {
                    overlayPayoutEqualsTexts[i].text = "=";
                    overlayPayoutEqualsTexts[i].color = rank == YahtzeeRank.None ? ChaosDiceUiPalette.Red : ChaosDiceUiPalette.TextBody;
                }
                if (overlayPayoutAmountTexts[i] != null)
                {
                    overlayPayoutAmountTexts[i].text = FormatOverlayAmount(rowPayout);
                    overlayPayoutAmountTexts[i].color = rank == YahtzeeRank.None ? ChaosDiceUiPalette.Red : ChaosDiceUiPalette.TextBody;
                }

                var isCurrent = overlayRollStarted && rank == currentRank;
                if (overlayPayoutRows[i] != null)
                {
                    overlayPayoutRows[i].sprite = skin != null ? skin.DiceMultiplierTableRow : overlayPayoutRows[i].sprite;
                    overlayPayoutRows[i].color = Color.white;
                    overlayPayoutRows[i].enabled = isCurrent;
                }

                if (overlayPayoutOutlines[i] != null)
                {
                    overlayPayoutOutlines[i].enabled = true;
                }
            }
        }
        private static string FormatPayoutFormula(BigInteger stake, float multiplier)
        {
            return $"{FormatOverlayAmount(stake)} x {multiplier:0.##}";
        }

        // Display only: never convert wide money to float or change the authoritative preview.
        private static string FormatOverlayAmount(BigInteger value)
        {
            if (BigInteger.Abs(value) < 100000) return value.ToString("N0");
            var digits = BigInteger.Abs(value).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var fraction = digits.Substring(1, 2).TrimEnd('0');
            return (value.Sign < 0 ? "-" : "") + digits[0]
                + (fraction.Length > 0 ? "." + fraction : "") + "e" + (digits.Length - 1);
        }


        private int[] BuildStableDiceHighlightGroups(int[] diceValues, YahtzeeRank rank)
        {
            var groups = new int[5];
            if (rank == YahtzeeRank.None || diceValues == null || diceValues.Length < 5)
            {
                ClearOverlayDiceHighlightGroups();
                return groups;
            }

            if (rank == YahtzeeRank.Straight)
            {
                for (var i = 0; i < groups.Length; i++)
                {
                    groups[i] = 1;
                }

                CopyOverlayDiceHighlightGroups(groups);
                return groups;
            }

            var counts = new int[7];
            for (var i = 0; i < diceValues.Length; i++)
            {
                counts[Mathf.Clamp(diceValues[i], 1, 6)]++;
            }

            var highlightFaces = new int[2];
            for (var face = 1; face <= 6; face++)
            {
                if (IsHighlightedFace(rank, counts[face]))
                {
                    if (highlightFaces[0] == 0)
                    {
                        highlightFaces[0] = face;
                    }
                    else if (highlightFaces[1] == 0)
                    {
                        highlightFaces[1] = face;
                    }
                }
            }

            var preferredGroupByFace = new int[7];
            for (var i = 0; i < overlayHeldDice.Length && i < diceValues.Length && i < overlayDiceHighlightGroups.Length; i++)
            {
                var face = Mathf.Clamp(diceValues[i], 1, 6);
                var previousGroup = overlayDiceHighlightGroups[i];
                if (overlayHeldDice[i] && previousGroup > 0 && preferredGroupByFace[face] == 0)
                {
                    preferredGroupByFace[face] = previousGroup;
                }
            }

            var firstFace = highlightFaces[0];
            var secondFace = highlightFaces[1];
            if (firstFace > 0 && secondFace > 0)
            {
                var firstPreferred = preferredGroupByFace[firstFace];
                var secondPreferred = preferredGroupByFace[secondFace];
                if (firstPreferred == 2 || secondPreferred == 1)
                {
                    var swap = firstFace;
                    firstFace = secondFace;
                    secondFace = swap;
                }
            }

            for (var i = 0; i < diceValues.Length; i++)
            {
                if (diceValues[i] == firstFace)
                {
                    groups[i] = 1;
                }
                else if (diceValues[i] == secondFace)
                {
                    groups[i] = 2;
                }
            }

            CopyOverlayDiceHighlightGroups(groups);
            return groups;
        }

        private void RefreshDiceOverlay()
        {
            if (manager == null || manager.Economy == null)
            {
                return;
            }
            if (diceOverlayGoldText != null)
            {
                diceOverlayGoldText.text = $"보유 골드: {manager.Economy.Gold:N0}";
            }

            if (diceStakeInput != null)
            {
                if (!diceStakeInput.isFocused)
                {
                    diceStakeInput.SetTextWithoutNotify($"{overlayStake:N0}");
                }
            }
            else if (diceOverlayStakeText != null)
            {
                diceOverlayStakeText.text = $"{overlayStake:N0}";
            }

            if (diceStakeSliderFill != null && diceStakeSlider != null)
            {
                var range = Mathf.Max(1f, diceStakeSlider.maxValue - diceStakeSlider.minValue);
                diceStakeSliderFill.fillAmount = Mathf.Clamp01(GoldMath.Ratio(overlayStake - 10, BigInteger.Max(1, (manager != null && manager.Economy != null ? (BigInteger)manager.Economy.Gold : 10) - 10)));
            }

            RefreshDiceStakePresets(overlaySelectedPreset);
            var diceValues = GetOverlayDiceValues();
            var rank = overlayRollStarted ? YahtzeeGambleSystem.EvaluateRank(diceValues) : YahtzeeRank.None;
            RefreshOverlayDiceSprites(diceValues, rank);
            RefreshOverlayPayoutTable(rank);

            var settlementPreview = overlayRollStarted ? PreviewOverlaySettlement(rank, diceValues) : null;
            var multiplier = settlementPreview != null ? settlementPreview.QuotedMultiplier ?? settlementPreview.Multiplier : 0f;
            var payout = settlementPreview != null ? settlementPreview.ReturnAmount + settlementPreview.RuleGoldReward : 0;
            var net = payout - overlayStake;
            if (diceOverlayRankText != null)
            {
                diceOverlayRankText.text = overlayRollStarted
                    ? GetRankDisplayName(rank)
                    : "굴리기 전";
            }

            if (diceOverlayPayoutFormulaText != null)
            {
                diceOverlayPayoutFormulaText.text = overlayRollStarted
                    ? FormatPayoutFormula(overlayStake, multiplier)
                    : FormatOverlayAmount(overlayStake);
            }

            if (diceOverlayPayoutText != null)
            {
                diceOverlayPayoutText.text = overlayRollStarted && settlementPreview != null
                    ? FormatOverlayAmount(payout)
                    : FormatOverlayAmount(overlayStake);
            }

            if (diceOverlayNetText != null)
            {
                diceOverlayNetText.text = overlayRollStarted
                    ? (net.Sign > 0 ? "+" : "") + FormatOverlayAmount(net) : "0";
                diceOverlayNetText.color = overlayRollStarted
                    ? net >= 0 ? new Color(0.22f, 0.62f, 0.18f) : new Color(0.78f, 0.10f, 0.07f)
                    : ChaosDiceUiPalette.TextBody;
            }

            if (diceOverlayRollText != null)
            {
                diceOverlayRollText.text = $"굴리기 ({overlayPrepRerolls})";
            }

            if (diceOverlayHintText != null && string.IsNullOrEmpty(diceOverlayHintText.text))
            {
                diceOverlayHintText.text = "고정할 주사위를 클릭하세요";
            }

            var canRoll = !overlayRollStarted || !AreAllOverlayDiceHeld() && overlayPrepRerolls > 0;
            var canConfirm = overlayRollStarted || manager.Economy.Gold >= overlayStake;
            SetButtonInteractable(UiCommand.DiceRoll, canRoll);
            SetButtonInteractable(UiCommand.DiceConfirm, canConfirm);

            SetButtonInteractable(UiCommand.DiceClose, !overlayRollStarted);
            SetButtonInteractable(UiCommand.StakePreset, !overlayRollStarted);
            SetButtonInteractable(UiCommand.StakeAdjust, !overlayRollStarted);
            if (diceStakeSlider != null)
            {
                diceStakeSlider.interactable = !overlayRollStarted;
            }
            if (diceStakeInput != null)
            {
                diceStakeInput.interactable = !overlayRollStarted;
            }
        }

        /// <summary>씬 베이크본과 런타임 생성본에 동일한 도박 오버레이 비주얼을 멱등 적용한다.</summary>
        internal void RetrofitDiceOverlayVisuals()
        {
            if (diceOverlayPanel == null)
            {
                return;
            }

            var root = diceOverlayPanel.transform;
            SetImageFallback(root, "DiceOverlaySheet", ChaosDiceUiPalette.PanelCream);
            SetImageFallback(root, "BettingTitlePanel", ChaosDiceUiPalette.PanelCream);
            SetImageFallback(root, "DiceStakeAmountPanel", ChaosDiceUiPalette.PanelSunken);
            SetImageFallback(root, "RollTitlePanel", ChaosDiceUiPalette.PanelCream);
            SetImageFallback(root, "MultiplierSection", ChaosDiceUiPalette.PanelCream);
            SetImageFallback(root, "ExpectedPayoutSection", ChaosDiceUiPalette.PanelSunken);
            SetImageColor(root, "SectionDivider", ChaosDiceUiPalette.Ink);
            SetRectHeight(root, "SectionDivider", 4f);

            foreach (var layoutName in new[]
                     {
                         "Header", "BettingSection", "DiceRollSection", "DiceOverlayDiceRow",
                         "RankSummary", "ActionButtons"
                     })
            {
                SetInvisibleGraphic(FindChild(root, layoutName));
            }

            var close = FindChild(root, "DICE_CLOSE");
            if (close != null)
            {
                SetInvisibleGraphic(close);
                EnsureText(close.transform, "Glyph", "x", 0f, 0f, 70f, 70f, 48f,
                    ChaosDiceUiPalette.Ink, TextAlignmentOptions.Center);
                SetButtonTransitionNone(close);
            }

            for (var i = 0; i < overlayPresetImages.Length; i++)
            {
                var preset = FindChild(root, "DICE_PRESET_" + i);
                if (preset == null)
                {
                    continue;
                }

                var image = preset.GetComponent<Image>();
                if (image != null)
                {
                    image.color = ChaosDiceUiPalette.PanelSunken;
                    overlayPresetImages[i] = image;
                }

                SetFirstLabelColor(preset, ChaosDiceUiPalette.TextBody);
                var outline = CombatHud.GetOrAddComponent<Outline>(preset);
                ConfigureOutline(outline, ChaosDiceUiPalette.HighlightSelect, 8f);
                outline.enabled = false;
                SetButtonTransitionNone(preset);
            }

            var rankSummary = FindChild(root, "RankSummary");
            if (rankSummary != null)
            {
                var medalObject = FindChild(rankSummary.transform, "DiceRankMedal");
                if (medalObject == null)
                {
                    medalObject = new GameObject("DiceRankMedal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    medalObject.transform.SetParent(rankSummary.transform, false);
                    Place(medalObject.GetComponent<RectTransform>(), 0f, 52f, 118f, 118f);
                    medalObject.transform.SetAsFirstSibling();
                }

                diceRankMedal = medalObject.GetComponent<Image>();
                if (diceRankMedal != null)
                {
                    if (diceRankMedal.sprite == null && skin != null)
                    {
                        diceRankMedal.sprite = skin.RuleTierIconGold;
                    }

                    diceRankMedal.color = ChaosDiceUiPalette.RankNone;
                    diceRankMedal.preserveAspect = true;
                    diceRankMedal.raycastTarget = false;
                }
            }

            SetTextColor(root, "DiceRankLabel", ChaosDiceUiPalette.TextBody);
            SetTextColor(root, "DiceHoldHint", ChaosDiceUiPalette.TextSecondary);

            for (var i = 0; i < overlayDiceImages.Length; i++)
            {
                var dieButton = FindChild(root, "DICE_" + i);
                var dieButtonImage = dieButton != null ? dieButton.GetComponent<Image>() : null;
                if (dieButtonImage != null)
                {
                    dieButtonImage.color = ChaosDiceUiPalette.DiceFace;
                }

                var faceObject = FindChild(root, "DICE_FACE_" + i);
                var face = faceObject != null ? faceObject.GetComponent<Image>() : null;
                if (face != null)
                {
                    face.color = face.sprite != null ? Color.white : ChaosDiceUiPalette.DiceFace;
                    overlayDiceImages[i] = face;
                }

                var holdObject = FindChild(root, "DICE_HOLD_" + i);
                var hold = holdObject != null ? holdObject.GetComponent<Image>() : null;
                if (hold != null)
                {
                    hold.color = ChaosDiceUiPalette.HighlightSelect;
                    overlayDiceBorders[i] = hold;
                }

                if (dieButton != null)
                {
                    var label = FindChild(dieButton.transform, "DICE_HOLD_LABEL_" + i);
                    if (label == null)
                    {
                        label = AddPixelPanel(dieButton.transform, "DICE_HOLD_LABEL_" + i,
                            0f, -43f, 76f, 34f, ChaosDiceUiPalette.HighlightSelect, null);
                        AddPixelText(label.transform, "Text", "고정", 0f, 0f, 64f, 28f, 18f,
                            ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
                    }

                    overlayHoldLabels[i] = label;
                    label.SetActive(overlayRollStarted && overlayHeldDice[i]);
                }
            }

            var sliderBackground = FindChild(root, "Background");
            SetImageFallback(sliderBackground, ChaosDiceUiPalette.BgWallSlot);
            var sliderFill = FindChild(root, "DiceStakeSliderFill");
            SetImageFallback(sliderFill, ChaosDiceUiPalette.HighlightSelect);
            var sliderHandle = FindChild(root, "Handle");
            SetImageFallback(sliderHandle, ChaosDiceUiPalette.PanelCream);

            for (var i = 0; i < overlayPayoutRows.Length; i++)
            {
                var row = FindChild(root, "DICE_PAYOUT_ROW_" + i);
                if (row == null)
                {
                    continue;
                }

                var rowImage = row.GetComponent<Image>();
                if (rowImage != null)
                {
                    rowImage.color = rowImage.sprite != null ? Color.white : ChaosDiceUiPalette.PanelCream;
                    overlayPayoutRows[i] = rowImage;
                }

                var textColor = i == OverlayPayoutRankOrder.Length - 1
                    ? ChaosDiceUiPalette.Red
                    : ChaosDiceUiPalette.TextBody;
                var legacyTextTransform = row.transform.Find("Text");
                var legacyText = legacyTextTransform != null ? legacyTextTransform.gameObject : null;
                if (legacyText != null)
                {
                    DestroyUiObject(legacyText);
                }

                overlayPayoutNameTexts[i] = EnsureText(
                    row.transform, "Name", GetRankDisplayName(OverlayPayoutRankOrder[i]),
                    -118f, 0f, 170f, 38f, 22f, textColor, TextAlignmentOptions.Left);
                overlayPayoutTexts[i] = EnsureText(
                    row.transform, "Value", string.Empty,
                    2f, 0f, 136f, 38f, 22f, textColor, TextAlignmentOptions.Right);
                overlayPayoutEqualsTexts[i] = EnsureText(
                    row.transform, "Equals", "=", 83f, 0f, 20f, 38f, 22f, textColor, TextAlignmentOptions.Center);
                overlayPayoutAmountTexts[i] = EnsureText(
                    row.transform, "Amount", string.Empty, 143f, 0f, 86f, 38f, 22f, textColor, TextAlignmentOptions.Right);

                var separator = FindChild(row.transform, "RowSeparatorOutline");
                if (separator != null)
                {
                    DestroyUiObject(separator);
                }

                var outline = CombatHud.GetOrAddComponent<Outline>(row);
                outline.effectColor = new Color(0f, 1f, 0.139f, 1f);
                outline.effectDistance = new Vector2(5f, 5f);
                outline.useGraphicAlpha = false;
                outline.enabled = true;
                overlayPayoutOutlines[i] = outline;
                overlayPayoutOutlineMarkers[i] = null;
            }

            var images = diceOverlayPanel.GetComponentsInChildren<Image>(true);
            var dimImage = diceOverlayPanel.GetComponent<Image>();
            for (var i = 0; i < images.Length; i++)
            {
                if (images[i] == dimImage)
                {
                    continue;
                }

                var color = images[i].color;
                color.a = 1f;
                images[i].color = color;
            }

            RefreshDiceStakePresets(overlaySelectedPreset);
        }
        private void RefreshDiceStakePresets(int selected)
        {
            overlaySelectedPreset = selected >= 0 && selected < overlayPresetImages.Length ? selected : -1;
            var normalSprite = skin != null ? skin.ButtonMin : null;
            var selectedSprite = skin != null ? skin.ButtonAllIn : null;
            for (var i = 0; i < overlayPresetImages.Length; i++)
            {
                var image = overlayPresetImages[i];
                if (image == null)
                {
                    continue;
                }

                var isSelected = i == overlaySelectedPreset;
                var targetSprite = isSelected ? selectedSprite : normalSprite;
                if (targetSprite != null)
                {
                    image.sprite = targetSprite;
                }
                image.color = Color.white;
                var outline = image.GetComponent<Outline>();
                if (outline != null)
                {
                    outline.enabled = false;
                }

                SetFirstLabelColor(image.gameObject, ChaosDiceUiPalette.TextBody);
            }
        }

        private void ShowGamble(GambleResult result)
        {
            if (result == null)
            {
                if (gambleText != null)
                {
                    gambleText.text = "Not enough gold or wrong phase.";
                }

                return;
            }

            var visibleDice = result.DiceInSlotOrder ?? result.Dice;
            var dice = string.Join(" ", visibleDice.Select(value => value.ToString()));
            if (gambleText != null)
            {
                gambleText.text = $"{dice}  {result.Pattern}  x{result.Multiplier:0.00}  Return {result.ReturnAmount}  Profit {result.Profit}";
            }

            for (var i = 0; i < gambleDiceImages.Length; i++)
            {
                if (gambleDiceImages[i] == null)
                {
                    continue;
                }

                var sprite = skin != null ? skin.GetDiceSprite(visibleDice[i]) : null;
                gambleDiceImages[i].sprite = sprite;
                gambleDiceImages[i].enabled = sprite != null;
            }
        }

        internal void SelectDiceStakePreset(int preset)
        {
            if (settlementRequestInFlight || manager == null || manager.Economy == null || overlayRollStarted)
            {
                return;
            }

            var gold = BigInteger.Max(0, manager.Economy.Gold);
            BigInteger stake = 10;
            if (preset == 1)
            {
                stake = BigInteger.Max(10, gold / 2);
            }
            else if (preset == 2)
            {
                stake = gold;
            }

            SetDiceStake(stake, preset);
        }

        internal void AdjustDiceStake(int delta)
        {
            SetDiceStake(overlayStake + delta, -1);
        }

        private void SetDiceStake(BigInteger stake, int preset)
        {
            if (settlementRequestInFlight) return;
            if (manager == null || manager.Economy == null || overlayRollStarted)
            {
                return;
            }

            var availableGold = BigInteger.Max(10, manager.Economy.Gold);
            var max = availableGold;
            var previousStake = overlayStake;
            overlayStake = BigInteger.Min(BigInteger.Max(10, stake), max);
            if (overlayStake != previousStake)
            {
                GameCueBus.Emit(CueKind.BetTick, Vector2.zero);
            }
            overlaySelectedPreset = preset >= 0 ? preset : -1;

            if (diceStakeSlider != null)
            {
                diceStakeSlider.wholeNumbers = false;
                diceStakeSlider.minValue = 0;
                diceStakeSlider.maxValue = 1;
                diceStakeSlider.SetValueWithoutNotify(GoldMath.Ratio(overlayStake - 10, BigInteger.Max(1, max - 10)));
            }

            RefreshDiceOverlay();
        }



        private void CommitDiceStakeInput(string value)
                {
            if (settlementRequestInFlight) return;
                    if (diceStakeInput == null)
                    {
                        return;
                    }

                    if (overlayRollStarted || !BigInteger.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var stake))
                    {
                        diceStakeInput.SetTextWithoutNotify(overlayStake.ToString("N0"));
                        return;
                    }

                    SetDiceStake(stake, -1);
                }

        private static int CollectRollingDiceSlots(bool[] heldMask, int[] rollingSlots)
        {
            var count = 0;
            for (var slot = 0; slot < heldMask.Length; slot++)
            {
                if (!heldMask[slot])
                {
                    rollingSlots[count++] = slot;
                }
            }

            return count;
        }

        private IEnumerator RunDiceRollPresentation(int[] rollingSlots, int rollingCount)
        {
            var previousLandTime = 0f;
            for (var i = 0; i < rollingCount; i++)
            {
                var landTime = DICE_ROLL_DURATION
                    + i * DICE_LAND_STAGGER
                    + UnityEngine.Random.Range(-DICE_LAND_JITTER, DICE_LAND_JITTER);
                var interval = landTime - previousLandTime;
                if (interval > 0f)
                {
                    yield return new WaitForSecondsRealtime(interval);
                }
                previousLandTime = landTime;

                var slot = rollingSlots[i];
                SetDiceSpinObjectActive(slot, false);
            }

            diceRollPresentationCoroutine = null;
        }

        internal void CancelDiceRollPresentation()
        {
            if (diceRollPresentationCoroutine != null)
            {
                StopCoroutine(diceRollPresentationCoroutine);
                diceRollPresentationCoroutine = null;
            }

            SetAllDiceSpinObjectsActive(false);
        }

        private void SetRollingDiceSpinObjectsActive(int[] rollingSlots, int rollingCount, bool active)
        {
            for (var i = 0; i < rollingCount; i++)
            {
                SetDiceSpinObjectActive(rollingSlots[i], active);
            }
        }

        private int[] GetOverlayDiceValues()
        {
            var values = new int[5];
            for (var i = 0; i < values.Length; i++)
            {
                var value = overlayRollStarted && manager != null && manager.Gamble != null && manager.Gamble.Dice.Count > i ? manager.Gamble.Dice[i] : i + 1;
                values[i] = Mathf.Clamp(value, 1, 6);
            }

            return values;
        }

        private GambleResult PreviewOverlaySettlement(YahtzeeRank rank, int[] diceValues = null)
        {
            if (manager != null && manager.CommanderAbility != null)
            {
                var balance = overlayRollStarted ? overlayBalanceBeforeStake : manager.Economy != null ? (BigInteger)manager.Economy.Gold : overlayStake;
                return manager.CommanderAbility.PreviewSettlement(overlayStake, rank, manager.Rules, diceValues, balance);
            }

            var multiplier = YahtzeeGambleSystem.CalculateMultiplier(
                overlayStake,
                rank,
                manager != null ? manager.SelectedCommander : null,
                manager != null ? manager.Rules : null);
            return new GambleResult
            {
                Rank = rank,
                Stake = overlayStake,
                Pattern = YahtzeeGambleSystem.GetPatternName(rank),
                Multiplier = multiplier,
                Payout = GoldMath.RoundProduct(overlayStake, multiplier)
            };
        }

        private Sprite GetOverlayDiceSprite(int face, int group)
        {
            if (skin == null)
            {
                return null;
            }

            face = Mathf.Clamp(face, 1, 6);
            var index = face - 1;
            if (group == 1 && skin.DiceYellow != null && skin.DiceYellow.Length > index)
            {
                return skin.DiceYellow[index];
            }

            if (group == 2 && skin.DiceBlue != null && skin.DiceBlue.Length > index)
            {
                return skin.DiceBlue[index];
            }

            return skin.DiceWhite != null && skin.DiceWhite.Length > index ? skin.DiceWhite[index] : null;
        }

        private void CopyOverlayDiceHighlightGroups(int[] groups)
        {
            for (var i = 0; i < overlayDiceHighlightGroups.Length; i++)
            {
                overlayDiceHighlightGroups[i] = groups != null && i < groups.Length ? groups[i] : 0;
            }
        }

        private void ClearOverlayDiceHighlightGroups()
        {
            for (var i = 0; i < overlayDiceHighlightGroups.Length; i++)
            {
                overlayDiceHighlightGroups[i] = 0;
            }
        }

        private static bool IsHighlightedFace(YahtzeeRank rank, int count)
        {
            switch (rank)
            {
                case YahtzeeRank.Yahtzee:
                    return count == 5;
                case YahtzeeRank.FourOfAKind:
                    return count == 4;
                case YahtzeeRank.FullHouse:
                    return count == 3 || count == 2;
                case YahtzeeRank.Triple:
                    return count == 3;
                case YahtzeeRank.TwoPair:
                    return count == 2;
                case YahtzeeRank.OnePair:
                    return count == 2;
                default:
                    return false;
            }
        }







        private bool IsDiceRollPresentationActive => diceRollPresentationCoroutine != null;

    }
}
