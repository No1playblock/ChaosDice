using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ChaosDice
{
    public sealed class TowerHitObservation
    {
        public int TowerId, EnemyId, CritStacks;
        public BigDyadic RawDamage, EffectiveDamage;
        public bool IsDot, IsSpreadSecondary;
    }

    public sealed partial class TowerCombat : MonoBehaviour, IRuleDotProcessor
    {
        private const float SniperPierceHalfWidth = 0.62f;
        public event Action<TowerHitObservation> HitApplied;
        internal Func<float> Clock { get; set; } = () => Time.time;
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
            public BigDyadic Damage;
            public float FeedbackBaseDamage;
            public bool HasFeedbackBase;
            public bool FeedbackAugmentOnly;
            public BigDyadic ExecuteBonus;
            public bool CarryConsumed, ExtraPierceTarget, ExpandedTarget;
            public long VisualAttackId;
            public Vector2 SpreadOrigin;
            public Vector2 HitPosition;
            public int SourceTowerId;
            public int CritStacks;
            public bool DoubleAttackApplied;
            public bool DoubleStrikeEcho;
            public BigDyadic? StatusDamage;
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
            public bool FeedbackAugmentOnly;
            public Vector2 Position;
            public float Radius;
            public float FeedbackBaseRadius;
            public float Duration;
            public float TickInterval;
            public float Elapsed;
            public float NextTickAt;
            public int ChainDepth;
            public bool BoundaryShown;
            public float RadiusWithoutWide;
        }

        private readonly List<AreaDotField> activeAreaDotFields = new List<AreaDotField>();
        private readonly List<PendingHit> pendingHits = new List<PendingHit>();
        private readonly Dictionary<int, AlleyStackState> alleyStackStates = new Dictionary<int, AlleyStackState>();
        private readonly List<EnemyRuntime> areaTargets = new List<EnemyRuntime>(24);
        private readonly RuleAttackFrame attackFrame = new RuleAttackFrame();
        private bool lastCalculatedDoubleAttack;
        private float lastCalculatedBaseDamage;
        private BigDyadic lastCalculatedExecuteBonus;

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
            AdvanceCombat(Time.deltaTime);
        }

        // Explicit time step lets balance verification run the real combat path.
        internal void AdvanceCombat(float deltaTime)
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

            UpdatePendingHits(deltaTime);
            UpdateAreaDotFields(deltaTime);
            rules?.AdvanceRuleDots(deltaTime, this);

            var enemies = wave.Enemies;
            var towers = board.Towers;
            for (var i = 0; i < towers.Count; i++)
            {
                var tower = towers[i];
                tower.Cooldown -= deltaTime;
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
                    rules.ContributeTowerRuntimeMods(tower.Id, Clock(), ref runtimeMods);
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
            using (var cycle = new DoubleStrikeCycle(this))
            {
            var towerPosition = board.GetTowerWorldPosition(tower);
            var targetPosition = target.Position;
            var hits = new List<AttackHit>();
            var projectileTargets = new List<Vector2>(20);
            var projectileContinuesPastTarget = new List<bool>(20);
            var projectileOrigins = new List<Vector2>(2);
            var projectileAimTargets = new List<Vector2>(2);
            var projectileLives = new List<EnemyRuntime>(20);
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
                    var shotOrigin = towerPosition;
                    var shotDirection = Vector2.up;
                    var aimPosition = target.Position;
                    var aimTargetId = -1;
                    var candidates = nativePierce
                        ? BuildSniperPierceCandidates(towerPosition, tower.View, target,
                            GetTowerRange(tower, definition), wave.Enemies, tower.Upgrade.HasBranch(6),
                            excludedAimTargetId, out aimTargetId, out shotOrigin, out shotDirection, out aimPosition)
                        : BuildPierceCandidates(towerPosition, target, GetTowerRange(tower, definition),
                            wave.Enemies, false, excludedAimTargetId, out aimTargetId);
                    if (line > 0 && candidates.Count == 0)
                    {
                        candidates = nativePierce
                            ? BuildSniperPierceCandidates(towerPosition, tower.View, target,
                                GetTowerRange(tower, definition), wave.Enemies, true, -1,
                                out aimTargetId, out shotOrigin, out shotDirection, out aimPosition)
                            : BuildPierceCandidates(towerPosition, target, GetTowerRange(tower, definition),
                                wave.Enemies, true, -1, out aimTargetId);
                    }
                    excludedAimTargetId = aimTargetId;

                    var hitsThisLine = Mathf.Min(pierceCount, candidates.Count);
                    var feedbackUpgrade = tower.Upgrade.CreateFeedbackBaseline();
                    var feedbackCount = nativePierce ? UpgradeTuning.SniperPierceCount(definition.BasePierceCount, feedbackUpgrade) : 1;
                    var feedbackHits = Mathf.Min(feedbackCount, candidates.Count);
                    totalPrimaryHits += hitsThisLine;
                    var endpointProjection = hitsThisLine > 0 && nativePierce
                        ? Vector2.Dot(ObjectPoolManager.SniperTargetWorldPoint(candidates[hitsThisLine - 1].Position) - shotOrigin, shotDirection)
                        : 0f;
                    if (hitsThisLine > 0)
                    {
                        var endpoint = nativePierce
                            ? shotOrigin + shotDirection * endpointProjection
                                - new Vector2(0f, ObjectPoolManager.SNIPER_TARGET_UI_OFFSET_Y / ObjectPoolManager.PixelsPerWorldUnit)
                            : candidates[hitsThisLine - 1].Position;
                        projectileTargets.Add(endpoint);
                        projectileLives.Add(candidates[hitsThisLine - 1]);
                        projectileContinuesPastTarget.Add(false);
                        if (nativePierce)
                        {
                            projectileOrigins.Add(shotOrigin);
                            projectileAimTargets.Add(aimPosition);
                        }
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
                            lastCalculatedBaseDamage *= UpgradeTuning.SniperPierceDamageScaleForHits(definition.BasePierceCount, feedbackUpgrade, feedbackHits);
                            damage *= UpgradeTuning.SniperPierceDamageScaleForHits(
                                definition.BasePierceCount,
                                tower.Upgrade,
                                hitsThisLine);
                            lastCalculatedExecuteBonus *= UpgradeTuning.SniperPierceDamageScaleForHits(definition.BasePierceCount, tower.Upgrade, hitsThisLine);
                        }
                        if (nativePierce && rules != null)
                        {
                            damage *= rules.PierceDamageMultiplier;
                            lastCalculatedExecuteBonus *= rules.PierceDamageMultiplier;
                        }

                        var feedbackAugmentOnly = i >= feedbackCount || (line > 0 && !feedbackUpgrade.HasBranch(7));
                        if (feedbackAugmentOnly) lastCalculatedBaseDamage = 0f;
                        var distanceRatio = nativePierce
                            ? endpointProjection > 0.0001f
                                ? Mathf.Clamp01(Vector2.Dot(ObjectPoolManager.SniperTargetWorldPoint(enemy.Position) - shotOrigin, shotDirection) / endpointProjection)
                                : 1f
                            : endpointDistance > 0.0001f
                                ? Mathf.Clamp01(Vector2.Distance(towerPosition, enemy.Position) / endpointDistance)
                                : 1f;
                        AddAttackHit(hits, tower.Id, enemy, damage, emberRatio, emberDuration, attackFrame.EmberRuleId,
                            nativePierce, i, line,
                            ObjectPoolManager.BULLET_FLIGHT_TIME * distanceRatio + line * ObjectPoolManager.MULTISHOT_STAGGER, critStacks, feedbackAugmentOnly);
                        if (rules != null && rules.AddsPierceTarget)
                        { var visualHit = hits[hits.Count-1]; visualHit.ExtraPierceTarget = i == pierceCount - 1; hits[hits.Count-1] = visualHit; }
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
                    projectileLives.Add(shotTarget);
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
                    var alleyMultiplier = GetAlleyStackDamageMultiplier(tower, shotTarget);
                    damage *= alleyMultiplier;
                    lastCalculatedBaseDamage *= shotDamageScale * (tower.Upgrade.HasBranch(2) ? UpgradeTuning.BranchPowerRatio : 1f) * alleyMultiplier;
                    lastCalculatedExecuteBonus *= shotDamageScale * (tower.Upgrade.HasBranch(2) ? UpgradeTuning.BranchPowerRatio : 1f) * alleyMultiplier;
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
                    projectileContinuesPastTarget, projectileOrigins, projectileAimTargets,
                    areaRadius, tower.View, resolveAttack, cycle.Applied, projectileLives, wave);
            }
            else
            {
                resolveAttack();
            }
            }
        }

        private List<EnemyRuntime> BuildSniperPierceCandidates(
            Vector2 towerPosition,
            GameObject towerView,
            EnemyRuntime primary,
            float range,
            IReadOnlyList<EnemyRuntime> enemies,
            bool alignForMostHits,
            int excludedAimTargetId,
            out int aimTargetId,
            out Vector2 shotOrigin,
            out Vector2 shotDirection,
            out Vector2 aimPosition)
        {
            var result = new List<EnemyRuntime>();
            aimTargetId = primary != null ? primary.Id : -1;
            shotOrigin = towerPosition;
            shotDirection = Vector2.up;
            aimPosition = primary != null ? primary.Position : towerPosition;
            if (enemies == null || primary == null) return result;

            var bestCount = -1;
            var bestAimId = int.MaxValue;
            var aimCount = alignForMostHits ? enemies.Count : 1;
            for (var aimIndex = 0; aimIndex < aimCount; aimIndex++)
            {
                var aim = alignForMostHits ? enemies[aimIndex] : primary;
                if (aim == null || (alignForMostHits && aim.Id == excludedAimTargetId)
                    || !IsWithinReach(aim.Position, range)) continue;

                var origin = objectPool != null
                    ? objectPool.GetSniperShotOriginWorld(towerPosition, aim.Position, towerView)
                    : towerPosition;
                var direction = ObjectPoolManager.SniperTargetWorldPoint(aim.Position) - origin;
                if (direction.sqrMagnitude <= 0.0001f) continue;
                direction.Normalize();

                var line = new List<EnemyRuntime>();
                for (var enemyIndex = 0; enemyIndex < enemies.Count; enemyIndex++)
                {
                    var enemy = enemies[enemyIndex];
                    if (enemy == null || !IsWithinReach(enemy.Position, range)) continue;
                    if (TryGetPierceProjection(origin, direction,
                            ObjectPoolManager.SniperTargetWorldPoint(enemy.Position),
                            SniperPierceHalfWidth, out _)) line.Add(enemy);
                }

                if (line.Count <= bestCount && (line.Count != bestCount || aim.Id >= bestAimId)) continue;
                result = line;
                bestCount = line.Count;
                bestAimId = aim.Id;
                aimTargetId = aim.Id;
                aimPosition = aim.Position;
                shotOrigin = origin;
                shotDirection = direction;
            }

            var selectedOrigin = shotOrigin;
            var selectedDirection = shotDirection;
            result.Sort((left, right) =>
            {
                var leftProjection = Vector2.Dot(ObjectPoolManager.SniperTargetWorldPoint(left.Position) - selectedOrigin, selectedDirection);
                var rightProjection = Vector2.Dot(ObjectPoolManager.SniperTargetWorldPoint(right.Position) - selectedOrigin, selectedDirection);
                var order = leftProjection.CompareTo(rightProjection);
                return order != 0 ? order : left.Id.CompareTo(right.Id);
            });
            return result;
        }

        internal static bool TryGetPierceProjection(Vector2 origin, Vector2 direction, Vector2 point,
            float halfWidth, out float projection)
        {
            var offset = point - origin;
            projection = Vector2.Dot(offset, direction);
            if (projection < 0f) return false;
            var perpendicularSq = Mathf.Max(0f, offset.sqrMagnitude - projection * projection);
            return perpendicularSq < halfWidth * halfWidth;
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



        private BigDyadic CalculateDamage(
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
            var feedbackUpgrade = tower.Upgrade != null ? tower.Upgrade.CreateFeedbackBaseline() : null;
            var feedbackDamage = baseDamage * (feedbackUpgrade != null ? feedbackUpgrade.DMult : 1f);
            lastCalculatedDoubleAttack = false;
            lastCalculatedExecuteBonus = 0;
            BigDyadic damage = baseDamage * (tower.Upgrade != null ? tower.Upgrade.DMult : 1f);
            if (isNativePierce && tower.Upgrade != null && tower.Upgrade.HasBranch(6))
            {
                damage *= UpgradeTuning.BranchPowerRatio;
                if (feedbackUpgrade != null && feedbackUpgrade.HasBranch(6)) feedbackDamage *= UpgradeTuning.BranchPowerRatio;
            }
            if (isNativePierce && tower.Upgrade != null && tower.Upgrade.HasBranch(8))
            {
                damage *= UpgradeTuning.WeightedPierceDamageMultiplier(hitIndex, hitCount);
                if (feedbackUpgrade != null && feedbackUpgrade.HasBranch(8)) feedbackDamage *= UpgradeTuning.WeightedPierceDamageMultiplier(hitIndex, Mathf.Min(hitCount, UpgradeTuning.SniperPierceCount(definition.BasePierceCount, feedbackUpgrade)));
            }
            emberRatio = 0f;
            emberDuration = 0f;

            var runtimeMods = RuleMods.Identity();
            if (rules != null)
            {
                rules.ContributeTowerRuntimeMods(tower.Id, Clock(), ref runtimeMods);
            }

            var critChance = UpgradeTuning.CritChance(definition.CritChance, tower.Upgrade);
            critChance += rules != null ? rules.TowerCritChanceAdd + runtimeMods.TowerCritChanceAdd : 0f;
            var critMultiplier = tower.Faction == TowerFaction.Alley
                ? UpgradeTuning.AlleyCritDamageMultiplier
                : (definition.CritMult > 0f ? definition.CritMult : 2f);
            if (tower.Faction == TowerFaction.Alley) critChance = Mathf.Clamp01(critChance);
            if (rules != null && tower.Faction != TowerFaction.Alley)
            {
                critMultiplier += Mathf.Max(0f, rules.TowerCritMultiplierAdd + runtimeMods.TowerCritMultiplierAdd);
            }

            var critRoll = UnityEngine.Random.value;
            critStacks = UpgradeTuning.CriticalStackCount(critChance, critRoll);
            var baseCritChance = UpgradeTuning.CritChance(definition.CritChance, feedbackUpgrade);
            var baseCritMultiplier = tower.Faction == TowerFaction.Alley ? UpgradeTuning.AlleyCritDamageMultiplier : (definition.CritMult > 0f ? definition.CritMult : 2f);
            lastCalculatedBaseDamage = feedbackDamage * Mathf.Pow(Mathf.Max(1f, baseCritMultiplier), UpgradeTuning.CriticalStackCount(baseCritChance, critRoll));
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
                damage += BigDyadic.Max(0, enemy.Hp) * rules.TowerCurrentHpDamageRate;
                if (rules.ExecuteHpRatio > 0f && enemy.Definition != null && enemy.Definition.MaxHp > 0f && enemy.Hp <= enemy.Definition.ExactMaxHp * rules.ExecuteHpRatio)
                {
                    lastCalculatedExecuteBonus = BigDyadic.Max(0, enemy.Hp - damage);
                    damage = BigDyadic.Max(damage, enemy.Hp);
                }
            }

            damage *= runtimeMods.TowerDamageMultiplier;
            lastCalculatedExecuteBonus *= runtimeMods.TowerDamageMultiplier;
            if (!isCrit)
            {
                rules.ResetTowerRuntime(tower.Id, RuleRuntimeReset.OnNonCrit);
            }

            if (doubleStrikeCycleActive ? doubleStrikeCycleApplied
                : rules.TowerDoubleAttackChance > 0f && UnityEngine.Random.value < rules.TowerDoubleAttackChance)
            {
                damage *= 2f;
                lastCalculatedExecuteBonus *= 2f;
                lastCalculatedDoubleAttack = true;
            }

            if (isDot && enemy != null && enemy.Definition != null)
            {
                damage += enemy.Definition.ExactMaxHp * rules.DotMaxHpPerTickAdd;
                damage *= rules.TowerDotMultiplier;
                lastCalculatedExecuteBonus *= rules.TowerDotMultiplier;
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
                enemyHpRatio: enemy != null && enemy.Definition != null && enemy.Definition.MaxHp > 0f ? new ExactHpRatio(enemy.Hp, enemy.Definition.ExactMaxHp) : default,
                isCrit: isCrit,
                hitIndex: hitIndex,
                hitCount: hitCount,
                time: Clock(),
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
                var goldBefore = economy != null ? economy.Gold : 0;
                economy?.AddGold(attackFrame.GoldReward);
                if (economy != null) ResultFeedback.Publish(new ResultContribution(ResultResource.Gold, enemy != null ? enemy.Id : 0, args.WorldPosition, System.Numerics.BigInteger.Zero, economy.Gold - goldBefore));
                if(economy != null && economy.Gold > goldBefore) rules.EmitAppliedEffect(56,args.WorldPosition,(float)(economy.Gold-goldBefore));
            }
            damage *= attackFrame.DamageMultiplier;
            lastCalculatedExecuteBonus *= attackFrame.DamageMultiplier;
            if (enemy != null)
            {
                damage *= rules.RuntimeState.GetEnemyDamageTakenMultiplier(enemy.Id);
                lastCalculatedExecuteBonus *= rules.RuntimeState.GetEnemyDamageTakenMultiplier(enemy.Id);
            }

            emberRatio = attackFrame.EmberDamageRatio;
            emberDuration = attackFrame.EmberDuration;

            return BigDyadic.Max(0, damage);
        }

        private void SpawnAreaDotFields(TowerDefinition definition, TowerInstance sourceTower, Vector2 position, float radius)
        {
            // G3-dependent branch IDs 12-14 are deliberately not offered. Existing
            // saved bits therefore do not reactivate their retired multi-field behavior.
            SpawnAreaDotField(definition, sourceTower, position, radius);
        }
        private void SpawnAreaDotField(TowerDefinition definition, TowerInstance sourceTower, Vector2 position, float radius, int chainDepth = 0, float damageScale = 1f, bool feedbackAugmentOnly = false)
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
                RadiusWithoutWide = radius / (rules != null && rules.HasRule(16) ? Mathf.Max(float.Epsilon, rules.GetRuleById(16).EffectValue) : 1f),
                DamageScale = Mathf.Max(0f, damageScale),
                FeedbackAugmentOnly = feedbackAugmentOnly,
                Position = position,
                Radius = Mathf.Max(0f, radius),
                FeedbackBaseRadius = Mathf.Max(0f, definition.SplashRadius),
                Duration = UpgradeTuning.WitchDuration(definition.DotDuration, sourceTower != null ? sourceTower.Upgrade : null),
                TickInterval = Mathf.Max(0.01f, definition.DotTickInterval),
                Elapsed = 0f,
                NextTickAt = Mathf.Max(0.01f, definition.DotTickInterval),
                ChainDepth = Mathf.Max(0, chainDepth)
            });
            GameCueBus.Emit(CueKind.FieldDeploy, position, variant: (int)sourceTower.Faction);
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
            using (var cycle = new DoubleStrikeCycle(this))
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
            if (cycle.Applied && objectPool!=null) objectPool.ShowAppliedDoubleHitMarker(board.GetTowerWorldPosition(sourceTower));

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
                var applied = ApplyDoubleStrikeDot(new AttackHit
                {
                    Enemy = enemy,
                    Damage = damage,
                    ExecuteBonus = lastCalculatedExecuteBonus * densityMultiplier * Mathf.Max(0, field.DamageScale),
                    ExpandedTarget = rules != null && rules.HasRule(16) && (enemy.Position-field.Position).sqrMagnitude <= radiusSq && (enemy.Position-field.Position).sqrMagnitude > field.RadiusWithoutWide * field.RadiusWithoutWide,
                    ExtraPierceTarget = (enemy.Position-field.Position).sqrMagnitude > radiusSq,
                    FeedbackBaseDamage = field.FeedbackAugmentOnly || (enemy.Position - field.Position).sqrMagnitude > field.FeedbackBaseRadius * field.FeedbackBaseRadius ? 0f : lastCalculatedBaseDamage * Mathf.Max(0f, field.DamageScale),
                    HasFeedbackBase = true,
                    FeedbackAugmentOnly = field.FeedbackAugmentOnly || (enemy.Position - field.Position).sqrMagnitude > field.FeedbackBaseRadius * field.FeedbackBaseRadius,
                    HitPosition = enemy.Position,
                    SourceTowerId = field.SourceTowerId,
                    CritStacks = 0,
                    DoubleAttackApplied = lastCalculatedDoubleAttack,
                    EmberDamageRatio = emberRatio,
                    EmberDuration = emberDuration,
                    EmberRuleId = attackFrame.EmberRuleId,
                    IsDot = true,
                    DotChainDepth = field.ChainDepth,
                    DotRemainingDuration = Mathf.Max(0f, field.Duration - field.Elapsed),
                    DotTickInterval = field.TickInterval
                });
                if (applied && damage > 0 && !field.BoundaryShown && rules != null && rules.HasRule(16))
                {
                    field.BoundaryShown = true;
                    RuleCombatVisuals.Publish(new RuleCombatVisualSignal(116, field.Position, wave.GetInstanceID(), 0, field.SourceTowerId, RuleCombatVisuals.NextAttack(), field.Radius));
                }
            }
            }
        }

        private static int ComparePierceTargets(EnemyRuntime left, EnemyRuntime right)
        {
            var depthComparison = left.Position.y.CompareTo(right.Position.y);
            return depthComparison != 0 ? depthComparison : left.Id.CompareTo(right.Id);
        }

        private void AddAttackHit(List<AttackHit> hits, int sourceTowerId, EnemyRuntime enemy, BigDyadic damage, float emberRatio,
            float emberDuration, int emberRuleId, bool isPierceImpact = false, int pierceVariant = 0,
            int shotIndex = 0, float visualDelay = 0f, int critStacks = 0, bool feedbackAugmentOnly = false)
        {
            if (hits == null || enemy == null)
            {
                return;
            }

            hits.Add(new AttackHit
            {
                Enemy = enemy,
                Damage = damage,
                FeedbackBaseDamage = lastCalculatedBaseDamage,
                ExecuteBonus = lastCalculatedExecuteBonus,
                ExtraPierceTarget = false,
                HasFeedbackBase = true,
                FeedbackAugmentOnly = feedbackAugmentOnly,
                HitPosition = enemy.Position,
                SourceTowerId = sourceTowerId,
                CanCarryDamage = true,
                IsPierceImpact = isPierceImpact,
                PierceVariant = pierceVariant,
                ShotIndex = Mathf.Max(0, shotIndex),
                VisualDelay = Mathf.Max(0f, visualDelay),
                CritStacks = Mathf.Max(0, critStacks),
                DoubleAttackApplied = lastCalculatedDoubleAttack,
                EmberDamageRatio = emberRatio,
                EmberDuration = emberDuration,
                EmberRuleId = emberRuleId
            });
        }

        // A display-only contact point, shared by all enemy archetypes. Do not move damage/AoE origins.
        internal static Vector2 GetOrdinaryImpactPosition(EnemyRuntime enemy, Vector2 fallback)
        {
            if (enemy == null) return fallback;
            var height = enemy.ViewProfile != null ? enemy.ViewProfile.VisualHeight
                : enemy.Definition != null ? WaveSystem.GetEnemyVisualHeight(enemy.Definition.Archetype) : 0.92f;
            return enemy.Position + Vector2.down * (height * 0.10f);
        }

        private void ApplyAttackHits(List<AttackHit> hits)
        {
            if (hits == null || wave == null || !wave.IsRunning)
            {
                return;
            }

            var hitCount = hits.Count;
            var visualAttackId = RuleCombatVisuals.NextAttack();
            for (var i = 0; i < hits.Count; i++)
            {
                var hit = hits[i];
                hit.VisualAttackId = visualAttackId;
                if (hit.DoubleAttackApplied)
                {
                    hit.StatusDamage = hit.Damage;
                    hit.Damage *= .5f;
                    hit.ExecuteBonus *= .5f;
                    var echo = CreateDoubleStrikeEcho(hit);
                    // Insert echo first: existing reverse due-hit traversal resolves the primary
                    // before its echo even when a long frame makes both due together.
                    pendingHits.Add(new PendingHit { Hit=echo, Delay=hit.VisualDelay+DoubleStrikeGap,
                        HitIndex=i+1, HitCount=hitCount });
                }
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
                enemyHpRatio: enemy.Definition != null && enemy.Definition.MaxHp > 0f ? new ExactHpRatio(enemy.Hp, enemy.Definition.ExactMaxHp) : default,
                hitIndex: hitIndex,
                hitCount: hitCount,
                time: Clock(),
                attackFrame: attackFrame);
            rules.FireAttackHitBefore(args);
            hit.CarryConsumed = attackFrame.CarryDamageConsumed > 0;
            hit.Damage = BigDyadic.Max(0, hit.Damage + attackFrame.BonusDamage);
            var hpBefore = BigDyadic.Max(0, enemy.Hp);
            if (!ApplyDamageNow(hit))
            {
                return;
            }

            attackFrame.OverkillDamage = BigDyadic.Max(0, hit.Damage - hpBefore);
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
                    time: Clock(),
                    isDot: hit.IsDot,
                    dotChainDepth: hit.DotChainDepth,
                    attackFrame: attackFrame);
                rules.FireTrigger(RuleTrigger.OnEnemyKilled, killArgs);
            }

            var hpBeforeHit = BigDyadic.Max(0, enemy.Hp);
            var feedbackPosition = enemy.Position;
            var visualWaveId = wave.GetInstanceID();
            var visualLifeId = enemy.Id;
            if (!wave.DamageEnemy(enemy, hit.Damage, showHitFeedback: !hit.IsDot))
            {
                return false;
            }

            var actualVisualDamage = BigDyadic.Min(hpBeforeHit, BigDyadic.Max(0, hit.Damage));
            if (actualVisualDamage > 0)
            {
                var executionKilled = hit.ExecuteBonus > 0 && killed && hit.Damage - hit.ExecuteBonus < hpBeforeHit;
                var cause = RuleCombatVisuals.SelectHitCause(executionKilled, hit.CarryConsumed, hit.ExtraPierceTarget, hit.ExpandedTarget);
                var visualId = hit.VisualAttackId != 0 ? hit.VisualAttackId : RuleCombatVisuals.NextAttack();
                if (cause != 0) RuleCombatVisuals.Publish(new RuleCombatVisualSignal(cause, feedbackPosition, visualWaveId, visualLifeId, hit.SourceTowerId, visualId));
                if (hit.IsSpreadSecondary)
                {
                    RuleCombatVisuals.Publish(new RuleCombatVisualSignal(18, feedbackPosition, visualWaveId, visualLifeId, hit.SourceTowerId, visualId));
                    RuleCombatVisuals.Publish(new RuleCombatVisualSignal(18, hit.SpreadOrigin, visualWaveId, 0, hit.SourceTowerId, visualId, UpgradeTuning.SpreadHitRadius));
                }
            }
            var sourceTower = FindTower(hit.SourceTowerId);
            if (hit.IsDot)
            {
                if(actualVisualDamage>0) objectPool?.ShowDotTickImpact(enemy,hit.HitPosition);
            }
            else if (!hit.IsSpreadSecondary)
            {
                var ordinaryImpactPosition = GetOrdinaryImpactPosition(hit.Enemy, hit.HitPosition);
                if (hit.IsPierceImpact)
                {
                    GameCueBus.Emit(CueKind.PierceHit, hit.HitPosition, variant: hit.PierceVariant);
                    objectPool?.ShowTowerHitImpact(ordinaryImpactPosition, TowerImpactVfxKind.Pierce,
                        hit.VisualDelay, hit.CritStacks,
                        sourceTower != null ? sourceTower.View : null);
                }
                else
                {
                    var definition = sourceTower != null && board != null ? board.GetDefinition(sourceTower) : null;
                    var isSplash = definition != null && definition.AttackType == TowerAttackType.AreaDoT;
                    objectPool?.ShowTowerHitImpact(isSplash ? hit.HitPosition : ordinaryImpactPosition,
                        isSplash ? TowerImpactVfxKind.Splash : TowerImpactVfxKind.Shard,
                        hit.VisualDelay, hit.CritStacks,
                        sourceTower != null ? sourceTower.View : null);
                }
            }
            if (hit.EmitSpreadRipple)
            {
                objectPool?.ShowSpreadRipple(hit.HitPosition, UpgradeTuning.SpreadHitRadius,
                    hit.VisualDelay, sourceTower != null ? sourceTower.View : null);
            }
            if (hit.CritStacks > 0)
            {
                GameCueBus.Emit(CueKind.TowerCrit, hit.HitPosition, magnitude: hit.CritStacks);
            }
            var augmentOnly = hit.FeedbackAugmentOnly || hit.DotRuleId > 0 || hit.IsSpreadSecondary;
            // Additional targets / gifted branches have no retained baseline target history.
            // Show the observed total rather than inventing that counterfactual contribution.
            var splitKnown = augmentOnly || (hit.HasFeedbackBase
                && (sourceTower == null || sourceTower.Upgrade.FeedbackAugmentBranchBits == 0)
                && !(hit.IsDot && rules != null && rules.HasRule(22)));
            var appliedDamage = BigDyadic.Min(hpBeforeHit, BigDyadic.Max(0, hit.Damage));
            var feedbackBase = augmentOnly ? (BigDyadic)0 : BigDyadic.Min(hpBeforeHit, Mathf.Max(0f, hit.FeedbackBaseDamage));
            ResultFeedback.Publish(new ResultContribution(ResultResource.Damage, enemy.Id, feedbackPosition,
                feedbackBase, appliedDamage, splitKnown, hit.DoubleStrikeEcho ? (int)(hit.VisualAttackId & 0x3fffffff)+1 : 0));
            score?.RegisterDamage(hit.Damage);
            HitApplied?.Invoke(new TowerHitObservation {
                TowerId = hit.SourceTowerId, EnemyId = enemy.Id, CritStacks = hit.CritStacks,
                RawDamage = hit.Damage, EffectiveDamage = appliedDamage,
                IsDot = hit.IsDot, IsSpreadSecondary = hit.IsSpreadSecondary
            });

            if (!killed && hit.EmberDamageRatio > 0f && hit.EmberDuration > 0f && rules != null)
            {
                var tickInterval = UpgradeTuning.RuleDotTickInterval;
                rules.ApplyOrRefreshRuleDot(new RuleDotState
                {
                    RuleId = hit.EmberRuleId,
                    SourceTowerId = hit.SourceTowerId,
                    TargetId = enemy.Id,
                    TickDamage = (hit.StatusDamage ?? hit.Damage) * hit.EmberDamageRatio,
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

            var damage = dot.TickDamage + enemy.Definition.ExactMaxHp * (rules != null ? rules.DotMaxHpPerTickAdd : 0f);
            if (rules != null)
            {
                damage *= rules.TowerDotMultiplier;
                damage *= rules.DotAffectedDamageMultiplier;
                damage *= rules.RuntimeState.GetEnemyDamageTakenMultiplier(enemy.Id);
            }

            ApplyDamageNow(new AttackHit
            {
                Enemy = enemy,
                Damage = BigDyadic.Max(0, damage),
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
            if (hits == null || hits.Count == 0 || tower == null || !tower.Upgrade.HasBranch(9) || wave == null)
            {
                return;
            }

            var endpoint = hits[hits.Count - 1];
            var radius = UpgradeTuning.SniperExplosionRadius * (tower.Upgrade.HasBranch(11) ? 2f : 1f);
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
                    FeedbackBaseDamage = endpoint.FeedbackBaseDamage * UpgradeTuning.SniperExplosionDamageScale * (tower.Upgrade.CreateFeedbackBaseline().HasBranch(11) ? UpgradeTuning.SniperWideExplosionDamageScale : 1f),
                    HasFeedbackBase = endpoint.HasFeedbackBase && !endpoint.FeedbackAugmentOnly,
                    FeedbackAugmentOnly = !tower.Upgrade.CreateFeedbackBaseline().HasBranch(9) || (!tower.Upgrade.CreateFeedbackBaseline().HasBranch(11) && (enemy.Position - endpoint.HitPosition).sqrMagnitude > UpgradeTuning.SniperExplosionRadius * UpgradeTuning.SniperExplosionRadius),
                    HitPosition = enemy.Position,
                    SourceTowerId = tower.Id,
                    CritStacks = endpoint.CritStacks,
                    ShotIndex = endpoint.ShotIndex,
                    VisualDelay = endpoint.VisualDelay,
                    EmberDamageRatio = endpoint.EmberDamageRatio,
                    EmberDuration = endpoint.EmberDuration,
                    EmberRuleId = endpoint.EmberRuleId,
                    BranchExplosionDepth = 1,
                    DoubleAttackApplied = endpoint.DoubleAttackApplied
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

            var radius = UpgradeTuning.SniperExplosionRadius * (tower.Upgrade.HasBranch(11) ? 2f : 1f);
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
                    FeedbackBaseDamage = source.FeedbackBaseDamage,
                    HasFeedbackBase = source.HasFeedbackBase,
                    FeedbackAugmentOnly = source.FeedbackAugmentOnly || !tower.Upgrade.CreateFeedbackBaseline().HasBranch(10),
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
            if (tower == null || !tower.Upgrade.HasBranch(15))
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
            var feedbackUpgrade = tower.Upgrade.CreateFeedbackBaseline();
            var feedbackMaxGeneration = feedbackUpgrade.HasBranch(16) ? 3 : 1;
            var feedbackAugmentOnly = source.FeedbackAugmentOnly || !feedbackUpgrade.HasBranch(15) || source.DotChainDepth >= feedbackMaxGeneration;
            SpawnAreaDotField(definition, tower, source.HitPosition, radius, source.DotChainDepth + 1, tickScale, feedbackAugmentOnly);
        }
        private void AppendSpreadHits(List<AttackHit> hits, int primaryCount)
        {
            if (hits == null || wave == null || rules == null || rules.SpreadDamageRatio <= 0f || primaryCount <= 0)
            {
                return;
            }

            var radius = UpgradeTuning.SpreadHitRadius;
            var radiusSq = radius * radius;
            var enemies = wave.Enemies;
            var originalCount = Mathf.Min(primaryCount, hits.Count);
            for (var i = 0; i < originalCount; i++)
            {
                var primary = hits[i];
                primary.EmitSpreadRipple = false;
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
                        DoubleAttackApplied = primary.DoubleAttackApplied,
                        SpreadOrigin = primary.HitPosition,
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

            var radius = UpgradeTuning.RuleAreaBaseRadius * rules.TowerAreaMultiplier;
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

            var tickInterval = source.DotTickInterval > 0f ? source.DotTickInterval : UpgradeTuning.RuleDotTickInterval;
            var duration = Mathf.Max(tickInterval, source.DotRemainingDuration);
            rules.ApplyOrRefreshRuleDot(new RuleDotState
            {
                RuleId = source.DotRuleId,
                SourceTowerId = source.SourceTowerId,
                TargetId = nearest.Id,
                TickDamage = BigDyadic.Max(0, source.Damage * (1f / Mathf.Max(float.Epsilon, rules.TowerDotMultiplier))),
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


    }
}
