using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ChaosDice
{
    public sealed class WaveSystem : MonoBehaviour
    {
        private static readonly int[] RuleDraftWaveSchedule = { 1, 7, 15, 20 };
        private const int EnemyHealthBarCapacity = 24;
        private const float EnemyHealthBarBaseWidth = 72f;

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

        [SerializeField] private float laneX = 0f;
        [SerializeField] private float spawnY = 4.55f;
        [SerializeField] private float baseY = 0f;
        [SerializeField] private Sprite enemySprite;
        [SerializeField] private Sprite pigeonSprite;
        [SerializeField] private Sprite squirrelSprite;
        [SerializeField] private Sprite raccoonSprite;
        [SerializeField] private Sprite foxSprite;
        [SerializeField] private ObjectPoolManager objectPool;
        [SerializeField] private MergeBoard board;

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

        public IReadOnlyList<EnemyRuntime> Enemies => enemies;
        public bool IsRunning => running;
        public int Spawned => spawned;
        public int TargetCount => currentWave != null ? currentWave.EnemyCount : 0;

        public void Configure(ObjectPoolManager poolManager, MergeBoard mergeBoard)
        {
            objectPool = poolManager;
            board = mergeBoard;
        }

        public void Configure(ObjectPoolManager poolManager)
        {
            Configure(poolManager, board);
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
            spawned = 0;
            spawnTimer = 0f;
            running = true;
            Changed?.Invoke();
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
            if (spawned < currentWave.EnemyCount && spawnTimer <= 0f)
            {
                SpawnEnemy();
                spawnTimer = currentWave.SpawnInterval;
            }

            for (var i = enemies.Count - 1; i >= 0; i--)
            {
                var enemy = enemies[i];
                enemy.Position += Vector2.down * enemy.Definition.MoveSpeed * Time.deltaTime;
                if (HasEnteredBase(enemy))
                {
                    enemies.RemoveAt(i);
                    ReleaseEnemyView(enemy);
                    EnemyLeaked?.Invoke(enemy);
                    Changed?.Invoke();
                }
            }

            RefreshEnemyViews();

            if (spawned >= currentWave.EnemyCount && enemies.Count == 0)
            {
                var clearedWave = currentWave;
                running = false;
                currentWave = null;
                WaveCleared?.Invoke(clearedWave);
                Changed?.Invoke();
            }
        }

        private void SpawnEnemy()
        {
            var enemy = new EnemyRuntime
            {
                Id = nextEnemyId++,
                Definition = currentWave.Enemy,
                Hp = currentWave.Enemy.MaxHp,
                Position = CreateSpawnPosition()
            };
            enemies.Add(enemy);
            spawned++;
            CreateEnemyView(enemy);
            RefreshEnemyViews();
            Changed?.Invoke();
        }

        private Vector2 CreateSpawnPosition()
        {
            if (board == null)
            {
                return new Vector2(laneX, spawnY);
            }

            var bounds = board.GetPlacementWorldBounds();
            return new Vector2(UnityEngine.Random.Range(bounds.xMin, bounds.xMax), spawnY);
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

        private void KillEnemy(EnemyRuntime enemy)
        {
            enemies.Remove(enemy);
            ReleaseEnemyView(enemy);
            EnemyKilled?.Invoke(enemy);
            Changed?.Invoke();
        }

        private void CreateEnemyView(EnemyRuntime enemy)
        {
            var view = objectPool != null
                ? objectPool.GetEnemyView(transform, $"Enemy_{enemy.Id}")
                : new GameObject($"Enemy_{enemy.Id}");
            if (objectPool == null)
            {
                view.transform.SetParent(transform, false);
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

            var renderer = enemy.View.GetComponent<SpriteRenderer>() ?? enemy.View.AddComponent<SpriteRenderer>();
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

    public sealed class TowerCombat : MonoBehaviour
    {
        [SerializeField] private MergeBoard board;
        [SerializeField] private WaveSystem wave;
        [SerializeField] private ScoreSystem score;
        [SerializeField] private RuleDraftSystem rules;
        [SerializeField] private ObjectPoolManager objectPool;

        private sealed class AttackHit
        {
            public EnemyRuntime Enemy;
            public float Damage;
            public Vector2 HitPosition;
        }

        public void Configure(MergeBoard mergeBoard, WaveSystem waveSystem, ScoreSystem scoreSystem, RuleDraftSystem ruleSystem, ObjectPoolManager poolManager)
        {
            board = mergeBoard;
            wave = waveSystem;
            score = scoreSystem;
            rules = ruleSystem;
            objectPool = poolManager;
        }

        public void Configure(MergeBoard mergeBoard, WaveSystem waveSystem, ScoreSystem scoreSystem, RuleDraftSystem ruleSystem)
        {
            Configure(mergeBoard, waveSystem, scoreSystem, ruleSystem, objectPool);
        }

        private void Update()
        {
            if (board == null || wave == null)
            {
                return;
            }

            if (!wave.IsRunning)
            {
                return;
            }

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
                    continue;
                }

                Fire(tower, definition, target);
                var intervalMultiplier = rules != null ? rules.TowerAttackIntervalMultiplier : 1f;
                tower.Cooldown = Mathf.Max(0.08f, definition.FireInterval * intervalMultiplier);
            }
        }

        private EnemyRuntime FindTarget(TowerInstance tower, TowerDefinition definition, IReadOnlyList<EnemyRuntime> enemies)
        {
            var towerPosition = board.GetTowerWorldPosition(tower);
            var range = definition.Range * (rules != null ? rules.TowerRangeMultiplier : 1f);
            var rangeSq = range * range;
            EnemyRuntime best = null;
            var bestY = float.PositiveInfinity;

            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                var sqr = ((Vector2)enemy.Position - towerPosition).sqrMagnitude;
                if (sqr <= rangeSq && enemy.Position.y < bestY)
                {
                    best = enemy;
                    bestY = enemy.Position.y;
                }
            }

            return best;
        }

        private void Fire(TowerInstance tower, TowerDefinition definition, EnemyRuntime target)
        {
            var towerPosition = board.GetTowerWorldPosition(tower);
            var targetPosition = target.Position;
            var hits = new List<AttackHit>();
            var areaRadius = 0f;

            if (definition.AttackType == TowerAttackType.AreaDoT)
            {
                areaRadius = definition.SplashRadius * (rules != null ? rules.TowerAreaMultiplier : 1f);
                var enemies = wave.Enemies;
                for (var i = enemies.Count - 1; i >= 0; i--)
                {
                    var enemy = enemies[i];
                    if ((enemy.Position - targetPosition).sqrMagnitude <= areaRadius * areaRadius)
                    {
                        AddAttackHit(hits, enemy, CalculateDamage(tower, definition, enemy));
                    }
                }
            }
            else if (definition.AttackType == TowerAttackType.PierceLine)
            {
                var enemies = wave.Enemies;
                var candidates = new List<EnemyRuntime>();
                var range = definition.Range * (rules != null ? rules.TowerRangeMultiplier : 1f);
                var rangeSq = range * range;
                for (var i = 0; i < enemies.Count; i++)
                {
                    var enemy = enemies[i];
                    if (Mathf.Abs(enemy.Position.x - targetPosition.x) < 0.62f
                        && (enemy.Position - towerPosition).sqrMagnitude <= rangeSq)
                    {
                        candidates.Add(enemy);
                    }
                }

                candidates.Sort(ComparePierceTargets);
                var pierceCount = Mathf.Max(1, definition.BasePierceCount
                                               + Mathf.Max(0, tower.Level - 1) * definition.PierceCountPerLevel);
                var hitCount = Mathf.Min(pierceCount, candidates.Count);
                for (var i = 0; i < hitCount; i++)
                {
                    var enemy = candidates[i];
                    var falloff = Mathf.Pow(Mathf.Clamp01(definition.PierceFalloff), i);
                    AddAttackHit(hits, enemy, CalculateDamage(tower, definition, enemy) * falloff);
                }
            }
            else
            {
                AddAttackHit(hits, target, CalculateDamage(tower, definition, target));
            }

            Action resolveHits = () => ApplyAttackHits(hits);
            if (objectPool != null)
            {
                objectPool.PlayTowerAttack(tower.Faction, towerPosition, targetPosition, areaRadius, tower.View, resolveHits);
            }
            else
            {
                resolveHits();
            }
        }

        private float CalculateDamage(TowerInstance tower, TowerDefinition definition, EnemyRuntime enemy)
        {
            var level = Mathf.Max(1, tower.Level);
            var damage = definition.Damage * Mathf.Pow(Mathf.Max(1f, definition.MergeGrowth), level - 1);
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

            if (rules.TowerCritChanceAdd > 0f && UnityEngine.Random.value < rules.TowerCritChanceAdd)
            {
                damage *= 2f + Mathf.Max(0f, rules.TowerCritMultiplierAdd);
            }

            if (rules.TowerDoubleAttackChance > 0f && UnityEngine.Random.value < rules.TowerDoubleAttackChance)
            {
                damage *= 2f;
            }

            return Mathf.Max(0f, damage);
        }

        private static int ComparePierceTargets(EnemyRuntime left, EnemyRuntime right)
        {
            var depthComparison = left.Position.y.CompareTo(right.Position.y);
            return depthComparison != 0 ? depthComparison : left.Id.CompareTo(right.Id);
        }

        private static void AddAttackHit(List<AttackHit> hits, EnemyRuntime enemy, float damage)
        {
            if (hits == null || enemy == null)
            {
                return;
            }

            hits.Add(new AttackHit
            {
                Enemy = enemy,
                Damage = damage,
                HitPosition = enemy.Position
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
                ApplyDamageNow(hit.Enemy, hit.Damage, hit.HitPosition);
            }
        }

        private void ApplyDamageNow(EnemyRuntime enemy, float damage, Vector2 hitPosition)
        {
            if (wave == null || !wave.DamageEnemy(enemy, damage))
            {
                return;
            }

            objectPool?.ShowDamageNumber(hitPosition, damage);
            score?.RegisterDamage(damage);
        }
    }
}
