using BigInteger = System.Numerics.BigInteger;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;
using static ChaosDice.CommanderQueries;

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

        
        internal const float DRAW_READY_GLOW_DURATION = 0.6f;
        private const string CanvasVersionMarkerName = "_GameOverWaveSplit_v1";

        [SerializeField] private GameLoopManager manager;
        [SerializeField] private ChaosDiceUiSkin skin;
        private SettingsScreen settingsScreen;
        private ChuruScreen churuScreen;
        private CombatHud combatHud;
        private TowerUpgradeScreen towerUpgradeScreen;
        private ProfileScreen profileScreen;
        private AvatarPickerScreen avatarPickerScreen;
        private LeaderboardScreen leaderboardScreen;
        private FriendScreen friendScreen;
        private CommanderScreen commanderScreen;
        private DiceGambleScreen diceGambleScreen;
        [SerializeField] private GambleSettlementView gambleSettlementView;
        private RuleCardScreen ruleCardScreen;
        private GameObject leaderboardPanel;
        private bool leaderboardShowingFriends;

        private DiceGambleScreen DiceGamble =>
            diceGambleScreen ??= new DiceGambleScreen(
                () => skin,
                () => manager,
                () => runPanel,
                () => canvas,
                () => overlayPrepRerolls,
                value => overlayPrepRerolls = value,
                StartCoroutine,
                StopCoroutine,
                SetButtonInteractable,
                GetRankDisplayName,
                CacheImageArray,
                ConfigureDiceActionButtonPressFeedback,
                () => gambleSettlementView);

        private GameObject diceOverlayPanel
        {
            get => DiceGamble.DiceOverlayPanel;
            set => DiceGamble.DiceOverlayPanel = value;
        }

        private Image[] gambleDiceImages
        {
            get => DiceGamble.GambleDiceImages;
            set => DiceGamble.GambleDiceImages = value;
        }

        private GameObject mockupDiceOverlayPanel
        {
            get => DiceGamble.MockupDiceOverlayPanel;
            set => DiceGamble.MockupDiceOverlayPanel = value;
        }

        private TextMeshProUGUI gambleText
        {
            get => DiceGamble.GambleText;
            set => DiceGamble.GambleText = value;
        }

        private void OpenDiceOverlay()
        {
            DiceGamble.OpenDiceOverlay();
        }
        private void CloseDiceOverlay() => DiceGamble.CloseDiceOverlay();
        private void RollDiceOverlay() => DiceGamble.RollDiceOverlay();
        private void ConfirmDiceOverlay() => DiceGamble.ConfirmDiceOverlay();

        private void RollDicePreview() => DiceGamble.RollDicePreview();
        private void ConfirmMockupDiceOverlay() => DiceGamble.ConfirmMockupDiceOverlay();
        private void ToggleOverlayDie(int index) => DiceGamble.ToggleOverlayDie(index);
        private void SelectDiceStake(BigInteger stake) => DiceGamble.SelectDiceStake(stake);
        private void SelectDiceStakePreset(int preset) => DiceGamble.SelectDiceStakePreset(preset);
        private void AdjustDiceStake(int delta) => DiceGamble.AdjustDiceStake(delta);

        private void RetrofitDiceOverlayVisuals() => DiceGamble.RetrofitDiceOverlayVisuals();
        private void CancelDiceRollPresentation() => DiceGamble.CancelDiceRollPresentation();
        private void CancelDiceSuccessPresentation() => DiceGamble.CancelSuccessPresentation();

        private void CacheDiceOverlayReferences() => DiceGamble.CacheDiceOverlayReferences();
        private void BindDiceOverlayInputs() => DiceGamble.BindDiceOverlayInputs();


        private RuleCardScreen RuleCard =>
            ruleCardScreen ??= new RuleCardScreen(
                () => skin, () => manager, () => canvas, () => rulePanel,
                () => ruleText, value => ruleText = value,
                AugmentFamilySprite, MakeButton, SetButtonLabel);


        private void RefreshRule() => RuleCard.RefreshRule();
        private GameObject FindRuleCard(int index) => RuleCard.FindRuleCard(index);
        private void RefreshRuleChoice(int index) => RuleCard.RefreshRuleChoice(index);
        private static void SetRuleRefreshButtonState(GameObject refresh, bool interactable) =>
            RuleCardScreen.SetRuleRefreshButtonState(refresh, interactable);
        private static string GetRuleRefreshButtonName(int index) =>
            RuleCardScreen.GetRuleRefreshButtonName(index);
        private static string GetRuleCardName(int index) => RuleCardScreen.GetRuleCardName(index);
        private static string GetRuleTierName(RuleTier tier) => RuleCardScreen.GetRuleTierName(tier);
        private static string GetRuleSynergyTagDisplayName(SynergyTag tag) =>
            RuleCardScreen.GetRuleSynergyTagDisplayName(tag);
        private void RefreshRuleCardSprites(int index, GameObject card, string tierName, RuleDefinition rule) =>
            RuleCard.RefreshRuleCardSprites(index, card, tierName, rule);
        private ProfileScreen Profile =>
            profileScreen ??= new ProfileScreen(
                () => skin,
                () => manager,
                () => canvas,
                () => inGameProfileOverlayPanel,
                value => inGameProfileOverlayPanel = value,
                () => diceOverlayPanel,
                () => rulePanel,
                () => avatarPickerPanel,
                () => settingsOverlayPanel,
                () => selectedCommanderIndex,
                () => combatHud,
                AugmentFamilySprite,
                BindButtonActions,
                ConfigureDisabledSocialEntry,
                CreateDimOverlay,
                GetRuleTierName,
                GetRuleSynergyTagDisplayName,
                HideMockupOverlays,
                InitializeCombatHud,
                RefreshAvatarSurfaces);

        private GameObject profileOverlayPanel
        {
            get => Profile.ProfileOverlayPanel;
            set => Profile.ProfileOverlayPanel = value;
        }

        private void RefreshProfileOverlay() => Profile.RefreshProfileOverlay();
        private void UpdateProfileOverlayInput() => Profile.UpdateProfileOverlayInput();

        private void RefreshInGameProfileOverlay() => Profile.RefreshInGameProfileOverlay();
        private void ApplyInGameProfileTypography() => Profile.ApplyInGameProfileTypography();
        private void ApplyRunInfoLayoutV2() => Profile.ApplyRunInfoLayoutV2();
        private void OpenInGameProfileOverlay() => Profile.OpenInGameProfileOverlay();
        private void CloseInGameProfileOverlay() => Profile.CloseInGameProfileOverlay();
        private void SetInGameProfileTab(int tab) => Profile.SetInGameProfileTab(tab);

        private RectTransform RetrofitRunInfoVisuals() => Profile.RetrofitRunInfoVisuals();

        private AvatarPickerScreen AvatarPicker =>
            avatarPickerScreen ??= new AvatarPickerScreen(
                () => skin,
                () => profileOverlayPanel,
                () => commanderPanel,
                () => leaderboardPanel,
                () => settingsOverlayPanel);

        private GameObject avatarPickerPanel
        {
            get => AvatarPicker.AvatarPickerPanel;
            set => AvatarPicker.AvatarPickerPanel = value;
        }

        private void RefreshAvatarSurfaces() => AvatarPicker.RefreshAvatarSurfaces();
        private void OpenAvatarPicker() => AvatarPicker.OpenAvatarPicker();
        private void CloseAvatarPicker() => AvatarPicker.CloseAvatarPicker();
        private void SelectAvatarCell(int index) => AvatarPicker.SelectAvatarCell(index);
        private void ApplyAvatarSelection() => AvatarPicker.ApplyAvatarSelection();
        private void UpdateAvatarPickerInput() => AvatarPicker.UpdateAvatarPickerInput();

        private LeaderboardScreen Leaderboard =>
            leaderboardScreen ??= new LeaderboardScreen(
                () => skin,
                () => leaderboardPanel,
                () => leaderboardShowingFriends,
                value => leaderboardShowingFriends = value,
                value => activeLobbyScreen = value,
                () => socialRequestCount,
                LobbyScreenLeaderboard,
                SocialFriendFeaturesEnabled,
                ApplyMockupScreenRuntimeVisibility,
                ShowSocialFeatureNotice,
                RefreshAvatarSurfaces,
                AddSizedBottomNav);

        private void ShowLeaderboardScreen() => Leaderboard.ShowLeaderboardScreen();
        private void ShowGlobalLeaderboard() => Leaderboard.ShowGlobalLeaderboard();
        private void ShowFriendsLeaderboard() => Leaderboard.ShowFriendsLeaderboard();

        private void EnsureLeaderboardRowsVisible() => Leaderboard.EnsureLeaderboardRowsVisible();
        private void AddLeaderboardRankRow(Transform parent, int rank, string nickname, int wave, string action, int portraitIndex, float y) =>
            Leaderboard.AddLeaderboardRankRow(parent, rank, nickname, wave, action, portraitIndex, y);
        private void RefreshLeaderboardScope() => Leaderboard.RefreshLeaderboardScope();

        private FriendScreen Friend =>
            friendScreen ??= new FriendScreen(
                () => skin,
                () => leaderboardPanel,
                () => selectedCommanderIndex,
                () => manager,
                () => canvas,
                SocialFriendFeaturesEnabled,
                BindButtonActions,
                RefreshMainLobbyNotificationBadgeVisualV2,
                EnsureCommanderUpgradeRoster);

        private GameObject friendAddPanel
        {
            get => Friend.FriendAddPanel;
            set => Friend.FriendAddPanel = value;
        }

        private GameObject friendRequestPanel
        {
            get => Friend.FriendRequestPanel;
            set => Friend.FriendRequestPanel = value;
        }

        private int socialRequestCount => Friend.SocialRequestCount;

        private void RefreshFriendRequestInbox() => Friend.RefreshFriendRequestInbox();
        private void UpgradeCurrentCommander() => Friend.UpgradeCurrentCommander();
        private void RespondFriendRequest(int requestIndex) => Friend.RespondFriendRequest(requestIndex);


        private void AddFriendRequestInboxRow(Transform parent, string nickname, string code, int portraitIndex, int requestIndex, float y) =>
            Friend.AddFriendRequestInboxRow(parent, nickname, code, portraitIndex, requestIndex, y);

        private CommanderScreen Commander =>
            commanderScreen ??= new CommanderScreen(
                () => skin,
                () => manager,
                () => commanderPanel,
                () => churuScreen,
                () => socialRequestCount,
                value => activeLobbyScreen = value,
                LobbyScreenCommanderUpgrade,
                LobbySelectedPointerName,
                BindButtonActions,
                RefreshLobbySilverBellAmountLabels,
                TryCloneMainLobbyTopResourceBar,
                ApplyMockupScreenRuntimeVisibility,
                AddSizedBottomNav,
                AbilityIconSprite,
                MarkLobbyVisualV2Dirty);

        private GameObject commanderUpgradePanel
        {
            get => Commander.CommanderUpgradePanel;
            set => Commander.CommanderUpgradePanel = value;
        }

        private GameObject commanderDetailUpgradeOverlayPanel
        {
            get => Commander.CommanderDetailUpgradeOverlayPanel;
            set => Commander.CommanderDetailUpgradeOverlayPanel = value;
        }

        private void ShowCommanderUpgradeScreen() => Commander.ShowCommanderUpgradeScreen();


        private void OpenCommanderDetailUpgrade(int commanderIndex) => Commander.OpenCommanderDetailUpgrade(commanderIndex);
        private void UpgradeCommanderDetailBranch(string branchId, int silverBellCost) =>
            Commander.UpgradeCommanderDetailBranch(branchId, silverBellCost);
        private void ResetCommanderDetailUpgrade() => Commander.ResetCommanderDetailUpgrade();
        private void EnsureCommanderUpgradeRoster() => Commander.EnsureCommanderUpgradeRoster();

        private void SetCommanderDetailTrack(bool ultimate) => Commander.SetCommanderDetailTrack(ultimate);
        private void UpgradeCommanderDetailBranchV2(int branchIndex) => Commander.UpgradeCommanderDetailBranchV2(branchIndex);
        private void OpenCommanderTrackResetConfirmation() => Commander.OpenCommanderTrackResetConfirmation();
        private void CloseCommanderTrackResetConfirmation() => Commander.CloseCommanderTrackResetConfirmation();
        private void ResetCommanderDetailTrackV2() => Commander.ResetCommanderDetailTrackV2();
        private void EnsureMainLobbyVisualV2() => Commander.EnsureMainLobbyVisualV2();
        private void EnsureCommanderRosterVisualV2() => Commander.EnsureCommanderRosterVisualV2();
        private void EnsureCommanderDetailVisualV2() => Commander.EnsureCommanderDetailVisualV2();
        private bool EnsureLobbyNotificationBadgeVisualV2(Transform lobby) =>
            Commander.EnsureLobbyNotificationBadgeVisualV2(lobby);
        private void RefreshMainLobbyNotificationBadgeVisualV2() => Commander.RefreshMainLobbyNotificationBadgeVisualV2();

        private void MarkLobbyVisualV2Dirty(bool changed)
        {
#if UNITY_EDITOR
            if (changed && !Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
#endif
        }

        private TowerUpgradeScreen TowerUpgrade =>
            towerUpgradeScreen ??= new TowerUpgradeScreen(
                skin,
                manager,
                () => runPanel,
                () => transform,
                AbilityIconSprite);

        private void UpdateTowerUpgradeSellInput() => TowerUpgrade.UpdateTowerUpgradeSellInput();

        private void CacheBoardUpgradeUiOnly() => TowerUpgrade.CacheBoardUpgradeUiOnly();
        private void RefreshBoardUpgradeUi() => TowerUpgrade.RefreshBoardUpgradeUi();
        internal void RetrofitTowerUpgradeOverlayForEditor() =>
            TowerUpgrade.RetrofitTowerUpgradeOverlayForEditor();

        private readonly Dictionary<Button, string> churuReadyButtonLabels = new Dictionary<Button, string>();
        private readonly Dictionary<Button, Color> churuReadyButtonColors = new Dictionary<Button, Color>();
        private readonly Dictionary<Button, Color> churuReadyButtonLabelColors = new Dictionary<Button, Color>();

        private Canvas canvas;
        private TextMeshProUGUI draftCostLabel;
        private GameObject commanderPanel;
        private GameObject runPanel;
        private GameObject entityLayerPanel;
        private GameObject currencyVfxLayerPanel;
        private GameObject placementAreaPanel;
        private Image placementAreaImage;
        private GameObject baseBoundaryPanel;
        private GameObject outlinedBaseBoundaryPanel;
        private GameObject rulePanel;
        private GameObject inGameProfileOverlayPanel;
        private GameObject gameOverPanel;
        private GameObject debugStatePanel;
        private TextMeshProUGUI commanderName;
        private TextMeshProUGUI commanderDetails;
        private TextMeshProUGUI commanderStyleText;
        private TextMeshProUGUI commanderBestRecordText;
        private TextMeshProUGUI lobbySilverBellText;
        private TextMeshProUGUI lobbyProfileNameText;
        private string lobbyProfileDefaultName;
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
        private TextMeshProUGUI payoutTableText;
        private TextMeshProUGUI ruleText;
        private TextMeshProUGUI gameOverText;
        private TextMeshProUGUI gameOverWaveCountText;
        private TextMeshProUGUI gameOverBestWaveCountText;
        private TextMeshProUGUI gameOverKillsText;
        private TextMeshProUGUI gameOverGamblesText;
        private TextMeshProUGUI gameOverTimeText;
        private GameObject gameOverNewRecordRibbon;
        private System.Numerics.BigInteger gameOverCountupTarget;
        private float gameOverCountupStartedAt;
        private bool gameOverCountupActive;
        private TextMeshProUGUI debugStateText;
        private int selectedCommanderIndex;
        private CommanderLobbyIdlePlayer commanderLobbyIdlePlayer;
        private int overlayPrepRerolls;

        private bool restoredSavedCommanderSelection;
        private bool balanceUiInitialized;
        private bool loggedMissingManager;
        private bool bootUiInitialized;
        private int pendingCommanderRunIndex = -1;
        private UiRefreshArea pendingRefreshAreas;
        
        private Coroutine drawReadyGlowCoroutine;
        private Image drawReadyGlowImage;
private Vector2Int lastCurrencyAnchorScreenSize = new Vector2Int(-1, -1);

        private void Awake()
        {
            ResolveDependencies();
            if (!Application.isPlaying)
            {
                return;
            }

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
            AccountSessionEvents.Authenticated += HandleAccountAuthenticated;
            AccountSessionEvents.Ready += HandleNicknameReady;
            combatHud?.BindRuleFeedbackEvents();
            combatHud?.BindScreenVfxEvents();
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
            CancelDiceSuccessPresentation();
            StopDrawReadyGlow();
            combatHud?.CancelScreenVfx();

            GameLoopManager.OnStateChanged -= HandleStateChanged;
            GameLoopManager.OnSnapshotChanged -= HandleSnapshotChanged;
            GameLoopManager.OnBootCompleted -= HandleBootCompleted;
            AccountSessionEvents.Authenticated -= HandleAccountAuthenticated;
            AccountSessionEvents.Ready -= HandleNicknameReady;
            combatHud?.UnbindRuleFeedbackEvents();
            combatHud?.UnbindScreenVfxEvents();
            balanceUiInitialized = false;
            bootUiInitialized = false;
            pendingCommanderRunIndex = -1;
            pendingRefreshAreas = UiRefreshArea.None;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && Application.isPlaying)
            {
                diceGambleScreen?.SuspendSettlementPresentation();
            }
            else if (!paused) diceGambleScreen?.ResumeSettlementPresentation();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!Application.isPlaying) return;
            if (!focused) diceGambleScreen?.SuspendSettlementPresentation();
            else diceGambleScreen?.ResumeSettlementPresentation();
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

        private void Update()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            combatHud?.Update();
            diceGambleScreen?.UpdateSettlementPresentation(Time.unscaledDeltaTime);
        }

        private void LateUpdate()
                {
                    if (!Application.isPlaying)
                    {
                        return;
                    }

                    RefreshCurrencyHudAnchorsIfNeeded();
                    combatHud?.UpdateUltimateReadyPulse();
                    combatHud?.UpdateDangerVignette();
                    if (manager != null && manager.IsPaused)
                    {
                        combatHud?.CancelScreenVfx();
                    }
                    UpdateNextWaveBadgePulse();
                    churuScreen?.UpdateChuruUi();
                    UpdateProfileOverlayInput();
                    UpdateAvatarPickerInput();
                     UpdateTowerUpgradeSellInput();
                     UpdateGameOverCountup();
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
            combatHud?.HandleRuleFeedbackStateChanged(state);
            diceGambleScreen?.CancelSuccessPresentation();
            if (state == GameState.GameOver && manager != null && manager.Score != null)
            {
                gameOverCountupTarget = manager.Score.WavesSurvived;
                gameOverCountupStartedAt = Time.unscaledTime;
                gameOverCountupActive = gameOverCountupTarget > 0;
                // Resolve the current result subtree and publish the final run values
                // before its visibility changes, even when no score changed this frame.
                CacheGameOverReferences();
                RefreshGameOver();
            }
            else if (state != GameState.GameOver)
            {
                gameOverCountupActive = false;
            }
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
            if (Application.isPlaying && baseBoundaryPanel != null && outlinedBaseBoundaryPanel != baseBoundaryPanel)
            {
                CombatScreenVfx.ApplyBaseBoundaryLabelOutline(baseBoundaryPanel);
                outlinedBaseBoundaryPanel = baseBoundaryPanel;
            }
            combatHud.EnsureScreenVfxLayers();
            ApplyEntityLayerOrder();
            BindEntityLayerRuntimeReferences();
            if (Application.isPlaying && manager != null && manager.IsBootReady)
            {
                BindButtonActions();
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
            CacheDiceOverlayReferences();
            rulePanel = FindChild(canvas.transform, "RuleDraft");
            gameOverPanel = FindChild(canvas.transform, "GameOver");
            CacheMockupScreens();
            InitializeChuruScreen();
            churuScreen.InvalidateChuruUiReferenceCache();

            inGameProfileOverlayPanel = FindChild(canvas.transform, "InGameProfileOverlay");
            debugStatePanel = FindChild(canvas.transform, "DebugStateOverlay");
            debugStateText = FindFirstLabel(FindChild(debugStatePanel != null ? debugStatePanel.transform : null, "DebugStateText"));
            var commanderRoot = commanderPanel != null ? commanderPanel.transform : null;
            var commanderCard = FindChild(commanderRoot, "CommanderCard");
            commanderName = FindFirstLabel(FindChild(commanderRoot, "CharacterName")) ?? FindFirstLabel(commanderCard);
            var lobbyProfile = FindChild(commanderRoot, "LobbyProfile");
            lobbyProfileNameText = FindFirstLabel(FindChild(lobbyProfile != null ? lobbyProfile.transform : null, "ProfileName"));
            if (lobbyProfileNameText != null && lobbyProfileDefaultName == null)
                lobbyProfileDefaultName = lobbyProfileNameText.text;
            if (lobbyProfileNameText != null)
            {
                lobbyProfileNameText.enableAutoSizing = true;
                lobbyProfileNameText.fontSizeMin = 14f;
                lobbyProfileNameText.textWrappingMode = TextWrappingModes.NoWrap;
            }
            var commanderStyleBadge = FindChild(commanderRoot, "CharacterStyleBadge")
                                      ?? FindChild(commanderRoot, "CharacterStyle");
            commanderStyleText = FindFirstLabel(commanderStyleBadge);
            commanderBestRecordText = FindFirstLabel(FindChild(commanderRoot, "CharacterBestRecord"));
            commanderDetails = commanderStyleText ?? FindLabel(commanderCard, 1);
            lobbySilverBellText = FindFirstLabel(FindChild(commanderRoot, "LobbySilverBellAmount"));
            var fullBody = FindChild(commanderRoot, "CharacterFullBody");
            commanderFullBodyImage = fullBody != null ? fullBody.GetComponent<Image>() : null;
            commanderLobbyIdlePlayer = fullBody != null ? fullBody.GetComponent<CommanderLobbyIdlePlayer>() : null;
            commanderFullBodyFallbackText = FindFirstLabel(FindChild(commanderRoot, "CharacterImageFallback"));
            var runRoot = runPanel != null ? runPanel.transform : null;
            var actionBar = FindChild(runRoot, "Buttons");
            var actionBarRoot = actionBar != null ? actionBar.transform : null;
            var draftButton = FindChild(actionBarRoot, "ROLL TOWER");
            var drawCostPanel = FindChild(draftButton != null ? draftButton.transform : null, "DrawCostPanel");
            var drawCostTextRoot = FindChild(drawCostPanel != null ? drawCostPanel.transform : null, "DrawCostText");
            draftCostLabel = FindFirstLabel(drawCostTextRoot);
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
            payoutTableText = FindFirstLabel(FindChild(runPanel != null ? runPanel.transform : null, "PayoutTable"));
            ruleText = FindFirstLabel(FindChild(rulePanel != null ? rulePanel.transform : null, "RuleSubtitle")) ?? FindLabel(rulePanel, 1);
            CacheGameOverReferences();

            InitializeCombatHud();
            RefreshAvatarSurfaces();
        }

        private void CacheGameOverReferences()
        {
            gameOverText = FindFirstLabel(FindChild(gameOverPanel != null ? gameOverPanel.transform : null, "WaveResult"));
            gameOverWaveCountText = FindFirstLabel(FindChild(gameOverPanel != null ? gameOverPanel.transform : null, "WaveCount"));
            var gameOverRoot = gameOverPanel != null ? gameOverPanel.transform : null;
            gameOverNewRecordRibbon = FindChild(gameOverRoot, "NewRecordRibbon");
            gameOverBestWaveCountText = FindFirstLabel(FindChild(gameOverRoot, "BestWaveCount"));
            var summaryRoot = FindChild(gameOverRoot, "RunSummaryPanel")?.transform;
            gameOverKillsText = FindFirstLabel(FindChild(FindChild(summaryRoot, "Kills")?.transform, "Value"));
            gameOverGamblesText = FindFirstLabel(FindChild(FindChild(summaryRoot, "Dice")?.transform, "Value"));
            gameOverTimeText = FindFirstLabel(FindChild(FindChild(summaryRoot, "Time")?.transform, "Value"));
            if (gameOverText == null)
            {
                gameOverText = FindLabel(gameOverPanel, 1);
            }
        }

        private void MarkRuleFeedbackOwnerDirty()
        {
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        private void InitializeCombatHud()
        {
            if (combatHud != null)
            {
                return;
            }

            var ultimateRingWidget = new UltimateRingWidget(
                () => runPanel,
                ultimateRingFill,
                ultimateRingBackground,
                ultimateReadyGlow,
                Profile.InGameProfileReadyRect);
            var screenVfx = new CombatScreenVfx(
                () => skin,
                () => manager,
                () => canvas,
                () => runPanel,
                () => baseHpFill,
                StartCoroutine,
                StopCoroutine,
                GetRankDisplayName,
                () => baseBoundaryPanel);
            screenVfx.SetDrawReadyGlowRequester(RequestDrawReadyGlow);
            var ruleFeedback = new CombatRuleFeedback(
                AugmentFamilySprite,
                () => canvas,
                FindRuleCard,
                () => manager,
                MarkRuleFeedbackOwnerDirty,
                () => rulePanel,
                () => skin,
                () => commanderPortraitImage);
            combatHud = new CombatHud(
                () => skin,
                () => manager,
                () => canvas,
                () => runPanel,
                () => entityLayerPanel,
                () => baseHpFill,
                ultimateRingWidget,
                screenVfx,
                ruleFeedback,
                RetrofitRunInfoVisuals,
                RetrofitDiceOverlayVisuals);
        }

private void RequestDrawReadyGlow()
        {
            if (!Application.isPlaying || runPanel == null) return;

            var actionBar = FindChild(runPanel.transform, "Buttons");
            var drawButton = FindChild(actionBar != null ? actionBar.transform : null, "ROLL TOWER");
            if (drawButton == null) return;

            var glowObject = FindChild(drawButton.transform, "DrawReadyGlow");
            if (glowObject == null)
            {
                glowObject = new GameObject(
                    "DrawReadyGlow",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                glowObject.transform.SetParent(drawButton.transform, false);
                glowObject.transform.SetAsFirstSibling();

                var rect = glowObject.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(-6f, -6f);
                rect.offsetMax = new Vector2(6f, 6f);

                var source = drawButton.GetComponent<Image>();
                var createdImage = glowObject.GetComponent<Image>();
                createdImage.sprite = source != null ? source.sprite : ChaosVisuals.CircleSprite;
                createdImage.type = source != null ? source.type : Image.Type.Simple;
                createdImage.preserveAspect = false;
                createdImage.raycastTarget = false;
                createdImage.color = Color.clear;
            }

            var glow = glowObject.GetComponent<Image>();
            if (glow == null) return;

            StopDrawReadyGlow();
            drawReadyGlowImage = glow;
            drawReadyGlowImage.gameObject.SetActive(true);
            drawReadyGlowImage.rectTransform.localScale = Vector3.one;
            drawReadyGlowCoroutine = StartCoroutine(RunDrawReadyGlow());
        }

        private IEnumerator RunDrawReadyGlow()
        {
            var reducedMotion = SaveManager.LoadReducedMotion();
            var elapsed = 0f;
            while (elapsed < DRAW_READY_GLOW_DURATION)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / DRAW_READY_GLOW_DURATION);
                var pulse = Mathf.Sin(t * Mathf.PI);
                var color = new Color(1f, 0.82f, 0.18f, Mathf.Lerp(0.18f, 0.72f, pulse));
                drawReadyGlowImage.color = color;
                if (!reducedMotion)
                    drawReadyGlowImage.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.08f, pulse);
                yield return null;
            }

            if (drawReadyGlowImage != null)
            {
                drawReadyGlowImage.color = Color.clear;
                drawReadyGlowImage.rectTransform.localScale = Vector3.one;
                drawReadyGlowImage.gameObject.SetActive(false);
            }
            drawReadyGlowCoroutine = null;
        }

        private void StopDrawReadyGlow()
        {
            if (drawReadyGlowCoroutine != null)
            {
                StopCoroutine(drawReadyGlowCoroutine);
                drawReadyGlowCoroutine = null;
            }

            if (drawReadyGlowImage != null)
            {
                drawReadyGlowImage.color = Color.clear;
                drawReadyGlowImage.rectTransform.localScale = Vector3.one;
                drawReadyGlowImage.gameObject.SetActive(false);
            }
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

                    churuScreen?.CacheChuruUiReferences();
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

                    churuScreen?.BindChuruNapPopoverActions();
                    settingsScreen.BindSettingsOverlayActions();
                    BindDiceOverlayInputs();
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





        private void ApplyEntityLayerOrder()
                {
                    if (!Application.isPlaying)
                    {
                        return;
                    }

                    ConfigureLayerCanvas(entityLayerPanel, 20, true);
                    ConfigureLayerCanvas(runPanel, 40, true);
                    ConfigureLayerCanvas(combatHud?.DangerVignetteLayerPanel, 44, false);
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
                    ConfigureLayerCanvas(combatHud?.ScreenVfxLayerPanel, 54, false);
                    ConfigureLayerCanvas(settingsOverlayPanel, 55, true);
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
                areas |= UiRefreshArea.Profile | UiRefreshArea.GameOver;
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
                churuScreen?.RefreshLobbyChuruAmountLabels();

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
                
            StopDrawReadyGlow();
                combatHud?.CancelScreenVfx();
            }

            ApplyMockupScreenRuntimeVisibility(manager.State);
        }



        /// <summary>
        /// Applies visibility defaults only immediately after Build creates a brand-new canvas.
        /// This must never run against an existing baked canvas.
        /// </summary>

        private void RefreshCommander()
                {
                    RefreshLobbyProfileName();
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
                        var animated = Application.isPlaying && commanderLobbyIdlePlayer != null && commanderLobbyIdlePlayer.Bind(
                            commander.CommanderId == 0 && nap == null && skin != null ? skin.DaebakLobbyIdle : null);
                        if (!animated)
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

                    churuScreen?.RefreshLobbyChuruAmountLabels();
                }

        private void RefreshLobbyProfileName()
        {
            if (lobbyProfileNameText != null)
                lobbyProfileNameText.text = AccountSessionEvents.IsRankEligible
                    ? AccountSessionEvents.Nickname : lobbyProfileDefaultName;
        }

        private void HandleNicknameReady()
        {
            RefreshLobbyProfileName();
            RefreshProfileOverlay();
        }

        private void HandleAccountAuthenticated()
        {
            RefreshLobbyProfileName();
            RefreshProfileOverlay();
        }

        private CommanderProfile[] GetCommanderProfiles() => CommanderQueries.GetCommanderProfiles(manager);

        private int GetCommanderBranchRank(CommanderProfile commander, string branchId)
            => CommanderQueries.GetCommanderBranchRank(manager, commander, branchId);

        private int GetCommanderTrackRankV2(CommanderProfile commander, bool ultimate)
            => CommanderQueries.GetCommanderTrackRankV2(manager, commander, ultimate);

        private int GetCommanderMasteryRankV2(CommanderProfile commander)
            => CommanderQueries.GetCommanderMasteryRankV2(manager, commander);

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

        private static System.Numerics.BigInteger GetCommanderBestWave(int index)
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

        private static NextWaveBadgeKind GetNextWaveBadge(BigInteger waveNumber)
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
                if (badgeImage != null && badge != NextWaveBadgeKind.None)
                {
                    var badgeSprite = skin == null
                        ? null
                        : badge == NextWaveBadgeKind.Boss
                            ? skin.InGameHudWaveBadgeBoss
                            : skin.InGameHudWaveBadgeSpike;
                    badgeImage.sprite = badgeSprite;
                    badgeImage.preserveAspect = true;
                    badgeImage.color = badgeSprite != null
                        ? Color.white
                        : (badge == NextWaveBadgeKind.Boss
                            ? new Color(0.55f, 0.10f, 0.42f, 0.94f)
                            : new Color(0.68f, 0.19f, 0.12f, 0.94f));
                }
            }

            if (nextWaveText != null)
            {
                nextWaveText.text = string.Empty;
                nextWaveText.color = InkText();
            }

            UpdateHudSpeedLabel(manager.GameSpeed);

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

            combatHud?.RefreshUltimateRingVisuals(manager.CommanderAbility != null && manager.CommanderAbility.IsUltimateReady);

            if (waveText != null)
            {
                waveText.text = $"W{manager.CurrentWave}";
            }

            if (goldText != null)
            {
                if (diceGambleScreen != null) diceGambleScreen.RefreshGoldDisplay(goldText);
                else goldText.text = HudAmountText.Format(manager.Economy.Gold);
            }

            if (bellText != null)
            {
                bellText.text = HudAmountText.Format(manager.SessionSilverBellGained);
            }

            if (baseText != null)
            {
                baseText.text = $"\uAE30\uC9C0 HP {manager.BaseHp.Hp}/{manager.BaseHp.MaxHp}";
            }

            combatHud?.RefreshBaseHpFill();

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

            if (draftCostLabel != null) draftCostLabel.text = $"{manager.GetDraftCost():N0}";
            SetButtonLabel("START WAVE", "\uC804\uD22C \uC2DC\uC791");

            RefreshBoardUpgradeUi();

            if (payoutTableText != null)
            {
                payoutTableText.text = "\uBC30\uB2F9\uD45C  \uD398\uC5B4x0.10  \uD22C\uD398\uC5B4x0.20  \uD2B8\uB9AC\uD50Cx0.40  \uD480\uD558\uC6B0\uC2A4x1.10  \uD3EC\uCE74\uB4DCx1.50  \uC2A4\uD2B8x2.20  \uC57C\uCD94x4.00";
            }
        }

        private void InitializeChuruScreen()
        {
            if (churuScreen != null || canvas == null)
            {
                return;
            }

            churuScreen = new ChuruScreen(
                skin,
                canvas,
                () => (commanderPanel != null && commanderPanel.activeInHierarchy)
                    || (commanderUpgradePanel != null && commanderUpgradePanel.activeInHierarchy),
                () =>
                {
                    var profiles = GetCommanderProfiles();
                    var commanderNameValue = profiles != null && profiles.Length > 0
                        ? profiles[Mathf.Clamp(selectedCommanderIndex, 0, profiles.Length - 1)].DisplayName
                        : "커맨더";
                    return commanderNameValue;
                },
                canStart =>
                {
                    var index = (int)UiCommand.StartRun;
                    if (index <= 0 || index >= buttonsByCommand.Length)
                    {
                        return;
                    }

                    var buttons = buttonsByCommand[index];
                    if (buttons == null)
                    {
                        return;
                    }

                    for (var i = 0; i < buttons.Count; i++)
                    {
                        var button = buttons[i];
                        if (button == null)
                        {
                            continue;
                        }

                        CacheChuruReadyButtonState(button);
                        button.interactable = true;
                        if (button.targetGraphic != null)
                        {
                            button.targetGraphic.color = canStart
                                ? churuReadyButtonColors[button]
                                : ChaosDiceUiPalette.BtnDisabled;
                        }

                        var label = FindFirstLabel(button.gameObject);
                        if (label != null)
                        {
                            label.text = canStart ? churuReadyButtonLabels[button] : "회복 중";
                            label.color = canStart ? churuReadyButtonLabelColors[button] : ChaosDiceUiPalette.TextDisabled;
                        }
                    }
                });
        }

        private void CacheChuruReadyButtonState(Button button)
        {
            if (button == null)
            {
                return;
            }

            if (!churuReadyButtonColors.ContainsKey(button))
            {
                churuReadyButtonColors.Add(
                    button,
                    button.targetGraphic != null ? button.targetGraphic.color : Color.white);
            }

            if (!churuReadyButtonLabels.ContainsKey(button))
            {
                var label = FindFirstLabel(button.gameObject);
                churuReadyButtonLabels.Add(button, label != null ? label.text : string.Empty);
            }

            if (!churuReadyButtonLabelColors.ContainsKey(button))
            {
                var label = FindFirstLabel(button.gameObject);
                churuReadyButtonLabelColors.Add(button, label != null ? label.color : Color.white);
            }

        }

        private void UpdateHudSpeedLabel(int speed)
        {
            if (hudSpeedLabel != null)
            {
                hudSpeedLabel.text = speed >= 2 ? "2x" : "1x";
            }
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











        private void RefreshGameOver()
        {
            if (manager == null || manager.Score == null || manager.PlayRecord == null)
            {
                Debug.LogError("[ChaosDiceRuntimeUI] GameOver result data is unavailable.", this);
                return;
            }

            var score = manager.Score;
            if (gameOverWaveCountText != null && !gameOverCountupActive)
            {
                gameOverWaveCountText.text = score.WavesSurvived.ToString();
            }
            if (gameOverBestWaveCountText != null)
                gameOverBestWaveCountText.text = score.HighScore.ToString();
            if (gameOverKillsText != null)
                gameOverKillsText.text = score.Kills.ToString();
            if (gameOverGamblesText != null)
                gameOverGamblesText.text = manager.PlayRecord.GetRunTotalGambles() + "회";
            if (gameOverTimeText != null)
            {
                var seconds = Mathf.Max(0, Mathf.FloorToInt(score.RunElapsedSeconds));
                gameOverTimeText.text = (seconds / 60) + ":" + (seconds % 60).ToString("D2");
            }
            if (gameOverNewRecordRibbon != null)
                gameOverNewRecordRibbon.SetActive(score.IsNewHighScore);
        }

        private void UpdateGameOverCountup()
        {
            if (!gameOverCountupActive || gameOverWaveCountText == null || manager == null || manager.State != GameState.GameOver)
                return;
            var step = Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime - gameOverCountupStartedAt) / 0.05f), 0, 40);
            gameOverWaveCountText.text = (gameOverCountupTarget * step / 40).ToString();
            if (step >= 40) gameOverCountupActive = false;
        }

        private void RefreshButtonStates()
        {
            if (canvas == null || manager == null || manager.Economy == null || manager.Board == null || manager.Rules == null || manager.CommanderAbility == null)
            {
                return;
            }

            var inPrep = manager.IsPrepActionAvailable;
            var inRun = inPrep || manager.State == GameState.WaveCombat;
            var draftCost = manager.GetDraftCost();
            var gamble = manager.Gamble;
            SetButtonInteractable(UiCommand.RollTower, inPrep && manager.CanDrawDraft() && manager.Economy.Gold >= draftCost);
            SetButtonInteractable(
                UiCommand.OpenGamble,
                inPrep && manager.Economy.Gold >= 10 && gamble != null && gamble.HasGambleChargeLeft);
            if (manager.State == GameState.PrepPhase && gamble != null)
            {
                SetButtonLabel("GAMBLE 40", $"도박 {gamble.GamblesAvailable}회");
            }
            SetButtonLabelColor(
                "GAMBLE 40",
                gamble != null && gamble.IsGambleBankFull
                    ? ChaosDiceUiPalette.HighlightSelect
                    : ChaosDiceUiPalette.TextOnDark);

            SetButtonInteractable(UiCommand.StartWave, inPrep);
            SetButtonInteractable(UiCommand.HudSpeedToggle, inRun);
            SetButtonInteractable(UiCommand.Ultimate, inRun && manager.CommanderAbility != null && manager.CommanderAbility.CanActivateUltimate(manager.Gamble));
            churuScreen?.RefreshChuruStartButtonVisuals();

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
                        churuScreen?.ShowChuruNapPopover();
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

























        private static void EmitUiTap(UiCommand command)
        {
            // These actions already publish their dedicated result cue.
            if (command == UiCommand.DiceHold || command == UiCommand.UpgradeBranchSelect)
            {
                return;
            }

            // Roll buttons should not add the generic UI tap over their action audio.
            if (command == UiCommand.RollTower
                || command == UiCommand.DiceRoll
                || command == UiCommand.DiceRollPreview)
            {
                return;
            }

            var variant = GetUiTapVariant(command);
            if (variant == 0)
            {
                GameCueBus.Emit(CueKind.UiTap, Vector2.zero);
                return;
            }

            GameCueBus.Emit(CueKind.UiTap, Vector2.zero, variant: variant);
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




    }
}
