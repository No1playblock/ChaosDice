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
        [SerializeField] private Sprite enemySprite;
        [SerializeField] private Sprite pigeonSprite;
        [SerializeField] private Sprite squirrelSprite;
        [SerializeField] private Sprite raccoonSprite;
        [SerializeField] private Sprite foxSprite;
        [SerializeField] private ObjectPoolManager objectPool;
        [SerializeField] private BoardSystem board;
        [SerializeField] private RuleDraftSystem rules;

        private readonly List<EnemyRuntime> enemies = new List<EnemyRuntime>();
        private readonly List<EnemyRuntime> healthBarCandidates = new List<EnemyRuntime>(EnemyHealthBarCapacity);
        private WaveDefinition currentWave;
        private float spawnTimer;
        private int spawned;
        private int nextEnemyId = 1;
        private bool running;

        public static event Action Changed;
        public static event Action<EnemyRuntime> EnemyKilled;
        public static event Action<EnemyRuntime> EnemyLeaked;
        public static event Action<WaveDefinition> WaveCleared;
        public static event Action<WaveSystem, int, int> SpawnProgressed;
        public static event Action<int> RoundBoundaryReached;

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
            spawned = 0;
            running = false;
            Changed?.Invoke();
        }

        public void BeginWave(int waveNumber)
        {
            currentWave = ChaosDiceDefaults.CreateWave(waveNumber);
            GameCueBus.Emit(CueKind.WaveStart, Vector2.zero, variant: waveNumber);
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

            enemy.Hp -= Mathf.Max(0f, damage);
            if (enemy.Hp <= 0f)
            {
                KillEnemy(enemy);
            }
            else
            {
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

            spawnTimer -= Time.deltaTime;
            if (spawned < currentWave.SpawnQueue.Length && spawnTimer <= 0f)
            {
                SpawnEnemy();
                spawnTimer = currentWave.SpawnInterval;
            }

            for (var i = enemies.Count - 1; i >= 0; i--)
            {
                var enemy = enemies[i];
                enemy.Position += Vector2.down * enemy.Definition.MoveSpeed * LaneSpeedBase * GetWorldLaneLength() * Time.deltaTime;
                var boundaryY = board != null ? board.GetBaseBoundaryY() : baseY;
                var laneLength = Mathf.Max(0.01f, spawnY - boundaryY);
                var progress = Mathf.Clamp01((spawnY - enemy.Position.y) / laneLength);
                if (progress >= baseProximityStart)
                {
                    rules?.MarkEnemyNearBase(enemy.Id, enemy.Position);
                }

                if (HasEnteredBase(enemy))
                {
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

            RefreshEnemyViews();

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
                Position = CreateSpawnPosition()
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

            if (board != null)
            {
                return enemy.Position.y <= board.GetBaseBoundaryY();
            }

            return enemy.Position.y <= baseY;
        }

        private float GetWorldLaneLength()
        {
            var boundaryY = board != null ? board.GetBaseBoundaryY() : baseY;
            return Mathf.Max(0.01f, Mathf.Abs(spawnY - boundaryY));
        }

        private void KillEnemy(EnemyRuntime enemy)
        {
            enemies.Remove(enemy);
            ReleaseEnemyView(enemy);
            EnemyKilled?.Invoke(enemy);
            var variant = enemy.Definition != null && (enemy.Definition.Archetype == EnemyArchetype.Brute || enemy.Definition.Archetype == EnemyArchetype.Boss) ? 1 : 0;
            GameCueBus.Emit(CueKind.EnemyKill, enemy.Position, variant: variant);
            Changed?.Invoke();
        }

        private void CompleteWave(WaveDefinition clearedWave)
        {
            WaveCleared?.Invoke(clearedWave);
            GameCueBus.Emit(CueKind.WaveClear, Vector2.zero);
        }


#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool DebugCompleteWave()
        {
            if (!running || currentWave == null) return false;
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
            var view = objectPool != null
                ? objectPool.GetEnemyView(transform, $"Enemy_{enemy.Id}")
                : new GameObject($"Enemy_{enemy.Id}");
            if (objectPool == null)
            {
                view.transform.SetParent(transform, false);
                view.AddComponent<SpriteRenderer>();
            }

            enemy.View = view;
        }

        private void ApplyEnemyView(EnemyRuntime enemy)
        {
            if (enemy.View == null)
            {
                return;
            }

            var authoredSprite = GetEnemySprite(enemy.Definition.Archetype);
            var sprite = authoredSprite != null ? authoredSprite : ChaosVisuals.EnemySprite;
            var color = authoredSprite != null ? Color.white : enemy.Definition.Color;
            var visualHeight = GetEnemyVisualHeight(enemy.Definition.Archetype);
            if (objectPool != null)
            {
                objectPool.ApplyView(enemy.View, sprite, color, string.Empty, enemy.Position, visualHeight, 2.2f, 10);
                return;
            }

            enemy.View.transform.position = enemy.Position;
            enemy.View.transform.localScale = new Vector3(0.58f, 0.58f, 1f);

            var renderer = enemy.View.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = enemy.View.AddComponent<SpriteRenderer>();
            }
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = 10;
            FitViewHeight(enemy.View.transform, renderer, visualHeight);

            var label = enemy.View.GetComponentInChildren<TextMeshPro>();
            if (label != null)
            {
                label.text = string.Empty;
                label.gameObject.SetActive(false);
            }
        }

        private void RefreshEnemyViews()
        {
            healthBarCandidates.Clear();
            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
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

        private Sprite GetEnemySprite(EnemyArchetype archetype)
        {
            Sprite sprite;
            switch (archetype)
            {
                case EnemyArchetype.Runner:
                    sprite = squirrelSprite;
                    break;
                case EnemyArchetype.Brute:
                    sprite = raccoonSprite;
                    break;
                case EnemyArchetype.Boss:
                    sprite = foxSprite;
                    break;
                default:
                    sprite = pigeonSprite;
                    break;
            }

            return sprite != null ? sprite : enemySprite;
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

        private sealed class AreaDotField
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
        private readonly Dictionary<int, int> pursuitStacks = new Dictionary<int, int>();
        private readonly Dictionary<int, float> frenzyUntil = new Dictionary<int, float>();
        private readonly HashSet<int> chaseCooldownResets = new HashSet<int>();
        private readonly List<EnemyRuntime> areaTargets = new List<EnemyRuntime>(24);
        private readonly RuleAttackFrame attackFrame = new RuleAttackFrame();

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
        }

        public void Configure(BoardSystem boardSystem, WaveSystem waveSystem, ScoreSystem scoreSystem, RuleDraftSystem ruleSystem)
        {
            Configure(boardSystem, waveSystem, scoreSystem, ruleSystem, objectPool);
        }

        private void OnDisable()
        {
            activeAreaDotFields.Clear();
            pursuitStacks.Clear();
            frenzyUntil.Clear();
            chaseCooldownResets.Clear();
        }

        private void Update()
        {
            if (board == null || wave == null)
            {
                return;
            }

            if (!wave.IsRunning)
            {
                activeAreaDotFields.Clear();
                pursuitStacks.Clear();
                frenzyUntil.Clear();
                chaseCooldownResets.Clear();
                return;
            }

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
                if (tower.Upgrade.HasBranch(5) && frenzyUntil.TryGetValue(tower.Id, out var activeUntil) && activeUntil > Time.time)
                {
                    upgradedInterval /= UpgradeTuning.FrenzySpeedMultiplier;
                }
                tower.Cooldown = chaseCooldownResets.Remove(tower.Id)
                    ? 0f
                    : Mathf.Max(float.Epsilon, upgradedInterval * intervalMultiplier);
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
                if (IsWithinReach(enemy.Position.y, range)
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

        private bool IsWithinReach(float enemyY, float range)
        {
            var boundaryY = board != null ? board.GetBaseBoundaryY() : baseY;
            return enemyY <= boundaryY + Mathf.Max(0f, range);
        }

        private void Fire(TowerInstance tower, TowerDefinition definition, EnemyRuntime target)
        {
            var towerPosition = board.GetTowerWorldPosition(tower);
            var targetPosition = target.Position;
            var hits = new List<AttackHit>();
            var pursuitDamageMultiplier = tower.Upgrade.HasBranch(4) && pursuitStacks.TryGetValue(tower.Id, out var pursuit)
                ? 1f + pursuit * UpgradeTuning.PursuitDamagePerKill
                : 1f;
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
                var enemies = wave.Enemies;
                var candidates = new List<EnemyRuntime>();
                var range = GetTowerRange(tower, definition);
                for (var i = 0; i < enemies.Count; i++)
                {
                    var enemy = enemies[i];
                    if (Mathf.Abs(enemy.Position.x - targetPosition.x) < 0.62f
                        && IsWithinReach(enemy.Position.y, range))
                    {
                        candidates.Add(enemy);
                    }
                }

                candidates.Sort(ComparePierceTargets);
                var nativePierce = definition.AttackType == TowerAttackType.PierceLine;
                var pierceCount = nativePierce
                    ? Mathf.Max(1, definition.BasePierceCount + (tower.Upgrade.HasBranch(8) ? 2 : 0))
                    : 1;
                if (rules != null && rules.AddsPierceTarget)
                {
                    pierceCount++;
                }

                var hitsPerSegment = Mathf.Min(pierceCount, candidates.Count);
                var segmentCount = nativePierce
                    ? UpgradeTuning.BeamSegmentCount(definition.BeamPathMult, tower.Upgrade)
                    : 1;
                var totalHitCount = hitsPerSegment * segmentCount;
                for (var segment = 0; segment < segmentCount; segment++)
                {
                    for (var i = 0; i < hitsPerSegment; i++)
                    {
                        // Each segment retraces the current line and may hit the same enemy again.
                        var enemy = candidates[i];
                        var hitIndex = segment * hitsPerSegment + i + 1;
                        var damage = CalculateDamage(tower, definition, enemy, hitIndex, totalHitCount, nativePierce, false, out var emberRatio, out var emberDuration);
                        if (nativePierce && rules != null)
                        {
                            damage *= rules.PierceDamageMultiplier;
                        }

                        AddAttackHit(hits, tower.Id, enemy, damage, emberRatio, emberDuration, attackFrame.EmberRuleId);
                        if (nativePierce)
                        {
                            GameCueBus.Emit(CueKind.PierceHit, enemy.Position, variant: i);
                        }
                    }
                }

                AppendSniperExplosionHits(hits, tower);
                AppendSpreadHits(hits, totalHitCount);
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
                    var damage = CalculateDamage(tower, definition, target, shot + 1, shotCount, false, false, out var emberRatio, out var emberDuration) * shotDamageScale * pursuitDamageMultiplier;
                    if (tower.Upgrade.HasBranch(2) && shot % 2 == 1) damage *= UpgradeTuning.AlleyPrecisionSecondShotMultiplier;
                    AddAttackHit(hits, tower.Id, target, damage, emberRatio, emberDuration, attackFrame.EmberRuleId);
                }
                AppendSpreadHits(hits, shotCount);
                resolveAttack = () => ApplyAttackHits(hits);
            }

            if (pursuitDamageMultiplier > 1f)
            {
                pursuitStacks.Remove(tower.Id);
            }

            if (objectPool != null)
            {
                objectPool.PlayTowerAttack(tower.Faction, towerPosition, targetPosition, areaRadius, tower.View, resolveAttack);
            }
            else
            {
                resolveAttack();
            }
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
            float baseDamageOverride = -1f)
        {
            var baseDamage = baseDamageOverride >= 0f ? baseDamageOverride : definition.Damage;
            var damage = baseDamage * (tower.Upgrade != null ? tower.Upgrade.DMult : 1f);
            damage *= UpgradeTuning.BranchDamageMultiplier(tower);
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

            var critStacks = UpgradeTuning.CriticalStackCount(critChance, UnityEngine.Random.value);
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
            var boundaryY = board != null ? board.GetBaseBoundaryY() : baseY;
            var normalizedDistance = enemy != null
                ? Mathf.Clamp01(Mathf.Max(0f, enemy.Position.y - boundaryY) / range)
                : 0f;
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
            var count = sourceTower != null && sourceTower.Upgrade.HasBranch(13) ? 3
                : sourceTower != null && sourceTower.Upgrade.HasBranch(12) ? 2
                : 1;
            for (var i = 0; i < count; i++)
            {
                var angle = count > 1 ? i * Mathf.PI * 2f / count : 0f;
                var offset = count > 1 ? new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * 0.28f : Vector2.zero;
                SpawnAreaDotField(definition, sourceTower, position + offset, radius);
            }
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
                Duration = sourceTower != null && sourceTower.Upgrade.HasBranch(14)
                    ? Mathf.Max(UpgradeTuning.WitchExtendedFieldDuration, UpgradeTuning.WitchDuration(definition.DotDuration, sourceTower.Upgrade))
                    : sourceTower != null && sourceTower.Upgrade.HasBranch(13)
                        ? Mathf.Max(UpgradeTuning.WitchTripleFieldDuration, UpgradeTuning.WitchDuration(definition.DotDuration, sourceTower.Upgrade))
                        : UpgradeTuning.WitchDuration(definition.DotDuration, sourceTower != null ? sourceTower.Upgrade : null),
                TickInterval = Mathf.Max(0.01f, definition.DotTickInterval),
                Elapsed = 0f,
                NextTickAt = Mathf.Max(0.01f, definition.DotTickInterval),
                ChainDepth = Mathf.Max(0, chainDepth)
            });
            GameCueBus.Emit(CueKind.FieldDeploy, position, variant: (int)TowerFaction.Witch);
        }

        private void UpdateAreaDotFields(float deltaTime)
        {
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
                    field.Definition.DotTickDamage) * densityMultiplier * Mathf.Max(0f, field.DamageScale);
                ApplyDamageNow(new AttackHit
                {
                    Enemy = enemy,
                    Damage = damage,
                    HitPosition = enemy.Position,
                    SourceTowerId = field.SourceTowerId,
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

        private static void AddAttackHit(List<AttackHit> hits, int sourceTowerId, EnemyRuntime enemy, float damage, float emberRatio, float emberDuration, int emberRuleId)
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

            for (var i = 0; i < hits.Count; i++)
            {
                var hit = hits[i];
                ApplyDamageNow(hit);
            }
        }

        private void ApplyDamageNow(in AttackHit hit)
        {
            var enemy = hit.Enemy;
            if (wave == null || enemy == null)
            {
                return;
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
                return;
            }

            objectPool?.ShowDamageNumber(hit.HitPosition, hit.Damage);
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
                return;
            }

            ApplyAlleyKillBranches(hit.SourceTowerId);
            TrySpawnDerivedAreaDot(hit);
            TryChainSniperExplosion(hit);
            if (rules == null)
            {
                return;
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
                IsDot = true,
                DotRuleId = dot.RuleId,
                DotChainDepth = dot.ChainDepth,
                DotRemainingDuration = dot.RemainingDuration,
                DotTickInterval = dot.TickInterval,
                EmberRuleId = dot.RuleId
            });
            return FindEnemy(dot.TargetId) != null;
        }

        private void ApplyAlleyKillBranches(int towerId)
        {
            var tower = FindTower(towerId);
            if (tower == null || tower.Faction != TowerFaction.Alley)
            {
                return;
            }

            if (tower.Upgrade.HasBranch(3))
            {
                chaseCooldownResets.Add(tower.Id);
                tower.Cooldown = 0f;
            }
            if (tower.Upgrade.HasBranch(4))
            {
                pursuitStacks.TryGetValue(tower.Id, out var stacks);
                pursuitStacks[tower.Id] = stacks + 1;
            }
            if (tower.Upgrade.HasBranch(5))
            {
                frenzyUntil[tower.Id] = Mathf.Max(Time.time + 3f, frenzyUntil.TryGetValue(tower.Id, out var current) ? current : 0f);
            }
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
            for (var i = 0; i < originalCount && hits.Count < 20; i++)
            {
                var primary = hits[i];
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

        private float GetAreaBaselineRadius()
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
    }
}
