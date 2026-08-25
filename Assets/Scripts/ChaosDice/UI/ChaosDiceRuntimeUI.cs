using System;
using System.Collections;
using System.Linq;
using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ChaosDice
{
    [ExecuteAlways]
    public sealed partial class ChaosDiceRuntimeUI : MonoBehaviour
    {
        [Flags]
        private enum UiRefreshArea
        {
            None = 0,
            Hierarchy = 1 << 0,
            Visibility = 1 << 1,
            Commander = 1 << 2,
            LobbyCurrency = 1 << 3,
            Run = 1 << 4,
            Rule = 1 << 5,
            GameOver = 1 << 6,
            Buttons = 1 << 7,
            Profile = 1 << 8,
            Debug = 1 << 10,
            All = Hierarchy | Visibility | Commander | LobbyCurrency | Run | Rule |
                  GameOver | Buttons | Profile | Debug
        }

        private const string CanvasVersionMarkerName = "_GameOverWaveSplit_v1";

        // 12 authored spin frames at 48 fps form one 0.25-second loop.
        private const int DICE_SPIN_FPS = 48;
        // UX tuning knob: match the 0.60-second SFX_Dice_Roll clip (GDD F6).
        private const float DICE_ROLL_DURATION = 0.60f;
        private const float DICE_LAND_STAGGER = 0.07f;
        private const float DICE_LAND_JITTER = 0.02f;
        private const float DICE_SPIN_WIDTH = 181f;
        private const float DICE_SPIN_HEIGHT = 183f;

        [SerializeField] private GameLoopManager manager;
        [SerializeField] private ChaosDiceUiSkin skin;

        private Canvas canvas;
        private GameObject commanderPanel;
        private GameObject runPanel;
        private GameObject entityLayerPanel;
        private GameObject currencyVfxLayerPanel;
        private GameObject placementAreaPanel;
        private Image placementAreaImage;
        private GameObject baseBoundaryPanel;
        private GameObject diceOverlayPanel;
        private GameObject rulePanel;
        private GameObject gameOverPanel;
        private GameObject debugStatePanel;
        private TextMeshProUGUI commanderName;
        private TextMeshProUGUI commanderDetails;
        private TextMeshProUGUI commanderStyleText;
        private TextMeshProUGUI commanderBestRecordText;
        private TextMeshProUGUI lobbySilverBellText;
        private Image commanderFullBodyImage;
        private TextMeshProUGUI commanderFullBodyFallbackText;
        private Image commanderPortraitImage;
        private Image ultimateIconImage;
        private Image ultimateRingBackground;
        private Image ultimateRingFill;
        private Image ultimateReadyGlow;
        private TextMeshProUGUI topText;
        private TextMeshProUGUI nextWaveText;
        private GameObject nextWaveBadge;
        private TextMeshProUGUI hudSpeedLabel;
        private TextMeshProUGUI boardText;
        private TextMeshProUGUI phaseText;
        private TextMeshProUGUI waveText;
        private TextMeshProUGUI goldText;
        private TextMeshProUGUI bellText;
        private TextMeshProUGUI baseText;
        private Image baseHpFill;
        private TextMeshProUGUI towerText;
        private TextMeshProUGUI enemyText;
        private TextMeshProUGUI emptyBoardText;
        private TextMeshProUGUI boardFullText;
        private TextMeshProUGUI actionHintText;
        private TextMeshProUGUI gambleText;
        private TextMeshProUGUI payoutTableText;
        private TextMeshProUGUI diceOverlayGoldText;
        private TextMeshProUGUI diceOverlayStakeText;
        private TextMeshProUGUI diceOverlayRankText;
        private TextMeshProUGUI diceOverlayPayoutFormulaText;
        private TextMeshProUGUI diceOverlayPayoutText;
        private TextMeshProUGUI diceOverlayNetText;
        private TMP_InputField diceStakeInput;
        private TextMeshProUGUI diceOverlayRollText;
        private TextMeshProUGUI diceOverlayHintText;
        private TextMeshProUGUI ruleText;
        private TextMeshProUGUI gameOverText;
        private TextMeshProUGUI gameOverWaveCountText;
        private TextMeshProUGUI debugStateText;
        private readonly Image[] gambleDiceImages = new Image[5];
        private readonly Image[] overlayDiceImages = new Image[5];
        private readonly GameObject[] overlayDiceSpinObjects = new GameObject[5];
        private readonly Image[] overlayDiceBorders = new Image[5];
        private readonly Image[] overlayPresetImages = new Image[3];
        private readonly Image[] overlayPayoutRows = new Image[8];
        private readonly TextMeshProUGUI[] overlayPayoutTexts = new TextMeshProUGUI[8];
        private readonly TextMeshProUGUI[] overlayPayoutNameTexts = new TextMeshProUGUI[8];
        private readonly bool[] overlayHeldDice = new bool[5];
        private readonly int[] overlayDiceHighlightGroups = new int[5];
        private Slider diceStakeSlider;
        private Image diceStakeSliderFill;
        private int selectedCommanderIndex;
        private int overlayStake = 10;
        private int overlaySelectedPreset;
        private int overlayPrepRerolls;
        private bool overlayRollStarted;

        private Coroutine diceRollPresentationCoroutine;
        private bool restoredSavedCommanderSelection;
        private bool balanceUiInitialized;
        private bool loggedMissingManager;
        private bool bootUiInitialized;
        private int pendingCommanderRunIndex = -1;
        private UiRefreshArea pendingRefreshAreas;
        private Vector2Int lastCurrencyAnchorScreenSize = new Vector2Int(-1, -1);

        private void Awake()
        {
            ResolveDependencies();
            if (!Application.isPlaying)
            {
                return;
            }

            settingsGameSpeed = SaveManager.LoadGameSpeed();
            EnsureEventSystem();
            EnsureCanvasBuilt();
        }

        private void OnEnable()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            ResolveDependencies();
            EnsureEventSystem();
            EnsureCanvasBuilt();
            GameLoopManager.OnStateChanged += HandleStateChanged;
            GameLoopManager.OnSnapshotChanged += HandleSnapshotChanged;
            GameLoopManager.OnBootCompleted += HandleBootCompleted;
            BindRuleFeedbackEvents();
            BindScreenVfxEvents();
            if (BalanceDatabaseBootstrap.IsLoaded)
            {
                HandleBalanceLoaded();
            }

            if (manager != null && manager.IsBootReady)
            {
                HandleBootCompleted();
            }
        }

        private void OnDisable()
        {
            loggedMissingManager = false;
            if (!Application.isPlaying)
            {
                return;
            }

            CancelDiceRollPresentation();
            CancelScreenVfx();

            GameLoopManager.OnStateChanged -= HandleStateChanged;
            GameLoopManager.OnSnapshotChanged -= HandleSnapshotChanged;
            GameLoopManager.OnBootCompleted -= HandleBootCompleted;
            UnbindRuleFeedbackEvents();
            UnbindScreenVfxEvents();
            balanceUiInitialized = false;
            bootUiInitialized = false;
            pendingCommanderRunIndex = -1;
            pendingRefreshAreas = UiRefreshArea.None;
        }

        private IEnumerator Start()
        {
            if (!Application.isPlaying)
            {
                yield break;
            }

            ResolveDependencies();
            EnsureCanvasBuilt();
            yield return BalanceDatabaseBootstrap.PreloadAsync();
            if (!BalanceDatabaseBootstrap.IsLoaded)
            {
                Debug.LogError("[ChaosDiceRuntimeUI] Lobby boot blocked because balance CSV preload failed: " + BalanceDatabaseBootstrap.LoadFailure);
                enabled = false;
                yield break;
            }

            ChuruWallet.Settle();
            pendingRefreshAreas |= UiRefreshArea.LobbyCurrency | UiRefreshArea.Buttons;


            HandleBalanceLoaded();
            if (manager != null && manager.IsBootReady)
            {
                HandleBootCompleted();
            }
        }

        private void HandleBalanceLoaded()
        {
            if (balanceUiInitialized || !BalanceDatabaseBootstrap.IsLoaded)
            {
                return;
            }

            balanceUiInitialized = true;

            BindButtonActions();
            RefreshRuntimeVisibility();
            RefreshCommander();
            RefreshLobbySilverBellAmountLabels();
        }

        private void LateUpdate()
                {
                    if (!Application.isPlaying)
                    {
                        return;
                    }

                    RefreshCurrencyHudAnchorsIfNeeded();
                    UpdateUltimateReadyPulse();
                    UpdateDangerVignette();
                    if (manager != null && manager.IsPaused)
                    {
                        CancelScreenVfx();
                    }
                    UpdateNextWaveBadgePulse();
                    UpdateChuruUi();
                    UpdateProfileOverlayInput();
                    UpdateAvatarPickerInput();
                    UpdateTowerUpgradeSellInput();
                    if (pendingRefreshAreas == UiRefreshArea.None)
                    {
                        return;
                    }

                    var areas = pendingRefreshAreas;
                    pendingRefreshAreas = UiRefreshArea.None;
                    RefreshAreas(areas);
                }



        private void HandleBootCompleted()
        {
            ResolveDependencies();
            if (bootUiInitialized || manager == null || !manager.IsBootReady)
            {
                return;
            }

            HandleBalanceLoaded();
            bootUiInitialized = true;
            BindButtonActions();
            Refresh();
            if (pendingCommanderRunIndex >= 0)
            {
                var commanderIndex = pendingCommanderRunIndex;
                pendingCommanderRunIndex = -1;
                GameLoopRequestBus.RequestStartRun(commanderIndex);
            }
        }

        private void HandleStateChanged(GameState state)
        {
            HandleRuleFeedbackStateChanged(state);
        }

        private void HandleSnapshotChanged(GameSnapshotChange changes)
        {
            pendingRefreshAreas |= GetRefreshAreas(changes);
        }

        private void ResolveDependencies()
        {
            skin = skin != null ? skin : GetComponent<ChaosDiceUiSkin>();
        }

        private void EnsureCanvasBuilt()
        {
            if (canvas == null)
            {
                canvas = GetComponentInChildren<Canvas>(true);
            }

            if (canvas == null)
            {
                Debug.LogError(
                    "[ChaosDiceRuntimeUI] 씬에 Canvas가 없다. UI는 SampleScene에 베이크돼 있으며 " +
                    "코드로 재구축하지 않는다. 씬이 손상됐다면 git에서 복원할 것.", this);
                return;
            }

            ConfigureCanvasRenderMode(canvas);
            CacheGeneratedReferences();
            EnsureScreenVfxLayers();
            ApplyEntityLayerOrder();
            BindEntityLayerRuntimeReferences();
            if (Application.isPlaying && manager != null && manager.IsBootReady)
            {
                BindButtonActions();
            }
        }



        private void Build()
        {
            var existingRoot = transform.Find("ChaosDiceCanvas");
            if (existingRoot != null)
            {
                canvas = existingRoot.GetComponent<Canvas>();
                if (canvas == null)
                {
                    Debug.LogError("[ChaosDiceRuntimeUI] Existing ChaosDiceCanvas has no Canvas component. Fix the authored scene instead of repairing it at runtime.", existingRoot);
                    return;
                }

                CacheGeneratedReferences();
                BindEntityLayerRuntimeReferences();
                return;
            }

            canvas = new GameObject("ChaosDiceCanvas").AddComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            ConfigureCanvasInfrastructure(canvas);
            CreateCanvasVersionMarker(canvas.transform);

            var root = CreatePanel("Root", canvas.transform, new Color(0.04f, 0.05f, 0.08f, 0.88f));
            ApplySprite(root.GetComponent<Image>(), skin != null ? skin.MainBackground : null, Color.white);
            Stretch(root.GetComponent<RectTransform>());

            commanderPanel = CreateMainLobbySizedPanel(root.transform);
            runPanel = CreateMainHudSizedPanel(root.transform);
            ApplySprite(runPanel != null ? runPanel.GetComponent<Image>() : null, skin != null ? skin.InGameHudBackground : null, new Color(0f, 0f, 0f, 0f));
            entityLayerPanel = CreateEntityLayerPanel(root.transform);
            EnsureCurrencyVfxLayer();
            EnsureScreenVfxLayers();
            diceOverlayPanel = CreateDiceOverlayPanel(root.transform);
            rulePanel = CreateRuleSizedPanel(root.transform);
            gameOverPanel = CreateGameOverSizedPanel(root.transform);
            BuildMockupScreens(root.transform);
            inGameProfileOverlayPanel = CreateInGameProfileOverlay(root.transform);
            SetVisible(inGameProfileOverlayPanel, false);
            RetrofitIngameVisuals();
            ApplyInGameProfileTypography();
            RetrofitSocialVisuals();
            CreateDebugStateOverlay(root.transform);
            ApplyEntityLayerOrder();
            BindEntityLayerRuntimeReferences();
        }

        private static void ConfigureCanvasInfrastructure(Canvas targetCanvas)
        {
            if (targetCanvas == null)
            {
                return;
            }

            ConfigureCanvasRenderMode(targetCanvas);
            targetCanvas.sortingOrder = 0;

            var scaler = targetCanvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = targetCanvas.gameObject.AddComponent<CanvasScaler>();
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.55f;
            if (targetCanvas.GetComponent<GraphicRaycaster>() == null)
            {
                targetCanvas.gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        private static void ConfigureCanvasRenderMode(Canvas targetCanvas)
        {
            if (targetCanvas == null)
            {
                return;
            }

            var mainCamera = Camera.main;
            if (mainCamera == null)
            {
                targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                targetCanvas.worldCamera = null;
                return;
            }

            targetCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            targetCanvas.worldCamera = mainCamera;
            targetCanvas.planeDistance = 1f;
            targetCanvas.overrideSorting = false;
            targetCanvas.sortingLayerName = "Default";
            targetCanvas.sortingOrder = 0;
        }


        private static void CreateCanvasVersionMarker(Transform parent)
        {
            var marker = new GameObject(CanvasVersionMarkerName);
            marker.transform.SetParent(parent, false);
            marker.SetActive(false);
        }



        private void CacheGeneratedReferences()
        {
            commanderPanel = FindChild(canvas.transform, "MainLobby");
            if (commanderPanel == null)
            {
                commanderPanel = FindChild(canvas.transform, "CommanderSelect");
            }
            runPanel = FindChild(canvas.transform, "MainHUD");
            if (runPanel == null)
            {
                runPanel = FindChild(canvas.transform, "InGameHUD");
            }
            CacheBoardUpgradeUiReferences();
            entityLayerPanel = FindChild(canvas.transform, "EntityLayer");
            currencyVfxLayerPanel = FindChild(canvas.transform, "CurrencyVfxLayer");
            placementAreaPanel = FindChild(canvas.transform, "TowerPlacementArea");
            placementAreaImage = placementAreaPanel != null ? placementAreaPanel.GetComponent<Image>() : null;
            baseBoundaryPanel = FindChild(entityLayerPanel != null ? entityLayerPanel.transform : null, "BaseBoundaryLine");
            diceOverlayPanel = FindChild(canvas.transform, "DiceOverlay");
            rulePanel = FindChild(canvas.transform, "RuleDraft");
            gameOverPanel = FindChild(canvas.transform, "GameOver");
            CacheMockupScreens();
            InvalidateChuruUiReferenceCache();

            inGameProfileOverlayPanel = FindChild(canvas.transform, "InGameProfileOverlay");
            debugStatePanel = FindChild(canvas.transform, "DebugStateOverlay");
            debugStateText = FindFirstLabel(FindChild(debugStatePanel != null ? debugStatePanel.transform : null, "DebugStateText"));
            var commanderRoot = commanderPanel != null ? commanderPanel.transform : null;
            var commanderCard = FindChild(commanderRoot, "CommanderCard");
            commanderName = FindFirstLabel(FindChild(commanderRoot, "CharacterName")) ?? FindFirstLabel(commanderCard);
            var commanderStyleBadge = FindChild(commanderRoot, "CharacterStyleBadge")
                                      ?? FindChild(commanderRoot, "CharacterStyle");
            commanderStyleText = FindFirstLabel(commanderStyleBadge);
            commanderBestRecordText = FindFirstLabel(FindChild(commanderRoot, "CharacterBestRecord"));
            commanderDetails = commanderStyleText ?? FindLabel(commanderCard, 1);
            lobbySilverBellText = FindFirstLabel(FindChild(commanderRoot, "LobbySilverBellAmount"));
            var fullBody = FindChild(commanderRoot, "CharacterFullBody");
            commanderFullBodyImage = fullBody != null ? fullBody.GetComponent<Image>() : null;
            commanderFullBodyFallbackText = FindFirstLabel(FindChild(commanderRoot, "CharacterImageFallback"));
            var runRoot = runPanel != null ? runPanel.transform : null;
            var actionBar = FindChild(runRoot, "Buttons");
            var actionBarRoot = actionBar != null ? actionBar.transform : null;
            var commanderPortrait = FindChild(actionBarRoot, "PortraitImage");
            commanderPortraitImage = commanderPortrait != null ? commanderPortrait.GetComponent<Image>() : null;
            var ultimateButton = FindChild(actionBarRoot, "ULTIMATE");
            var ultimateRoot = ultimateButton != null ? ultimateButton.transform : null;
            var ultimateIcon = FindChild(ultimateRoot, "UltimateIcon");
            ultimateIconImage = ultimateIcon != null ? ultimateIcon.GetComponent<Image>() : null;
            topText = FindFirstLabel(FindChild(runRoot, "HudTopText"));
            nextWaveBadge = FindChild(runRoot, "NextWaveBadge");
            nextWaveText = FindFirstLabel(FindChild(runRoot, "NextWaveChip"));
            var speedButton = FindChild(runRoot, "HUD_SPEED");
            hudSpeedLabel = FindFirstLabel(speedButton);
            boardText = FindFirstLabel(FindChild(runRoot, "BoardStatus"));
            phaseText = FindFirstLabel(FindChild(ultimateRoot, "UltimateChargeText"))
                ?? FindFirstLabel(FindChild(runRoot, "PhaseBadge"));
            var ultimateRingBackgroundObject = FindChild(ultimateRoot, "UltimateRingBackground");
            ultimateRingBackground = ultimateRingBackgroundObject != null ? ultimateRingBackgroundObject.GetComponent<Image>() : null;
            var ultimateRingFillObject = FindChild(ultimateRoot, "UltimateRingFill");
            ultimateRingFill = ultimateRingFillObject != null ? ultimateRingFillObject.GetComponent<Image>() : null;
            var ultimateReadyGlowObject = FindChild(ultimateRoot, "UltimateReadyGlow");
            ultimateReadyGlow = ultimateReadyGlowObject != null ? ultimateReadyGlowObject.GetComponent<Image>() : null;
            waveText = FindFirstLabel(FindChild(runPanel != null ? runPanel.transform : null, "WaveCard"));
            goldText = FindFirstLabel(FindChild(runPanel != null ? runPanel.transform : null, "GoldCard"));
            bellText = FindFirstLabel(FindChild(runPanel != null ? runPanel.transform : null, "BellCard"));
            baseText = FindFirstLabel(FindChild(runPanel != null ? runPanel.transform : null, "BaseCard"));
            var baseFill = FindChild(runPanel != null ? runPanel.transform : null, "BaseHpFill");
            baseHpFill = baseFill != null ? baseFill.GetComponent<Image>() : null;
            towerText = FindFirstLabel(FindChild(runPanel != null ? runPanel.transform : null, "TowerCard"));
            enemyText = FindFirstLabel(FindChild(runPanel != null ? runPanel.transform : null, "EnemyCard"));
            emptyBoardText = FindFirstLabel(FindChild(runPanel != null ? runPanel.transform : null, "EmptyBoardPrompt"));
            boardFullText = FindFirstLabel(FindChild(runPanel != null ? runPanel.transform : null, "BoardFullBanner"));
            actionHintText = FindFirstLabel(FindChild(runPanel != null ? runPanel.transform : null, "ActionHint"));
            gambleText = FindFirstLabel(FindChild(runPanel != null ? runPanel.transform : null, "GambleResult"));
            payoutTableText = FindFirstLabel(FindChild(runPanel != null ? runPanel.transform : null, "PayoutTable"));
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
            ruleText = FindFirstLabel(FindChild(rulePanel != null ? rulePanel.transform : null, "RuleSubtitle")) ?? FindLabel(rulePanel, 1);
            gameOverText = FindFirstLabel(FindChild(gameOverPanel != null ? gameOverPanel.transform : null, "WaveResult"));
            gameOverWaveCountText = FindFirstLabel(FindChild(gameOverPanel != null ? gameOverPanel.transform : null, "WaveCount"));
            if (gameOverText == null)
            {
                gameOverText = FindLabel(gameOverPanel, 1);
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

            RefreshAvatarSurfaces();
        }
        private void CacheBoardUpgradeUiReferences()
        {
            // Authored board UI is the source of truth; cache only, with no creation, deletion, or geometry mutation.
            CacheBoardUpgradeUiOnly();
        }


        private void BindButtonActions()
                {
                    if (canvas == null)
                    {
                        return;
                    }

                    CacheChuruUiReferences();
                    ClearButtonCommandCache();
                    var tags = canvas.GetComponentsInChildren<UiCommandTag>(true);
                    for (var i = 0; i < tags.Length; i++)
                    {
                        var tag = tags[i];
                        var button = tag.GetComponent<Button>();
                        if (button == null)
                        {
                            continue;
                        }

                        button.onClick.RemoveAllListeners();
                        var uiTapCommand = tag.Command;
                        button.onClick.AddListener(() => EmitUiTap(uiTapCommand));
                        BindCommand(button, tag.Command, tag.Param);
                        CacheButtonCommand(tag.Command, button);
                    }

                    BindChuruNapPopoverActions();
                    BindSettingsOverlayActions();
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

        private static void EnsureSelectableHitTarget(Selectable selectable)
        {
            if (selectable == null)
            {
                return;
            }

            var ownGraphic = selectable.GetComponent<Graphic>();
            var hitTarget = selectable.targetGraphic != null ? selectable.targetGraphic : ownGraphic;
            if (hitTarget == null)
            {
                var image = selectable.gameObject.AddComponent<Image>();
                image.color = Color.clear;
                hitTarget = image;
            }

            hitTarget.raycastTarget = true;
            selectable.targetGraphic = hitTarget;
            if (ownGraphic != null)
            {
                ownGraphic.raycastTarget = true;
            }
        }

        private static void EnsureBottomNavHitTarget(UiCommandTag tag, Button button)
        {
            if (tag == null ||
                button == null ||
                button.targetGraphic != null ||
                button.transform.parent == null ||
                button.transform.parent.name != "NavBottomBar")
            {
                return;
            }

            var command = tag.Command;
            if (command != UiCommand.ReturnToLobby &&
                command != UiCommand.ShowCommanderUpgrade &&
                command != UiCommand.ShowLeaderboard)
            {
                return;
            }

            EnsureSelectableHitTarget(button);
        }


        private GameObject CreateMainLobbyPanel(Transform parent)
        {
            var panel = CreatePanel("MainLobby", parent, new Color(0f, 0f, 0f, 0f));
            Stretch(panel.GetComponent<RectTransform>());

            var top = CreatePanel("LobbyTopBar", panel.transform, new Color(0.06f, 0.07f, 0.11f, 0.92f));
            ApplySprite(top.GetComponent<Image>(), skin != null ? skin.TopResourceBar : null, new Color(0.06f, 0.07f, 0.11f, 0.92f));
            Anchor(top.GetComponent<RectTransform>(), new Vector2(0.04f, 0.90f), new Vector2(0.96f, 0.985f));
            var topLayout = top.AddComponent<HorizontalLayoutGroup>();
            topLayout.padding = new RectOffset(22, 22, 10, 10);
            topLayout.spacing = 14;
            topLayout.childAlignment = TextAnchor.MiddleCenter;
            topLayout.childControlHeight = true;
            topLayout.childControlWidth = true;
            topLayout.childForceExpandWidth = false;
            AddIcon(top.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null, 54);
            var currency = AddLabel(top.transform, "\uBC29\uC6B8 120", 24, TextAlignmentOptions.Left);
            currency.name = "CurrencyText";
            currency.enableWordWrapping = false;
            var currencyLayout = currency.GetComponent<LayoutElement>();
            if (currencyLayout != null)
            {
                currencyLayout.minWidth = 560f;
                currencyLayout.preferredWidth = 620f;
                currencyLayout.flexibleWidth = 1f;
            }
            MakeIconButton(top.transform, "CurrencyPlus", skin != null ? skin.ButtonPlus : null, () => { }, new Color(0.95f, 0.66f, 0.22f), 58);

            var title = CreatePanel("LobbyTitle", panel.transform, new Color(0f, 0f, 0f, 0f));
            Anchor(title.GetComponent<RectTransform>(), new Vector2(0.08f, 0.80f), new Vector2(0.92f, 0.89f));
            AddLabel(title.transform, "\uB300\uBC15", 56, TextAlignmentOptions.Center);

            var commanderCard = CreatePanel("CommanderCard", panel.transform, new Color(0.07f, 0.08f, 0.12f, 0.88f));
            ApplySprite(commanderCard.GetComponent<Image>(), skin != null ? skin.PersonalityBadge : null, new Color(0.07f, 0.08f, 0.12f, 0.88f));
            Anchor(commanderCard.GetComponent<RectTransform>(), new Vector2(0.08f, 0.43f), new Vector2(0.92f, 0.78f));
            var cardLayout = commanderCard.AddComponent<VerticalLayoutGroup>();
            cardLayout.padding = new RectOffset(34, 34, 34, 28);
            cardLayout.spacing = 12;
            cardLayout.childControlHeight = true;
            cardLayout.childControlWidth = true;
            commanderName = AddLabel(commanderCard.transform, string.Empty, 40, TextAlignmentOptions.Center);
            commanderDetails = AddLabel(commanderCard.transform, string.Empty, 24, TextAlignmentOptions.Center);
            var commanderControls = CreateRow(commanderCard.transform);
            commanderControls.name = "CommanderControls";
            MakeButton(commanderControls.transform, "<", () => ChangeCommander(-1), new Color(0.18f, 0.22f, 0.30f), UiCommand.CommanderStep, -1);
            MakeButton(commanderControls.transform, ">", () => ChangeCommander(1), new Color(0.18f, 0.22f, 0.30f), UiCommand.CommanderStep, 1);

            var startDock = CreatePanel("StartDock", panel.transform, new Color(0f, 0f, 0f, 0f));
            Anchor(startDock.GetComponent<RectTransform>(), new Vector2(0.10f, 0.28f), new Vector2(0.90f, 0.40f));
            var startButton = MakeButton(startDock.transform, "START RUN", StartSelectedCommanderRun, new Color(0.95f, 0.66f, 0.22f), UiCommand.StartRun);
            Stretch(startButton.GetComponent<RectTransform>());

            var quickActions = CreatePanel("QuickActions", panel.transform, new Color(0f, 0f, 0f, 0f));
            Anchor(quickActions.GetComponent<RectTransform>(), new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.255f));
            var quickLayout = quickActions.AddComponent<GridLayoutGroup>();
            quickLayout.spacing = new Vector2(14, 10);
            quickLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            quickLayout.constraintCount = 2;
            quickLayout.cellSize = new Vector2(440, 76);
            MakeLobbyNavButton(quickActions.transform, "COMMANDERS", skin != null ? skin.IconCommanderUpgrade : null, new Color(0.18f, 0.35f, 0.72f), false, UiCommand.ShowCommanderUpgrade);
            MakeLobbyNavButton(quickActions.transform, "LEADERBOARD", skin != null ? skin.IconRanking : null, new Color(0.28f, 0.20f, 0.46f), false, UiCommand.ShowLeaderboard);

            var bottomNav = CreatePanel("BottomNav", panel.transform, new Color(0.05f, 0.06f, 0.10f, 0.94f));
            ApplySprite(bottomNav.GetComponent<Image>(), skin != null ? skin.BottomNavBar : null, new Color(0.05f, 0.06f, 0.10f, 0.94f));
            Anchor(bottomNav.GetComponent<RectTransform>(), new Vector2(0.04f, 0.025f), new Vector2(0.96f, 0.135f));
            var navLayout = bottomNav.AddComponent<GridLayoutGroup>();
            navLayout.padding = new RectOffset(18, 18, 12, 12);
            navLayout.spacing = new Vector2(16, 0);
            navLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            navLayout.constraintCount = 3;
            navLayout.cellSize = new Vector2(300, 86);
            MakeLobbyNavButton(bottomNav.transform, "LOBBY", skin != null ? skin.IconMainLobby : null, new Color(0.16f, 0.22f, 0.30f), true, UiCommand.ReturnToLobby);
            MakeLobbyNavButton(bottomNav.transform, "PLAY", skin != null ? skin.IconDiceStart : null, new Color(0.16f, 0.22f, 0.30f), false, UiCommand.StartRun);
            MakeLobbyNavButton(bottomNav.transform, "RANK", skin != null ? skin.IconRanking : null, new Color(0.16f, 0.22f, 0.30f), false, UiCommand.ShowLeaderboard);
            return panel;
        }

        private GameObject CreateMainHudPanel(Transform parent)
        {
            var panel = CreatePanel("MainHUD", parent, new Color(0f, 0f, 0f, 0f));
            Stretch(panel.GetComponent<RectTransform>());

            var top = CreatePanel("TopResourceBar", panel.transform, new Color(0.06f, 0.07f, 0.11f, 0.92f));
            ApplySprite(top.GetComponent<Image>(), skin != null ? skin.TopResourceBar : null, new Color(0.06f, 0.07f, 0.11f, 0.92f));
            Anchor(top.GetComponent<RectTransform>(), new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.985f));
            topText = AddLabel(top.transform, string.Empty, 28, TextAlignmentOptions.Center);

            var waveStatus = CreatePanel("WaveStatus", panel.transform, new Color(0.05f, 0.06f, 0.10f, 0.70f));
            Anchor(waveStatus.GetComponent<RectTransform>(), new Vector2(0.04f, 0.78f), new Vector2(0.96f, 0.89f));
            var waveLayout = waveStatus.AddComponent<GridLayoutGroup>();
            waveLayout.padding = new RectOffset(12, 12, 12, 12);
            waveLayout.spacing = new Vector2(10, 10);
            waveLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            waveLayout.constraintCount = 4;
            waveLayout.cellSize = new Vector2(240, 84);
            phaseText = AddStatCard(waveStatus.transform, "PhaseBadge", "PREP");
            waveText = AddStatCard(waveStatus.transform, "WaveCard", "Wave 1");
            goldText = AddStatCard(waveStatus.transform, "GoldCard", "120");
            baseText = AddStatCard(waveStatus.transform, "BaseCard", "Base 20/20");

            var board = CreatePanel("BoardStatus", panel.transform, new Color(0.08f, 0.09f, 0.14f, 0.76f));
            Anchor(board.GetComponent<RectTransform>(), new Vector2(0.04f, 0.56f), new Vector2(0.96f, 0.765f));
            var boardLayout = board.AddComponent<VerticalLayoutGroup>();
            boardLayout.padding = new RectOffset(20, 20, 16, 16);
            boardLayout.spacing = 8;
            boardLayout.childControlHeight = true;
            boardLayout.childControlWidth = true;
            boardText = AddLabel(board.transform, string.Empty, 24, TextAlignmentOptions.Center);
            var boardRow = CreateRow(board.transform);
            boardRow.name = "BoardStatRow";
            towerText = AddStatCard(boardRow.transform, "TowerCard", "Towers 0");
            enemyText = AddStatCard(boardRow.transform, "EnemyCard", "Enemies 0/0");
            var actionHint = CreatePanel("ActionHint", board.transform, new Color(0.10f, 0.11f, 0.16f, 0.72f));
            actionHint.AddComponent<LayoutElement>().preferredHeight = 60;
            actionHintText = AddLabel(actionHint.transform, "Roll towers, gamble gold, then start wave", 20, TextAlignmentOptions.Center);
            actionHintText.enableAutoSizing = true;
            actionHintText.fontSizeMin = 13;
            actionHintText.fontSizeMax = 22;
            Stretch(actionHintText.GetComponent<RectTransform>(), 12, 12, 6, 6);

            var bottom = CreatePanel("Buttons", panel.transform, new Color(0.05f, 0.06f, 0.10f, 0.92f));
            Anchor(bottom.GetComponent<RectTransform>(), new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.25f));
            var grid = bottom.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(18, 18, 18, 18);
            grid.spacing = new Vector2(14, 14);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.cellSize = new Vector2(480, 82);

            MakeButton(bottom.transform, "ROLL TOWER", GameLoopRequestBus.RequestRollTower, new Color(0.95f, 0.66f, 0.20f), UiCommand.RollTower);
            MakeButton(bottom.transform, "GAMBLE 40", null, new Color(0.88f, 0.28f, 0.40f), UiCommand.OpenGamble);
            MakeButton(bottom.transform, "START WAVE", GameLoopRequestBus.RequestStartWave, new Color(0.35f, 0.82f, 0.56f), UiCommand.StartWave);
            MakeButton(bottom.transform, "ULTIMATE", GameLoopRequestBus.RequestUltimate, new Color(0.55f, 0.42f, 0.90f), UiCommand.Ultimate);
            MakeButton(bottom.transform, "HOME", GameLoopRequestBus.RequestEnterCommanderSelect, new Color(0.18f, 0.22f, 0.30f), UiCommand.ReturnToLobby);

            var gamble = CreatePanel("GambleResult", panel.transform, new Color(0.06f, 0.07f, 0.11f, 0.72f));
            Anchor(gamble.GetComponent<RectTransform>(), new Vector2(0.04f, 0.28f), new Vector2(0.96f, 0.54f));
            var gambleLayout = gamble.AddComponent<VerticalLayoutGroup>();
            gambleLayout.padding = new RectOffset(18, 18, 12, 12);
            gambleLayout.spacing = 8;
            gambleLayout.childAlignment = TextAnchor.MiddleCenter;
            gambleLayout.childControlWidth = true;
            gambleLayout.childForceExpandWidth = true;
            gambleText = AddLabel(gamble.transform, "Gamble result", 24, TextAlignmentOptions.Center);
            var diceRow = CreateRow(gamble.transform);
            diceRow.name = "DiceRow";
            for (var i = 0; i < gambleDiceImages.Length; i++)
            {
                gambleDiceImages[i] = CreateDiceImage(diceRow.transform);
            }
            return panel;
        }

        private GameObject CreateRulePanel(Transform parent)
        {
            var panel = CreatePanel("RuleDraft", parent, new Color(0.07f, 0.08f, 0.12f, 0.96f));
            Stretch(panel.GetComponent<RectTransform>(), 72f, 72f, 72f, 72f);
            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(44, 44, 64, 64);
            layout.spacing = 24;

            AddLabel(panel.transform, "RULE DRAFT", 50, TextAlignmentOptions.Center);
            ruleText = AddLabel(panel.transform, string.Empty, 28, TextAlignmentOptions.Center);
            MakeButton(panel.transform, GetRuleCardName(0), () => GameLoopRequestBus.RequestRuleChoice(0), new Color(0.95f, 0.66f, 0.20f), UiCommand.RuleChoice, 0);
            MakeButton(panel.transform, GetRuleRefreshButtonName(0), () => RefreshRuleChoice(0), new Color(0.72f, 0.50f, 0.16f), UiCommand.RuleRefresh, 0);
            MakeButton(panel.transform, GetRuleCardName(1), () => GameLoopRequestBus.RequestRuleChoice(1), new Color(0.30f, 0.66f, 0.96f), UiCommand.RuleChoice, 1);
            MakeButton(panel.transform, GetRuleRefreshButtonName(1), () => RefreshRuleChoice(1), new Color(0.46f, 0.48f, 0.52f), UiCommand.RuleRefresh, 1);
            MakeButton(panel.transform, GetRuleCardName(2), () => GameLoopRequestBus.RequestRuleChoice(2), new Color(0.35f, 0.82f, 0.56f), UiCommand.RuleChoice, 2);
            MakeButton(panel.transform, GetRuleRefreshButtonName(2), () => RefreshRuleChoice(2), new Color(0.45f, 0.22f, 0.70f), UiCommand.RuleRefresh, 2);
            return panel;
        }

        private GameObject CreateGameOverPanel(Transform parent)
        {
            var panel = CreatePanel("GameOver", parent, new Color(0.07f, 0.08f, 0.12f, 0.96f));
            ApplySprite(panel.GetComponent<Image>(), skin != null ? skin.GameOverBackground : null, new Color(0.07f, 0.08f, 0.12f, 0.96f));
            Stretch(panel.GetComponent<RectTransform>(), 72f, 72f, 72f, 72f);
            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(44, 44, 64, 64);
            layout.spacing = 24;

            AddLabel(panel.transform, "GAME OVER", 58, TextAlignmentOptions.Center);
            gameOverText = AddLabel(panel.transform, string.Empty, 30, TextAlignmentOptions.Center);
            MakeButton(panel.transform, "RETRY", StartSelectedCommanderRun, new Color(0.95f, 0.66f, 0.22f), UiCommand.Retry);
            MakeButton(panel.transform, "HOME", GameLoopRequestBus.RequestEnterCommanderSelect, new Color(0.18f, 0.22f, 0.30f), UiCommand.ReturnToLobby);
            return panel;
        }

        private GameObject CreateEntityLayerPanel(Transform parent)
        {
            var layer = new GameObject("EntityLayer", typeof(RectTransform), typeof(CanvasGroup));
            layer.transform.SetParent(parent, false);
            Stretch(layer.GetComponent<RectTransform>());
            var group = layer.GetComponent<CanvasGroup>();
            group.blocksRaycasts = true;
            group.interactable = true;
            CreatePlacementAreaPanel(layer.transform);
            CreateBaseBoundaryLinePanel(layer.transform);
            return layer;
        }

        private void CreatePlacementAreaPanel(Transform parent)
        {
            placementAreaPanel = new GameObject("TowerPlacementArea", typeof(RectTransform), typeof(Image));
            placementAreaPanel.transform.SetParent(parent, false);
            placementAreaImage = placementAreaPanel.GetComponent<Image>();
            placementAreaImage.sprite = ChaosVisuals.SquareSprite;
            placementAreaImage.color = new Color(0f, 0f, 0f, 0f);
            placementAreaImage.raycastTarget = false;
            placementAreaPanel.transform.SetAsFirstSibling();
        }

        private void BindEntityLayerRuntimeReferences()
        {
            if (manager == null || manager.ObjectPool == null || entityLayerPanel == null)
            {
                return;
            }

            manager.ObjectPool.SetUiRoot(entityLayerPanel.GetComponent<RectTransform>());
            manager.ObjectPool.SetCurrencyVfxRoot(
                currencyVfxLayerPanel != null ? currencyVfxLayerPanel.GetComponent<RectTransform>() : null);
            manager.ObjectPool.SetCurrencyDropIcons(
                skin != null ? skin.InGameHudGoldIcon : null,
                skin != null
                    ? (skin.CurrencyDropBellIcon != null ? skin.CurrencyDropBellIcon : skin.InGameHudSilverBellIcon)
                    : null);
            lastCurrencyAnchorScreenSize = new Vector2Int(-1, -1);
        }

        private void EnsurePlacementAreaPanel()
        {
            if (entityLayerPanel == null)
            {
                return;
            }

            if (placementAreaPanel == null)
            {
                placementAreaPanel = FindChild(entityLayerPanel.transform, "TowerPlacementArea");
                placementAreaImage = placementAreaPanel != null ? placementAreaPanel.GetComponent<Image>() : null;
            }

            if (placementAreaPanel == null)
            {
                CreatePlacementAreaPanel(entityLayerPanel.transform);
            }
        }

        private void EnsureBaseBoundaryLinePanel()
        {
            if (entityLayerPanel == null)
            {
                return;
            }

            if (baseBoundaryPanel == null)
            {
                baseBoundaryPanel = FindChild(entityLayerPanel.transform, "BaseBoundaryLine");
            }

            if (baseBoundaryPanel == null)
            {
                CreateBaseBoundaryLinePanel(entityLayerPanel.transform);
            }
        }

        private void CreateBaseBoundaryLinePanel(Transform parent)
        {
            baseBoundaryPanel = new GameObject("BaseBoundaryLine", typeof(RectTransform));
            baseBoundaryPanel.transform.SetParent(parent, false);
            EnsureBaseBoundaryDashes();
        }

        private void RefreshPlacementAreaVisual()
        {
            if (manager == null || manager.Board == null || placementAreaPanel == null)
            {
                return;
            }

            var bounds = manager.Board.GetPlacementWorldBounds();
            var rect = placementAreaPanel.GetComponent<RectTransform>();
            rect.anchoredPosition = ObjectPoolManager.WorldToUiPosition(bounds.center);
            rect.sizeDelta = ObjectPoolManager.WorldToUiPosition(bounds.size);
            if (placementAreaImage != null)
            {
                placementAreaImage.color = new Color(0f, 0f, 0f, 0f);
                placementAreaImage.raycastTarget = false;
            }

            if (manager.ObjectPool != null)
            {
                manager.ObjectPool.ConfigureRangeDismissArea(rect.anchoredPosition, rect.sizeDelta, manager.ObjectPool.HideTowerRange);
            }

            RefreshBaseBoundaryVisual(bounds);
        }

        private void RefreshBaseBoundaryVisual(Rect placementBounds)
        {
            EnsureBaseBoundaryLinePanel();
            if (baseBoundaryPanel == null)
            {
                return;
            }

            var rect = baseBoundaryPanel.GetComponent<RectTransform>();
            rect.anchoredPosition = ObjectPoolManager.WorldToUiPosition(new Vector2(placementBounds.center.x, placementBounds.yMax));
            rect.sizeDelta = new Vector2(placementBounds.width * ObjectPoolManager.PixelsPerWorldUnit, 34f);
            EnsureBaseBoundaryDashes();
            RefreshBaseBoundaryDashes(rect.sizeDelta.x);
        }

        private void EnsureBaseBoundaryDashes()
        {
            if (baseBoundaryPanel == null)
            {
                return;
            }

            for (var i = 0; i < 22; i++)
            {
                var dashName = $"BaseBoundaryDash_{i:D2}";
                if (FindChild(baseBoundaryPanel.transform, dashName) != null)
                {
                    continue;
                }

                var dash = new GameObject(dashName, typeof(RectTransform), typeof(Image));
                dash.transform.SetParent(baseBoundaryPanel.transform, false);
                var image = dash.GetComponent<Image>();
                image.sprite = ChaosVisuals.SquareSprite;
                image.color = new Color(1f, 0.95f, 0.55f, 0.88f);
                image.raycastTarget = false;
            }

            if (FindChild(baseBoundaryPanel.transform, "BaseBoundaryLabel") == null)
            {
                var labelObject = new GameObject("BaseBoundaryLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelObject.transform.SetParent(baseBoundaryPanel.transform, false);
                var label = labelObject.GetComponent<TextMeshProUGUI>();
                label.text = "기지 방어선";
                label.alignment = TextAlignmentOptions.Center;
                label.fontSize = 20f;
                label.color = new Color(1f, 0.96f, 0.68f, 0.95f);
                label.raycastTarget = false;
            }
        }

        private void RefreshBaseBoundaryDashes(float width)
        {
            var dashCount = 22;
            var dashWidth = Mathf.Max(18f, width / (dashCount * 1.65f));
            var step = width / dashCount;
            for (var i = 0; i < dashCount; i++)
            {
                var dash = FindChild(baseBoundaryPanel.transform, $"BaseBoundaryDash_{i:D2}");
                if (dash == null)
                {
                    continue;
                }

                var rect = dash.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(-width * 0.5f + step * (i + 0.5f), 0f);
                rect.sizeDelta = new Vector2(dashWidth, 8f);
            }

            var labelObject = FindChild(baseBoundaryPanel.transform, "BaseBoundaryLabel");
            if (labelObject != null)
            {
                var rect = labelObject.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(0f, 18f);
                rect.sizeDelta = new Vector2(180f, 28f);
            }
        }

        private void ApplyEntityLayerOrder()
                {
                    if (!Application.isPlaying)
                    {
                        return;
                    }

                    ConfigureLayerCanvas(entityLayerPanel, 20, true);
                    ConfigureLayerCanvas(runPanel, 40, true);
                    ConfigureLayerCanvas(dangerVignetteLayerPanel, 44, false);
                    ConfigureLayerCanvas(currencyVfxLayerPanel, 45, false);

                    // Gameplay entities and their full-screen interaction surfaces remain below
                    // the HUD so TowerPlacementArea/TowerRangeDismissSurface cannot intercept
                    // action-bar and stepper pointer events. Overlay canvases remain above both.
                    ConfigureMainHudRaycastPassThrough();
                    ConfigureLayerCanvas(rulePanel, 50, true);
                    ConfigureLayerCanvas(gameOverPanel, 51, true);
                    ConfigureLayerCanvas(diceOverlayPanel, 52, true);
                    ConfigureLayerCanvas(mockupDiceOverlayPanel, 52, true);
                    ConfigureLayerCanvas(pauseOverlayPanel, 53, true);
                    ConfigureLayerCanvas(screenVfxLayerPanel, 54, false);
                }

        private static void ConfigureLayerCanvas(GameObject layer, int sortingOrder, bool requiresRaycaster)
                {
                    if (layer == null)
                    {
                        return;
                    }

                    var layerCanvas = layer.GetComponent<Canvas>();
                    if (layerCanvas == null)
                    {
                        layerCanvas = layer.AddComponent<Canvas>();
                    }

                    layerCanvas.overrideSorting = true;
                    layerCanvas.sortingLayerName = "Default";
                    layerCanvas.sortingOrder = sortingOrder;

                    if (requiresRaycaster && layer.GetComponent<GraphicRaycaster>() == null)
                    {
                        layer.AddComponent<GraphicRaycaster>();
                    }
                }


        private void EnsureDebugStateOverlay()
        {
            if (canvas == null)
            {
                return;
            }

            debugStatePanel = FindChild(canvas.transform, "DebugStateOverlay");
            if (debugStatePanel == null)
            {
                var root = FindChild(canvas.transform, "Root");
                if (root != null)
                {
                    CreateDebugStateOverlay(root.transform);
                }
            }

            debugStatePanel = FindChild(canvas.transform, "DebugStateOverlay");
            debugStateText = FindFirstLabel(debugStatePanel);
        }

        private void CreateDebugStateOverlay(Transform parent)
        {
            if (parent == null)
            {
                return;
            }

            var existing = FindChild(parent, "DebugStateOverlay");
            if (existing != null)
            {
                debugStatePanel = existing;
                debugStateText = FindFirstLabel(existing);
                return;
            }

            debugStatePanel = CreatePanel("DebugStateOverlay", parent, new Color(0f, 0f, 0f, 0.72f));
            var image = debugStatePanel.GetComponent<Image>();
            image.raycastTarget = false;

            var rect = debugStatePanel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(18f, -18f);
            rect.sizeDelta = new Vector2(610f, 166f);

            debugStateText = AddPixelText(debugStatePanel.transform, "DebugStateText", "STATE: -", 0, 0, 584, 140, 24, Color.white, TextAlignmentOptions.Left);
            debugStateText.raycastTarget = false;
            debugStateText.enableAutoSizing = false;
            debugStateText.fontSize = 24f;
            debugStateText.lineSpacing = -6f;
        }

        private void RefreshDebugState()
        {
            if (debugStateText == null)
            {
                return;
            }

            var content = leaderboardPanel != null ? FindChild(leaderboardPanel.transform, "Content") : null;
            var contentCount = content != null ? content.transform.childCount.ToString() : "null";
            var state = manager != null ? manager.State.ToString() : "NO_MANAGER";
            var activeScreen = Application.isPlaying ? "PLAY" : "EDIT";
            debugStateText.text =
                $"STATE: {state} / {activeScreen}\n" +
                $"Lobby:{ActiveStatus(commanderPanel)} HUD:{ActiveStatus(runPanel)} Entity:{ActiveStatus(entityLayerPanel)}\n" +
                $"LB:{ActiveStatus(leaderboardPanel)} Content:{ActiveStatus(content)} Rows:{contentCount}\n" +
                $"Dice:{ActiveStatus(diceOverlayPanel)} Rule:{ActiveStatus(rulePanel)} GameOver:{ActiveStatus(gameOverPanel)}";
        }

        private static string ActiveStatus(GameObject target)
        {
            if (target == null)
            {
                return "null";
            }

            return target.activeInHierarchy ? "on" : target.activeSelf ? "parent-off" : "off";
        }

        private void Refresh()
        {
            RefreshAreas(UiRefreshArea.All);
        }

        private static UiRefreshArea GetRefreshAreas(GameSnapshotChange changes)
        {
            if (changes == GameSnapshotChange.None)
            {
                return UiRefreshArea.None;
            }

            if ((changes & GameSnapshotChange.State) != 0)
            {
                return UiRefreshArea.All;
            }

            var areas = UiRefreshArea.Debug;
            if ((changes & GameSnapshotChange.Economy) != 0)
            {
                areas |= UiRefreshArea.Run | UiRefreshArea.Buttons;
            }

            if ((changes & GameSnapshotChange.BaseHp) != 0)
            {
                areas |= UiRefreshArea.Run;
            }

            if ((changes & GameSnapshotChange.Score) != 0)
            {
                areas |= UiRefreshArea.Run | UiRefreshArea.GameOver;
            }

            if ((changes & GameSnapshotChange.Board) != 0)
            {
                areas |= UiRefreshArea.Run | UiRefreshArea.Buttons;
            }

            if ((changes & GameSnapshotChange.Wave) != 0)
            {
                areas |= UiRefreshArea.Run | UiRefreshArea.Buttons | UiRefreshArea.Profile;
            }

            if ((changes & GameSnapshotChange.Gamble) != 0)
            {
                areas |= UiRefreshArea.Run | UiRefreshArea.Buttons | UiRefreshArea.Profile;
            }

            if ((changes & GameSnapshotChange.CommanderAbility) != 0)
            {
                areas |= UiRefreshArea.Run | UiRefreshArea.Buttons | UiRefreshArea.Profile;
            }

            if ((changes & GameSnapshotChange.Rules) != 0)
            {
                areas |= UiRefreshArea.Run | UiRefreshArea.Rule | UiRefreshArea.Buttons |
                         UiRefreshArea.Profile;
            }

            if ((changes & GameSnapshotChange.Meta) != 0)
            {
                areas |= UiRefreshArea.Commander | UiRefreshArea.LobbyCurrency | UiRefreshArea.Profile;
            }



            if ((changes & GameSnapshotChange.GameSpeed) != 0)
            {
                areas |= UiRefreshArea.Run;
            }
            if ((changes & GameSnapshotChange.PlayRecord) != 0)
            {
                areas |= UiRefreshArea.Profile;
            }

            return areas;
        }

        private void RefreshAreas(UiRefreshArea areas)
        {
            if (areas == UiRefreshArea.None)
            {
                return;
            }

            pendingRefreshAreas &= ~areas;
            if (manager == null)
            {
                ResolveDependencies();
            }

            if (canvas == null || commanderPanel == null || runPanel == null)
            {
                EnsureCanvasBuilt();
            }

            if (manager == null)
            {
                if (!loggedMissingManager)
                {
                    loggedMissingManager = true;
                    Debug.LogError("[ChaosDiceRuntimeUI] GameLoopManager reference is missing. Assign manager in Inspector; UI will not refresh.", this);
                }

                if ((areas & UiRefreshArea.Debug) != 0)
                {
                    RefreshDebugState();
                }

                return;
            }

            if ((areas & UiRefreshArea.Hierarchy) != 0)
            {
                BindEntityLayerRuntimeReferences();
            }

            if ((areas & UiRefreshArea.Visibility) != 0)
            {
                RefreshRuntimeVisibility();
            }

            if ((areas & UiRefreshArea.Commander) != 0)
            {
                RefreshCommander();
            }

            if ((areas & UiRefreshArea.LobbyCurrency) != 0)
            {
                RefreshLobbySilverBellAmountLabels();
                RefreshLobbyChuruAmountLabels();

            }

            if ((areas & UiRefreshArea.Run) != 0)
            {
                RefreshRun();
            }

            if ((areas & UiRefreshArea.Rule) != 0)
            {
                RefreshRule();
            }

            if ((areas & UiRefreshArea.GameOver) != 0)
            {
                RefreshGameOver();
            }

            if ((areas & UiRefreshArea.Buttons) != 0)
            {
                RefreshButtonStates();
            }

            if ((areas & UiRefreshArea.Profile) != 0)
            {
                RefreshInGameProfileOverlay();
            }

            if ((areas & UiRefreshArea.Debug) != 0)
            {
                RefreshDebugState();
            }
        }

        private void RefreshRuntimeVisibility()
        {
            if (commanderPanel != null)
            {
                commanderPanel.SetActive(manager.State == GameState.CommanderSelect);
            }

            if (runPanel != null)
            {
                runPanel.SetActive(manager.State == GameState.PrepPhase || manager.State == GameState.WaveCombat);
            }

            if (entityLayerPanel != null)
            {
                entityLayerPanel.SetActive(manager.State == GameState.PrepPhase || manager.State == GameState.WaveCombat);
            }

            if (diceOverlayPanel != null && (manager.State == GameState.CommanderSelect || manager.State == GameState.GameOver || manager.Rules != null && manager.Rules.IsPanelOpen))
            {
                diceOverlayPanel.SetActive(false);
            }

            if (rulePanel != null)
            {
                rulePanel.SetActive(manager.State == GameState.PrepPhase && manager.Rules != null && manager.Rules.IsPanelOpen);
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(manager.State == GameState.GameOver);
            }

            if (manager.State == GameState.GameOver)
            {
                CancelScreenVfx();
            }

            ApplyMockupScreenRuntimeVisibility(manager.State);
        }



        /// <summary>
        /// Applies visibility defaults only immediately after Build creates a brand-new canvas.
        /// This must never run against an existing baked canvas.
        /// </summary>
        private void ApplyFreshBuildScreenPreview()
        {
            if (commanderPanel != null)
            {
                commanderPanel.SetActive(true);
            }

            if (runPanel != null)
            {
                runPanel.SetActive(false);
            }

            if (diceOverlayPanel != null)
            {
                diceOverlayPanel.SetActive(false);
            }

            if (entityLayerPanel != null)
            {
                entityLayerPanel.SetActive(false);
            }

            if (rulePanel != null)
            {
                rulePanel.SetActive(false);
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            ApplyMockupScreenEditPreview();
        }

        private void RefreshCommander()
                {
                    var churu = ChuruWallet.Settle();
                    var commanders = GetCommanderProfiles();
                    RestoreSavedCommanderSelection(commanders.Length);
                    selectedCommanderIndex = Mathf.Clamp(selectedCommanderIndex, 0, commanders.Length - 1);
                    var commander = commanders[selectedCommanderIndex];
                    if (commanderName != null)
                    {
                        commanderName.text = commander.DisplayName;
                    }

                    var style = GetCommanderStyle(commander);
                    if (commanderStyleText != null)
                    {
                        commanderStyleText.text = style;
                    }

                    if (commanderDetails != null)
                    {
                        commanderDetails.text = style;
                    }

                    if (commanderBestRecordText != null)
                    {
                        commanderBestRecordText.text = $"\uCD5C\uACE0 \uAE30\uB85D: \uC6E8\uC774\uBE0C {GetCommanderBestWave(commander.CommanderId)}";
                    }

                    if (lobbySilverBellText != null)
                    {
                        lobbySilverBellText.text = GetSilverBellCount().ToString("N0");
                    }

                    var nap = churu < ChuruConfig.RunCost && skin != null
                        ? skin.GetCommanderNapSprite(commander.CommanderId)
                        : null;
                    var heroic = skin != null ? skin.GetCommanderFullBodySprite(commander) : null;
                    var displayedFullBody = nap != null ? nap : heroic;
                    if (commanderFullBodyImage != null)
                    {
                        commanderFullBodyImage.sprite = displayedFullBody != null
                            ? displayedFullBody
                            : skin != null ? skin.IconCommanderUpgrade : null;
                        commanderFullBodyImage.color = displayedFullBody != null
                            ? Color.white
                            : GetCommanderTint(selectedCommanderIndex);
                        commanderFullBodyImage.preserveAspect = true;
                    }

                    if (commanderFullBodyFallbackText != null)
                    {
                        commanderFullBodyFallbackText.text = fullBodyLabel(commander);
                        commanderFullBodyFallbackText.gameObject.SetActive(displayedFullBody == null);
                    }

                    RefreshLobbyChuruAmountLabels();
                }

        private CommanderProfile[] GetCommanderProfiles()
        {
            if (!Application.isPlaying)
            {
                return ChaosDiceDefaults.CreateCommanders();
            }

            BalanceDatabaseBootstrap.EnsureLoaded();
            if (manager != null && manager.IsBootReady)
            {
                return manager.Commanders;
            }

            return CommanderDatabaseCsv.LoadOrDefault(ChaosDiceDefaults.CreateCommanders());
        }

        private int GetSilverBellCount()
        {
            var meta = manager != null ? manager.GetComponent<MetaProgressionManager>() : null;
            return meta != null ? meta.SilverBell : 0;
        }

        private void RefreshLobbySilverBellAmountLabels()
        {
            if (canvas == null)
            {
                return;
            }

            var value = GetSilverBellCount().ToString("N0");
            var labels = canvas.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (var i = 0; i < labels.Length; i++)
            {
                if (labels[i] != null && (labels[i].name == "LobbySilverBellAmount" || labels[i].transform.parent != null && labels[i].transform.parent.name == "LobbySilverBellAmount"))
                {
                    labels[i].text = value;
                }
            }
        }

        private static string GetCommanderStyle(CommanderProfile commander)
        {
            if (commander != null && !string.IsNullOrEmpty(commander.GamblingStyleLabel))
            {
                return commander.GamblingStyleLabel;
            }

            switch (commander.Archetype)
            {
                case CommanderArchetype.ExtraRoll:
                    return "\uB9AC\uB864 \uBCF4\uC874";
                case CommanderArchetype.Jackpot:
                    return "\uC7AD\uD31F \uD655\uB960";
                case CommanderArchetype.Downside:
                    return "\uC704\uD5D8 \uC911\uAC1C";
                case CommanderArchetype.DiceCraft:
                    return "\uB0A9\uC8FC\uC0AC\uC704";
                case CommanderArchetype.Combo:
                    return "\uC5F0\uC1C4 \uCF64\uBCF4";
                default:
                    return "\uD55C\uBC29 \uBCA0\uD305";
            }
        }

        private static int GetCommanderBestWave(int index)
        {
            return SaveManager.LoadCommanderHighScore(index);
        }

        private void RestoreSavedCommanderSelection(int commanderCount)
        {
            if (restoredSavedCommanderSelection)
            {
                return;
            }

            restoredSavedCommanderSelection = true;
            if (manager == null || commanderCount <= 0)
            {
                return;
            }

            var meta = manager.GetComponent<MetaProgressionManager>();
            selectedCommanderIndex = Mathf.Clamp(meta != null ? meta.SelectedCommanderIndex : SaveManager.LoadLastCommander(), 0, commanderCount - 1);
        }

        private static Color GetCommanderTint(int index)
        {
            var tints = new[]
            {
                new Color(1f, 0.78f, 0.28f, 0.96f),
                new Color(0.35f, 0.72f, 1f, 0.96f),
                new Color(0.80f, 0.42f, 1f, 0.96f),
                new Color(1f, 0.47f, 0.38f, 0.96f),
                new Color(0.54f, 0.95f, 0.76f, 0.96f),
                new Color(1f, 0.62f, 0.90f, 0.96f)
            };
            return tints[Mathf.Clamp(index, 0, tints.Length - 1)];
        }

        private enum NextWaveBadgeKind
        {
            None,
            Spike,
            Boss
        }

        private static NextWaveBadgeKind GetNextWaveBadge(int waveNumber)
        {
            if (ChaosDiceDefaults.IsBossWave(waveNumber))
            {
                return NextWaveBadgeKind.Boss;
            }

            return ChaosDiceDefaults.IsSpikeWave(waveNumber) ? NextWaveBadgeKind.Spike : NextWaveBadgeKind.None;
        }

        private static string GetNextWaveBadgeSymbol(NextWaveBadgeKind kind)
        {
            return kind == NextWaveBadgeKind.Boss ? "\u2605" : kind == NextWaveBadgeKind.Spike ? "\u25B2" : string.Empty;
        }

        private void UpdateNextWaveBadgePulse()
        {
            if (nextWaveBadge == null)
            {
                return;
            }

            if (!nextWaveBadge.activeInHierarchy)
            {
                nextWaveBadge.transform.localScale = Vector3.one;
                return;
            }

            var scale = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.06f;
            nextWaveBadge.transform.localScale = Vector3.one * scale;
        }

        private static string fullBodyLabel(CommanderProfile commander)
        {
            return commander.DisplayName;
        }

        private void RefreshRun()
        {
            if (manager.Economy == null || manager.BaseHp == null || manager.Board == null || manager.Wave == null || manager.Score == null || manager.Rules == null)
            {
                return;
            }

            var stateName = manager.State == GameState.WaveCombat ? "\uC804\uD22C" : "\uC900\uBE44";
            var towers = manager.Board.Towers.Count;
            var capacity = manager.Board.Capacity;
            var charge = manager.CommanderAbility != null ? manager.CommanderAbility.UltimateCharge : 0;
            var chargeValue = manager.CommanderAbility != null ? manager.CommanderAbility.UltimateChargeValue : 0f;
            var selectedCommander = manager.SelectedCommander;
            var commander = selectedCommander != null ? selectedCommander.DisplayName : "No Commander";
            var chargeMax = manager.CommanderAbility != null ? manager.CommanderAbility.UltimateChargeNeeded : CommanderAbilitySystem.UltimateChargeMax;
            var badge = GetNextWaveBadge(manager.CurrentWave + 1);
            if (topText != null)
            {
                topText.text = $"{stateName}  |  \uBCF4\uB4DC {towers}/{capacity}  |  HP {manager.BaseHp.Hp}/{manager.BaseHp.MaxHp}";
            }

            if (nextWaveBadge != null)
            {
                nextWaveBadge.SetActive(badge != NextWaveBadgeKind.None);
                var badgeImage = nextWaveBadge.GetComponent<Image>();
                if (badgeImage != null)
                {
                    badgeImage.color = badge == NextWaveBadgeKind.Boss
                        ? new Color(0.55f, 0.10f, 0.42f, 0.94f)
                        : new Color(0.68f, 0.19f, 0.12f, 0.94f);
                }
            }

            if (nextWaveText != null)
            {
                nextWaveText.text = GetNextWaveBadgeSymbol(badge);
                nextWaveText.color = InkText();
            }

            settingsGameSpeed = manager.GameSpeed >= 2 ? 2 : 1;
            if (hudSpeedLabel != null)
            {
                hudSpeedLabel.text = settingsGameSpeed >= 2 ? "2x" : "1x";
            }

            if (phaseText != null)
            {
                phaseText.text = manager.CommanderAbility != null && manager.CommanderAbility.IsUltimateReady
                    ? "READY"
                    : $"{charge}/{chargeMax}";
            }

            if (ultimateRingFill != null)
            {
                ultimateRingFill.fillAmount = chargeMax > 0 ? Mathf.Clamp01(chargeValue / chargeMax) : 0f;
            }

            RefreshUltimateRingVisuals(manager.CommanderAbility != null && manager.CommanderAbility.IsUltimateReady);

            if (waveText != null)
            {
                waveText.text = $"W{manager.CurrentWave}";
            }

            if (goldText != null)
            {
                goldText.text = $"{manager.Economy.Gold:N0}";
            }

            if (bellText != null)
            {
                bellText.text = $"{manager.SessionSilverBellGained:N0}";
            }

            if (baseText != null)
            {
                baseText.text = $"\uAE30\uC9C0 HP {manager.BaseHp.Hp}/{manager.BaseHp.MaxHp}";
            }

            if (baseHpFill != null)
            {
                var hpRatio = manager.BaseHp.MaxHp > 0 ? Mathf.Clamp01((float)manager.BaseHp.Hp / manager.BaseHp.MaxHp) : 0f;
                baseHpFill.fillAmount = hpRatio;
                baseHpFill.color = hpRatio <= BASE_HP_DANGER_THRESHOLD ? DangerRed : new Color(0.30f, 0.84f, 0.52f, 0.92f);
            }

            if (boardText != null)
            {
                boardText.text = $"{commander}\n\uADDC\uCE59: {manager.Rules.LastRuleName}  \uAD81\uADF9\uAE30 {charge}/{chargeMax}";
            }

            if (commanderPortraitImage != null)
            {
                var portrait = skin != null ? skin.GetCommanderPortraitSprite(selectedCommander) : null;
                var portraitIndex = selectedCommander != null ? selectedCommander.CommanderId : selectedCommanderIndex;
                commanderPortraitImage.sprite = portrait != null ? portrait : skin != null ? skin.IconCommanderUpgrade : null;
                commanderPortraitImage.color = portrait != null ? Color.white : GetCommanderTint(portraitIndex);
                commanderPortraitImage.preserveAspect = true;
            }

            if (ultimateIconImage != null)
            {
                // The ultimate icon is authored directly in UGUI and is shared by every commander for now.
                // Do not replace its sprite while refreshing the selected commander's portrait.
                ultimateIconImage.preserveAspect = true;
            }

            if (towerText != null)
            {
                towerText.text = $"\uD0C0\uC6CC {towers}/{capacity}";
            }

            if (enemyText != null)
            {
                enemyText.text = $"\uC801 {manager.Wave.Enemies.Count}/{manager.Wave.TargetCount}";
            }

            if (actionHintText != null)
            {
                if (manager.Board.IsFull)
                {
                    actionHintText.text = "\uBCF4\uB4DC \uAC00\uB4DD - \uBA38\uC9C0\uB85C \uACF5\uAC04 \uD655\uBCF4";
                }
                else if (manager.State == GameState.WaveCombat)
                {
                    actionHintText.text = "\uC804\uD22C \uC911: \uBAB9\uC744 \uBCF4\uBA70 \uBE60\uB974\uAC8C \uB3C4\uBC15/\uAD81\uADF9\uAE30";
                }
                else
                {
                    actionHintText.text = towers == 0 ? "\uBE48 \uBCF4\uB4DC - \uBF51\uAE30\uB85C \uC2DC\uC791" : "\uBF51\uAE30, \uB3C4\uBC15, \uC804\uD22C \uC2DC\uC791";
                }
            }

            if (emptyBoardText != null)
            {
                emptyBoardText.gameObject.SetActive(towers == 0 && manager.State == GameState.PrepPhase);
            }

            if (boardFullText != null)
            {
                boardFullText.gameObject.SetActive(manager.Board.IsFull);
            }

            SetButtonLabel("ROLL TOWER", "\uD0C0\uC6CC \uC0DD\uC131");
            SetButtonLabel("START WAVE", "\uC804\uD22C \uC2DC\uC791");

            RefreshBoardUpgradeUi();

            if (payoutTableText != null)
            {
                payoutTableText.text = "\uBC30\uB2F9\uD45C  \uD398\uC5B4x0.10  \uD22C\uD398\uC5B4x0.20  \uD2B8\uB9AC\uD50Cx0.40  \uD480\uD558\uC6B0\uC2A4x1.10  \uD3EC\uCE74\uB4DCx1.50  \uC2A4\uD2B8x2.20  \uC57C\uCD94x4.00";
            }
        }

        private void RefreshRule()
        {
            if (ruleText != null)
            {
                ruleText.text = "\uC774\uBC88 \uBE4C\uB4DC\uB97C \uC815\uD560 \uC99D\uAC15\uC744 \uD558\uB098 \uC120\uD0DD\uD558\uC138\uC694";
            }

            if (manager == null || manager.Rules == null || manager.State != GameState.PrepPhase || !manager.Rules.IsPanelOpen)
            {
                return;
            }

            RefreshRuleCard(0, manager.Rules.GetDraftChoice(0));
            RefreshRuleCard(1, manager.Rules.GetDraftChoice(1));
            RefreshRuleCard(2, manager.Rules.GetDraftChoice(2));
        }

        private void RefreshRuleCard(int index, RuleDefinition rule)
        {
            if (rulePanel == null || rule == null)
            {
                return;
            }

            var card = FindRuleCard(index);
            if (card == null)
            {
                SetButtonLabel(GetRuleCardName(index), $"{rule.RuleName}\n{GetRuleTierName(rule.Tier)}\n{rule.Description}");
                return;
            }

            var title = FindFirstLabel(FindChild(card.transform, "Title")) ?? FindLabel(card, 0);
            var tierName = GetRuleTierName(rule.Tier);
            RefreshRuleCardSprites(index, card, tierName, rule);
            if (title != null)
            {
                title.text = rule.RuleName;
                title.color = RuleTitleColor(tierName);
            }

            var description = FindFirstLabel(FindChild(card.transform, "Description")) ?? FindLabel(card, 1);
            if (description != null)
            {
                description.text = rule.Description;
                description.color = RuleDescriptionColor(tierName);
            }

            RefreshRuleCardBranches(card, rule, tierName);
        }

        private void RefreshRuleCardBranches(GameObject card, RuleDefinition rule, string tierName)
                {
                    if (card == null || rule == null)
                    {
                        return;
                    }

                    var branch = FindChild(card.transform, "Branch");
                    if (branch == null)
                    {
                        return;
                    }

                    var values = GetRuleBranchNames(rule);
                    var branchRoot = branch.transform;
                    var panelIndex = 0;
                    for (var i = 0; i < branchRoot.childCount; i++)
                    {
                        var panel = branchRoot.GetChild(i).gameObject;
                        if (!panel.name.StartsWith("BranchPanel", StringComparison.Ordinal))
                        {
                            continue;
                        }

                        var visible = panelIndex < values.Length;
                        panel.SetActive(visible);
                        if (visible)
                        {
                            var label = FindFirstLabel(panel);
                            if (label != null)
                            {
                                label.text = values[panelIndex];
                            }
                        }

                        panelIndex++;
                    }
                }

        private void ConfigureRuleBranchLayout(GameObject branch)
        {
            var layout = branch.GetComponent<HorizontalLayoutGroup>();
            if (layout == null)
            {
                layout = branch.AddComponent<HorizontalLayoutGroup>();
            }

            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 8f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        private static void ClearRuleBranchPanels(Transform branchRoot)
        {
            for (var i = branchRoot.childCount - 1; i >= 0; i--)
            {
                var child = branchRoot.GetChild(i);
                if (Application.isPlaying)
                {
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }



        private static string[] GetRuleBranchNames(RuleDefinition rule)
        {
            if (rule == null)
            {
                return new[] { GetDefaultRuleBranchName(tierName: null), GetDefaultRuleBranchName(tierName: null) };
            }

            return new[]
            {
                GetRuleDomainDisplayName(rule.Domain),
                GetRuleSynergyTagDisplayName(rule.SynergyTag)
            };
        }

        private void ConfigureMainHudRaycastPassThrough()
        {
            if (runPanel == null)
            {
                return;
            }

            // MainHUD and PlayField are transparent layout containers. When the HUD
            // is rendered above EntityLayer, their full-size Images must not consume
            // pointer events intended for draggable towers below them. Interactive
            // child Buttons keep their own target Graphics and remain raycastable.
            var hudImage = runPanel.GetComponent<Image>();
            if (hudImage != null)
            {
                hudImage.raycastTarget = false;
            }

            var playField = FindChild(runPanel.transform, "PlayField");
            var playFieldImage = playField != null ? playField.GetComponent<Image>() : null;
            if (playFieldImage != null)
            {
                playFieldImage.raycastTarget = false;
            }
        }

        private static string GetRuleDomainDisplayName(RuleDomain domain)
        {
            switch (domain)
            {
                case RuleDomain.Tower:
                    return "타워";
                case RuleDomain.Yacht:
                    return "야추";
                case RuleDomain.Gold:
                    return "골드";
                case RuleDomain.Defense:
                    return "방어";
                default:
                    return domain.ToString();
            }
        }

        private static string GetRuleSynergyTagDisplayName(SynergyTag tag)
        {
            switch (tag)
            {
                case SynergyTag.Rapid:
                    return "속사";
                case SynergyTag.Pierce:
                    return "관통";
                case SynergyTag.Area:
                    return "광역";
                case SynergyTag.Board:
                    return "보드";
                case SynergyTag.Dice:
                    return "주사위";
                case SynergyTag.Hand:
                    return "족보";
                case SynergyTag.Payout:
                    return "정산";
                case SynergyTag.Economy:
                    return "경제";
                case SynergyTag.Risk:
                    return "위험";
                case SynergyTag.Base:
                    return "기지";
                default:
                    return tag.ToString();
            }
        }

        private void RefreshRuleCardSprites(int index, GameObject card, string tierName, RuleDefinition rule)
        {
            if (skin == null || card == null)
            {
                return;
            }

            ApplySlicedSprite(card.GetComponent<Image>(), RuleCardSprite(tierName), Color.white);
            var tierBadge = FindChild(card.transform, "TierBadge");
            if (tierBadge != null)
            {
                ApplyAspectSprite(tierBadge.GetComponent<Image>(), RuleTierIconSprite(tierName), Color.white);
            }

            // TierIcon is the GDD augment-family medal slot. Its legacy scene-baked name must remain.
            var tierIcon = FindChild(card.transform, "TierIcon");
            if (tierIcon != null)
            {
                ApplyAspectSprite(tierIcon.GetComponent<Image>(),
                    AugmentFamilySprite(rule != null ? rule.IconId : null), Color.white);
            }

            var tierPill = FindChild(card.transform, "TierPill");
            if (tierPill != null)
            {
                ApplySprite(tierPill.GetComponent<Image>(), RuleBadgeSprite(tierName), RulePillColor(tierName));
            }

            var refresh = FindRuleRefreshButton(index);
            if (refresh != null)
            {
                var refreshUsed = manager != null && manager.Rules != null && manager.Rules.IsRefreshUsed(index);
                ApplySprite(refresh.GetComponent<Image>(), RuleRefreshSprite(tierName), Color.white);
                SetRuleRefreshButtonState(refresh, !refreshUsed);
            }
        }

        private void RefreshRuleChoice(int index)
        {
            if (manager != null)
            {
                GameLoopRequestBus.RequestRuleRefresh(index);
            }
        }

        private GameObject FindRuleRefreshButton(int index)
        {
            var refreshName = GetRuleRefreshButtonName(index);
            var refresh = FindChild(rulePanel != null ? rulePanel.transform : null, refreshName);
            return refresh != null ? refresh : FindChild(canvas != null ? canvas.transform : null, refreshName);
        }

        private GameObject FindRuleCard(int index)
        {
            var cardName = GetRuleCardName(index);
            var card = FindChild(rulePanel != null ? rulePanel.transform : null, cardName);
            return card != null ? card : FindChild(canvas != null ? canvas.transform : null, cardName);
        }

        private static void SetRuleRefreshButtonState(GameObject refresh, bool interactable)
        {
            if (refresh == null)
            {
                return;
            }

            var image = refresh.GetComponent<Image>();
            if (image != null)
            {
                image.color = interactable ? Color.white : RuleRefreshDisabledColor();
            }

            var button = refresh.GetComponent<Button>();
            if (button != null)
            {
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1f, 1f, 1f, 0.94f);
                colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
                colors.selectedColor = Color.white;
                colors.disabledColor = RuleRefreshDisabledColor();
                button.colors = colors;
                button.interactable = interactable;
            }
        }

        private static string GetRuleRefreshButtonName(int index)
        {
            switch (index)
            {
                case 0:
                    return "RuleRefresh_0";
                case 1:
                    return "RuleRefresh_1";
                case 2:
                    return "RuleRefresh_2";
                default:
                    return string.Empty;
            }
        }

        private static string GetRuleCardName(int index)
        {
            switch (index)
            {
                case 0:
                    return "RuleCard_0";
                case 1:
                    return "RuleCard_1";
                case 2:
                    return "RuleCard_2";
                default:
                    return string.Empty;
            }
        }

        private static string GetRuleTierName(RuleTier tier)
        {
            switch (tier)
            {
                case RuleTier.Platinum:
                    return "Platinum";
                case RuleTier.Gold:
                    return "Gold";
                default:
                    return "Silver";
            }
        }

        private void RefreshGameOver()
        {
            if (gameOverText == null || manager.Score == null)
            {
                return;
            }

            gameOverText.text = "WAVE";
            if (gameOverWaveCountText != null)
            {
                gameOverWaveCountText.text = manager.Score.WavesSurvived.ToString();
            }
        }

        private void RefreshButtonStates()
        {
            if (canvas == null || manager == null || manager.Economy == null || manager.Board == null || manager.Rules == null || manager.CommanderAbility == null)
            {
                return;
            }

            var inPrep = manager.IsPrepActionAvailable;
            var inRun = inPrep || manager.State == GameState.WaveCombat;
            var rollCost = manager.GetTowerRollCost();
            var gamble = manager.Gamble;
            SetButtonInteractable(UiCommand.RollTower, inRun && !manager.Board.IsFull && manager.Economy.Gold >= rollCost);
            SetButtonInteractable(
                UiCommand.OpenGamble,
                inPrep && manager.Economy.Gold >= 10 && gamble != null && gamble.HasGambleChargeLeft);
            if (manager.State == GameState.PrepPhase && gamble != null)
            {
                SetButtonLabel("GAMBLE 40", $"도박 x{gamble.GamblesAvailable}");
            }
            SetButtonLabelColor(
                "GAMBLE 40",
                gamble != null && gamble.IsGambleBankFull
                    ? ChaosDiceUiPalette.HighlightSelect
                    : ChaosDiceUiPalette.TextOnDark);

            SetButtonInteractable(UiCommand.StartWave, inPrep);
            SetButtonInteractable(UiCommand.HudSpeedToggle, inRun);
            SetButtonInteractable(UiCommand.Ultimate, inRun && manager.CommanderAbility != null && manager.CommanderAbility.CanActivateUltimate(manager.Gamble));
            RefreshChuruStartButtonVisuals();

        }

        private void ChangeCommander(int delta)
        {
            var count = GetCommanderProfiles().Length;
            selectedCommanderIndex = (selectedCommanderIndex + delta + count) % count;
            RefreshCommander();
        }

        private void StartSelectedCommanderRun()
                {
                    if (manager == null)
                    {
                        ResolveDependencies();
                    }

                    if (manager == null)
                    {
                        return;
                    }

                    if (!BalanceDatabaseBootstrap.IsLoaded)
                    {
                        Debug.LogError("[ChaosDiceRuntimeUI] Start run rejected because balance CSV preload has not completed.");
                        return;
                    }

                    if (!ChuruWallet.TrySpendRunCost())
                    {
                        ShowChuruNapPopover();
                        return;
                    }

                    pendingRefreshAreas |= UiRefreshArea.LobbyCurrency | UiRefreshArea.Buttons;
                    pendingCommanderRunIndex = selectedCommanderIndex;

                    if (!manager.gameObject.activeSelf)
                    {
                        manager.gameObject.SetActive(true);
                    }

                    if (manager.IsBootReady)
                    {
                        var commanderIndex = pendingCommanderRunIndex;
                        pendingCommanderRunIndex = -1;
                        GameLoopRequestBus.RequestStartRun(commanderIndex);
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

        private void OpenDiceOverlay()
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

        private void CloseDiceOverlay()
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

        private void SelectDiceStakePreset(int preset)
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

        private void AdjustDiceStake(int delta)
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
                    var input = GetOrAddComponent<TMP_InputField>(host);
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



        private void RollDiceOverlay()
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

        private void ConfirmDiceOverlay()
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

        private void ToggleOverlayDie(int index)
        {
            if (IsDiceRollPresentationActive || !overlayRollStarted || index < 0 || index >= overlayHeldDice.Length)
            {
                return;
            }

            overlayHeldDice[index] = !overlayHeldDice[index];
            GameCueBus.Emit(CueKind.DiceHold, Vector2.zero, variant: overlayHeldDice[index] ? 0 : 1);
            RefreshDiceOverlay();
        }

        private bool IsDiceRollPresentationActive => diceRollPresentationCoroutine != null;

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

        private void CancelDiceRollPresentation()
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

        private void SetAllDiceSpinObjectsActive(bool active)
        {
            for (var slot = 0; slot < overlayDiceSpinObjects.Length; slot++)
            {
                SetDiceSpinObjectActive(slot, active);
            }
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

        private static void EmitUiTap(UiCommand command)
        {
            var variant = GetUiTapVariant(command);
            if (variant == 0)
            {
                GameCueBus.Emit(CueKind.UiTap, Vector2.zero);
                return;
            }

            GameCueBus.Emit(CueKind.UiTap, Vector2.zero, variant: variant);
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

        private static string GetRankDisplayName(YahtzeeRank rank)
        {
            switch (rank)
            {
                case YahtzeeRank.OnePair:
                    return "원페어";
                case YahtzeeRank.TwoPair:
                    return "투페어";
                case YahtzeeRank.Triple:
                    return "트리플";
                case YahtzeeRank.FullHouse:
                    return "풀하우스";
                case YahtzeeRank.Straight:
                    return "스트레이트";
                case YahtzeeRank.FourOfAKind:
                    return "포카드";
                case YahtzeeRank.Yahtzee:
                    return "야추";
                default:
                    return "꽝";
            }
        }

        private static string FormatSigned(int value)
        {
            return value >= 0 ? $"+{value:N0}" : value.ToString("N0");
        }

        private static void EnsureEventSystem()
        {
            var existing = FindFirstObjectByType<EventSystem>();
            if (existing != null)
            {
                if (existing.GetComponent<InputSystemUIInputModule>() == null)
                {
                    existing.gameObject.AddComponent<InputSystemUIInputModule>();
                }

                return;
            }

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();
        }

        private static GameObject FindChild(Transform root, string childName)
        {
            if (root == null)
            {
                return null;
            }

            for (var i = 0; i < root.childCount; i++)
            {
                var child = root.GetChild(i);
                if (child.name == childName)
                {
                    return child.gameObject;
                }

                var nested = FindChild(child, childName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static TextMeshProUGUI FindLabel(GameObject root, int index)
        {
            if (root == null)
            {
                return null;
            }

            var labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            return index >= 0 && index < labels.Length ? labels[index] : null;
        }

        private static TextMeshProUGUI FindFirstLabel(GameObject root)
        {
            return FindLabel(root, 0);
        }

        private void SetButtonLabel(string buttonName, string label)
        {
            if (canvas == null)
            {
                return;
            }

            var target = FindChild(canvas.transform, buttonName);
            var text = FindFirstLabel(target);
            if (text != null)
            {
                text.text = label;
            }
        }

        private void SetButtonLabelColor(string buttonName, Color color)
        {
            if (canvas == null)
            {
                return;
            }

            var target = FindChild(canvas.transform, buttonName);
            var text = FindFirstLabel(target);
            if (text != null)
            {
                text.color = color;
            }
        }

        private void CacheImageArray(string prefix, Image[] target)
        {
            for (var i = 0; i < target.Length; i++)
            {
                var child = FindChild(diceOverlayPanel != null ? diceOverlayPanel.transform : null, $"{prefix}{i}");
                target[i] = child != null ? child.GetComponent<Image>() : null;
            }
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            panel.GetComponent<Image>().color = color;
            return panel;
        }

        private static GameObject CreateRow(Transform parent)
        {
            var row = CreatePanel("Row", parent, new Color(0f, 0f, 0f, 0f));
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            row.AddComponent<LayoutElement>().preferredHeight = 90;
            return row;
        }

        private static TextMeshProUGUI AddStatCard(Transform parent, string name, string text)
        {
            var card = CreatePanel(name, parent, new Color(0.10f, 0.11f, 0.16f, 0.72f));
            var layoutElement = card.AddComponent<LayoutElement>();
            layoutElement.preferredHeight = 78;
            layoutElement.flexibleWidth = 1f;
            var label = AddLabel(card.transform, text, 22, TextAlignmentOptions.Center);
            label.enableAutoSizing = true;
            label.fontSizeMin = 14;
            label.fontSizeMax = 24;
            Stretch(label.GetComponent<RectTransform>(), 8, 8, 6, 6);
            return label;
        }

        private static TextMeshProUGUI AddLabel(Transform parent, string text, float size, TextAlignmentOptions alignment)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = new Color(0.94f, 0.96f, 0.98f);
            label.enableWordWrapping = true;
            label.raycastTarget = false;
            var layoutElement = go.AddComponent<LayoutElement>();
            layoutElement.preferredHeight = Mathf.Max(70, size * 2.6f);
            layoutElement.flexibleWidth = 1f;
            layoutElement.minWidth = 24f;
            Stretch(go.GetComponent<RectTransform>());
            return label;
        }

        private Image CreateDiceImage(Transform parent)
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

        private Image AddIcon(Transform parent, string name, Sprite sprite, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = sprite != null ? Color.white : new Color(1f, 1f, 1f, 0.12f);
            image.preserveAspect = true;
            var layout = go.AddComponent<LayoutElement>();
            layout.preferredWidth = size;
            layout.preferredHeight = size;
            layout.minWidth = size;
            return image;
        }

        private Button MakeIconButton(Transform parent, string name, Sprite sprite, Action action, Color color, float size, UiCommand command = UiCommand.None, int param = 0)
        {
            var go = CreatePanel(name, parent, color);
            ApplySprite(go.GetComponent<Image>(), sprite, color);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.onClick.AddListener(() => action?.Invoke());
            SetUiCommand(go, command, param);
            var layout = go.AddComponent<LayoutElement>();
            layout.preferredWidth = size;
            layout.preferredHeight = size;
            layout.minWidth = size;
            return button;
        }

        private Button MakeLobbyNavButton(Transform parent, string label, Sprite icon, Color color, bool selected = false, UiCommand command = UiCommand.None, int param = 0)
        {
            var go = CreatePanel(label, parent, color);
            ApplySprite(go.GetComponent<Image>(), selected && skin != null ? skin.BottomNavSelectedPanel : null, color);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.interactable = true;
            SetUiCommand(go, command, param);

            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 8;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
            AddIcon(go.transform, $"{label}Icon", icon, 42);
            var text = AddLabel(go.transform, GetButtonDisplayText(label), 18, TextAlignmentOptions.Center);
            text.enableAutoSizing = true;
            text.enableWordWrapping = false;
            text.fontSizeMin = 12;
            text.fontSizeMax = 20;
            var textLayout = text.GetComponent<LayoutElement>();
            if (textLayout != null)
            {
                textLayout.minWidth = 98f;
                textLayout.preferredWidth = 150f;
                textLayout.flexibleWidth = 1f;
            }
            return button;
        }

        private Button MakeButton(Transform parent, string label, Action action, Color color, UiCommand command = UiCommand.None, int param = 0)
        {
            var go = CreatePanel(label, parent, color);
            ApplySprite(go.GetComponent<Image>(), ResolveButtonSprite(label), color);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.onClick.AddListener(() => action?.Invoke());
            SetUiCommand(go, command, param);
            go.AddComponent<LayoutElement>().preferredHeight = 88;

            var text = AddLabel(go.transform, GetButtonDisplayText(label), 27, TextAlignmentOptions.Center);
            text.color = Color.white;
            Stretch(text.GetComponent<RectTransform>());
            return button;
        }

        private Sprite ResolveButtonSprite(string label)
        {
            if (skin == null)
            {
                return null;
            }

            switch (label)
            {
                case "<":
                    return skin.ButtonArrowLeft;
                case ">":
                    return skin.ButtonArrowRight;
                case "START RUN":
                case "START WAVE":
                    return skin.ButtonGameStart;
                case "GAMBLE 40":
                    return skin.ButtonRoll;
                case "ROLL TOWER":
                case "MERGE":
                case "ULTIMATE":
                    return skin.ButtonConfirm;
                case "RETRY":
                    return skin.GameOverRestartButton;
                case "HOME":
                    return skin.GameOverSecondaryButton;
                default:
                    return null;
            }
        }

        private static string GetButtonDisplayText(string label)
        {
            switch (label)
            {
                case "START RUN":
                case "PLAY":
                    return "\uAC8C\uC784 \uC2DC\uC791";
                case "COMMANDERS":
                    return "\uCEE4\uB9E8\uB354 \uAC15\uD654";
                case "LEADERBOARD":
                case "RANK":
                    return "\uC21C\uC704";
                case "LOBBY":
                case "HOME":
                    return "\uBA54\uC778 \uB85C\uBE44";
                case "ROLL TOWER":
                    return "\uD0C0\uC6CC \uC0DD\uC131";
                case "MERGE":
                    return "\uD569\uC131";
                case "GAMBLE 40":
                    return "\uB3C4\uBC15";
                case "START WAVE":
                    return "\uC804\uD22C \uC2DC\uC791";
                case "ULTIMATE":
                    return "\uAD81\uADF9\uAE30";
                case "RETRY":
                    return "\uB2E4\uC2DC \uC2DC\uC791";
                default:
                    return label;
            }
        }



        private static void ApplySlicedSprite(Image image, Sprite sprite, Color fallbackColor)
        {
            ApplySprite(image, sprite, fallbackColor);
            if (image != null && sprite != null)
            {
                image.type = Image.Type.Sliced;
            }
        }

        private static void ApplyAspectSprite(Image image, Sprite sprite, Color fallbackColor)
        {
            ApplySprite(image, sprite, fallbackColor);
            if (image != null)
            {
                image.preserveAspect = true;
            }
        }
        private static void ApplySprite(Image image, Sprite sprite, Color fallbackColor)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = sprite;
            image.color = sprite != null ? Color.white : fallbackColor;
            image.type = sprite != null && sprite.border != Vector4.zero
                ? Image.Type.Sliced
                : Image.Type.Simple;
            image.preserveAspect = false;
        }

        private static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }


        private void RefreshCurrencyHudAnchors(bool force)
        {
            if (!Application.isPlaying || manager == null || manager.ObjectPool == null || entityLayerPanel == null || runPanel == null)
            {
                return;
            }

            var currentScreenSize = new Vector2Int(Screen.width, Screen.height);
            if (!force && currentScreenSize == lastCurrencyAnchorScreenSize)
            {
                return;
            }

            var anchorRoot = currencyVfxLayerPanel != null
                ? currencyVfxLayerPanel.GetComponent<RectTransform>()
                : entityLayerPanel.GetComponent<RectTransform>();
            var goldCard = FindChild(runPanel.transform, "GoldCard");
            var bellCard = FindChild(runPanel.transform, "BellCard");
            var goldRect = goldCard != null ? goldCard.GetComponent<RectTransform>() : null;
            var bellRect = bellCard != null ? bellCard.GetComponent<RectTransform>() : null;
            if (anchorRoot == null || goldRect == null || bellRect == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            var goldWorld = goldRect.TransformPoint(goldRect.rect.center);
            var bellWorld = bellRect.TransformPoint(bellRect.rect.center);
            var goldAnchor = (Vector2)anchorRoot.InverseTransformPoint(goldWorld);
            var bellAnchor = (Vector2)anchorRoot.InverseTransformPoint(bellWorld);
            manager.ObjectPool.SetCurrencyHudAnchors(goldAnchor, bellAnchor);
            lastCurrencyAnchorScreenSize = currentScreenSize;
        }


        private void RefreshCurrencyHudAnchorsIfNeeded()
        {
            if (lastCurrencyAnchorScreenSize.x != Screen.width || lastCurrencyAnchorScreenSize.y != Screen.height)
            {
                RefreshCurrencyHudAnchors(false);
            }
        }


        private void EnsureInGameHudCurrencyBellCard()
        {
            var topBar = FindChild(runPanel != null ? runPanel.transform : null, "TopResourceBar");
            if (topBar == null || topBar.transform.Find(InGameHudZoneAMarkerName) != null)
            {
                return;
            }

            var goldPanel = FindChild(topBar.transform, "GoldPanel");
            if (goldPanel == null)
            {
                return;
            }

            var bellPanel = FindChild(topBar.transform, "BellPanel");
            if (bellPanel == null)
            {
                var goldRect = goldPanel.GetComponent<RectTransform>();
                if (goldRect == null)
                {
                    return;
                }

                var totalWidth = Mathf.Max(150f, goldRect.sizeDelta.x);
                var gap = 8f;
                var bellWidth = Mathf.Clamp(totalWidth * 0.37f, 72f, 90f);
                var goldWidth = totalWidth - gap - bellWidth;
                var left = goldRect.anchoredPosition.x - totalWidth * 0.5f;
                var goldCenter = left + goldWidth * 0.5f;
                var bellCenter = left + goldWidth + gap + bellWidth * 0.5f;
                Place(goldRect, goldCenter, goldRect.anchoredPosition.y, goldWidth, goldRect.sizeDelta.y);

                var goldIconObject = FindChild(goldPanel.transform, "GoldIcon");
                var goldIconRect = goldIconObject != null ? goldIconObject.GetComponent<RectTransform>() : null;
                if (goldIconRect != null)
                {
                    var iconSize = Mathf.Min(44f, goldWidth * 0.31f);
                    Place(goldIconRect, -goldWidth * 0.29f, 0f, iconSize, iconSize);
                }

                var goldCard = FindChild(goldPanel.transform, "GoldCard");
                var goldCardRect = goldCard != null ? goldCard.GetComponent<RectTransform>() : null;
                if (goldCardRect != null)
                {
                    Place(goldCardRect, goldWidth * 0.17f, 0f, goldWidth * 0.56f, 52f);
                }

                bellPanel = AddPixelPanel(topBar.transform, "BellPanel", bellCenter, goldRect.anchoredPosition.y, bellWidth, goldRect.sizeDelta.y,
                    new Color(0.02f, 0.025f, 0.03f, 0.92f), skin != null ? skin.InGameHudScorePanel : null);
                var bellIconSize = Mathf.Min(42f, bellWidth * 0.46f);
                AddPixelImage(bellPanel.transform, "BellIcon", skin != null ? skin.InGameHudSilverBellIcon : null,
                    -bellWidth * 0.21f, 0f, bellIconSize, bellIconSize, Color.white, true);
                bellText = AddPixelText(bellPanel.transform, "BellCard", "0", bellWidth * 0.25f, 0f,
                    bellWidth * 0.38f, 52f, 27f, CreamText(), TextAlignmentOptions.Center);
                bellPanel.transform.SetSiblingIndex(goldPanel.transform.GetSiblingIndex() + 1);

#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    EditorUtility.SetDirty(this);
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
                }
#endif
            }
            else
            {
                var bellIconObject = FindChild(bellPanel.transform, "BellIcon");
                var bellIcon = bellIconObject != null ? bellIconObject.GetComponent<Image>() : null;
                if (bellIcon != null && skin != null && skin.InGameHudSilverBellIcon != null)
                {
                    bellIcon.sprite = skin.InGameHudSilverBellIcon;
                    bellIcon.color = Color.white;
                    bellIcon.preserveAspect = true;
                }

                bellText = FindFirstLabel(FindChild(bellPanel.transform, "BellCard"));
            }
            var currencyCardLayoutChanged = false;
            var fittedGoldCard = FindChild(goldPanel.transform, "GoldCard");
            var fittedGoldCardRect = fittedGoldCard != null ? fittedGoldCard.GetComponent<RectTransform>() : null;
            var fittedGoldPanelRect = goldPanel.GetComponent<RectTransform>();
            if (fittedGoldCardRect != null && fittedGoldPanelRect != null)
            {
                var desiredWidth = fittedGoldPanelRect.sizeDelta.x * 0.56f;
                if (!Mathf.Approximately(fittedGoldCardRect.sizeDelta.x, desiredWidth))
                {
                    Place(fittedGoldCardRect, fittedGoldPanelRect.sizeDelta.x * 0.17f, fittedGoldCardRect.anchoredPosition.y,
                        desiredWidth, fittedGoldCardRect.sizeDelta.y);
                    currencyCardLayoutChanged = true;
                }
            }

            goldText = FindFirstLabel(fittedGoldCard);
            currencyCardLayoutChanged |= ConfigureCurrencyCounterText(goldText);
            currencyCardLayoutChanged |= ConfigureCurrencyCounterText(bellText);

#if UNITY_EDITOR
            if (!Application.isPlaying && currencyCardLayoutChanged)
            {
                EditorUtility.SetDirty(this);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
#endif
        }


        private static bool ConfigureCurrencyCounterText(TextMeshProUGUI text)
        {
            if (text == null)
            {
                return false;
            }

            var changed = !text.enableAutoSizing
                || !Mathf.Approximately(text.fontSizeMin, 24f)
                || !Mathf.Approximately(text.fontSizeMax, 27f);
            if (!changed)
            {
                return false;
            }

            text.enableAutoSizing = true;
            text.fontSizeMin = 24f;
            text.fontSizeMax = 27f;
            return true;
        }


        private void EnsureCurrencyVfxLayer()
        {
            var root = runPanel != null ? runPanel.transform.parent : canvas != null ? canvas.transform : null;
            if (root == null)
            {
                return;
            }

            if (currencyVfxLayerPanel == null)
            {
                currencyVfxLayerPanel = FindChild(root, "CurrencyVfxLayer");
            }

            if (currencyVfxLayerPanel == null)
            {
                currencyVfxLayerPanel = new GameObject("CurrencyVfxLayer", typeof(RectTransform), typeof(CanvasGroup));
                currencyVfxLayerPanel.transform.SetParent(root, false);
                Stretch(currencyVfxLayerPanel.GetComponent<RectTransform>());
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    EditorUtility.SetDirty(this);
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
                }
#endif
            }

            var canvasGroup = currencyVfxLayerPanel.GetComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            canvasGroup.ignoreParentGroups = false;
        }
    }
}
