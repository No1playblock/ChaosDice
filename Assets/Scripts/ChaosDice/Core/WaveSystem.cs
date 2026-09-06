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
        internal const float BOSS_LEAD_DELAY = 2.0f;
        internal const float HIT_FLASH_DURATION = 0.12f;
        internal static readonly Color HIT_FLASH_COLOR = new Color32(0xD8, 0x20, 0x00, 0xFF);
        internal const float HIT_FLASH_STRENGTH = 0.85f;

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
        private Func<int> gameSpeedProvider = () => 1;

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
            if (currentWave.SpawnQueue.Length > 0)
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
                if (appliedDamage > 0f)
                {
                    var hitFlashDuration = ObjectPoolManager.ReadableDuration(
                        HIT_FLASH_DURATION, ObjectPoolManager.MIN_READABLE_FLASH, GetGameSpeed());
                    enemy.HitFlashRemaining = hitFlashDuration;
                    enemy.HitFlashDuration = hitFlashDuration;
                }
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
                    GameCueBus.Emit(
                        CueKind.LeakDamage,
                        new Vector2(enemy.Position.x, GetBaseBoundaryY()),
                        leakDamage / (float)maxHp,
                        variant: leakDamage);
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
                Position = CreateSpawnPosition(definition.Archetype),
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
            var archetype = enemy.Definition != null
                ? enemy.Definition.Archetype
                : EnemyArchetype.Grunt;
            var variant = 0;
            if (enemy.Definition != null)
            {
                if (enemy.Definition.Archetype == EnemyArchetype.Boss) variant = 2;
                else if (enemy.Definition.Archetype == EnemyArchetype.Brute) variant = 1;
            }
            // Magnitude carries the archetype in addition to the existing audio tier variant.
            GameCueBus.Emit(CueKind.EnemyKill, enemy.Position, magnitude: (float)archetype, variant: variant);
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
                var hitFlashDuration = enemy.HitFlashDuration > 0f ? enemy.HitFlashDuration : HIT_FLASH_DURATION;
                var t = Mathf.Clamp01(enemy.HitFlashRemaining / hitFlashDuration);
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
            var leftBoss = left.Definition != null
                && left.Definition.Archetype == EnemyArchetype.Boss;
            var rightBoss = right.Definition != null
                && right.Definition.Archetype == EnemyArchetype.Boss;
            if (leftBoss != rightBoss) return leftBoss ? -1 : 1;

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

        internal static float GetEnemyVisualHeight(EnemyArchetype archetype)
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

}
