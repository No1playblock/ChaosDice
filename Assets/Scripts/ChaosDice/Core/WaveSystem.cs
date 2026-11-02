using BigInteger = System.Numerics.BigInteger;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ChaosDice
{
    public sealed partial class WaveSystem : MonoBehaviour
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
        internal const float BOSS_LEAD_DELAY = 2.0f;
        internal const float HIT_FLASH_DURATION = 0.08f;
        internal static readonly Color HIT_FLASH_COLOR = new Color32(250, 250, 250, 230);

        public static IReadOnlyList<int> RuleDraftWaves => RuleDraftWaveSchedule;

        public static bool IsRuleDraftWave(BigInteger waveNumber)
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
        public static BigInteger RoundIndex(BigInteger waveNumber)
        {
            return ((BigInteger.Max(1, waveNumber) - 1) / RoundLength) + 1;
        }

        /// <summary>Returns whether the wave is the first wave of its five-wave round.</summary>
        public static bool IsRoundBoundary(BigInteger waveNumber)
        {
            return (BigInteger.Max(1, waveNumber) - 1) % RoundLength == 0;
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

        // Foot contact insets relative to each authored visual height (squirrel stays unchanged).
        [SerializeField] private float pigeonShadowFootInset = 0.12f;
        [SerializeField] private float raccoonShadowFootInset = 0.04f;
        [SerializeField] private float coyoteShadowFootInset = 0.14f;
        private float ShadowFootInset(EnemyArchetype kind) => kind == EnemyArchetype.Runner ? 0f : kind == EnemyArchetype.Brute ? raccoonShadowFootInset : kind == EnemyArchetype.Boss ? coyoteShadowFootInset : pigeonShadowFootInset;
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
        private WaveSpawnCursor spawnCursor;
        private float spawnTimer;
        private System.Numerics.BigInteger spawned;
        private int nextEnemyId = 1;
        private bool running;
        private float cachedBaseBoundaryY;
        private bool hasCachedBaseBoundary;
        private Vector2Int cachedBoundaryScreenSize;
        private EnemyStatusSystem status;
        private TowerCombat statusCombat;
        private Func<int> gameSpeedProvider = () => 1;

        public static event Action Changed;
        public static event Action<EnemyRuntime> EnemyKilled;
        public static event Action<EnemyRuntime> EnemyLeaked;
        public static event Action<WaveDefinition> WaveCleared;
        public static event Action<WaveSystem, System.Numerics.BigInteger, System.Numerics.BigInteger> SpawnProgressed;
        public static event Action<BigInteger> RoundBoundaryReached;

        private void Awake()
        {
            status = GetComponent<EnemyStatusSystem>();
            statusCombat=GetComponent<TowerCombat>();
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
            cachedBoundaryScreenSize = new Vector2Int(Screen.width, Screen.height);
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
        public System.Numerics.BigInteger Spawned => spawned;
        public System.Numerics.BigInteger TargetCount => currentWave != null && currentWave.SpawnPlan != null ? currentWave.SpawnPlan.Count : 0;
        public BigInteger CurrentWaveNumber => currentWave != null ? currentWave.WaveNumber : 0;

        internal static void EmitRoundBoundary(BigInteger roundIndex)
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

        private int GetGameSpeed()
        {
            return Mathf.Max(1, gameSpeedProvider != null ? gameSpeedProvider() : 1);
        }

        internal void SetGameSpeedProviderForTest(Func<int> provider)
        {
            gameSpeedProvider = provider ?? (() => 1);
        }

        public void ResetRun()
        {
            for (var i = 0; i < enemies.Count; i++)
            {
                ReleaseEnemyView(enemies[i]);
            }

            enemies.Clear();
            currentWave = null;
            spawnCursor = null;
            coldSnapRemaining = 0f;
            if (spikeFieldVisual != null) spikeFieldVisual.gameObject.SetActive(false);
            status?.PurgeAll();
            spawned = 0;
            running = false;
            Changed?.Invoke();
        }

        public void BeginWave(BigInteger waveNumber)
        {
            coldSnapRemaining = 0f;
            currentWave = ChaosDiceDefaults.CreateWave(waveNumber);
            spawnCursor = currentWave.SpawnPlan.CreateCursor();
            status?.PurgeAll();
            GameCueBus.EmitWave(CueKind.WaveStart, Vector2.zero, waveNumber);
            spawned = 0;
            spawnTimer = 0f;
            running = true;
            if (TargetCount > 0)
            {
                SpawnEnemy();
                if (currentWave.Kind == WaveKind.Boss)
                {
                    // spawnTimer is a countdown: hold the escort while the boss enters alone.
                    spawnTimer = BOSS_LEAD_DELAY;
                }
            }
            Changed?.Invoke();
        }

        public int DamageAllEnemiesByMaxHpRatio(float ratio, int visualRuleId = 0)
        {
            var hitCount = 0;
            for (var i = enemies.Count - 1; i >= 0; i--)
            {
                var enemy = enemies[i];
                if (enemy == null || enemy.Definition == null) continue;
                var position = enemy.Position;
                var damage = enemy.Definition.ExactMaxHp * ratio;
                  var feedbackDamage = BigDyadic.Min(BigDyadic.Max(0, enemy.Hp), BigDyadic.Max(0, damage)).ToSingle();
                if (DamageEnemy(enemy, damage))
                {
                    hitCount++;
                    if (visualRuleId != 0 && feedbackDamage > 0) RuleCombatVisuals.Publish(new RuleCombatVisualSignal(visualRuleId, position, GetInstanceID(), enemy.Id, 0, RuleCombatVisuals.NextAttack()));
                    ResultFeedback.Publish(new ResultContribution(ResultResource.Damage, enemy.Id, position, 0f, feedbackDamage));
                }
            }
            return hitCount;
        }

        public bool DamageEnemy(EnemyRuntime enemy, BigDyadic damage, bool showHitFeedback = true)
        {
            if (enemy == null || !enemies.Contains(enemy))
            {
                return false;
            }

            var appliedDamage = BigDyadic.Max(0, damage);
            enemy.Hp -= appliedDamage;
            if (enemy.Hp <= 0f)
            {
                KillEnemy(enemy);
            }
            else
            {
                if (appliedDamage > 0f && showHitFeedback && !SaveManager.LoadReducedMotion()
                    && enemy.HitFlashRemaining <= 0f && enemy.HitFlashCooldown <= 0f)
                {
                    enemy.HitFlashRemaining = HIT_FLASH_DURATION;
                    enemy.HitFlashDuration = HIT_FLASH_DURATION;
                    // A full normal interval prevents continuous fire becoming a permanent silhouette.
                    enemy.HitFlashCooldown = HIT_FLASH_DURATION * 2f;
                }
                RefreshEnemyViews();
            }

            return true;
        }

        private void Update()
        {
            if (hasCachedBaseBoundary && (cachedBoundaryScreenSize.x != Screen.width || cachedBoundaryScreenSize.y != Screen.height))
            {
                Canvas.ForceUpdateCanvases();
                CacheBaseBoundaryPosition();
            }

            AdvanceWave(Time.deltaTime);
        }

        // The same step is used by runtime Update and deterministic balance checks.
        internal void AdvanceWave(float deltaTime)
        {
            if (!running || currentWave == null)
            {
                return;
            }

            // R10-1 — 만료 처리가 피해와 이동보다 먼저다.
            status?.Tick(deltaTime);
            coldSnapRemaining = Mathf.Max(0f, coldSnapRemaining - deltaTime);

            // R10-2 — DoT 처치가 같은 틱에 다시 움직이지 않도록 역순으로 먼저 적용한다.
            for (var i = enemies.Count - 1; i >= 0; i--)
            {
                var enemy = enemies[i];
                var damagePerSecond = status != null ? status.GetDotDamagePerSecond(enemy.Id) : 0f;
                if (damagePerSecond > 0f)
                {
                    var dotDamage=damagePerSecond*deltaTime;
                    if(DamageEnemy(enemy,dotDamage,showHitFeedback:false) && dotDamage>0f)
                        objectPool?.ShowDotTickImpact(enemy,enemy.Position);
                }
            }


            spawnTimer -= deltaTime;
            if (spawned < TargetCount && spawnTimer <= 0f)
            {
                SpawnEnemy();
                spawnTimer = currentWave.SpawnInterval;
            }

            rules?.TickWaveEffects(this, deltaTime);
            RefreshRuleStatusVisuals();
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
                    if (status.HasStopSource(enemy.Id, 71)) enemy.Position.y = Mathf.Min(spawnY, enemy.Position.y);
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
                    // A lethal leak can reset this wave from inside the event callback.
                    if (!running || currentWave == null)
                    {
                        return;
                    }
                    var baseHp = GetComponent<BaseHPSystem>();
                    var maxHp = baseHp != null ? Mathf.Max(1, baseHp.MaxHp) : 1;
                    var leakDamage = enemy.Definition != null ? enemy.Definition.LeakDamage : 0;
                    GameCueBus.Emit(
                        CueKind.LeakDamage,
                        new Vector2(enemy.Position.x, GetBaseBoundaryY()),
                        leakDamage / (float)maxHp,
                        variant: leakDamage);
                    Changed?.Invoke();
                }
            }

            RefreshEnemyViews(true);

            if (spawned >= TargetCount && enemies.Count == 0)
            {
                var clearedWave = currentWave;
                running = false;
                currentWave = null;
                if (spikeFieldVisual != null) spikeFieldVisual.gameObject.SetActive(false);
                CompleteWave(clearedWave);
                Changed?.Invoke();
            }
        }

        private void SpawnEnemy()
        {
            if (spawnCursor == null) spawnCursor = currentWave.SpawnPlan.CreateCursor();
            if (!spawnCursor.TryNext(out var definition))
                throw new System.InvalidOperationException("Spawn cursor exhausted before wave count.");
            var enemy = new EnemyRuntime
            {
                Id = nextEnemyId++,
                Definition = definition,
                Hp = definition.ExactMaxHp,
                Position = CreateSpawnPosition(definition.Archetype),
                AnimPhase = UnityEngine.Random.value * GetEnemyWalkFrameCount(definition.Archetype)
            };
            enemies.Add(enemy);
            ApplyColdSnap(enemy);
            spawned++;
            if (currentWave.Kind == WaveKind.Boss && definition.Archetype == EnemyArchetype.Boss)
            {
                GameCueBus.Emit(CueKind.BossSpawn, enemy.Position);
            }
            SpawnProgressed?.Invoke(this, spawned, TargetCount);
            CreateEnemyView(enemy);
            RefreshEnemyViews();
            Changed?.Invoke();
        }

        /// <summary>적의 시각 폭을 고려해 스프라이트가 레인 밖으로 넘치지 않는 중심 x를 고른다.</summary>
        private Vector2 CreateSpawnPosition(EnemyArchetype archetype)
        {
            var halfVisualWidth = GetEnemyVisualHeight(archetype) * 0.5f;
            var usableHalfWidth = Mathf.Max(0f, laneHalfWidth - halfVisualWidth);
            return new Vector2(UnityEngine.Random.Range(-usableHalfWidth, usableHalfWidth), spawnY);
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
            spawned = TargetCount;
            spawnCursor?.Complete();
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
                enemy.ViewProfile = null;
                return;
            }

            var archetype = enemy.Definition != null ? enemy.Definition.Archetype : EnemyArchetype.Grunt;
            var view = objectPool.GetEnemyView(transform, $"Enemy_{enemy.Id}", archetype);
            if (view == null) return;
            enemy.View = view;
            var pooled = view.GetComponent<PooledView>();
            enemy.ViewProfile = pooled != null && pooled.EnemyProfile != null
                ? pooled.EnemyProfile
                : view.GetComponent<EnemyViewProfile>();
            enemy.HitVisual = pooled != null ? pooled.UiVisualRectTransform : null;
        }

        private void ApplyEnemyView(EnemyRuntime enemy)
        {
            if (enemy.View == null)
            {
                return;
            }

            var frameCount = GetEnemyWalkFrameCount(enemy);
            var frameIndex = Mathf.FloorToInt(enemy.AnimPhase) % frameCount;
            var authoredSprite = enemy.ViewProfile != null
                ? enemy.ViewProfile.GetWalkSprite(frameIndex)
                : null;
            if (authoredSprite == null)
            {
                authoredSprite = GetEnemySprite(enemy.Definition.Archetype, frameIndex);
            }

            var sprite = authoredSprite != null ? authoredSprite : ChaosVisuals.EnemySprite;
            var color = authoredSprite != null ? Color.white : enemy.Definition.Color;

            var visualHeight = GetEnemyVisualHeight(enemy);
            var shadowFootInset = enemy.ViewProfile != null
                ? enemy.ViewProfile.ShadowFootInset
                : ShadowFootInset(enemy.Definition.Archetype);
            if (objectPool == null)
            {
                if (Application.isPlaying) Debug.LogError("[WaveSystem] ObjectPoolManager must be configured before applying enemy views.", this);
                return;
            }

            objectPool.ApplyView(enemy.View, sprite, color, string.Empty, enemy.Position, visualHeight, 2.2f, 10, shadowFootInset);
            objectPool.ApplyEnemyHitFlash(enemy.View, enemy.HitFlashRemaining > 0f && !SaveManager.LoadReducedMotion());
            if (enemy.HitVisual != null)
            {
                var hitDuration = enemy.HitFlashDuration > 0f ? enemy.HitFlashDuration : HIT_FLASH_DURATION;
                var recoil = enemy.HitFlashRemaining > 0f && !SaveManager.LoadReducedMotion()
                    ? 5f * Mathf.Clamp01(enemy.HitFlashRemaining / hitDuration)
                    : 0f;
                enemy.HitVisual.anchoredPosition = new Vector2(0f, recoil);
            }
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
                    var frameCount = GetEnemyWalkFrameCount(enemy);
                    enemy.AnimPhase = Mathf.Repeat(enemy.AnimPhase + animationFps * Time.deltaTime * (status != null ? status.GetSpeedMultiplier(enemy.Id) : 1f), frameCount);
                    AdvanceHitFeedback(enemy, Time.deltaTime);
                }
                ApplyEnemyView(enemy);
                if (Application.isPlaying && enemy.View != null)
                {
                    if (enemy.StatusVisual == null)
                        enemy.StatusVisual = enemy.View.GetComponent<EnemyStatusVisual>() ?? enemy.View.AddComponent<EnemyStatusVisual>();
                    var kinds = status != null ? status.GetActiveKinds(enemy.Id) : StatusKind.None;
                    if (rules != null && rules.HasRuleDot(enemy.Id)) kinds |= StatusKind.Dot;
                    var burn=rules!=null?Mathf.Max(rules.RuntimeState.GetDotSourceRemaining(enemy.Id,15),rules.RuntimeState.GetDotSourceRemaining(enemy.Id,30)):0f;
                    if(statusCombat==null&&rules!=null&&rules.HasRule(20))statusCombat=GetComponent<TowerCombat>();
                    enemy.StatusVisual.SetActualRuleStates(burn,
                        rules!=null&&rules.HasRule(20)&&((kinds&StatusKind.Dot)!=0 || statusCombat?.HasActualDotAt(enemy)==true),
                        rules!=null&&rules.RuntimeState.Get(RuleRuntimeScope.Enemy,70,enemy.Id).Flag);
                    enemy.StatusVisual.Render(kinds, status != null && status.HasStopSource(enemy.Id, 34),
                        status != null && status.HasStopSource(enemy.Id, 34, true));
                    enemy.StatusVisual.RenderValues(status, enemy.Id);
                    enemy.StatusVisual.RenderDotDuration(rules != null ? rules.RuntimeState.GetDotRemaining(enemy.Id) : 0f);
                }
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
                var maxHp = BigDyadic.Max(1, enemy.Definition.ExactMaxHp);
                objectPool.ApplyEnemyHealthBar(
                    enemy.View,
                    enemy.Position,
                    GetEnemyVisualHeight(enemy),
                    GetEnemyHealthBarWidth(enemy),
                    enemy.Hp.RatioToSingle(maxHp));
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
                || enemy.Hp < enemy.Definition.ExactMaxHp - 0.001f;
        }

        private static int CompareEnemyHealthBarPriority(EnemyRuntime left, EnemyRuntime right)
        {
            var leftBoss = left.Definition != null
                && left.Definition.Archetype == EnemyArchetype.Boss;
            var rightBoss = right.Definition != null
                && right.Definition.Archetype == EnemyArchetype.Boss;
            if (leftBoss != rightBoss) return leftBoss ? -1 : 1;

            var depthComparison = left.Position.y.CompareTo(right.Position.y);
            return depthComparison != 0 ? depthComparison : left.Id.CompareTo(right.Id);
        }
        internal static void AdvanceHitFeedback(EnemyRuntime enemy, float deltaTime)
        {
            var step = Mathf.Max(0f, deltaTime);
            enemy.HitFlashRemaining = Mathf.Max(0f, enemy.HitFlashRemaining - step);
            enemy.HitFlashCooldown = Mathf.Max(0f, enemy.HitFlashCooldown - step);
        }

        private int GetEnemyWalkFrameCount(EnemyRuntime enemy)
        {
            if (enemy != null && enemy.ViewProfile != null && enemy.ViewProfile.WalkFrameCount > 0)
            {
                return enemy.ViewProfile.WalkFrameCount;
            }

            return enemy != null && enemy.Definition != null
                ? Mathf.Max(1, GetEnemyWalkFrameCount(enemy.Definition.Archetype))
                : 1;
        }

        private float GetEnemyVisualHeight(EnemyRuntime enemy)
        {
            if (enemy != null && enemy.ViewProfile != null)
            {
                return enemy.ViewProfile.VisualHeight;
            }

            return enemy != null && enemy.Definition != null
                ? GetEnemyVisualHeight(enemy.Definition.Archetype)
                : 0.92f;
        }

        private float GetEnemyHealthBarWidth(EnemyRuntime enemy)
        {
            if (enemy != null && enemy.ViewProfile != null && enemy.ViewProfile.HealthBarWidth > 0f)
            {
                return enemy.ViewProfile.HealthBarWidth;
            }

            return enemy != null && enemy.Definition != null
                ? GetEnemyHealthBarWidth(enemy.Definition.Archetype)
                : EnemyHealthBarBaseWidth;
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
            var authoredCount = EnemyPrefabCatalog.GetWalkFrameCount(archetype);
            if (authoredCount > 0)
            {
                return authoredCount;
            }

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

        internal static float GetEnemyVisualHeight(EnemyArchetype archetype)
        {
            var authoredHeight = EnemyPrefabCatalog.GetVisualHeight(archetype);
            if (authoredHeight > 0f)
            {
                return authoredHeight;
            }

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
            if (enemy != null)
            {
                enemy.HitFlashRemaining = 0f;
                enemy.HitFlashDuration = 0f;
                enemy.HitFlashCooldown = 0f;
            }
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
            enemy.ViewProfile = null;
            enemy.StatusVisual = null;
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

}
