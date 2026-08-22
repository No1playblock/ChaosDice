using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ChaosDice
{
    public sealed class WaveSystem : MonoBehaviour
    {
        private static readonly int[] RuleDraftWaveSchedule = { 1, 7, 15, 20 };
        // GDD #12 R6b round boundary. Reset source for the Yahtzee gamble hard cap (#11 R14/F5).
        // Keep independent from SpikePeriod even though both currently default to 5:
        // changing spike tuning must not change gamble balance (Yahtzee GDD E18).
        public const int RoundLength = 5;
        private const int EnemyHealthBarCapacity = 24;
        private const float EnemyHealthBarBaseWidth = 72f;
        // GDD #12 Wave Progression, F1/F2, locked 2026-07-20.
        internal const float MaxDepth = 1f;
        internal const float LaneSpeedBase = 0.085f;
        internal const float BaseSpawnInterval = 0.8f;
        private const float HIT_FLASH_DURATION = 0.12f;
        private static readonly Color HIT_FLASH_COLOR = new Color32(0xD8, 0x20, 0x00, 0xFF);
        private const float HIT_FLASH_STRENGTH = 0.85f;

        public static IReadOnlyList<int> RuleDraftWaves => RuleDraftWaveSchedule;

        public static bool IsRuleDraftWave(int waveNumber)
        {
            for (var i = 0; i < RuleDraftWaveSchedule.Length; i++)
            {
                if (RuleDraftWaveSchedule[i] == waveNumber)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Returns the one-based round index for W1-W5, W6-W10, and so on.</summary>
        public static int RoundIndex(int waveNumber)
        {
            return ((Mathf.Max(1, waveNumber) - 1) / RoundLength) + 1;
        }

        /// <summary>Returns whether the wave is the first wave of its five-wave round.</summary>
        public static bool IsRoundBoundary(int waveNumber)
        {
            return (Mathf.Max(1, waveNumber) - 1) % RoundLength == 0;
        }

        public const float DefaultSpawnY = 4.55f;
        public const float DefaultLaneHalfWidth = 2.75f;

        [SerializeField] private float laneHalfWidth = DefaultLaneHalfWidth;
        [SerializeField] private float spawnY = DefaultSpawnY;
        [SerializeField] private float baseY = 0f;
        [SerializeField, Range(0f, 1f)] private float baseProximityStart = 0.8f;
        private const int PigeonWalkFrameCount = 8;
        private const int SquirrelWalkFrameCount = 6;
        private const int RaccoonWalkFrameCount = 5;
        private const int CoyoteWalkFrameCount = 8;

        [SerializeField] private Sprite enemySprite;
        [SerializeField] private Sprite[] pigeonWalkSprites = new Sprite[PigeonWalkFrameCount];
        [SerializeField] private Sprite[] squirrelWalkSprites = new Sprite[SquirrelWalkFrameCount];
        [SerializeField] private Sprite[] raccoonWalkSprites = new Sprite[RaccoonWalkFrameCount];
        [SerializeField] private Sprite[] coyoteWalkSprites = new Sprite[CoyoteWalkFrameCount];
        [SerializeField] private ObjectPoolManager objectPool;
        [SerializeField] private BoardSystem board;
        [SerializeField] private RuleDraftSystem rules;
        [SerializeField] private RectTransform baseBoundaryLine;
        [SerializeField] private RectTransform entityLayerRoot;

        private readonly List<EnemyRuntime> enemies = new List<EnemyRuntime>();
        private readonly List<EnemyRuntime> healthBarCandidates = new List<EnemyRuntime>(EnemyHealthBarCapacity);
        private WaveDefinition currentWave;
        private float spawnTimer;
        private int spawned;
        private int nextEnemyId = 1;
        private bool running;
        private float cachedBaseBoundaryY;
        private bool hasCachedBaseBoundary;
        private EnemyStatusSystem status;

        public static event Action Changed;
        public static event Action<EnemyRuntime> EnemyKilled;
        public static event Action<EnemyRuntime> EnemyLeaked;
        public static event Action<WaveDefinition> WaveCleared;
        public static event Action<WaveSystem, int, int> SpawnProgressed;
        public static event Action<int> RoundBoundaryReached;

        private void Awake()
        {
            status = GetComponent<EnemyStatusSystem>();
            if (status == null)
            {
                status = gameObject.AddComponent<EnemyStatusSystem>();
            }
            LoadEnemyWalkSprites(ref pigeonWalkSprites, "pigeon", PigeonWalkFrameCount);
            LoadEnemyWalkSprites(ref squirrelWalkSprites, "squirrel", SquirrelWalkFrameCount);
            LoadEnemyWalkSprites(ref raccoonWalkSprites, "raccoon", RaccoonWalkFrameCount);
            LoadEnemyWalkSprites(ref coyoteWalkSprites, "coyote", CoyoteWalkFrameCount);
        }

        private void Start()
        {
            CacheBaseBoundaryPosition();
        }

        public bool CacheBaseBoundaryPosition()
        {
            if (baseBoundaryLine == null || entityLayerRoot == null)
            {
                Debug.LogError("[WaveSystem] BaseBoundaryLine and EntityLayer root must be assigned before the game starts.", this);
                return false;
            }

            var uiPosition = entityLayerRoot.InverseTransformPoint(baseBoundaryLine.position);
            cachedBaseBoundaryY = ObjectPoolManager.UiToWorldPosition(uiPosition).y;
            hasCachedBaseBoundary = true;
            return true;
        }



        private static void LoadEnemyWalkSprites(ref Sprite[] frames, string resourceName, int frameCount)
        {
            if (frames == null || frames.Length != frameCount)
            {
                frames = new Sprite[frameCount];
            }

            for (var i = 0; i < frames.Length; i++)
            {
                if (frames[i] == null)
                {
                    frames[i] = Resources.Load<Sprite>($"EnemyWalk/{resourceName}/enemy_{resourceName}_walk_f{i + 1:00}");
                }
            }
        }

        public IReadOnlyList<EnemyRuntime> Enemies => enemies;
        public bool IsRunning => running;
        public int Spawned => spawned;
        public int TargetCount => currentWave != null && currentWave.SpawnQueue != null ? currentWave.SpawnQueue.Length : 0;
        public int CurrentWaveNumber => currentWave != null ? currentWave.WaveNumber : 0;

        internal static void EmitRoundBoundary(int roundIndex)
        {
            RoundBoundaryReached?.Invoke(roundIndex);
        }

        public bool ContainsEnemy(EnemyRuntime enemy)
        {
            return enemy != null && enemies.Contains(enemy);
        }

        public void Configure(ObjectPoolManager poolManager, BoardSystem boardSystem)
        {
            Configure(poolManager, boardSystem, rules);
        }

        public void Configure(ObjectPoolManager poolManager, BoardSystem boardSystem, RuleDraftSystem ruleSystem)
        {
            objectPool = poolManager;
            board = boardSystem;
            rules = ruleSystem;
        }

        public void Configure(ObjectPoolManager poolManager)
        {
            Configure(poolManager, board, rules);
        }

        public void ResetRun()
        {
            for (var i = 0; i < enemies.Count; i++)
            {
                ReleaseEnemyView(enemies[i]);
            }

            enemies.Clear();
            currentWave = null;
            status?.PurgeAll();
            spawned = 0;
            running = false;
            Changed?.Invoke();
        }

        public void BeginWave(int waveNumber)
        {
            currentWave = ChaosDiceDefaults.CreateWave(waveNumber);
            status?.PurgeAll();
            GameCueBus.Emit(CueKind.WaveStart, Vector2.zero, variant: waveNumber);
            if (ChaosDiceDefaults.IsSpikeWave(waveNumber))
            {
                GameCueBus.Emit(CueKind.SpikeWarn, Vector2.zero);
            }
            spawned = 0;
            spawnTimer = 0f;
            running = true;
            if (currentWave.SpawnQueue.Length > 0) SpawnEnemy();
            Changed?.Invoke();
        }

        public int DamageAllEnemiesByMaxHpRatio(float ratio)
        {
            var hitCount = 0;
            for (var i = enemies.Count - 1; i >= 0; i--)
            {
                var enemy = enemies[i];
                if (enemy == null || enemy.Definition == null) continue;
                if (DamageEnemy(enemy, enemy.Definition.MaxHp * ratio)) hitCount++;
            }
            return hitCount;
        }

        public bool DamageEnemy(EnemyRuntime enemy, float damage)
        {
            if (enemy == null || !enemies.Contains(enemy))
            {
                return false;
            }

            var appliedDamage = Mathf.Max(0f, damage);
            enemy.Hp -= appliedDamage;
            if (enemy.Hp <= 0f)
            {
                KillEnemy(enemy);
            }
            else
            {
                if (appliedDamage > 0f) enemy.HitFlashRemaining = HIT_FLASH_DURATION;
                RefreshEnemyViews();
            }

            return true;
        }

        private void Update()
        {
            if (!running || currentWave == null)
            {
                return;
            }
            var deltaTime = Time.deltaTime;

            // R10-1 — 만료 처리가 피해와 이동보다 먼저다.
            status?.Tick(deltaTime);

            // R10-2 — DoT 처치가 같은 틱에 다시 움직이지 않도록 역순으로 먼저 적용한다.
            for (var i = enemies.Count - 1; i >= 0; i--)
            {
                var enemy = enemies[i];
                var damagePerSecond = status != null ? status.GetDotDamagePerSecond(enemy.Id) : 0f;
                if (damagePerSecond > 0f)
                {
                    DamageEnemy(enemy, damagePerSecond * deltaTime);
                }
            }


            spawnTimer -= deltaTime;
            if (spawned < currentWave.SpawnQueue.Length && spawnTimer <= 0f)
            {
                SpawnEnemy();
                spawnTimer = currentWave.SpawnInterval;
            }

            var worldLaneLength = GetWorldLaneLength();
            for (var i = enemies.Count - 1; i >= 0; i--)
            {
                var enemy = enemies[i];
                var moveSpeedActual = enemy.Definition.MoveSpeed * LaneSpeedBase * worldLaneLength;
                var speedMult = status != null ? status.GetSpeedMultiplier(enemy.Id) : 1f;
                enemy.Position += Vector2.down * moveSpeedActual * speedMult * deltaTime;

                // R10-5 — 강제 이동은 speedMult를 거치지 않는다. 정지 중에도 적용된다.
                var displace = status != null ? status.GetDisplacement(enemy.Id) : 0f;
                if (!Mathf.Approximately(displace, 0f))
                {
                    enemy.Position += Vector2.up * displace * moveSpeedActual * deltaTime;
                }
                var boundaryY = GetBaseBoundaryY();
                var laneLength = Mathf.Max(0.01f, spawnY - boundaryY);
                var progress = Mathf.Clamp01((spawnY - enemy.Position.y) / laneLength);
                if (progress >= baseProximityStart)
                {
                    rules?.MarkEnemyNearBase(enemy.Id, enemy.Position);
                }

                if (HasEnteredBase(enemy))
                {
                    status?.PurgeEnemy(enemy.Id);
                    enemies.RemoveAt(i);
                    ReleaseEnemyView(enemy);
                    EnemyLeaked?.Invoke(enemy);
                    var baseHp = GetComponent<BaseHPSystem>();
                    var maxHp = baseHp != null ? Mathf.Max(1, baseHp.MaxHp) : 1;
                    var leakDamage = enemy.Definition != null ? enemy.Definition.LeakDamage : 0;
                    GameCueBus.Emit(CueKind.LeakDamage, transform.position, leakDamage / (float)maxHp);
                    Changed?.Invoke();
                }
            }

            RefreshEnemyViews(true);

            if (spawned >= currentWave.SpawnQueue.Length && enemies.Count == 0)
            {
                var clearedWave = currentWave;
                running = false;
                currentWave = null;
                CompleteWave(clearedWave);
                Changed?.Invoke();
            }
        }

        private void SpawnEnemy()
        {
            var definition = currentWave.SpawnQueue[spawned];
            var enemy = new EnemyRuntime
            {
                Id = nextEnemyId++,
                Definition = definition,
                Hp = definition.MaxHp,
                Position = CreateSpawnPosition(),
                AnimPhase = UnityEngine.Random.value * GetEnemyWalkFrameCount(definition.Archetype)
            };
            enemies.Add(enemy);
            spawned++;
            if (currentWave.Kind == WaveKind.Boss && definition.Archetype == EnemyArchetype.Boss)
            {
                GameCueBus.Emit(CueKind.BossSpawn, enemy.Position);
            }
            SpawnProgressed?.Invoke(this, spawned, currentWave.SpawnQueue.Length);
            CreateEnemyView(enemy);
            RefreshEnemyViews();
            Changed?.Invoke();
        }

        private Vector2 CreateSpawnPosition()
        {
            return new Vector2(UnityEngine.Random.Range(-laneHalfWidth, laneHalfWidth), spawnY);
        }

        private bool HasEnteredBase(EnemyRuntime enemy)
        {
            if (enemy == null)
            {
                return false;
            }

            return enemy.Position.y <= GetBaseBoundaryY();
        }

        private float GetWorldLaneLength()
        {
            return Mathf.Max(0.01f, Mathf.Abs(spawnY - GetBaseBoundaryY()));
        }

        private float GetBaseBoundaryY()
        {
            return hasCachedBaseBoundary ? cachedBaseBoundaryY : baseY;
        }


        private void KillEnemy(EnemyRuntime enemy)
        {
            status?.PurgeEnemy(enemy.Id);
            enemies.Remove(enemy);
            ReleaseEnemyView(enemy);
            EnemyKilled?.Invoke(enemy);
            var variant = 0;
            if (enemy.Definition != null)
            {
                if (enemy.Definition.Archetype == EnemyArchetype.Boss) variant = 2;
                else if (enemy.Definition.Archetype == EnemyArchetype.Brute) variant = 1;
            }
            GameCueBus.Emit(CueKind.EnemyKill, enemy.Position, variant: variant);
            Changed?.Invoke();
        }

        private void CompleteWave(WaveDefinition clearedWave)
        {
            status?.PurgeAll();
            WaveCleared?.Invoke(clearedWave);
            GameCueBus.Emit(CueKind.WaveClear, Vector2.zero);
        }


#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool DebugCompleteWave()
        {
            if (!running || currentWave == null) return false;
            status?.PurgeAll();
            for (var i = enemies.Count - 1; i >= 0; i--) ReleaseEnemyView(enemies[i]);
            enemies.Clear();
            spawned = currentWave.SpawnQueue.Length;
            var clearedWave = currentWave;
            running = false;
            currentWave = null;
            CompleteWave(clearedWave);
            Changed?.Invoke();
            return true;
        }
#endif

        private void CreateEnemyView(EnemyRuntime enemy)
        {
            if (objectPool == null)
            {
                if (Application.isPlaying) Debug.LogError("[WaveSystem] ObjectPoolManager must be configured before creating enemy views.", this);
                enemy.View = null;
                return;
            }

            var view = objectPool.GetEnemyView(transform, $"Enemy_{enemy.Id}");
            if (view == null) return;
            enemy.View = view;
        }

        private void ApplyEnemyView(EnemyRuntime enemy)
        {
            if (enemy.View == null)
            {
                return;
            }

            var frameCount = GetEnemyWalkFrameCount(enemy.Definition.Archetype);
            var frameIndex = Mathf.FloorToInt(enemy.AnimPhase) % frameCount;
            var authoredSprite = GetEnemySprite(enemy.Definition.Archetype, frameIndex);
            var sprite = authoredSprite != null ? authoredSprite : ChaosVisuals.EnemySprite;
            var color = authoredSprite != null ? Color.white : enemy.Definition.Color;
            if (enemy.HitFlashRemaining > 0f)
            {
                var t = Mathf.Clamp01(enemy.HitFlashRemaining / HIT_FLASH_DURATION);
                var strength = HIT_FLASH_STRENGTH * (SaveManager.LoadReducedMotion() ? 0.5f : 1f);
                color = Color.Lerp(color, HIT_FLASH_COLOR, strength * t);
            }
            var visualHeight = GetEnemyVisualHeight(enemy.Definition.Archetype);
            if (objectPool == null)
            {
                if (Application.isPlaying) Debug.LogError("[WaveSystem] ObjectPoolManager must be configured before applying enemy views.", this);
                return;
            }

            objectPool.ApplyView(enemy.View, sprite, color, string.Empty, enemy.Position, visualHeight, 2.2f, 10);
        }

        private void RefreshEnemyViews(bool advanceWalkAnimation = false)
        {
            healthBarCandidates.Clear();
            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (advanceWalkAnimation)
                {
                    var animationFps = Mathf.Clamp(12f * enemy.Definition.MoveSpeed, 6f, 20f);
                    var frameCount = GetEnemyWalkFrameCount(enemy.Definition.Archetype);
                    enemy.AnimPhase = Mathf.Repeat(enemy.AnimPhase + animationFps * Time.deltaTime, frameCount);
                    enemy.HitFlashRemaining = Mathf.Max(0f, enemy.HitFlashRemaining - Time.deltaTime);
                }
                ApplyEnemyView(enemy);
                if (objectPool == null || !ShouldShowEnemyHealthBar(enemy))
                {
                    objectPool?.HideEnemyHealthBar(enemy.View);
                    continue;
                }

                healthBarCandidates.Add(enemy);
            }

            healthBarCandidates.Sort(CompareEnemyHealthBarPriority);
            for (var i = EnemyHealthBarCapacity; i < healthBarCandidates.Count; i++)
            {
                objectPool.HideEnemyHealthBar(healthBarCandidates[i].View);
            }

            var visibleCount = Mathf.Min(EnemyHealthBarCapacity, healthBarCandidates.Count);
            for (var i = visibleCount - 1; i >= 0; i--)
            {
                var enemy = healthBarCandidates[i];
                var maxHp = Mathf.Max(1f, enemy.Definition.MaxHp);
                objectPool.ApplyEnemyHealthBar(
                    enemy.View,
                    enemy.Position,
                    GetEnemyVisualHeight(enemy.Definition.Archetype),
                    GetEnemyHealthBarWidth(enemy.Definition.Archetype),
                    enemy.Hp / maxHp);
            }
        }

        private static bool ShouldShowEnemyHealthBar(EnemyRuntime enemy)
        {
            if (enemy == null || enemy.Definition == null)
            {
                return false;
            }

            var archetype = enemy.Definition.Archetype;
            return archetype == EnemyArchetype.Brute
                || archetype == EnemyArchetype.Boss
                || enemy.Hp < enemy.Definition.MaxHp - 0.001f;
        }

        private static int CompareEnemyHealthBarPriority(EnemyRuntime left, EnemyRuntime right)
        {
            var depthComparison = left.Position.y.CompareTo(right.Position.y);
            return depthComparison != 0 ? depthComparison : left.Id.CompareTo(right.Id);
        }

        private static float GetEnemyHealthBarWidth(EnemyArchetype archetype)
        {
            float multiplier;
            switch (archetype)
            {
                case EnemyArchetype.Runner:
                    multiplier = 0.7f;
                    break;
                case EnemyArchetype.Brute:
                    multiplier = 1.6f;
                    break;
                case EnemyArchetype.Boss:
                    multiplier = 2.6f;
                    break;
                default:
                    multiplier = 1f;
                    break;
            }

            return Mathf.Max(48f, EnemyHealthBarBaseWidth * multiplier);
        }

        private Sprite GetEnemySprite(EnemyArchetype archetype, int frameIndex)
        {
            var frames = GetEnemyWalkSprites(archetype);
            if (frames != null && frames.Length > 0)
            {
                var clampedIndex = Mathf.Clamp(frameIndex, 0, frames.Length - 1);
                if (frames[clampedIndex] != null)
                {
                    return frames[clampedIndex];
                }
            }

            return enemySprite;
        }

        private Sprite[] GetEnemyWalkSprites(EnemyArchetype archetype)
        {
            switch (archetype)
            {
                case EnemyArchetype.Runner:
                    return squirrelWalkSprites;
                case EnemyArchetype.Brute:
                    return raccoonWalkSprites;
                case EnemyArchetype.Boss:
                    return coyoteWalkSprites;
                default:
                    return pigeonWalkSprites;
            }
        }

        private static int GetEnemyWalkFrameCount(EnemyArchetype archetype)
        {
            switch (archetype)
            {
                case EnemyArchetype.Runner:
                    return SquirrelWalkFrameCount;
                case EnemyArchetype.Brute:
                    return RaccoonWalkFrameCount;
                case EnemyArchetype.Boss:
                    return CoyoteWalkFrameCount;
                default:
                    return PigeonWalkFrameCount;
            }
        }

        private static float GetEnemyVisualHeight(EnemyArchetype archetype)
        {
            const float gruntHeight = 0.92f;
            switch (archetype)
            {
                case EnemyArchetype.Runner:
                    return gruntHeight * 0.7f;
                case EnemyArchetype.Brute:
                    return gruntHeight * 1.6f;
                case EnemyArchetype.Boss:
                    return gruntHeight * 2.6f;
                default:
                    return gruntHeight;
            }
        }

        private void ReleaseEnemyView(EnemyRuntime enemy)
        {
            if (enemy == null || enemy.View == null)
            {
                return;
            }

            if (objectPool != null)
            {
                objectPool.ReleaseView(enemy.View);
            }
            else
            {
                ChaosVisuals.DestroyView(enemy.View);
            }

            enemy.View = null;
        }

        private static void FitViewHeight(Transform target, SpriteRenderer renderer, float desiredHeight)
        {
            var spriteHeight = renderer.sprite != null ? renderer.sprite.bounds.size.y : 1f;
            var scale = spriteHeight > 0.001f ? desiredHeight / spriteHeight : desiredHeight;
            target.localScale = Vector3.one * scale;
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
            EnemyKilled = null;
            EnemyLeaked = null;
            WaveCleared = null;
            SpawnProgressed = null;
            RoundBoundaryReached = null;
        }
    }

    public sealed class TowerCombat : MonoBehaviour, IRuleDotProcessor
    {
        [SerializeField] private BoardSystem board;
        [SerializeField] private WaveSystem wave;
        [SerializeField] private ScoreSystem score;
        [SerializeField] private RuleDraftSystem rules;
        [SerializeField] private EconomySystem economy;
        [SerializeField] private ObjectPoolManager objectPool;
        [SerializeField] private float baseY;

        private struct AttackHit
        {
            public EnemyRuntime Enemy;
            public float Damage;
            public Vector2 HitPosition;
            public int SourceTowerId;
            public int CritStacks;
            public bool CanCarryDamage;
            public bool IsPierceImpact;
            public int PierceVariant;
            public int ShotIndex;
            public float VisualDelay;
            public bool IsSpreadSecondary;
            public bool EmitSpreadRipple;
            public float EmberDamageRatio;
            public float EmberDuration;
            public int EmberRuleId;
            public bool IsDot;
            public int DotRuleId;
            public int DotChainDepth;
            public int BranchExplosionDepth;
            public float DotRemainingDuration;
            public float DotTickInterval;
        }

        private struct PendingHit
        {
            public AttackHit Hit;
            public float Delay;
            public int HitIndex;
            public int HitCount;
        }

        private struct AlleyStackState
        {
            public int LastTargetId;
            public int Stacks;
        }


        internal sealed class AreaDotField
        {
            public TowerDefinition Definition;
            public TowerInstance SourceTower;
            public int SourceTowerId;
            public float DamageScale;
            public Vector2 Position;
            public float Radius;
            public float Duration;
            public float TickInterval;
            public float Elapsed;
            public float NextTickAt;
            public int ChainDepth;
        }

        private readonly List<AreaDotField> activeAreaDotFields = new List<AreaDotField>();
        private readonly List<PendingHit> pendingHits = new List<PendingHit>();
        private readonly Dictionary<int, AlleyStackState> alleyStackStates = new Dictionary<int, AlleyStackState>();
        private readonly List<EnemyRuntime> areaTargets = new List<EnemyRuntime>(24);
        private readonly RuleAttackFrame attackFrame = new RuleAttackFrame();

        internal IReadOnlyList<AreaDotField> ActiveAreaDotFields => activeAreaDotFields;

        public void Configure(BoardSystem boardSystem, WaveSystem waveSystem, ScoreSystem scoreSystem, RuleDraftSystem ruleSystem, ObjectPoolManager poolManager)
        {
            Configure(boardSystem, waveSystem, scoreSystem, ruleSystem, economy, poolManager);
        }

        public void Configure(BoardSystem boardSystem, WaveSystem waveSystem, ScoreSystem scoreSystem, RuleDraftSystem ruleSystem, EconomySystem economySystem, ObjectPoolManager poolManager)
        {
            board = boardSystem;
            wave = waveSystem;
            score = scoreSystem;
            rules = ruleSystem;
            economy = economySystem;
            objectPool = poolManager;
            objectPool?.SetAreaDotFieldSource(this);
        }

        public void Configure(BoardSystem boardSystem, WaveSystem waveSystem, ScoreSystem scoreSystem, RuleDraftSystem ruleSystem)
        {
            Configure(boardSystem, waveSystem, scoreSystem, ruleSystem, objectPool);
        }

        private void OnDisable()
        {
            EmitFieldLoopStateIfActive();
            activeAreaDotFields.Clear();
            pendingHits.Clear();
            alleyStackStates.Clear();
        }

        private void Update()
        {
            if (board == null || wave == null)
            {
                return;
            }

            if (!wave.IsRunning)
            {
                EmitFieldLoopStateIfActive();
                activeAreaDotFields.Clear();
                pendingHits.Clear();
                alleyStackStates.Clear();
                return;
            }

            UpdatePendingHits(Time.deltaTime);
            UpdateAreaDotFields(Time.deltaTime);
            rules?.AdvanceRuleDots(Time.deltaTime, this);

            var enemies = wave.Enemies;
            var towers = board.Towers;
            for (var i = 0; i < towers.Count; i++)
            {
                var tower = towers[i];
                tower.Cooldown -= Time.deltaTime;
                if (tower.Cooldown > 0f)
                {
                    continue;
                }

                if (objectPool != null && objectPool.IsTowerAttackPending(tower.View))
                {
                    continue;
                }

                var definition = board.GetDefinition(tower);
                var target = FindTarget(tower, definition, enemies);
                if (target == null)
                {
                    rules?.ResetTowerRuntime(tower.Id, RuleRuntimeReset.OnIdle);
                    continue;
                }

                Fire(tower, definition, target);
                var intervalMultiplier = rules != null ? rules.TowerAttackIntervalMultiplier : 1f;
                if (rules != null)
                {
                    var runtimeMods = RuleMods.Identity();
                    rules.ContributeTowerRuntimeMods(tower.Id, Time.time, ref runtimeMods);
                    intervalMultiplier /= Mathf.Max(float.Epsilon, runtimeMods.TowerAttackSpeedMultiplier);
                }
                var baseInterval = definition.AttackType == TowerAttackType.AreaDoT
                    ? definition.RedeployInterval
                    : definition.FireInterval;
                var upgradedInterval = UpgradeTuning.AttackInterval(baseInterval, tower.Upgrade);
                tower.Cooldown = Mathf.Max(float.Epsilon, upgradedInterval * intervalMultiplier);
            }
        }

        private EnemyRuntime FindTarget(TowerInstance tower, TowerDefinition definition, IReadOnlyList<EnemyRuntime> enemies)
        {
            var range = GetTowerRange(tower, definition);
            EnemyRuntime best = null;
            var targetFarthest = rules != null && rules.TargetFarthestEnemy;
            var bestMetric = targetFarthest ? float.NegativeInfinity : float.PositiveInfinity;

            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                var metric = enemy.Position.y;
                if (IsWithinReach(enemy.Position, range)
                    && (targetFarthest ? metric > bestMetric : metric < bestMetric))
                {
                    best = enemy;
                    bestMetric = metric;
                }
            }

            return best;
        }

        private float GetTowerRange(TowerInstance tower, TowerDefinition definition)
        {
            var upgradedRange = UpgradeTuning.TowerRange(definition != null ? definition.Range : 0f, tower != null ? tower.Upgrade : null);
            return upgradedRange * (rules != null ? rules.TowerRangeMultiplier : 1f);
        }

        private bool IsWithinReach(Vector2 enemyPosition, float range)
        {
            var boundaryY = board != null ? board.GetBaseBoundaryY() : baseY;
            var depth = enemyPosition.y - boundaryY;
            if (depth < 0f)
            {
                return false;
            }

            var radius = Mathf.Max(0f, range);
            return enemyPosition.x * enemyPosition.x + depth * depth <= radius * radius;
        }

        private void Fire(TowerInstance tower, TowerDefinition definition, EnemyRuntime target)
        {
            var towerPosition = board.GetTowerWorldPosition(tower);
            var targetPosition = target.Position;
            var hits = new List<AttackHit>();
            var projectileTargets = new List<Vector2>(20);
            var projectileContinuesPastTarget = new List<bool>(20);
            var areaRadius = 0f;
            Action resolveAttack;

            if (definition.AttackType == TowerAttackType.AreaDoT)
            {
                areaRadius = definition.SplashRadius * (rules != null ? rules.TowerAreaMultiplier : 1f);
                var capturedRadius = areaRadius;
                var capturedTower = tower;
                resolveAttack = () => SpawnAreaDotFields(definition, capturedTower, targetPosition, capturedRadius);
            }
            else if (definition.AttackType == TowerAttackType.PierceLine || (rules != null && rules.AddsPierceTarget))
            {
                var nativePierce = definition.AttackType == TowerAttackType.PierceLine;
                var pierceCount = nativePierce
                    ? UpgradeTuning.SniperPierceCount(definition.BasePierceCount, tower.Upgrade)
                    : 1;
                if (rules != null && rules.AddsPierceTarget)
                {
                    pierceCount++;
                }

                var lineCount = nativePierce && tower.Upgrade.HasBranch(7) ? 2 : 1;
                var excludedAimTargetId = -1;
                var totalPrimaryHits = 0;
                for (var line = 0; line < lineCount; line++)
                {
                    var candidates = BuildPierceCandidates(
                        towerPosition,
                        target,
                        GetTowerRange(tower, definition),
                        wave.Enemies,
                        nativePierce && tower.Upgrade.HasBranch(6),
                        excludedAimTargetId,
                        out var aimTargetId);
                    if (line > 0 && candidates.Count == 0)
                    {
                        candidates = BuildPierceCandidates(
                            towerPosition,
                            target,
                            GetTowerRange(tower, definition),
                            wave.Enemies,
                            true,
                            -1,
                            out aimTargetId);
                    }
                    excludedAimTargetId = aimTargetId;

                    var hitsThisLine = Mathf.Min(pierceCount, candidates.Count);
                    totalPrimaryHits += hitsThisLine;
                    if (hitsThisLine > 0)
                    {
                        projectileTargets.Add(candidates[hitsThisLine - 1].Position);
                        projectileContinuesPastTarget.Add(nativePierce && ShouldSniperProjectileContinue(hitsThisLine, pierceCount));
                    }
                    var endpointDistance = hitsThisLine > 0
                        ? Vector2.Distance(towerPosition, candidates[hitsThisLine - 1].Position)
                        : 0f;
                    for (var i = 0; i < hitsThisLine; i++)
                    {
                        var enemy = candidates[i];
                        var damage = CalculateDamage(
                            tower,
                            definition,
                            enemy,
                            i + 1,
                            hitsThisLine,
                            nativePierce,
                            false,
                            out var emberRatio,
                            out var emberDuration,
                            out var critStacks);
                        if (nativePierce)
                        {
                            damage *= UpgradeTuning.SniperPierceDamageScaleForHits(
                                definition.BasePierceCount,
                                tower.Upgrade,
                                hitsThisLine);
                        }
                        if (nativePierce && rules != null)
                        {
                            damage *= rules.PierceDamageMultiplier;
                        }

                        var distanceRatio = endpointDistance > 0.0001f
                            ? Mathf.Clamp01(Vector2.Distance(towerPosition, enemy.Position) / endpointDistance)
                            : 1f;
                        AddAttackHit(hits, tower.Id, enemy, damage, emberRatio, emberDuration, attackFrame.EmberRuleId,
                            nativePierce, i, line,
                            ObjectPoolManager.PROJECTILE_FLIGHT_TIME * distanceRatio + line * ObjectPoolManager.MULTISHOT_STAGGER, critStacks);
                    }
                }

                AppendSniperExplosionHits(hits, tower);
                AppendSpreadHits(hits, totalPrimaryHits);
                resolveAttack = () => ApplyAttackHits(hits);
            }
            else
            {
                var shotCount = UpgradeTuning.AlleyProjectileCount(tower.Upgrade);
                var shotDamageScale = 1f;
                if (tower.Upgrade.HasBranch(1))
                {
                    shotCount = Mathf.Min(20, shotCount * 3);
                    shotDamageScale = UpgradeTuning.AlleyTripleShotDamageScale;
                }
                else if (tower.Upgrade.HasBranch(0))
                {
                    shotCount = Mathf.Min(20, shotCount * 2);
                }

                for (var shot = 0; shot < Mathf.Max(1, shotCount); shot++)
                {
                    var shotTarget = tower.Upgrade.HasBranch(2) && shot % 2 == 1
                        ? FindAlternateTarget(target, GetTowerRange(tower, definition))
                        : target;
                    projectileTargets.Add(shotTarget.Position);
                    projectileContinuesPastTarget.Add(false);
                    var damage = CalculateDamage(
                        tower,
                        definition,
                        shotTarget,
                        shot + 1,
                        shotCount,
                        false,
                        false,
                        out var emberRatio,
                        out var emberDuration,
                        out var critStacks) * shotDamageScale;
                    if (tower.Upgrade.HasBranch(2))
                    {
                        damage *= UpgradeTuning.BranchPowerRatio;
                    }
                    damage *= GetAlleyStackDamageMultiplier(tower, shotTarget);
                    AddAttackHit(hits, tower.Id, shotTarget, damage, emberRatio, emberDuration, attackFrame.EmberRuleId,
                        shotIndex: shot,
                        visualDelay: ObjectPoolManager.PROJECTILE_FLIGHT_TIME + shot * ObjectPoolManager.MULTISHOT_STAGGER,
                        critStacks: critStacks);
                }
                AppendSpreadHits(hits, shotCount);
                resolveAttack = () => ApplyAttackHits(hits);
            }

            if (objectPool != null)
            {
                objectPool.PlayTowerAttack(tower.Faction, towerPosition, targetPosition, projectileTargets,
                    projectileContinuesPastTarget, areaRadius, tower.View, resolveAttack);
            }
            else
            {
                resolveAttack();
            }
        }

        private List<EnemyRuntime> BuildPierceCandidates(
                    Vector2 origin,
                    EnemyRuntime primary,
                    float range,
                    IReadOnlyList<EnemyRuntime> enemies,
                    bool alignForMostHits,
                    int excludedAimTargetId,
                    out int aimTargetId)
        {
            var result = new List<EnemyRuntime>();
            aimTargetId = primary != null ? primary.Id : -1;
            if (enemies == null || primary == null)
            {
                return result;
            }

            if (!alignForMostHits)
            {
                for (var i = 0; i < enemies.Count; i++)
                {
                    var enemy = enemies[i];
                    if (enemy != null
                        && Mathf.Abs(enemy.Position.x - primary.Position.x) < 0.62f
                        && IsWithinReach(enemy.Position, range))
                    {
                        result.Add(enemy);
                    }
                }
                result.Sort(ComparePierceTargets);
                return result;
            }

            var bestCount = -1;
            var bestAimId = int.MaxValue;
            for (var aimIndex = 0; aimIndex < enemies.Count; aimIndex++)
            {
                var aim = enemies[aimIndex];
                if (aim == null || aim.Id == excludedAimTargetId || !IsWithinReach(aim.Position, range))
                {
                    continue;
                }

                var direction = aim.Position - origin;
                if (direction.sqrMagnitude <= 0.0001f)
                {
                    continue;
                }
                direction.Normalize();

                var line = new List<EnemyRuntime>();
                for (var enemyIndex = 0; enemyIndex < enemies.Count; enemyIndex++)
                {
                    var enemy = enemies[enemyIndex];
                    if (enemy == null || !IsWithinReach(enemy.Position, range))
                    {
                        continue;
                    }

                    var offset = enemy.Position - origin;
                    var projection = Vector2.Dot(offset, direction);
                    var perpendicularSq = Mathf.Max(0f, offset.sqrMagnitude - projection * projection);
                    if (projection >= 0f && perpendicularSq < 0.62f * 0.62f)
                    {
                        line.Add(enemy);
                    }
                }

                if (line.Count > bestCount || (line.Count == bestCount && aim.Id < bestAimId))
                {
                    result = line;
                    bestCount = line.Count;
                    bestAimId = aim.Id;
                    aimTargetId = aim.Id;
                }
            }

            result.Sort((left, right) =>
            {
                var distance = (left.Position - origin).sqrMagnitude.CompareTo((right.Position - origin).sqrMagnitude);
                return distance != 0 ? distance : left.Id.CompareTo(right.Id);
            });
            return result;
        }

        private EnemyRuntime FindAlternateTarget(EnemyRuntime primary, float range)
        {
            if (wave == null || primary == null)
            {
                return primary;
            }

            EnemyRuntime best = null;
            var enemies = wave.Enemies;
            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null || enemy == primary || !IsWithinReach(enemy.Position, range))
                {
                    continue;
                }

                if (best == null || ComparePierceTargets(enemy, best) < 0)
                {
                    best = enemy;
                }
            }
            return best ?? primary;
        }



        private float CalculateDamage(
            TowerInstance tower,
            TowerDefinition definition,
            EnemyRuntime enemy,
            int hitIndex,
            int hitCount,
            bool isNativePierce,
            bool isDot,
            out float emberRatio,
            out float emberDuration,
            out int critStacks,
            float baseDamageOverride = -1f)
        {
            var baseDamage = baseDamageOverride >= 0f ? baseDamageOverride : definition.Damage;
            var damage = baseDamage * (tower.Upgrade != null ? tower.Upgrade.DMult : 1f);
            if (isNativePierce && tower.Upgrade != null && tower.Upgrade.HasBranch(6))
            {
                damage *= UpgradeTuning.BranchPowerRatio;
            }
            if (isNativePierce && tower.Upgrade != null && tower.Upgrade.HasBranch(8))
            {
                damage *= UpgradeTuning.WeightedPierceDamageMultiplier(hitIndex, hitCount);
            }
            emberRatio = 0f;
            emberDuration = 0f;

            var runtimeMods = RuleMods.Identity();
            if (rules != null)
            {
                rules.ContributeTowerRuntimeMods(tower.Id, Time.time, ref runtimeMods);
            }

            var critChance = tower.Faction == TowerFaction.Alley
                ? UpgradeTuning.AlleyCritChance(definition.CritChance, tower.Upgrade)
                : 0f;
            critChance += rules != null ? rules.TowerCritChanceAdd + runtimeMods.TowerCritChanceAdd : 0f;
            var critMultiplier = definition.CritMult > 0f ? definition.CritMult : 2f;
            if (rules != null)
            {
                critMultiplier += Mathf.Max(0f, rules.TowerCritMultiplierAdd + runtimeMods.TowerCritMultiplierAdd);
            }

            critStacks = UpgradeTuning.CriticalStackCount(critChance, UnityEngine.Random.value);
            var isCrit = critStacks > 0;
            if (isCrit)
            {
                damage *= Mathf.Pow(Mathf.Max(1f, critMultiplier), critStacks);
            }

            if (rules == null)
            {
                return damage;
            }

            damage *= rules.TowerDamageMultiplier;
            damage += rules.TowerBonusDamagePerHit;
            if (enemy != null)
            {
                damage += Mathf.Max(0f, enemy.Hp) * rules.TowerCurrentHpDamageRate;
                if (rules.ExecuteHpRatio > 0f && enemy.Definition != null && enemy.Definition.MaxHp > 0f && enemy.Hp / enemy.Definition.MaxHp <= rules.ExecuteHpRatio)
                {
                    damage = Mathf.Max(damage, enemy.Hp);
                }
            }

            damage *= runtimeMods.TowerDamageMultiplier;
            if (!isCrit)
            {
                rules.ResetTowerRuntime(tower.Id, RuleRuntimeReset.OnNonCrit);
            }

            if (rules.TowerDoubleAttackChance > 0f && UnityEngine.Random.value < rules.TowerDoubleAttackChance)
            {
                damage *= 2f;
            }

            if (isDot && enemy != null && enemy.Definition != null)
            {
                damage += enemy.Definition.MaxHp * rules.DotMaxHpPerTickAdd;
                damage *= rules.TowerDotMultiplier;
            }

            var towerPosition = board.GetTowerWorldPosition(tower);
            var range = Mathf.Max(float.Epsilon, GetTowerRange(tower, definition));
            // Rule 12 is authored as Always, but its value is tower-specific. The attack
            // frame evaluates it from the final augmented/branched radius and canonical lane length.
            var laneLength = board != null ? Mathf.Max(float.Epsilon, board.GetLaneLength()) : range;
            var normalizedDistance = range / laneLength;
            attackFrame.Reset();
            var args = new RuleTriggerArgs(
                sourceId: tower.Id,
                targetId: enemy != null ? enemy.Id : 0,
                worldPosition: enemy != null ? enemy.Position : towerPosition,
                enemyHpRatio: enemy != null && enemy.Definition != null && enemy.Definition.MaxHp > 0f ? enemy.Hp / enemy.Definition.MaxHp : 0f,
                isCrit: isCrit,
                hitIndex: hitIndex,
                hitCount: hitCount,
                time: Time.time,
                normalizedDistance: normalizedDistance,
                targetHasDot: IsEnemyDotAffected(enemy),
                isNativePierce: isNativePierce,
                isDot: isDot,
                waveIndex: wave != null ? wave.CurrentWaveNumber : 0,
                attackFrame: attackFrame);
            rules.FireTrigger(RuleTrigger.OnTowerAttack, args);
            GameCueBus.Emit(CueKind.TowerFire, towerPosition, variant: (int)tower.Faction);
            if (rules.EmberDamageRatio > attackFrame.EmberDamageRatio)
            {
                attackFrame.EmberDamageRatio = rules.EmberDamageRatio;
                attackFrame.EmberDuration = rules.EmberDuration;
                attackFrame.EmberRuleId = rules.EmberRuleId;
            }
            if (attackFrame.GoldReward > 0)
            {
                economy?.AddGold(attackFrame.GoldReward);
            }
            damage *= attackFrame.DamageMultiplier;
            if (enemy != null)
            {
                damage *= rules.RuntimeState.GetEnemyDamageTakenMultiplier(enemy.Id);
            }

            emberRatio = attackFrame.EmberDamageRatio;
            emberDuration = attackFrame.EmberDuration;

            return Mathf.Max(0f, damage);
        }

        private void SpawnAreaDotFields(TowerDefinition definition, TowerInstance sourceTower, Vector2 position, float radius)
        {
            // G3-dependent branch IDs 12-14 are deliberately not offered. Existing
            // saved bits therefore do not reactivate their retired multi-field behavior.
            SpawnAreaDotField(definition, sourceTower, position, radius);
        }
        private void SpawnAreaDotField(TowerDefinition definition, TowerInstance sourceTower, Vector2 position, float radius, int chainDepth = 0, float damageScale = 1f)
        {
            if (wave == null || !wave.IsRunning || definition == null)
            {
                return;
            }

            activeAreaDotFields.Add(new AreaDotField
            {
                Definition = definition,
                SourceTower = sourceTower,
                SourceTowerId = sourceTower != null ? sourceTower.Id : 0,
                DamageScale = Mathf.Max(0f, damageScale),
                Position = position,
                Radius = Mathf.Max(0f, radius),
                Duration = UpgradeTuning.WitchDuration(definition.DotDuration, sourceTower != null ? sourceTower.Upgrade : null),
                TickInterval = Mathf.Max(0.01f, definition.DotTickInterval),
                Elapsed = 0f,
                NextTickAt = Mathf.Max(0.01f, definition.DotTickInterval),
                ChainDepth = Mathf.Max(0, chainDepth)
            });
            GameCueBus.Emit(CueKind.FieldDeploy, position, variant: (int)TowerFaction.Witch);
            GameCueBus.Emit(CueKind.FieldLoopState, position, variant: activeAreaDotFields.Count);
        }

        private void UpdateAreaDotFields(float deltaTime)
        {
            var countBeforeUpdate = activeAreaDotFields.Count;
            for (var i = activeAreaDotFields.Count - 1; i >= 0; i--)
            {
                var field = activeAreaDotFields[i];
                field.Elapsed += Mathf.Max(0f, deltaTime);

                while (field.NextTickAt <= field.Duration && field.NextTickAt <= field.Elapsed)
                {
                    ApplyAreaDotTick(field);
                    field.NextTickAt += field.TickInterval;
                }

                if (field.Elapsed >= field.Duration)
                {
                    activeAreaDotFields.RemoveAt(i);
                }
            }

            if (activeAreaDotFields.Count != countBeforeUpdate)
            {
                GameCueBus.Emit(CueKind.FieldLoopState, Vector2.zero, variant: activeAreaDotFields.Count);
            }
        }

        private void EmitFieldLoopStateIfActive()
        {
            if (activeAreaDotFields.Count > 0)
            {
                GameCueBus.Emit(CueKind.FieldLoopState, Vector2.zero, variant: 0);
            }
        }

        private void ApplyAreaDotTick(AreaDotField field)
        {
            if (field == null || field.Definition == null || wave == null || !wave.IsRunning)
            {
                return;
            }

            var radiusSq = field.Radius * field.Radius;
            var enemies = wave.Enemies;
            areaTargets.Clear();
            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if ((enemy.Position - field.Position).sqrMagnitude <= radiusSq)
                {
                    areaTargets.Add(enemy);
                }
            }

            if (rules != null && rules.AddsPierceTarget)
            {
                AddNearestOutsideAreaTarget(enemies, field.Position, radiusSq);
            }

            var hitCount = areaTargets.Count;
            var densityMultiplier = 1f + (rules != null ? rules.DensityDamagePerTargetAdd * hitCount : 0f);
            var sourceTower = field.SourceTower ?? FindTower(field.SourceTowerId);
            if (sourceTower == null)
            {
                return;
            }

            for (var i = hitCount - 1; i >= 0; i--)
            {
                var enemy = areaTargets[i];
                var damage = CalculateDamage(
                    sourceTower,
                    field.Definition,
                    enemy,
                    i + 1,
                    hitCount,
                    false,
                    true,
                    out var emberRatio,
                    out var emberDuration,
                    out _,
                    field.Definition.DotTickDamage) * densityMultiplier * Mathf.Max(0f, field.DamageScale);
                ApplyDamageNow(new AttackHit
                {
                    Enemy = enemy,
                    Damage = damage,
                    HitPosition = enemy.Position,
                    SourceTowerId = field.SourceTowerId,
                    CritStacks = 0,
                    EmberDamageRatio = emberRatio,
                    EmberDuration = emberDuration,
                    IsDot = true,
                    DotChainDepth = field.ChainDepth,
                    DotRemainingDuration = Mathf.Max(0f, field.Duration - field.Elapsed),
                    DotTickInterval = field.TickInterval
                });
            }
        }

        private static int ComparePierceTargets(EnemyRuntime left, EnemyRuntime right)
        {
            var depthComparison = left.Position.y.CompareTo(right.Position.y);
            return depthComparison != 0 ? depthComparison : left.Id.CompareTo(right.Id);
        }

        private static void AddAttackHit(List<AttackHit> hits, int sourceTowerId, EnemyRuntime enemy, float damage, float emberRatio,
            float emberDuration, int emberRuleId, bool isPierceImpact = false, int pierceVariant = 0,
            int shotIndex = 0, float visualDelay = 0f, int critStacks = 0)
        {
            if (hits == null || enemy == null)
            {
                return;
            }

            hits.Add(new AttackHit
            {
                Enemy = enemy,
                Damage = damage,
                HitPosition = enemy.Position,
                SourceTowerId = sourceTowerId,
                CanCarryDamage = true,
                IsPierceImpact = isPierceImpact,
                PierceVariant = pierceVariant,
                ShotIndex = Mathf.Max(0, shotIndex),
                VisualDelay = Mathf.Max(0f, visualDelay),
                CritStacks = Mathf.Max(0, critStacks),
                EmberDamageRatio = emberRatio,
                EmberDuration = emberDuration,
                EmberRuleId = emberRuleId
            });
        }

        private void ApplyAttackHits(List<AttackHit> hits)
        {
            if (hits == null || wave == null || !wave.IsRunning)
            {
                return;
            }

            var hitCount = hits.Count;
            for (var i = 0; i < hits.Count; i++)
            {
                var hit = hits[i];
                if (hit.VisualDelay > 0f)
                {
                    var delay = hit.VisualDelay;
                    hit.VisualDelay = 0f;
                    pendingHits.Add(new PendingHit
                    {
                        Hit = hit,
                        Delay = delay,
                        HitIndex = i + 1,
                        HitCount = hitCount
                    });
                    continue;
                }

                ApplyOneHit(hit, i + 1, hitCount);
            }
        }

        private void ApplyOneHit(in AttackHit hit, int hitIndex, int hitCount)
        {
            if (hit.CanCarryDamage)
            {
                ApplyAttackHitWithCarry(hit, hitIndex, hitCount);
            }
            else
            {
                ApplyDamageNow(hit);
            }
        }

        private void UpdatePendingHits(float deltaTime)
        {
            if (pendingHits.Count == 0) return;
            if (wave == null || !wave.IsRunning)
            {
                pendingHits.Clear();
                return;
            }

            deltaTime = Mathf.Max(0f, deltaTime);
            for (var i = pendingHits.Count - 1; i >= 0; i--)
            {
                var pending = pendingHits[i];
                pending.Delay -= deltaTime;
                if (pending.Delay > 0f)
                {
                    pendingHits[i] = pending;
                    continue;
                }

                pendingHits.RemoveAt(i);
                ApplyOneHit(pending.Hit, pending.HitIndex, pending.HitCount);
            }
        }

        private void ApplyAttackHitWithCarry(in AttackHit originalHit, int hitIndex, int hitCount)
        {
            var enemy = originalHit.Enemy;
            if (rules == null || wave == null || enemy == null || !wave.ContainsEnemy(enemy))
            {
                return;
            }

            var hit = originalHit;
            attackFrame.Reset();
            var args = new RuleTriggerArgs(
                sourceId: hit.SourceTowerId,
                targetId: enemy.Id,
                worldPosition: hit.HitPosition,
                enemyHpRatio: enemy.Definition != null && enemy.Definition.MaxHp > 0f ? enemy.Hp / enemy.Definition.MaxHp : 0f,
                hitIndex: hitIndex,
                hitCount: hitCount,
                time: Time.time,
                attackFrame: attackFrame);
            rules.FireAttackHitBefore(args);
            hit.Damage = Mathf.Max(0f, hit.Damage + attackFrame.BonusDamage);
            var hpBefore = Mathf.Max(0f, enemy.Hp);
            if (!ApplyDamageNow(hit))
            {
                return;
            }

            attackFrame.OverkillDamage = Mathf.Max(0f, hit.Damage - hpBefore);
            rules.FireAttackHitAfter(args);
        }

        private bool ApplyDamageNow(in AttackHit hit)
        {
            var enemy = hit.Enemy;
            if (wave == null || enemy == null)
            {
                return false;
            }

            var killed = hit.Damage >= enemy.Hp;
            if (killed && rules != null && wave.ContainsEnemy(enemy))
            {
                attackFrame.Reset();
                var killArgs = new RuleTriggerArgs(
                    sourceId: hit.SourceTowerId,
                    targetId: enemy.Id,
                    worldPosition: hit.HitPosition,
                    time: Time.time,
                    isDot: hit.IsDot,
                    dotChainDepth: hit.DotChainDepth,
                    attackFrame: attackFrame);
                rules.FireTrigger(RuleTrigger.OnEnemyKilled, killArgs);
            }

            if (!wave.DamageEnemy(enemy, hit.Damage))
            {
                return false;
            }

            var sourceTower = FindTower(hit.SourceTowerId);
            var sourceFaction = sourceTower != null ? sourceTower.Faction : TowerFaction.Witch;
            if (!hit.IsSpreadSecondary)
            {
                if (hit.IsPierceImpact)
                {
                    GameCueBus.Emit(CueKind.PierceHit, hit.HitPosition, variant: hit.PierceVariant);
                    objectPool?.ShowTowerHitImpact(hit.HitPosition, TowerImpactVfxKind.Pierce,
                        sourceFaction, hit.VisualDelay, hit.CritStacks);
                }
                else
                {
                    var sourceDefinition = sourceTower != null && board != null ? board.GetDefinition(sourceTower) : null;
                    var isSplash = hit.IsDot || sourceFaction == TowerFaction.Witch
                        || (sourceDefinition != null && sourceDefinition.AttackType == TowerAttackType.AreaDoT);
                    objectPool?.ShowTowerHitImpact(hit.HitPosition,
                        isSplash ? TowerImpactVfxKind.Splash : TowerImpactVfxKind.Shard,
                        sourceFaction,
                        hit.VisualDelay, hit.CritStacks);
                }
            }
            if (hit.EmitSpreadRipple)
            {
                objectPool?.ShowSpreadRipple(hit.HitPosition, GetAreaBaselineRadius(), sourceFaction,
                    hit.VisualDelay);
            }
            if (hit.CritStacks > 0)
            {
                GameCueBus.Emit(CueKind.TowerCrit, hit.HitPosition, magnitude: hit.CritStacks);
            }
            objectPool?.ShowDamageNumber(hit.HitPosition, hit.Damage, hit.VisualDelay, hit.CritStacks);
            score?.RegisterDamage(hit.Damage);

            if (!killed && hit.EmberDamageRatio > 0f && hit.EmberDuration > 0f && rules != null)
            {
                var tickInterval = GetRuleDotTickInterval();
                rules.ApplyOrRefreshRuleDot(new RuleDotState
                {
                    RuleId = hit.EmberRuleId,
                    SourceTowerId = hit.SourceTowerId,
                    TargetId = enemy.Id,
                    TickDamage = hit.Damage * hit.EmberDamageRatio,
                    RemainingDuration = hit.EmberDuration,
                    TickInterval = tickInterval,
                    TimeUntilTick = tickInterval,
                    LastPosition = enemy.Position
                });
            }

            if (!killed)
            {
                return true;
            }
            TrySpawnDerivedAreaDot(hit);
            TryChainSniperExplosion(hit);
            if (rules == null)
            {
                return true;
            }

            if (attackFrame.PandemicRequested)
            {
                TrySpreadPandemic(hit);
            }

            if (!hit.IsDot)
            {
                rules.RemoveEnemyRuntime(enemy.Id);
            }
            else
            {
                rules.RemoveEnemyRuleEntries(enemy.Id);
            }

            return true;
        }

        public bool ProcessRuleDotTick(in RuleDotState dot)
        {
            var enemy = FindEnemy(dot.TargetId);
            if (enemy == null || enemy.Definition == null)
            {
                return false;
            }

            var damage = dot.TickDamage + enemy.Definition.MaxHp * (rules != null ? rules.DotMaxHpPerTickAdd : 0f);
            if (rules != null)
            {
                damage *= rules.TowerDotMultiplier;
                damage *= rules.DotAffectedDamageMultiplier;
                damage *= rules.RuntimeState.GetEnemyDamageTakenMultiplier(enemy.Id);
            }

            ApplyDamageNow(new AttackHit
            {
                Enemy = enemy,
                Damage = Mathf.Max(0f, damage),
                HitPosition = enemy.Position,
                SourceTowerId = dot.SourceTowerId,
                CritStacks = 0,
                IsDot = true,
                DotRuleId = dot.RuleId,
                DotChainDepth = dot.ChainDepth,
                DotRemainingDuration = dot.RemainingDuration,
                DotTickInterval = dot.TickInterval,
                EmberRuleId = dot.RuleId
            });
            return FindEnemy(dot.TargetId) != null;
        }



        private void AppendSniperExplosionHits(List<AttackHit> hits, TowerInstance tower)
        {
            if (hits == null || hits.Count == 0 || tower == null || tower.Faction != TowerFaction.Sniper || !tower.Upgrade.HasBranch(9) || wave == null)
            {
                return;
            }

            var endpoint = hits[hits.Count - 1];
            var radius = GetAreaBaselineRadius() * UpgradeTuning.SniperExplosionRadiusScale * (tower.Upgrade.HasBranch(11) ? 2f : 1f);
            var radiusSq = radius * radius;
            var enemies = wave.Enemies;
            for (var i = 0; i < enemies.Count && hits.Count < 20; i++)
            {
                var enemy = enemies[i];
                if (enemy == null || ContainsEnemy(hits, enemy) || (enemy.Position - endpoint.HitPosition).sqrMagnitude > radiusSq)
                {
                    continue;
                }

                hits.Add(new AttackHit
                {
                    Enemy = enemy,
                    Damage = endpoint.Damage * UpgradeTuning.SniperExplosionDamageScale * (tower.Upgrade.HasBranch(11) ? UpgradeTuning.SniperWideExplosionDamageScale : 1f),
                    HitPosition = enemy.Position,
                    SourceTowerId = tower.Id,
                    CritStacks = endpoint.CritStacks,
                    ShotIndex = endpoint.ShotIndex,
                    VisualDelay = endpoint.VisualDelay,
                    EmberDamageRatio = endpoint.EmberDamageRatio,
                    EmberDuration = endpoint.EmberDuration,
                    EmberRuleId = endpoint.EmberRuleId,
                    BranchExplosionDepth = 1
                });
            }
        }

        private void TryChainSniperExplosion(in AttackHit source)
        {
            if (source.BranchExplosionDepth <= 0 || source.BranchExplosionDepth >= 2 || wave == null)
            {
                return;
            }

            var tower = FindTower(source.SourceTowerId);
            if (tower == null || !tower.Upgrade.HasBranch(10))
            {
                return;
            }

            var radius = GetAreaBaselineRadius() * UpgradeTuning.SniperExplosionRadiusScale * (tower.Upgrade.HasBranch(11) ? 2f : 1f);
            var radiusSq = radius * radius;
            var targets = new List<EnemyRuntime>();
            var enemies = wave.Enemies;
            for (var i = 0; i < enemies.Count && targets.Count < 20; i++)
            {
                var enemy = enemies[i];
                if (enemy != null && (enemy.Position - source.HitPosition).sqrMagnitude <= radiusSq)
                {
                    targets.Add(enemy);
                }
            }

            for (var i = 0; i < targets.Count; i++)
            {
                var enemy = targets[i];
                ApplyDamageNow(new AttackHit
                {
                    Enemy = enemy,
                    Damage = source.Damage,
                    HitPosition = enemy.Position,
                    SourceTowerId = source.SourceTowerId,
                    CritStacks = source.CritStacks,
                    BranchExplosionDepth = source.BranchExplosionDepth + 1
                });
            }
        }

        private void TrySpawnDerivedAreaDot(in AttackHit source)
        {
            if (!source.IsDot || wave == null)
            {
                return;
            }

            var tower = FindTower(source.SourceTowerId);
            if (tower == null || tower.Faction != TowerFaction.Witch || !tower.Upgrade.HasBranch(15))
            {
                return;
            }

            var maxGeneration = tower.Upgrade.HasBranch(16) ? 3 : 1;
            if (source.DotChainDepth >= maxGeneration)
            {
                return;
            }

            var definition = board != null ? board.GetDefinition(tower) : null;
            if (definition == null)
            {
                return;
            }

            var radius = definition.SplashRadius * (rules != null ? rules.TowerAreaMultiplier : 1f);
            var tickScale = tower.Upgrade.HasBranch(17) ? 1f : UpgradeTuning.DerivedFieldDamageScale;
            SpawnAreaDotField(definition, tower, source.HitPosition, radius, source.DotChainDepth + 1, tickScale);
        }
        private void AppendSpreadHits(List<AttackHit> hits, int primaryCount)
        {
            if (hits == null || wave == null || rules == null || rules.SpreadDamageRatio <= 0f || primaryCount <= 0)
            {
                return;
            }

            var radius = GetAreaBaselineRadius();
            var radiusSq = radius * radius;
            var enemies = wave.Enemies;
            var originalCount = Mathf.Min(primaryCount, hits.Count);
            for (var i = 0; i < originalCount; i++)
            {
                var primary = hits[i];
                primary.EmitSpreadRipple = true;
                hits[i] = primary;
                for (var j = 0; j < enemies.Count && hits.Count < 20; j++)
                {
                    var enemy = enemies[j];
                    if (enemy == null || ContainsEnemy(hits, enemy) || (enemy.Position - primary.HitPosition).sqrMagnitude > radiusSq)
                    {
                        continue;
                    }

                    hits.Add(new AttackHit
                    {
                        Enemy = enemy,
                        Damage = primary.Damage * rules.SpreadDamageRatio,
                        HitPosition = enemy.Position,
                        SourceTowerId = primary.SourceTowerId,
                        CritStacks = 0,
                        ShotIndex = primary.ShotIndex,
                        VisualDelay = primary.VisualDelay,
                        IsSpreadSecondary = true,
                        EmberDamageRatio = primary.EmberDamageRatio,
                        EmberDuration = primary.EmberDuration,
                        EmberRuleId = primary.EmberRuleId
                    });
                }
            }
        }

        private void TrySpreadPandemic(in AttackHit source)
        {
            if (rules == null || !rules.PandemicEnabled || source.DotChainDepth >= rules.PandemicMaxChain || wave == null)
            {
                return;
            }

            var radius = GetAreaBaselineRadius() * rules.TowerAreaMultiplier;
            var radiusSq = radius * radius;
            EnemyRuntime nearest = null;
            var nearestSq = float.PositiveInfinity;
            var enemies = wave.Enemies;
            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                var sqr = (enemy.Position - source.HitPosition).sqrMagnitude;
                if (sqr <= radiusSq && sqr < nearestSq)
                {
                    nearest = enemy;
                    nearestSq = sqr;
                }
            }

            if (nearest == null)
            {
                return;
            }

            var tickInterval = source.DotTickInterval > 0f ? source.DotTickInterval : GetRuleDotTickInterval();
            var duration = Mathf.Max(tickInterval, source.DotRemainingDuration);
            rules.ApplyOrRefreshRuleDot(new RuleDotState
            {
                RuleId = source.DotRuleId,
                SourceTowerId = source.SourceTowerId,
                TargetId = nearest.Id,
                TickDamage = Mathf.Max(0f, source.Damage / Mathf.Max(float.Epsilon, rules.TowerDotMultiplier)),
                RemainingDuration = duration,
                TickInterval = tickInterval,
                TimeUntilTick = tickInterval,
                ChainDepth = source.DotChainDepth + 1,
                LastPosition = nearest.Position
            });
        }

        private bool IsEnemyDotAffected(EnemyRuntime enemy)
        {
            if (enemy == null)
            {
                return false;
            }

            if (rules != null && rules.HasRuleDot(enemy.Id))
            {
                return true;
            }

            for (var i = 0; i < activeAreaDotFields.Count; i++)
            {
                var field = activeAreaDotFields[i];
                if ((enemy.Position - field.Position).sqrMagnitude <= field.Radius * field.Radius)
                {
                    return true;
                }
            }

            return false;
        }

        private TowerInstance FindTower(int towerId)
        {
            if (board == null)
            {
                return null;
            }

            var towers = board.Towers;
            for (var i = 0; i < towers.Count; i++)
            {
                if (towers[i].Id == towerId)
                {
                    return towers[i];
                }
            }

            return null;
        }

        private void AddNearestOutsideAreaTarget(IReadOnlyList<EnemyRuntime> enemies, Vector2 center, float radiusSq)
        {
            EnemyRuntime nearest = null;
            var nearestSq = float.PositiveInfinity;
            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                var sqr = (enemy.Position - center).sqrMagnitude;
                if (sqr > radiusSq && sqr < nearestSq)
                {
                    nearest = enemy;
                    nearestSq = sqr;
                }
            }

            if (nearest != null)
            {
                areaTargets.Add(nearest);
            }
        }

        private EnemyRuntime FindEnemy(int enemyId)
        {
            if (wave == null)
            {
                return null;
            }

            var enemies = wave.Enemies;
            for (var i = 0; i < enemies.Count; i++)
            {
                if (enemies[i].Id == enemyId)
                {
                    return enemies[i];
                }
            }

            return null;
        }

        public float GetAreaBaselineRadius()
        {
            var areaDefinition = board != null ? board.GetDefinition(TowerFaction.Witch) : null;
            return areaDefinition != null ? Mathf.Max(0f, areaDefinition.SplashRadius) : 0f;
        }

        private float GetRuleDotTickInterval()
        {
            var areaDefinition = board != null ? board.GetDefinition(TowerFaction.Witch) : null;
            return areaDefinition != null ? Mathf.Max(0.01f, areaDefinition.DotTickInterval) : 0.01f;
        }

        private static bool ContainsEnemy(List<AttackHit> hits, EnemyRuntime enemy)
        {
            for (var i = 0; i < hits.Count; i++)
            {
                if (ReferenceEquals(hits[i].Enemy, enemy))
                {
                    return true;
                }
            }

            return false;
        }


        private float GetAlleyStackDamageMultiplier(TowerInstance tower, EnemyRuntime enemy)
        {
            if (tower == null || enemy == null || tower.Upgrade == null
                || (!tower.Upgrade.HasBranch(3) && !tower.Upgrade.HasBranch(4)))
            {
                return 1f;
            }

            if (!alleyStackStates.TryGetValue(tower.Id, out var state))
            {
                state.LastTargetId = -1;
                state.Stacks = 0;
            }

            if (state.LastTargetId == enemy.Id)
            {
                state.Stacks++;
            }
            else if (!tower.Upgrade.HasBranch(4))
            {
                state.Stacks = 0;
            }

            state.LastTargetId = enemy.Id;
            alleyStackStates[tower.Id] = state;
            return Mathf.Max(0f, 1f + UpgradeTuning.StackGain * state.Stacks);
        }


        internal static bool ShouldSniperProjectileContinue(int hitsThisLine, int pierceCount)
        {
            return hitsThisLine > 0 && hitsThisLine < pierceCount;
        }
    }
}
