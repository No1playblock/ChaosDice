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
    internal sealed class DiceGambleScreen
    {
        private readonly Func<ChaosDiceUiSkin> skinAccessor;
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
        private readonly Func<int, string> formatSigned;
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
            Func<int, string> formatSigned,
            Action<Button> configureDiceActionButtonPressFeedback)
        {
            this.skinAccessor = skinAccessor ?? throw new ArgumentNullException(nameof(skinAccessor));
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
            this.formatSigned = formatSigned ?? throw new ArgumentNullException(nameof(formatSigned));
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
        private string FormatSigned(int value) => formatSigned(value);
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
        private int selectedDiceStake = 320;

        private GameObject diceOverlayPanel;
        private TextMeshProUGUI gambleText;
        private TextMeshProUGUI diceOverlayGoldText;
        private TextMeshProUGUI diceOverlayStakeText;
        private TextMeshProUGUI diceOverlayRankText;
        private TextMeshProUGUI diceOverlayPayoutFormulaText;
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
        private int overlayStake = 10;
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
                diceStakeSlider.onValueChanged.AddListener(value => SetDiceStake(Mathf.RoundToInt(value), -1));
            }

            if (diceStakeInput != null)
            {
                diceStakeInput.onEndEdit.RemoveAllListeners();
                diceStakeInput.onEndEdit.AddListener(CommitDiceStakeInput);
            }
        }

        private void OpenMockupDiceOverlay()
        {
            var gold = GetAvailableGold(manager);
            SelectDiceStake(gold >= 320 ? 320 : Mathf.Min(gold, 20));
            RollDicePreview();
            SetVisible(mockupDiceOverlayPanel, true);
        }

        internal void ConfirmMockupDiceOverlay()
        {
            if (manager != null)
            {
                ShowGamble(GameLoopRequestBus.RequestGamble(selectedDiceStake));
            }

            SetVisible(mockupDiceOverlayPanel, false);
        }

        internal void SelectDiceStake(int stake)
        {
            var gold = GetAvailableGold(manager);
            selectedDiceStake = Mathf.Clamp(stake, 1, Mathf.Max(1, gold));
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

        internal GameObject CreateDiceOverlayMockup(Transform parent)
        {
            var overlay = CreateDimOverlay("MockupDiceOverlay", parent);
            var card = CreateCreamCard("DiceCard", overlay.transform, new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.93f));
            AddAnchoredLabel(card.transform, "Title", "야추 타임!", new Vector2(0.16f, 0.90f), new Vector2(0.84f, 0.99f), 54, TextAlignmentOptions.Center, InkText());
            MakeMockupButton(card.transform, "CLOSE", "X", new Vector2(0.86f, 0.90f), new Vector2(0.96f, 0.99f), OrangeButton(), UiCommand.CloseOverlay);
            AddAnchoredLabel(card.transform, "StepBet", "1. 베팅액 선택", new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.88f), 32, TextAlignmentOptions.Center, InkText());
            AddAnchoredLabel(card.transform, "Gold", "보유 골드: 100", new Vector2(0.18f, 0.76f), new Vector2(0.82f, 0.82f), 26, TextAlignmentOptions.Center, InkText());
            MakeMockupButton(card.transform, "MIN", "최소", new Vector2(0.16f, 0.70f), new Vector2(0.38f, 0.76f), CreamButton(), UiCommand.StakeMin);
            MakeMockupButton(card.transform, "HALF", "1/2", new Vector2(0.40f, 0.70f), new Vector2(0.60f, 0.76f), CreamButton(), UiCommand.StakeHalf);
            MakeMockupButton(card.transform, "ALLIN", "올인", new Vector2(0.62f, 0.70f), new Vector2(0.84f, 0.76f), OrangeButton(), UiCommand.StakeAll);
            AddAnchoredLabel(card.transform, "BetAmount", "베팅  320", new Vector2(0.28f, 0.62f), new Vector2(0.72f, 0.69f), 34, TextAlignmentOptions.Center, InkText());
            AddAnchoredLabel(card.transform, "StepDice", "2. 주사위 굴리기 (무료 2회)", new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.62f), 32, TextAlignmentOptions.Center, InkText());
            AddDiceStrip(card.transform);
            AddPayoutTable(card.transform);
            AddAnchoredLabel(card.transform, "Expected", "예상 정산: 320 x 1.0 = 320 (+/-0)", new Vector2(0.10f, 0.14f), new Vector2(0.90f, 0.20f), 27, TextAlignmentOptions.Center, new Color(0.28f, 0.49f, 0.19f));
            MakeMockupButton(card.transform, "ROLL", "굴리기 (2)", new Vector2(0.08f, 0.03f), new Vector2(0.48f, 0.12f), new Color(0.12f, 0.53f, 0.86f, 1f), UiCommand.DiceRollPreview);
            MakeMockupButton(card.transform, "ROLL CONFIRM", "확정", new Vector2(0.52f, 0.03f), new Vector2(0.92f, 0.12f), GreenButton(), UiCommand.DiceConfirmMockup);
            return overlay;
        }

        private void AddDiceStrip(Transform parent)
        {
            var strip = CreatePanel("DiceStrip", parent, new Color(0f, 0f, 0f, 0f));
            Anchor(strip.GetComponent<RectTransform>(), new Vector2(0.08f, 0.47f), new Vector2(0.92f, 0.55f));
            var layout = strip.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            var faces = new[] { 4, 1, 5, 3, 2 };
            for (var i = 0; i < faces.Length; i++)
            {
                var image = AddIcon(strip.transform, $"Dice{faces[i]}", skin != null ? skin.GetDiceSprite(faces[i], i == 0 || i == 3) : null, 88);
                image.color = image.sprite != null ? Color.white : new Color(1f, 0.82f, 0.34f, 1f);
            }
        }

        private void AddPayoutTable(Transform parent)
        {
            var table = CreatePanel("PayoutTable", parent, new Color(1f, 0.95f, 0.84f, 0.78f));
            Anchor(table.GetComponent<RectTransform>(), new Vector2(0.12f, 0.22f), new Vector2(0.88f, 0.45f));
            var layout = table.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 10, 10);
            layout.spacing = 0;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            var rows = new[] { "야추!     x4.0", "스트레이트 x2.2", "포카인드  x1.5", "풀 하우스 x1.1", "트리플    x0.4", "투 페어   x0.2", "원 페어   x0.1", "꽝        x0" };
            foreach (var row in rows)
            {
                AddInkLabel(table.transform, row, 20, TextAlignmentOptions.Center).GetComponent<LayoutElement>().preferredHeight = 35;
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
            if (IsDiceRollPresentationActive || !overlayRollStarted || index < 0 || index >= overlayHeldDice.Length)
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

        private GameObject CreateDiceSpinLayer(Transform parent, GameObject face, GameObject border, int slot)
        {
            if (parent == null)
            {
                return null;
            }

            var sprite = skin != null && skin.DiceSpinFrames != null && skin.DiceSpinFrames.Length > 0
                ? skin.DiceSpinFrames[0]
                : null;
            var image = AddPixelImage(parent, $"DICE_SPIN_{slot}", sprite, 0, 0, DICE_SPIN_WIDTH, DICE_SPIN_HEIGHT, Color.white, true);
            var spin = image.gameObject;
            if (border != null)
            {
                spin.transform.SetSiblingIndex(border.transform.GetSiblingIndex());
            }
            else if (face != null)
            {
                spin.transform.SetSiblingIndex(face.transform.GetSiblingIndex() + 1);
            }

            spin.SetActive(false);
            return spin;
        }

        internal void ConfirmDiceOverlay()
                {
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
                    var result = GameLoopRequestBus.RequestOpenGambleResolve(overlayStake);
                    ShowGamble(result);
                    overlayRollStarted = false;
                    if (diceOverlayPanel != null) diceOverlayPanel.SetActive(false);
                    for (var i = 0; i < overlayDiceHighlightGroups.Length; i++) overlayDiceHighlightGroups[i] = 0;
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

            if (manager.Economy.Gold < overlayStake || !GameLoopRequestBus.RequestGambleStakeSpend(overlayStake))
            {
                if (diceOverlayHintText != null)
                {
                    diceOverlayHintText.text = "골드가 부족합니다";
                }

                RefreshDiceOverlay();
                return false;
            }

            GameCueBus.Emit(CueKind.BetConfirm, Vector2.zero);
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

        private void SyncDiceHoldBordersWithReference()
        {
            if (overlayDiceBorders.Length <= 3 || overlayDiceBorders[3] == null)
            {
                return;
            }

            var referenceImage = overlayDiceBorders[3];
            var referenceRect = referenceImage.GetComponent<RectTransform>();
            for (var i = 0; i < overlayDiceBorders.Length; i++)
            {
                var border = overlayDiceBorders[i];
                if (border == null || border == referenceImage)
                {
                    continue;
                }

                border.sprite = referenceImage.sprite;
                border.type = referenceImage.type;
                border.preserveAspect = referenceImage.preserveAspect;
                var rect = border.GetComponent<RectTransform>();
                if (referenceRect != null && rect != null)
                {
                    rect.anchorMin = referenceRect.anchorMin;
                    rect.anchorMax = referenceRect.anchorMax;
                    rect.pivot = referenceRect.pivot;
                    rect.sizeDelta = referenceRect.sizeDelta;
                    rect.anchoredPosition = referenceRect.anchoredPosition;
                    rect.localScale = referenceRect.localScale;
                    rect.localRotation = referenceRect.localRotation;
                }
            }
        }

        internal void RollDiceOverlay()
        {
            if (manager == null || manager.Gamble == null)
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
            GameCueBus.Emit(CueKind.DiceReroll, Vector2.zero, variant: overlayPrepRerolls <= 0 ? 1 : 0);
            GameLoopRequestBus.RequestManualGambleReroll(overlayHeldDice);
            RefreshDiceOverlay();
            StartDiceRollPresentation();
        }

        private void ConfigureDiceSpinLayer(GameObject spin)
        {
            if (spin == null)
            {
                return;
            }

            var rect = spin.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.sizeDelta = new Vector2(DICE_SPIN_WIDTH, DICE_SPIN_HEIGHT);
            }

            var image = spin.GetComponent<Image>();
            if (image != null)
            {
                image.raycastTarget = false;
                if (image.sprite == null && skin != null && skin.DiceSpinFrames != null && skin.DiceSpinFrames.Length > 0)
                {
                    image.sprite = skin.DiceSpinFrames[0];
                    image.color = Color.white;
                }
            }

            var animator = spin.GetComponent<Animator>();
            if (animator == null)
            {
                animator = spin.AddComponent<Animator>();
            }

            if (animator.runtimeAnimatorController == null && skin != null)
            {
                animator.runtimeAnimatorController = skin.DiceSpinController;
            }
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

            SetDiceStake(Mathf.Min(Mathf.Max(10, overlayStake), Mathf.Max(10, manager.Economy.Gold)), 0);
            if (diceOverlayHintText != null)
            {
                diceOverlayHintText.text = "고정할 주사위를 클릭하세요";
            }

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
                var rowMultiplier = preview.Multiplier;
                var rowPayout = preview.ReturnAmount;
                if (overlayPayoutNameTexts[i] != null)
                {
                    overlayPayoutNameTexts[i].text = GetRankDisplayName(rank);
                    overlayPayoutNameTexts[i].color = rank == YahtzeeRank.None ? ChaosDiceUiPalette.Red : ChaosDiceUiPalette.TextBody;
                }

                if (overlayPayoutTexts[i] != null)
                {
                    overlayPayoutTexts[i].text = $"×{rowMultiplier:0.##}   {rowPayout:N0}";
                    overlayPayoutTexts[i].color = rank == YahtzeeRank.None ? ChaosDiceUiPalette.Red : ChaosDiceUiPalette.TextBody;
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
                diceStakeSliderFill.fillAmount = Mathf.Clamp01((overlayStake - diceStakeSlider.minValue) / range);
            }

            RefreshDiceStakePresets(overlaySelectedPreset);
            var diceValues = GetOverlayDiceValues();
            var rank = overlayRollStarted ? YahtzeeGambleSystem.EvaluateRank(diceValues) : YahtzeeRank.None;
            RefreshOverlayDiceSprites(diceValues, rank);
            RefreshOverlayPayoutTable(rank);

            var settlementPreview = overlayRollStarted ? PreviewOverlaySettlement(rank, diceValues) : null;
            var multiplier = settlementPreview != null ? settlementPreview.Multiplier : 0f;
            var payout = settlementPreview != null ? settlementPreview.ReturnAmount : 0;
            var net = payout - overlayStake;
            if (diceOverlayRankText != null)
            {
                diceOverlayRankText.text = overlayRollStarted
                    ? settlementPreview != null && settlementPreview.Rank != rank
                        ? $"{GetRankDisplayName(rank)} -> {GetRankDisplayName(settlementPreview.Rank)}"
                        : GetRankDisplayName(rank)
                    : "굴리기 전";
            }

            if (diceOverlayPayoutFormulaText != null)
            {
                diceOverlayPayoutFormulaText.text = overlayRollStarted
                    ? $"{overlayStake:N0} x {multiplier:0.##} ="
                    : $"베팅 {overlayStake:N0} =";
            }

            if (diceOverlayPayoutText != null)
            {
                diceOverlayPayoutText.text = overlayRollStarted ? $"{payout:N0}" : $"{overlayStake:N0}";
                diceOverlayPayoutText.color = overlayRollStarted
                    ? net >= 0 ? new Color(0.42f, 1f, 0.58f) : new Color(1f, 0.50f, 0.42f)
                    : new Color(0.22f, 0.55f, 0.16f);
            }

            if (diceOverlayNetText != null)
            {
                diceOverlayNetText.text = overlayRollStarted ? FormatSigned(net) : "0";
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
                EnsureText(close.transform, "Glyph", "×", 0f, 0f, 70f, 70f, 48f,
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
                    88f, 0f, 220f, 38f, 22f, textColor, TextAlignmentOptions.Right);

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

            var dice = string.Join(" ", result.Dice.Select(value => value.ToString()));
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

                var sprite = skin != null ? skin.GetDiceSprite(result.Dice[i]) : null;
                gambleDiceImages[i].sprite = sprite;
                gambleDiceImages[i].enabled = sprite != null;
            }
        }

        internal void SelectDiceStakePreset(int preset)
        {
            if (manager == null || manager.Economy == null || overlayRollStarted)
            {
                return;
            }

            var gold = Mathf.Max(0, manager.Economy.Gold);
            var stake = 10;
            if (preset == 1)
            {
                stake = Mathf.Max(10, gold / 2);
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

        private void SetDiceStake(int stake, int preset)
        {
            if (manager == null || manager.Economy == null || overlayRollStarted)
            {
                return;
            }

            var availableGold = Mathf.Max(10, manager.Economy.Gold);
            var max = availableGold;
            var previousStake = overlayStake;
            overlayStake = Mathf.Clamp(stake, 10, max);
            if (overlayStake != previousStake)
            {
                GameCueBus.Emit(CueKind.BetTick, Vector2.zero);
            }
            overlaySelectedPreset = preset >= 0 ? preset : -1;

            if (diceStakeSlider != null)
            {
                diceStakeSlider.minValue = 10;
                diceStakeSlider.maxValue = max;
                diceStakeSlider.SetValueWithoutNotify(overlayStake);
            }

            RefreshDiceOverlay();
        }

        private TMP_InputField EnsureDiceStakeInput(GameObject host)
                {
                    if (host == null)
                    {
                        return null;
                    }

                    var text = host.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (text == null)
                    {
                        return null;
                    }

                    text.raycastTarget = true;
                    var input = CombatHud.GetOrAddComponent<TMP_InputField>(host);
                    input.textComponent = text;
                    input.textViewport = host.GetComponent<RectTransform>();
                    input.targetGraphic = text;
                    input.contentType = TMP_InputField.ContentType.IntegerNumber;
                    input.characterValidation = TMP_InputField.CharacterValidation.Integer;
                    input.lineType = TMP_InputField.LineType.SingleLine;
                    input.richText = false;
                    input.onFocusSelectAll = true;
                    input.restoreOriginalTextOnEscape = true;
                    input.SetTextWithoutNotify(text.text);
                    return input;
                }

        private void CommitDiceStakeInput(string value)
                {
                    if (diceStakeInput == null)
                    {
                        return;
                    }

                    if (overlayRollStarted || !int.TryParse(value, out var stake))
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
                GameCueBus.Emit(CueKind.DiceLand, Vector2.zero, variant: slot);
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
                return manager.CommanderAbility.PreviewSettlement(overlayStake, rank, manager.Rules, diceValues);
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
                Payout = Mathf.RoundToInt(overlayStake * multiplier)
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

        internal Image CreateDiceImage(Transform parent)
        {
            var go = new GameObject("Dice", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.preserveAspect = true;
            image.enabled = false;
            go.AddComponent<LayoutElement>().preferredWidth = 74;
            go.GetComponent<LayoutElement>().preferredHeight = 74;
            return image;
        }

        internal GameObject CreateDiceOverlayPanel(Transform parent)
        {
            var panel = CreatePanel("DiceOverlay", parent, new Color(0f, 0f, 0f, 0.66f));
            Stretch(panel.GetComponent<RectTransform>());

            var sheet = AddPixelPanel(panel.transform, "DiceOverlaySheet", 0, 35, 920, 1510, ChaosDiceUiPalette.PanelCream, skin != null ? skin.DiceOverlayBase : null);

            var header = AddPixelPanel(sheet.transform, "Header", 0, 630, 820, 150, new Color(0f, 0f, 0f, 0f), null);
            AddPixelText(header.transform, "DiceOverlayTitle", "\uC57C\uCD94 \uD0C0\uC784!", 0, 20, 560, 90, 58, InkText(), TextAlignmentOptions.Center);
            AddPixelText(header.transform, "TitleSparkLeft", string.Empty, -270, 23, 60, 60, 36, Color.white, TextAlignmentOptions.Center);
            AddPixelText(header.transform, "TitleSparkRight", string.Empty, 270, 23, 60, 60, 36, Color.white, TextAlignmentOptions.Center);
            MakePixelButton(header.transform, "DICE_CLOSE", string.Empty, 358, 20, 96, 96, ChaosDiceUiPalette.Ink, 1, skin != null ? skin.ButtonClose : null, UiCommand.DiceClose);

            var bettingSection = AddPixelPanel(sheet.transform, "BettingSection", 0, 360, 800, 390, new Color(0f, 0f, 0f, 0f), null);
            AddPixelPanel(bettingSection.transform, "BettingTitlePanel", 0, 154, 760, 121, ChaosDiceUiPalette.PanelCream, skin != null ? skin.DiceBettingTitlePanel : null);
            AddPixelText(bettingSection.transform, "BettingTitle", "1. \uBCA0\uD305\uC561 \uC120\uD0DD", 0, 156, 600, 70, 36, InkText(), TextAlignmentOptions.Center);
            diceOverlayGoldText = AddPixelText(bettingSection.transform, "DiceOverlayGold", "\uBCF4\uC720 \uACE8\uB4DC: 100", 25, 95, 420, 46, 28, InkText(), TextAlignmentOptions.Center);
            AddPixelImage(bettingSection.transform, "GoldIcon", skin != null ? skin.IconCurrencyChip : null, -148, 95, 42, 43, Color.white, true);
            MakePixelButton(bettingSection.transform, "DICE_PRESET_0", "\uCD5C\uC18C", -250, 24, 180, 72, ChaosDiceUiPalette.PanelSunken, 30, skin != null ? skin.ButtonMin : null, UiCommand.StakePreset, 0);
            MakePixelButton(bettingSection.transform, "DICE_PRESET_1", "1/2", 0, 24, 180, 72, ChaosDiceUiPalette.PanelSunken, 32, skin != null ? skin.ButtonMin : null, UiCommand.StakePreset, 1);
            MakePixelButton(bettingSection.transform, "DICE_PRESET_2", "\uC62C\uC778", 250, 24, 190, 61, ChaosDiceUiPalette.PanelSunken, 30, skin != null ? skin.ButtonMin : null, UiCommand.StakePreset, 2);
            MakePixelButton(bettingSection.transform, "DICE_STAKE_MINUS", string.Empty, -350, -82, 70, 74, CreamButton(), 1, skin != null ? skin.ButtonStakeMinus : null, UiCommand.StakeAdjust, -10);
            MakePixelButton(bettingSection.transform, "DICE_STAKE_PLUS", string.Empty, 350, -82, 70, 74, CreamButton(), 1, skin != null ? skin.ButtonStakePlus : null, UiCommand.StakeAdjust, 10);
            CreateDiceStakeSlider(bettingSection.transform);
            var stakeAmountPanel = AddPixelPanel(bettingSection.transform, "DiceStakeAmountPanel", 0, -172, 290, 78, ChaosDiceUiPalette.PanelSunken, skin != null ? skin.DiceExpectedPayoutPanel : null);
            AddPixelText(stakeAmountPanel.transform, "DiceStakeLabel", "\uBCA0\uD305", -82, 0, 72, 52, 29, InkText(), TextAlignmentOptions.Center);
            AddPixelImage(stakeAmountPanel.transform, "StakeGoldIcon", skin != null ? skin.IconCurrencyChip : null, -22, 0, 44, 46, Color.white, true);
            diceOverlayStakeText = AddPixelText(stakeAmountPanel.transform, "DiceStakeAmount", "10", 58, 0, 112, 56, 34, InkText(), TextAlignmentOptions.Center);
            diceStakeInput = EnsureDiceStakeInput(diceOverlayStakeText.transform.parent.gameObject);

            AddPixelPanel(sheet.transform, "SectionDivider", 0, 105, 760, 4, ChaosDiceUiPalette.Ink, null);

            var rollSection = AddPixelPanel(sheet.transform, "DiceRollSection", 0, -45, 800, 310, new Color(0f, 0f, 0f, 0f), null);
            AddPixelPanel(rollSection.transform, "RollTitlePanel", 0, 130, 760, 74, ChaosDiceUiPalette.PanelCream, skin != null ? skin.DiceBettingTitlePanel : null);
            AddPixelText(rollSection.transform, "DiceRollTitle", "2. \uC8FC\uC0AC\uC704 \uAD74\uB9AC\uAE30 (\uBB34\uB8CC 2\uD68C)", 0, 130, 720, 62, 34, InkText(), TextAlignmentOptions.Center);
            var diceRow = AddPixelPanel(rollSection.transform, "DiceOverlayDiceRow", 0, 32, 760, 132, new Color(0f, 0f, 0f, 0f), null);
            for (var i = 0; i < 5; i++)
            {
                var x = -304 + i * 152;
                var dieButton = AddPixelPanel(diceRow.transform, $"DICE_{i}", x, 0, 128, 128, ChaosDiceUiPalette.DiceFace, null);
                dieButton.AddComponent<Button>().targetGraphic = dieButton.GetComponent<Image>();
                SetUiCommand(dieButton, UiCommand.DiceHold, i);
                var die = AddPixelImage(dieButton.transform, "Face", skin != null && skin.DiceWhite != null && skin.DiceWhite.Length > 0 ? skin.DiceWhite[0] : null, 0, 0, 122, 128, Color.white, true);
                die.name = $"DICE_FACE_{i}";
                var spinSprite = skin != null && skin.DiceSpinFrames != null && skin.DiceSpinFrames.Length > 0
                    ? skin.DiceSpinFrames[0]
                    : null;
                var spin = AddPixelImage(dieButton.transform, $"DICE_SPIN_{i}", spinSprite, 0, 0, DICE_SPIN_WIDTH, DICE_SPIN_HEIGHT, Color.white, true);
                var spinAnimator = spin.gameObject.AddComponent<Animator>();
                spinAnimator.runtimeAnimatorController = skin != null ? skin.DiceSpinController : null;
                spin.gameObject.SetActive(false);
                var border = AddPixelImage(dieButton.transform, $"DICE_HOLD_{i}", skin != null ? skin.DiceBorder : null, 0, 0, 128, 128, ChaosDiceUiPalette.HighlightSelect, true);
                border.color = ChaosDiceUiPalette.HighlightSelect;
                border.enabled = false;
            }

            diceOverlayHintText = AddPixelText(rollSection.transform, "DiceHoldHint", "\uACE0\uC815\uD560 \uC8FC\uC0AC\uC704\uB97C \uD074\uB9AD\uD558\uC138\uC694", 0, -72, 620, 44, 25, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);

            var multiplierSection = AddPixelPanel(sheet.transform, "MultiplierSection", 0, -355, 760, 442, ChaosDiceUiPalette.PanelCream, skin != null ? skin.DiceMultiplierTableOuter : null);
            var rankSummary = AddPixelPanel(multiplierSection.transform, "RankSummary", -230, 0, 260, 330, new Color(0f, 0f, 0f, 0f), null);
            diceOverlayRankText = AddPixelText(rankSummary.transform, "DiceRankLabel", "\uC6D0 \uD398\uC5B4", 0, 52, 240, 96, 52, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelText(rankSummary.transform, "MultiplierGuideLabel", "\uBC30\uC728 \uC77C\uB78C", 0, -52, 230, 50, 26, InkText(), TextAlignmentOptions.Center);
            for (var i = 0; i < OverlayPayoutRankOrder.Length; i++)
            {
                var y = 169 - i * 47;
                var rank = OverlayPayoutRankOrder[i];
                var textColor = rank == YahtzeeRank.None ? ChaosDiceUiPalette.Red : ChaosDiceUiPalette.TextBody;
                var row = AddPixelPanel(multiplierSection.transform, $"DICE_PAYOUT_ROW_{i}", 190, y, 430, 44, ChaosDiceUiPalette.PanelCream, skin != null ? skin.DiceMultiplierTableRow : null);
                row.GetComponent<Image>().enabled = false;
                var outline = row.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 1f, 0.139f, 1f);
                outline.effectDistance = new Vector2(5f, 5f);
                outline.useGraphicAlpha = false;
                outline.enabled = true;
                AddPixelText(row.transform, "Name", GetRankDisplayName(rank), -118, 0, 170, 38, 22, textColor, TextAlignmentOptions.Left);
                AddPixelText(row.transform, "Value", $"×{YahtzeeGambleSystem.GetMultiplier(rank):0.##}", 88, 0, 220, 38, 22, textColor, TextAlignmentOptions.Right);
            }

            var expectedSection = AddPixelPanel(sheet.transform, "ExpectedPayoutSection", 0, -615, 760, 78, ChaosDiceUiPalette.PanelSunken, skin != null ? skin.DiceExpectedPayoutPanel : null);
            AddPixelText(expectedSection.transform, "DicePayoutLabel", "\uC608\uC0C1 \uC815\uC0B0:", -278, 0, 180, 58, 27, InkText(), TextAlignmentOptions.Left);
            diceOverlayPayoutFormulaText = AddPixelText(expectedSection.transform, "DicePayoutFormula", "\uBCA0\uD305 10 =", 5, 0, 340, 58, 27, InkText(), TextAlignmentOptions.Right);
            diceOverlayPayoutText = AddPixelText(expectedSection.transform, "DicePayoutResult", "10", 274, 0, 210, 58, 29, InkText(), TextAlignmentOptions.Left);

            var actions = AddPixelPanel(sheet.transform, "ActionButtons", 0, -720, 760, 132, new Color(0f, 0f, 0f, 0f), null);
            var rollButton = MakePixelButton(actions.transform, "DICE_ROLL", "\uAD74\uB9AC\uAE30 (2)", -205, 0, 340, 132, ChaosDiceUiPalette.BtnBuild, 36, skin != null ? skin.ButtonRoll : null, UiCommand.DiceRoll);
            ConfigureDiceActionButtonPressFeedback(rollButton);
            AddPixelImage(rollButton.transform, "RollIcon", skin != null ? skin.DiceRollIcon : null, -110, 0, 75, 84, Color.white, true);
            var rollText = FindChild(rollButton.transform, "Text");
            if (rollText != null)
            {
                Place(rollText.GetComponent<RectTransform>(), 48, 0, 224, 98);
            }

            var confirmButton = MakePixelButton(actions.transform, "DICE_CONFIRM", "\uD655\uC815", 205, 0, 340, 132, ChaosDiceUiPalette.BtnPositive, 38, skin != null ? skin.ButtonConfirm : null, UiCommand.DiceConfirm);
            ConfigureDiceActionButtonPressFeedback(confirmButton);
            AddPixelImage(confirmButton.transform, "ConfirmIcon", skin != null ? skin.DiceConfirmIcon : null, -95, 0, 82, 84, Color.white, true);
            var confirmText = FindChild(confirmButton.transform, "Text");
            if (confirmText != null)
            {
                Place(confirmText.GetComponent<RectTransform>(), 48, 0, 220, 98);
            }

            panel.SetActive(false);
            return panel;
        }

        private Slider CreateDiceStakeSlider(Transform parent)
        {
            var sliderObject = new GameObject("DiceStakeSlider", typeof(RectTransform), typeof(Slider));
            sliderObject.transform.SetParent(parent, false);
            Place(sliderObject.GetComponent<RectTransform>(), 0, -82, 575, 76);
            var slider = sliderObject.GetComponent<Slider>();
            slider.minValue = 10;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.value = 10;

            var background = AddPixelImage(sliderObject.transform, "Background", skin != null && skin.DiceSliderEmpty != null ? skin.DiceSliderEmpty : skin != null ? skin.ProgressEmpty : null, 0, 0, 575, 34, Color.white, false);
            background.color = background.sprite != null ? Color.white : ChaosDiceUiPalette.BgWallSlot;
            var fill = AddPixelImage(sliderObject.transform, "DiceStakeSliderFill", skin != null && skin.DiceSliderFull != null ? skin.DiceSliderFull : skin != null ? skin.ProgressFull : null, 0, 0, 575, 34, Color.white, false);
            fill.color = fill.sprite != null ? Color.white : ChaosDiceUiPalette.HighlightSelect;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            var handle = AddPixelImage(sliderObject.transform, "Handle", skin != null ? skin.IconCurrencyChip : null, 0, 0, 72, 72, Color.white, true);
            handle.color = handle.sprite != null ? Color.white : ChaosDiceUiPalette.PanelCream;
            slider.targetGraphic = handle;
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            background.raycastTarget = true;
            return slider;
        }

        private bool IsDiceRollPresentationActive => diceRollPresentationCoroutine != null;

    }
}
