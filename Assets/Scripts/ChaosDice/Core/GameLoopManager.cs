using BigInteger = System.Numerics.BigInteger;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    [Flags]
    public enum GameSnapshotChange
    {
        None = 0,
        State = 1 << 0,
        Economy = 1 << 1,
        BaseHp = 1 << 2,
        Score = 1 << 3,
        Board = 1 << 4,
        Wave = 1 << 5,
        Gamble = 1 << 6,
        CommanderAbility = 1 << 7,
        Rules = 1 << 8,
        Meta = 1 << 9,
        PlayRecord = 1 << 10,
        Pause = 1 << 11,
        GameSpeed = 1 << 12,
        All = State | Economy | BaseHp | Score | Board | Wave | Gamble |
              CommanderAbility | Rules | Meta | PlayRecord | Pause | GameSpeed
    }

    public sealed class CommanderBranchUpgradeRequest
    {
        public CommanderBranchUpgradeRequest(int commanderIndex, string branchId, int silverBellCost, int maxRank)
        {
            CommanderIndex = commanderIndex;
            BranchId = branchId;
            SilverBellCost = silverBellCost;
            MaxRank = maxRank;
        }

        public int CommanderIndex { get; }
        public string BranchId { get; }
        public int SilverBellCost { get; }
        public int MaxRank { get; }
        public bool Succeeded { get; internal set; }
    }

    public sealed class GambleStakeRequest
    {
        public GambleStakeRequest(BigInteger stake) => Stake = stake;
        public BigInteger Stake { get; }
        public bool Succeeded { get; internal set; }
    }

    public sealed class GambleChargeRequest
    {
        public bool Succeeded { get; internal set; }
    }

    public sealed class GambleResolutionRequest
    {
        public GambleResolutionRequest(BigInteger stake, Action accepted = null)
        {
            Stake = stake;
            Accepted = accepted;
        }
        public BigInteger Stake { get; }
        public GambleResult Result { get; internal set; }
        internal Action Accepted { get; }
        internal void NotifyAccepted()
        {
            // A presentation failure must never interrupt an accepted economic operation.
            try { Accepted?.Invoke(); }
            catch (Exception exception) { Debug.LogException(exception); }
        }
    }

    public sealed class RuleRefreshRequest
    {
        public RuleRefreshRequest(int index) => Index = index;
        public int Index { get; }
        public bool Succeeded { get; internal set; }
    }

    public sealed class ManualGambleStartRequest
    {
        public int FreeRerolls { get; internal set; }
    }

    public static class GameLoopRequestBus
    {
        public static event Action EnterCommanderSelectRequested;
        public static event Action<int> StartRunRequested;
        public static event Action RestartRunRequested;
        public static event Action PauseRequested;
        public static event Action ResumeRequested;
        public static event Action<int> GameSpeedRequested;
        public static event Action<CommanderBranchUpgradeRequest> CommanderBranchUpgradeRequested;
        public static event Action RollTowerRequested;
        public static event Action<int> UpgradeRequested;
        public static event Action UpgradePaymentRequested;
        public static event Action<int> UpgradeCardSelected;
        public static event Action UpgradeCloseRequested;
        public static event Action UpgradeSellRequested;
        public static event Action UpgradeSellCancelRequested;
        public static event Action UpgradeSellConfirmRequested;
        public static event Action StartWaveRequested;
        public static event Action<GambleResolutionRequest> GambleRequested;
        public static event Action<GambleStakeRequest> GambleStakeSpendRequested;

        public static event Action<GambleChargeRequest> GambleEntryRequested;
        public static event Action<GambleChargeRequest> GambleChargeRequested;

        public static event Action<GambleResolutionRequest> OpenGambleResolveRequested;
        public static event Action<ManualGambleStartRequest> ManualGambleStartRequested;
        public static event Action<bool[]> ManualGambleRerollRequested;
        public static event Action UltimateRequested;
        public static event Action<int> RuleChoiceRequested;
        public static event Action<RuleRefreshRequest> RuleRefreshRequested;

        public static void RequestEnterCommanderSelect() => EnterCommanderSelectRequested?.Invoke();
        public static void RequestStartRun(int commanderIndex) => StartRunRequested?.Invoke(commanderIndex);
        public static void RequestRestartRun() => RestartRunRequested?.Invoke();
        public static void RequestPause() => PauseRequested?.Invoke();
        public static void RequestResume() => ResumeRequested?.Invoke();
        public static void RequestGameSpeed(int value) => GameSpeedRequested?.Invoke(value);
        public static void RequestRollTower() => RollTowerRequested?.Invoke();
        public static void RequestUpgrade(int slot) => UpgradeRequested?.Invoke(slot);
        public static void RequestUpgradePayment() => UpgradePaymentRequested?.Invoke();
        public static void RequestUpgradeCard(int cardIndex) => UpgradeCardSelected?.Invoke(cardIndex);
        public static void RequestUpgradeClose() => UpgradeCloseRequested?.Invoke();
        public static void RequestUpgradeSell() => UpgradeSellRequested?.Invoke();
        public static void RequestUpgradeSellCancel() => UpgradeSellCancelRequested?.Invoke();
        public static void RequestUpgradeSellConfirm() => UpgradeSellConfirmRequested?.Invoke();
        public static void RequestStartWave() => StartWaveRequested?.Invoke();
        public static void RequestUltimate() => UltimateRequested?.Invoke();
        public static void RequestRuleChoice(int index) => RuleChoiceRequested?.Invoke(index);

        public static bool RequestCommanderBranchUpgrade(int commanderIndex, string branchId, int silverBellCost, int maxRank = MetaConstants.MAX_RANK)
        {
            var request = new CommanderBranchUpgradeRequest(commanderIndex, branchId, silverBellCost, maxRank);
            CommanderBranchUpgradeRequested?.Invoke(request);
            return request.Succeeded;
        }

        public static GambleResult RequestGamble(BigInteger stake)
        {
            var request = new GambleResolutionRequest(stake);
            GambleRequested?.Invoke(request);
            return request.Result;
        }

        public static bool RequestGambleStakeSpend(BigInteger stake)
        {
            var request = new GambleStakeRequest(stake);
            GambleStakeSpendRequested?.Invoke(request);
            return request.Succeeded;
        }

        public static bool RequestGambleCharge()
        {
            var request = new GambleChargeRequest();
            GambleChargeRequested?.Invoke(request);
            return request.Succeeded;
        }


        public static GambleResult RequestOpenGambleResolve(BigInteger stake, Action accepted = null)
        {
            var request = new GambleResolutionRequest(stake, accepted);
            OpenGambleResolveRequested?.Invoke(request);
            return request.Result;
        }

        public static ManualGambleStartRequest RequestManualGambleStart()
        {
            var request = new ManualGambleStartRequest();
            ManualGambleStartRequested?.Invoke(request);
            return request;
        }

        public static void RequestManualGambleReroll(bool[] heldDice) => ManualGambleRerollRequested?.Invoke(heldDice);

        public static bool RequestRuleRefresh(int index)
        {
            var request = new RuleRefreshRequest(index);
            RuleRefreshRequested?.Invoke(request);
            return request.Succeeded;
        }


        public static bool RequestOpenGambleEntry()
        {
            var request = new GambleChargeRequest();
            GambleEntryRequested?.Invoke(request);
            return request.Succeeded;
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            EnterCommanderSelectRequested = null;
            StartRunRequested = null;
            RestartRunRequested = null;
            PauseRequested = null;
            ResumeRequested = null;
            GameSpeedRequested = null;
            CommanderBranchUpgradeRequested = null;
            RollTowerRequested = null;
            UpgradeRequested = null;
            UpgradePaymentRequested = null;
            UpgradeCardSelected = null;
            UpgradeCloseRequested = null;
            UpgradeSellRequested = null;
            UpgradeSellCancelRequested = null;
            UpgradeSellConfirmRequested = null;
            StartWaveRequested = null;
            GambleRequested = null;
            GambleStakeSpendRequested = null;
            GambleEntryRequested = null;
            GambleChargeRequested = null;
            OpenGambleResolveRequested = null;
            ManualGambleStartRequested = null;
            ManualGambleRerollRequested = null;
            UltimateRequested = null;
            RuleChoiceRequested = null;
            RuleRefreshRequested = null;
        }
    }

    public sealed class GameLoopManager : MonoBehaviour
    {
        internal const float WAVE_CLEAR_TO_PREP_DELAY = 0.8f;

        [SerializeField] private EconomySystem economy;
        [SerializeField] private BaseHPSystem baseHp;
        [SerializeField] private ScoreSystem score;
        [SerializeField] private BoardSystem board;
        [SerializeField] private TowerUpgradeSystem upgrades;
        [SerializeField] private WaveSystem wave;
        [SerializeField] private TowerCombat combat;
        [SerializeField] private YahtzeeGambleSystem gamble;
        [SerializeField] private CommanderAbilitySystem commanderAbility;
        [SerializeField] private RuleDraftSystem rules;
        [SerializeField] private MetaProgressionManager meta;
        [SerializeField] private ObjectPoolManager objectPool;
        [SerializeField] private PlayRecordSystem playRecord;

        private TowerDefinition[] towers;
        private CommanderProfile[] commanders;
        private BigInteger currentWave = 1;
        private BigInteger lastBoundaryRoundIndex;
        private bool paused;
        private bool bootReady;
        private int gameSpeed = 1;
        private int deferredFreeTowerCount;
        private bool deliveringFreeTowers;
        private int sessionSilverBellGained;
        private long nextGambleSettlementId;
        private long augmentRunEpoch;
        private BigInteger lastAugmentSettledWave;

        public static event Action<GameState> OnStateChanged;
        /// <summary>Score-write lifecycle; adapters do not own gameplay state.</summary>
        public static event Action RankedRunStarted;
        public static event Action<LeaderboardRunScore> RankedRunFinished;
        public static event Action RankedRunAbandoned;
        public static event Action<GameSnapshotChange> OnSnapshotChanged;
        public static event Action OnBootCompleted;

        public GameState State { get; private set; } = GameState.CommanderSelect;
        public BigInteger CurrentWave => currentWave;
        public IReadOnlyList<TowerDefinition> TowerDefinitions
        {
            get
            {
                EnsureConfigured();
                return towers;
            }
        }

        public CommanderProfile[] Commanders
        {
            get
            {
                EnsureConfigured();
                return commanders;
            }
        }
        public CommanderProfile SelectedCommander { get; private set; }
        public EconomySystem Economy => economy;
        public BaseHPSystem BaseHp => baseHp;
        public ScoreSystem Score => score;
        public BoardSystem Board => board;
        public TowerUpgradeSystem Upgrades => upgrades;
        public WaveSystem Wave => wave;
        public YahtzeeGambleSystem Gamble => gamble;
        public CommanderAbilitySystem CommanderAbility => commanderAbility;
        public RuleDraftSystem Rules => rules;
        public bool IsPrepActionAvailable =>
            State == GameState.PrepPhase && (upgrades == null || !upgrades.BlocksPreparation) && (rules == null || (!rules.IsPanelOpen && !rules.Preparation.HasPending));
        public ObjectPoolManager ObjectPool => objectPool;
        public PlayRecordSystem PlayRecord => playRecord;
        public bool IsBootReady => bootReady;
        public bool IsPaused => paused;
        public int GameSpeed => gameSpeed;
        public int SessionSilverBellGained => sessionSilverBellGained;

        private void Awake()
        {
            SaveManager.EnsureInitialized();
            gameSpeed = SaveManager.LoadGameSpeed();
        }

        private void OnEnable()
        {
            BaseHPSystem.Destroyed += HandleBaseDestroyed;
            WaveSystem.EnemyKilled += HandleEnemyKilled;
            WaveSystem.EnemyLeaked += HandleEnemyLeaked;
            WaveSystem.WaveCleared += HandleWaveCleared;
            WaveSystem.SpawnProgressed += HandleWaveSpawnProgressed;
            EconomySystem.Changed += NotifyEconomyChanged;
            BaseHPSystem.Changed += NotifyBaseHpChanged;
            ScoreSystem.Changed += NotifyScoreChanged;
            BoardSystem.Changed += HandleBoardChanged;
            WaveSystem.Changed += NotifyWaveChanged;
            CommanderAbilitySystem.Changed += NotifyCommanderAbilityChanged;
            RuleDraftSystem.Changed += NotifyRulesChanged;
            MetaProgressionManager.Changed += NotifyMetaChanged;
            PlayRecordSystem.Changed += NotifyPlayRecordChanged;
            GameLoopRequestBus.EnterCommanderSelectRequested += EnterCommanderSelect;
            GameLoopRequestBus.StartRunRequested += StartRun;
            GameLoopRequestBus.RestartRunRequested += RestartRun;
            GameLoopRequestBus.PauseRequested += PauseGame;
            GameLoopRequestBus.ResumeRequested += ResumeGame;
            GameLoopRequestBus.GameSpeedRequested += SetGameSpeed;
            GameLoopRequestBus.CommanderBranchUpgradeRequested += HandleCommanderBranchUpgradeRequested;
            GameLoopRequestBus.RollTowerRequested += HandleRollTowerRequested;
            GameLoopRequestBus.UpgradeRequested += HandleUpgradeRequested;
            GameLoopRequestBus.UpgradePaymentRequested += HandleUpgradePaymentRequested;
            GameLoopRequestBus.UpgradeCardSelected += HandleUpgradeCardSelected;
            GameLoopRequestBus.UpgradeCloseRequested += HandleUpgradeCloseRequested;
            GameLoopRequestBus.UpgradeSellRequested += HandleUpgradeSellRequested;
            GameLoopRequestBus.UpgradeSellCancelRequested += HandleUpgradeSellCancelRequested;
            GameLoopRequestBus.UpgradeSellConfirmRequested += HandleUpgradeSellConfirmRequested;
            GameLoopRequestBus.StartWaveRequested += StartWave;
            GameLoopRequestBus.GambleRequested += HandleGambleRequested;
            GameLoopRequestBus.GambleStakeSpendRequested += HandleGambleStakeSpendRequested;

            GameLoopRequestBus.GambleEntryRequested += HandleGambleEntryRequested;
            GameLoopRequestBus.GambleChargeRequested += HandleGambleChargeRequested;

            GameLoopRequestBus.OpenGambleResolveRequested += HandleOpenGambleResolveRequested;
            GameLoopRequestBus.ManualGambleStartRequested += HandleManualGambleStartRequested;
            GameLoopRequestBus.ManualGambleRerollRequested += HandleManualGambleRerollRequested;
            GameLoopRequestBus.UltimateRequested += ActivateUltimate;
            GameLoopRequestBus.RuleChoiceRequested += ApplyRuleChoice;
            GameLoopRequestBus.RuleRefreshRequested += HandleRuleRefreshRequested;
        }

        private void OnDisable()
        {
            BaseHPSystem.Destroyed -= HandleBaseDestroyed;
            WaveSystem.EnemyKilled -= HandleEnemyKilled;
            WaveSystem.EnemyLeaked -= HandleEnemyLeaked;
            WaveSystem.WaveCleared -= HandleWaveCleared;
            WaveSystem.SpawnProgressed -= HandleWaveSpawnProgressed;
            EconomySystem.Changed -= NotifyEconomyChanged;
            BaseHPSystem.Changed -= NotifyBaseHpChanged;
            ScoreSystem.Changed -= NotifyScoreChanged;
            BoardSystem.Changed -= HandleBoardChanged;
            WaveSystem.Changed -= NotifyWaveChanged;
            CommanderAbilitySystem.Changed -= NotifyCommanderAbilityChanged;
            RuleDraftSystem.Changed -= NotifyRulesChanged;
            MetaProgressionManager.Changed -= NotifyMetaChanged;
            PlayRecordSystem.Changed -= NotifyPlayRecordChanged;
            GameLoopRequestBus.EnterCommanderSelectRequested -= EnterCommanderSelect;
            GameLoopRequestBus.StartRunRequested -= StartRun;
            GameLoopRequestBus.RestartRunRequested -= RestartRun;
            GameLoopRequestBus.PauseRequested -= PauseGame;
            GameLoopRequestBus.ResumeRequested -= ResumeGame;
            GameLoopRequestBus.GameSpeedRequested -= SetGameSpeed;
            GameLoopRequestBus.CommanderBranchUpgradeRequested -= HandleCommanderBranchUpgradeRequested;
            GameLoopRequestBus.RollTowerRequested -= HandleRollTowerRequested;
            GameLoopRequestBus.UpgradeRequested -= HandleUpgradeRequested;
            GameLoopRequestBus.UpgradePaymentRequested -= HandleUpgradePaymentRequested;
            GameLoopRequestBus.UpgradeCardSelected -= HandleUpgradeCardSelected;
            GameLoopRequestBus.UpgradeCloseRequested -= HandleUpgradeCloseRequested;
            GameLoopRequestBus.UpgradeSellRequested -= HandleUpgradeSellRequested;
            GameLoopRequestBus.UpgradeSellCancelRequested -= HandleUpgradeSellCancelRequested;
            GameLoopRequestBus.UpgradeSellConfirmRequested -= HandleUpgradeSellConfirmRequested;
            GameLoopRequestBus.StartWaveRequested -= StartWave;
            GameLoopRequestBus.GambleRequested -= HandleGambleRequested;
            GameLoopRequestBus.GambleStakeSpendRequested -= HandleGambleStakeSpendRequested;

            GameLoopRequestBus.GambleEntryRequested -= HandleGambleEntryRequested;
            GameLoopRequestBus.GambleChargeRequested -= HandleGambleChargeRequested;

            GameLoopRequestBus.OpenGambleResolveRequested -= HandleOpenGambleResolveRequested;
            GameLoopRequestBus.ManualGambleStartRequested -= HandleManualGambleStartRequested;
            GameLoopRequestBus.ManualGambleRerollRequested -= HandleManualGambleRerollRequested;
            GameLoopRequestBus.UltimateRequested -= ActivateUltimate;
            GameLoopRequestBus.RuleChoiceRequested -= ApplyRuleChoice;
            GameLoopRequestBus.RuleRefreshRequested -= HandleRuleRefreshRequested;
        }

        private void HandleCommanderBranchUpgradeRequested(CommanderBranchUpgradeRequest request)
        {
            request.Succeeded = TryUpgradeCommanderBranch(request.CommanderIndex, request.BranchId, request.SilverBellCost, request.MaxRank);
        }

        private void HandleRollTowerRequested() => RollTower();
        private void HandleUpgradeRequested(int slot) => upgrades?.BeginUpgrade(slot);
        private void HandleUpgradePaymentRequested() => upgrades?.ConfirmPayment();
        private void HandleUpgradeCardSelected(int index)
        {
            if (upgrades != null && upgrades.SelectOption(index))
            {
                NotifySnapshot(GameSnapshotChange.Board | GameSnapshotChange.Economy);
            }
        }
        private void HandleUpgradeCloseRequested() => upgrades?.CancelQuote();
        private void HandleUpgradeSellRequested()
        {
            if (upgrades != null && upgrades.BeginSell()) NotifyBoardChanged();
        }
        private void HandleUpgradeSellCancelRequested()
        {
            if (upgrades == null || upgrades.Phase != UpgradePhase.Selling) return;
            upgrades.CancelSell();
            NotifyBoardChanged();
        }
        private void HandleUpgradeSellConfirmRequested() => upgrades?.ConfirmSell();
        private void HandleGambleRequested(GambleResolutionRequest request) => request.Result = GambleGold(request.Stake);
        private void HandleGambleStakeSpendRequested(GambleStakeRequest request) => request.Succeeded = TrySpendGambleStake(request.Stake);
        private void HandleGambleChargeRequested(GambleChargeRequest request)
        {
            request.Succeeded = IsPrepActionAvailable
                                && gamble != null
                                && gamble.TryConsumeGambleCharge();
            if (request.Succeeded)
            {
                NotifySnapshot(GameSnapshotChange.Gamble);
            }
        }

        private void HandleOpenGambleResolveRequested(GambleResolutionRequest request) => request.Result = ResolveOpenGambleWithReceipt(request.Stake, request);
        private void HandleManualGambleStartRequested(ManualGambleStartRequest request)
        {
            request.FreeRerolls = 2
                                  + (commanderAbility != null ? commanderAbility.ConsumeFreeRerollsForGamble() : 0)
                                  + (rules != null ? rules.PrepRerollBonus : 0);
            gamble?.BeginManualRoll(commanderAbility, request.FreeRerolls);
        }

        private void HandleManualGambleRerollRequested(bool[] heldDice) => gamble?.RerollManual(heldDice);

        private void HandleRuleRefreshRequested(RuleRefreshRequest request) => request.Succeeded = RefreshRuleChoice(request.Index);

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) score?.PauseRun();
            else if (!paused) score?.ResumeRun();
            if (!pauseStatus)
            {
                return;
            }

            if (playRecord != null)
            {
                playRecord.Flush();
            }

            // 드롭된 은방울은 지연 저장돼 있다 — 강제 종료 전에 디스크로 넘긴다 (#19 E6)
            meta?.FlushPendingSilverBell();
        }

        private IEnumerator Start()
        {
            yield return BalanceDatabaseBootstrap.PreloadAsync();
            if (!BalanceDatabaseBootstrap.IsLoaded)
            {
                Debug.LogError("[GameLoopManager] Boot blocked because balance CSV preload failed: " + BalanceDatabaseBootstrap.LoadFailure);
                enabled = false;
                yield break;
            }

            EnsureConfigured();
            bootReady = true;
            OnBootCompleted?.Invoke();

            if (State == GameState.CommanderSelect && SelectedCommander == null)
            {
                EnterCommanderSelect();
            }
        }

        public void EnterCommanderSelect()
        {
            EnsureConfigured();
            ResumeGame();
            RankedRunAbandoned?.Invoke();
            if (State != GameState.CommanderSelect && playRecord != null)
            {
                playRecord.EndRun(score != null ? score.Kills : 0);
            }

            SelectedCommander = null;
            SetState(GameState.CommanderSelect);
        }

        public void StartRun(int commanderIndex)
        {
            EnsureConfigured();
            if (upgrades != null && !upgrades.TryPrepareExplicitNewRun()) return;
            augmentRunEpoch++;
            lastAugmentSettledWave = 0;
            ResumeGame();
            commanderIndex = Mathf.Clamp(commanderIndex, 0, commanders.Length - 1);
            meta.SelectCommander(commanderIndex);
            SelectedCommander = commanders[commanderIndex];
            currentWave = 1;
            lastBoundaryRoundIndex = 0;
            deferredFreeTowerCount = 0;
            sessionSilverBellGained = 0;

            economy.ResetRun();
            baseHp.ResetRun();
            score.ResetRun();
            board.ResetRun();
            upgrades.ResetRun();
            upgrades.BeginWave(1);
            wave.ResetRun();
            gamble.ResetRun();

            rules.ResetRun();
            AugmentSettlementFactors.ResetRun();
            rules.UpdateCurrentGold(economy.Gold);
            playRecord.BeginRun();
            ApplyRuleStateModifiers();
            commanderAbility.Configure(SelectedCommander, meta);

            RankedRunStarted?.Invoke();
            EnterPrepPhaseOrRuleDraft();
        }

        public void RestartRun()
        {
            var index = meta != null ? meta.SelectedCommanderIndex : 0;
            StartRun(index);
        }

        public void PauseGame()
        {
            if (State != GameState.PrepPhase && State != GameState.WaveCombat)
            {
                return;
            }

            paused = true;
            score?.PauseRun();
            Time.timeScale = 0f;
            NotifySnapshot(GameSnapshotChange.Pause);
        }

        public void ResumeGame()
        {
            var targetTimeScale = UsesBattleSpeed(State) ? gameSpeed : 1f;
            if (!paused && Mathf.Approximately(Time.timeScale, targetTimeScale))
            {
                return;
            }

            paused = false;
            score?.ResumeRun();
            Time.timeScale = targetTimeScale;
            NotifySnapshot(GameSnapshotChange.Pause);
        }

        public void SetGameSpeed(int value)
        {
            gameSpeed = value >= 2 ? 2 : 1;
            SaveManager.SaveGameSpeed(gameSpeed);
            if (!paused && UsesBattleSpeed(State))
            {
                Time.timeScale = gameSpeed;
            }

            NotifySnapshot(GameSnapshotChange.GameSpeed);
        }

        public bool TryUpgradeCommanderBranch(int commanderIndex, string branchId, int silverBellCost, int maxRank = MetaConstants.MAX_RANK)
        {
            if (commanders == null || commanders.Length == 0 || meta == null)
            {
                return false;
            }

            commanderIndex = Mathf.Clamp(commanderIndex, 0, commanders.Length - 1);
            var commander = commanders[commanderIndex];
            var rank = meta.GetCommanderBranchRank(commander.Id, branchId);
            if (rank >= maxRank || !meta.TrySpendSilverBell(silverBellCost))
            {
                return false;
            }

            meta.SetCommanderBranchRank(commander.Id, branchId, rank + 1);
            NotifySnapshot(GameSnapshotChange.Meta);
            return true;
        }

        public bool RollTower()
        {
            if (!IsPrepActionAvailable)
            {
                GameCueBus.Emit(CueKind.UiReject, Vector2.zero, variant: 0);
                return false;
            }

            if (board == null)
            {
                GameCueBus.Emit(CueKind.UiReject, Vector2.zero, variant: 0);
                return false;
            }

            if (upgrades == null || !upgrades.CanBeginDraft(currentWave))
            {
                GameCueBus.Emit(CueKind.UiReject, Vector2.zero, variant: 1);
                return false;
            }

            var cost = GetDraftCost();
            if (economy.Gold < cost)
            {
                GameCueBus.Emit(CueKind.UiReject, Vector2.zero, variant: 0);
                return false;
            }

            if (!upgrades.BeginDraft(currentWave))
            {
                GameCueBus.Emit(CueKind.UiReject, Vector2.zero, variant: 0);
                return false;
            }

            // The old tower-roll trigger now represents one paid draft action. The
            // shared draft cost itself stays on the baseline formula; existing rule
            // multipliers remain available for their legacy roll consumers.
            rules?.FireTrigger(
                RuleTrigger.OnTowerRoll,
                new RuleTriggerArgs(
                    waveIndex: currentWave,
                    gold: economy.Gold,
                    amount: cost));
            rules?.NotifyTowerRolled();

            NotifySnapshot(GameSnapshotChange.Economy | GameSnapshotChange.Board);
            return true;
        }

        public void StartWave()
        {
            if (!IsPrepActionAvailable)
            {
                return;
            }

            rules?.Preparation.BeginCombat(economy.Gold, board.CurrentNetInvestment,
                rules.MinimumPaidUpgradeQuote(board, GetDraftCost()), rules.HasRule(66));
            rules?.BeginWaveRuntime(board.CurrentNetInvestment, economy.Gold);
            SetState(GameState.WaveCombat);
            wave.BeginWave(currentWave);
            QueueFreeTowers(rules != null ? rules.ApplyNextWaveOpening(wave) : 0);
        }

        public GambleResult GambleGold(BigInteger stake)
        {
            if (!IsPrepActionAvailable)
            {
                return null;
            }

            if (gamble == null || !gamble.HasGambleChargeLeft)
            {
                return null;
            }

            var balanceBeforeStake = economy.Gold;
            if (!economy.TrySpendGold(stake))
            {
                return null;
            }

            if (!gamble.TryConsumeGambleCharge())
            {
                economy.AddGold(stake);
                return null;
            }

            gamble.SetSettlementBalanceBeforeStake(balanceBeforeStake);
            var result = gamble.Resolve(stake, SelectedCommander, commanderAbility, rules, currentWave, GetTowerRollCost(), GetBossBounty(currentWave));
            if (result == null)
            {
                economy.AddGold(stake);
                gamble.CancelOpenGambleEntry();
                NotifySnapshot(GameSnapshotChange.Economy | GameSnapshotChange.Gamble);
                return null;
            }

            ApplyResolvedGambleRewards(result);
            gamble.CancelOpenGambleEntry();
            NotifySnapshot(GameSnapshotChange.Economy | GameSnapshotChange.Gamble);
            return result;
        }

        public bool TrySpendGambleStake(BigInteger stake)
        {
            if (!IsPrepActionAvailable)
            {
                return false;
            }

            if (gamble == null || !gamble.HasOpenGambleEntry)
            {
                return false;
            }

            return economy.TrySpendGold(stake);
        }

        public BigInteger GetTowerRollCost()
        {
            if (economy == null)
            {
                return 0;
            }

            var baseCost = economy.GetTowerRollCost(currentWave);
            var cost = rules != null ? rules.GetTowerRollCost(baseCost) : baseCost;
            rules?.UpdateCurrentTowerRollCost(cost);
            return cost;
        }

        public BigInteger GetDraftCost()
        {
            if (economy == null || upgrades == null)
            {
                return 0;
            }

            return upgrades.GetNextDraftCost(currentWave);
        }

        public bool CanDrawDraft()
        {
            return IsPrepActionAvailable
                   && upgrades != null
                   && economy != null
                   && upgrades.CanBeginDraft(currentWave)
                   && economy.Gold >= GetDraftCost();
        }

        /// <summary>True only during the synchronous accepted manual settlement. Legacy VFX/audio must not celebrate this early event.</summary>
        public static bool IsOpenGambleResolutionInProgress { get; private set; }

        public GambleResult ResolveOpenGamble(BigInteger stake) => ResolveOpenGambleWithReceipt(stake, null);

        private GambleResult ResolveOpenGambleWithReceipt(BigInteger stake, GambleResolutionRequest request)
        {
            if (!IsPrepActionAvailable || gamble == null || !gamble.HasOpenGambleEntry)
            {
                return null;
            }

            if (!gamble.TryCommitOpenGambleEntry())
            {
                economy?.AddGold(stake);
                gamble.CancelOpenGambleEntry();
                NotifySnapshot(GameSnapshotChange.Economy | GameSnapshotChange.Gamble);
                return null;
            }

            request?.NotifyAccepted();
            var previousResolutionScope = IsOpenGambleResolutionInProgress;
            IsOpenGambleResolutionInProgress = true;
            try
            {
                gamble.SetSettlementBalanceBeforeStake(economy.Gold + stake);
                var result = gamble.ResolveManual(stake, SelectedCommander, commanderAbility, rules, currentWave, GetTowerRollCost(), GetBossBounty(currentWave));
                if (result == null)
                {
                    economy.AddGold(stake);
                    gamble.CancelOpenGambleEntry();
                    NotifySnapshot(GameSnapshotChange.Economy | GameSnapshotChange.Gamble);
                    return null;
                }

                ApplyResolvedGambleRewards(result);
                gamble.CancelOpenGambleEntry();
                NotifySnapshot(GameSnapshotChange.Economy | GameSnapshotChange.Gamble);
                return result;
            }
            finally { IsOpenGambleResolutionInProgress = previousResolutionScope; }
        }

        private void ApplyResolvedGambleRewards(GambleResult result)
        {
            if (result == null || result.SettlementId > 0) return;
            var goldBefore = economy.Gold;
            economy.AddGold(result.ReturnAmount + result.RuleGoldReward);
            ResultFeedback.Publish(new ResultContribution(ResultResource.Gold, 0, Vector2.zero,
                result.HasFeedbackBaseReturn ? result.FeedbackBaseReturn : result.ReturnAmount, economy.Gold - goldBefore, result.HasFeedbackBaseReturn));
            QueueFreeTowers(result.RuleFreeTowerCount);
            rules?.FireTrigger(
                RuleTrigger.OnPayout,
                new RuleTriggerArgs(
                    handTier: (int)result.Rank,
                    waveIndex: currentWave,
                    gold: economy.Gold,
                    amount: result.Profit,
                    dice: result.Dice));
            result.SettlementId = ++nextGambleSettlementId;
            result.ConfirmedReturnAmount = economy.Gold - goldBefore;
            result.ConfirmedNetProfit = result.ConfirmedReturnAmount - result.Stake;
            result.ConfirmedGoldBalance = economy.Gold;
            rules?.Preparation.RecordFinalGamble(result.SettlementId, result.BalanceBeforeStake, economy.Gold);
            result.IncomeRows = result.IncomeTrace?.Confirm(result, goldBefore);
            result.AugmentFactors = AugmentSettlementFactors.Capture(result, rules);
            AugmentSettlementFactors.Publish(result);
        }

        private void QueueFreeTowers(int count)
        {
            if (count <= 0) return;
            deferredFreeTowerCount += count;
            TryDeliverDeferredFreeTowers();
        }

        private void TryDeliverDeferredFreeTowers()
        {
            if (deliveringFreeTowers || board == null || deferredFreeTowerCount <= 0) return;
            deliveringFreeTowers = true;
            try
            {
                while (deferredFreeTowerCount > 0)
                {
                    if (!board.RollRandomTower())
                    {
                        Debug.LogWarning("[S3] Free tower delivery deferred until a board slot opens.");
                        return;
                    }
                    deferredFreeTowerCount--;
                    var delivered = board.Towers[board.Towers.Count - 1];
                    ResultFeedback.Publish(new ResultContribution(ResultResource.TowerCount, delivered.Id, board.GetTowerWorldPosition(delivered), 0f, 1f));
                }
            }
            finally
            {
                deliveringFreeTowers = false;
            }
        }

        private void HandleBoardChanged()
        {
            TryDeliverDeferredFreeTowers();
            NotifyBoardChanged();
        }

        private void HandleWaveSpawnProgressed(WaveSystem source, System.Numerics.BigInteger spawned, System.Numerics.BigInteger target)
        {
            if (source != wave || target <= 0 || rules == null) return;
            rules.ApplyWaveSpawnProgress(source, new ExactHpRatio((BigDyadic)spawned, (BigDyadic)target));
        }

        private static BigInteger GetBossBounty(BigInteger waveIndex)
        {
            var definitions = EnemyPrefabCatalog.LoadRequired();
            for (var i = 0; i < definitions.Length; i++)
            {
                if (definitions[i] != null && definitions[i].Archetype == EnemyArchetype.Boss)
                {
                    return ChaosDiceDefaults.ScaleBounty(definitions[i].GoldReward, waveIndex);
                }
            }
            return 0;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool DebugGrantRule(int ruleId)
        {
            return rules != null && rules.DebugGrantRuleById(ruleId);
        }

        public bool DebugForceDiceFaces(int first, int second, int third, int fourth, int fifth)
        {
            return gamble != null && gamble.DebugForceDiceFaces(first, second, third, fourth, fifth);
        }

        public bool DebugAdvanceWave()
        {
            if (State == GameState.PrepPhase)
            {
                StartWave();
                return State == GameState.WaveCombat;
            }
            return State == GameState.WaveCombat && wave != null && wave.DebugCompleteWave();
        }

        public bool DebugPlaceTower(TowerFaction faction)
        {
            return board != null && board.DebugPlaceTower(faction);
        }

        public bool DebugRevokeRule(int ruleId)
        {
            return rules != null && rules.DebugRevokeRuleById(ruleId);
        }

        public void DebugClearRules()
        {
            if (rules != null) rules.DebugClearRules();
        }
#endif

        public void ActivateUltimate()
        {
            if (commanderAbility.ActivateUltimate(economy, gamble))
            {
                NotifySnapshot(GameSnapshotChange.CommanderAbility | GameSnapshotChange.Economy | GameSnapshotChange.Gamble);
            }
        }

        public void ApplyRuleChoice(int index)
        {
            if (State != GameState.PrepPhase || rules == null || !rules.IsPanelOpen)
            {
                return;
            }

            if (rules.ApplyChoice(index))
            {
                ApplyRuleStateModifiers();
                RefreshRuleActivationFeedback(true);
                SetState(GameState.PrepPhase);
            }
        }

        public bool RefreshRuleChoice(int index)
        {
            if (State != GameState.PrepPhase || rules == null || !rules.IsPanelOpen)
            {
                return false;
            }

            var refreshed = rules.RefreshChoice(index);
            if (refreshed)
            {
                NotifySnapshot(GameSnapshotChange.Rules);
            }

            return refreshed;
        }

        private void HandleEnemyKilled(EnemyRuntime enemy)
        {
            var reward = RunSettlement.Kill(enemy, economy, score, rules);
            // 은방울 영구 드롭 (#19 F1, ADR-0011 — GLM 직접 호출 전용)
            var bellDropped = meta != null && meta.OnEnemyKilled(currentWave);
            if (bellDropped)
            {
                sessionSilverBellGained++;
            }

            ResultFeedback.Publish(new ResultContribution(ResultResource.Gold, enemy.Id, enemy.Position,
                enemy.Definition.GoldReward, reward));
            objectPool?.PlayCurrencyDrop(enemy.Position, reward, bellDropped);
        }

        private void HandleEnemyLeaked(EnemyRuntime enemy)
        {
            RunSettlement.Leak(enemy, baseHp, rules, wave);
        }

        private void HandleWaveCleared(WaveDefinition waveDefinition)
        {
            // The final leaking enemy can empty the wave in the same frame that it
            // destroys the base. BaseHPSystem.Destroyed transitions to GameOver
            // first; do not let the subsequent WaveCleared event overwrite it.
            if (State == GameState.GameOver)
            {
                return;
            }

            if (waveDefinition.WaveNumber <= lastAugmentSettledWave) return;
            lastAugmentSettledWave = waveDefinition.WaveNumber;
            RunSettlement.Clear(waveDefinition, economy, score, baseHp, rules, wave, objectPool);

            // GDD #11 R14/E17b — 도박 횟수는 웨이브 단위로 "지급"된다(리셋 아님).
            // 미사용분은 GambleBankMax(3)까지 이월되고 초과분은 소멸한다.
            // 여기가 지급 지점인 이유: 웨이브당 정확히 1회 실행되며 연출 지연 후 프렙에 진입한다.
            // 라운드 경계 신호(WaveSystem.RoundBoundaryReached)에 연결하지 말 것 —
            // 그러면 5웨이브에 2회가 되어 밸런스 전제가 바뀐다.
            gamble?.GrantWaveGambles();
            StartCoroutine(EnterPrepAfterWaveClearDelay(augmentRunEpoch, currentWave));
        }

        private IEnumerator EnterPrepAfterWaveClearDelay(long expectedRunEpoch, BigInteger clearedWave)
        {
            yield return new WaitForSeconds(WAVE_CLEAR_TO_PREP_DELAY);
            while (augmentRunEpoch == expectedRunEpoch && State == GameState.WaveCombat && upgrades != null && upgrades.BlocksPreparation)
                yield return null; // Keep original paid cards/gift. Clear money has already settled once.
            if (augmentRunEpoch != expectedRunEpoch || currentWave != clearedWave) yield break;
            if (State != GameState.WaveCombat)
            {
                yield break;
            }
            currentWave++;
            upgrades?.BeginWave(currentWave);
            EnterPrepPhaseOrRuleDraft();
        }

        private void EnterPrepPhaseOrRuleDraft()
        {
            var roundIndex = WaveSystem.RoundIndex(currentWave);
            if (WaveSystem.IsRoundBoundary(currentWave) && roundIndex != lastBoundaryRoundIndex)
            {
                lastBoundaryRoundIndex = roundIndex;
                WaveSystem.EmitRoundBoundary(roundIndex);
            }

            rules?.BeginPreparation(currentWave, economy.Gold, board.CurrentNetInvestment);
            SetState(GameState.PrepPhase);
            if (ChaosDiceDefaults.IsSpikeWave(currentWave))
            {
                GameCueBus.EmitWave(CueKind.SpikeWarn, Vector2.zero, currentWave);
            }
            if (rules != null && WaveSystem.IsRuleDraftWave(currentWave))
            {
                rules.OpenDraft(currentWave);
            }
        }

        private void HandleBaseDestroyed()
        {
            if (State == GameState.GameOver)
            {
                return;
            }
            upgrades?.ResetRun(); // GameOver discards the unresolved run gift/payment.
            var wavesSurvived = score != null ? score.WavesSurvived : 0;
            score?.FinalizeRun(SaveManager.LoadHighScore());
            SaveManager.TrySaveHighScore(wavesSurvived);
            SaveManager.TrySaveCommanderHighScore(
                SelectedCommander != null ? SelectedCommander.CommanderId : SaveManager.LoadLastCommander(),
                wavesSurvived);
            if (playRecord != null)
            {
                playRecord.EndRun(score != null ? score.Kills : 0);
            }

            // 그 판에 드롭된 은방울은 GameOver에도 유지된다 (#19 E7) — 여기서 디스크 확정
            meta?.FlushPendingSilverBell();
            if (sessionSilverBellGained > 0)
            {
                GameCueBus.Emit(CueKind.BellGain, Vector2.zero);
            }

            SetState(GameState.GameOver);
            if (score != null)
                RankedRunFinished?.Invoke(new LeaderboardRunScore(score.WavesSurvived, score.Kills, score.DamageDealt));
            wave?.ResetRun();
            board?.ResetRun();
            objectPool?.ClearBattleVisuals();
        }

        private void SetState(GameState next)
        {
            State = next;
            if (!paused)
            {
                Time.timeScale = UsesBattleSpeed(State) ? gameSpeed : 1f;
            }
            OnStateChanged?.Invoke(State);
            NotifySnapshot(GameSnapshotChange.State);
        }

        private static bool UsesBattleSpeed(GameState state)
        {
            return state == GameState.WaveCombat;
        }

        private static void NotifyEconomyChanged() => NotifySnapshot(GameSnapshotChange.Economy);
        private void NotifyBaseHpChanged()
        {
            if (baseHp != null) rules?.UpdateBaseHp(baseHp.Hp,baseHp.MaxHp);
            NotifySnapshot(GameSnapshotChange.BaseHp);
        }
        private static void NotifyScoreChanged() => NotifySnapshot(GameSnapshotChange.Score);
        private static void NotifyBoardChanged() => NotifySnapshot(GameSnapshotChange.Board);
        private static void NotifyWaveChanged() => NotifySnapshot(GameSnapshotChange.Wave);
        private static void NotifyCommanderAbilityChanged() => NotifySnapshot(GameSnapshotChange.CommanderAbility);
        private static void NotifyRulesChanged() => NotifySnapshot(GameSnapshotChange.Rules);
        private static void NotifyMetaChanged() => NotifySnapshot(GameSnapshotChange.Meta);
        private static void NotifyPlayRecordChanged() => NotifySnapshot(GameSnapshotChange.PlayRecord);

        private static void NotifySnapshot(GameSnapshotChange changes)
        {
            if (changes != GameSnapshotChange.None)
            {
                OnSnapshotChanged?.Invoke(changes);
            }
        }

        private void ApplyRuleStateModifiers()
        {
            if (baseHp != null && rules != null)
            {
                baseHp.ApplyMaxHpMultiplier(rules.BaseMaxHpMultiplier);
            }
        }

        private void RefreshRuleActivationFeedback(bool announceInitial)
        {
            if (rules == null || economy == null || baseHp == null)
            {
                return;
            }

            rules.RefreshActivationFeedback(economy.Gold, baseHp.Hp, baseHp.MaxHp, announceInitial);
        }

        private void EnsureReferences()
        {
            // 씬에 컴포넌트가 이미 있으면 그것을 쓴다. AddComponent는 코드 생성 경로용 폴백이며,
            // 씬 경로에서 여기 걸리면 씬 참조가 깨진 것이다(2026-08-23 미싱 스크립트 복구 참조).
            economy = economy != null ? economy : GetOrAdd<EconomySystem>();
            baseHp = baseHp != null ? baseHp : GetOrAdd<BaseHPSystem>();
            score = score != null ? score : GetOrAdd<ScoreSystem>();
            board = board != null ? board : GetOrAdd<BoardSystem>();
            upgrades = upgrades != null ? upgrades : GetOrAdd<TowerUpgradeSystem>();
            wave = wave != null ? wave : GetOrAdd<WaveSystem>();
            combat = combat != null ? combat : GetOrAdd<TowerCombat>();
            gamble = gamble != null ? gamble : GetOrAdd<YahtzeeGambleSystem>();
            commanderAbility = commanderAbility != null ? commanderAbility : GetOrAdd<CommanderAbilitySystem>();
            rules = rules != null ? rules : GetOrAdd<RuleDraftSystem>();
            meta = meta != null ? meta : GetOrAdd<MetaProgressionManager>();
            objectPool = objectPool != null ? objectPool : GetOrAdd<ObjectPoolManager>();
            playRecord = playRecord != null ? playRecord : GetOrAdd<PlayRecordSystem>();
        }

        private void EnsureConfigured()
        {
            BalanceDatabaseBootstrap.EnsureLoaded();
            EnsureReferences();
            objectPool.SetGameSpeedProviderForTest(() => GameSpeed);
            wave.SetGameSpeedProviderForTest(() => GameSpeed);

            if (towers == null || towers.Length == 0)
            {
                towers = TowerDatabaseCsv.LoadRequired();
            }

            if (commanders == null || commanders.Length == 0)
            {
                commanders = CommanderDatabaseCsv.LoadOrDefault(ChaosDiceDefaults.CreateCommanders());
            }

            economy.Configure(rules);
            board.Configure(towers, objectPool, rules, economy);
            upgrades.Configure(board, economy, rules);
            wave.Configure(objectPool, board, rules);
            combat.Configure(board, wave, score, rules, economy, objectPool);
        }

        private T GetOrAdd<T>() where T : Component
        {
            var component = GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }


        private void HandleGambleEntryRequested(GambleChargeRequest request)
        {
            request.Succeeded = IsPrepActionAvailable
                                && gamble != null
                                && gamble.TryOpenGambleEntry();
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            OnStateChanged = null;
            RankedRunStarted = null;
            RankedRunFinished = null;
            RankedRunAbandoned = null;
            OnSnapshotChanged = null;
            OnBootCompleted = null;
        }
    }
}
