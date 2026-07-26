using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ChaosDice
{
    public sealed class MergeBoard : MonoBehaviour
    {
        [SerializeField] private int width = 5;
        [SerializeField] private int depth = 5;
        [SerializeField] private Vector2 origin = new Vector2(-2.5f, -3.2f);
        [SerializeField] private Vector2 cellSize = new Vector2(1.25f, 1.08f);
        [SerializeField] private Rect freePlacementBounds = new Rect(-4.1f, -4.466667f, 8.2f, 4.466667f);
        [SerializeField] private Sprite alleyTowerSprite;
        [SerializeField] private Sprite sniperTowerSprite;
        [SerializeField] private Sprite witchTowerSprite;
        [SerializeField] private ObjectPoolManager objectPool;
        [SerializeField] private RuleDraftSystem rules;
        [SerializeField] private float towerDropRadius = 0.72f;
        [SerializeField] private int randomPlacementAttempts = 80;
        [SerializeField, Tooltip("타워 클릭/드래그 사거리 미리보기를 표시합니다.")]
        private bool showTowerRangePreview;

        private readonly List<TowerInstance> towers = new List<TowerInstance>();
        private TowerDefinition[] definitions;
        private int nextTowerId = 1;
        private int selectedTowerId = -1;
        private readonly RuleMergeFrame mergeFrame = new RuleMergeFrame();

        public static event Action Changed;

        public IReadOnlyList<TowerInstance> Towers => towers;
        public int Capacity => Mathf.Max(1, width * depth);
        public bool IsFull => towers.Count >= Capacity;

        public void Configure(TowerDefinition[] towerDefinitions, ObjectPoolManager poolManager)
        {
            Configure(towerDefinitions, poolManager, rules);
        }

        public void Configure(TowerDefinition[] towerDefinitions, ObjectPoolManager poolManager, RuleDraftSystem ruleSystem)
        {
            definitions = towerDefinitions;
            objectPool = poolManager;
            rules = ruleSystem;
        }

        public void ResetRun()
        {
            ClearSelectedTower();
            for (var i = 0; i < towers.Count; i++)
            {
                ReleaseTowerView(towers[i]);
            }

            towers.Clear();
            nextTowerId = 1;
            Changed?.Invoke();
        }

        public bool RollRandomTower()
        {
            return RollRandomTowerAtLevel(1);
        }

        public bool RollRandomTowerAtLevel(int level)
        {
            if (IsFull || !TryGetFreeWorldPosition(out var worldPosition))
            {
                return false;
            }

            GameCueBus.Emit(CueKind.GachaRoll, GetPlacementWorldBounds().center, variant: level);
            var faction = (TowerFaction)UnityEngine.Random.Range(0, 3);
            AddTower(faction, Mathf.Max(1, level), worldPosition);
            return true;
        }

        public bool MergeFirstAvailable()
        {
            for (var i = 0; i < towers.Count; i++)
            {
                for (var j = i + 1; j < towers.Count; j++)
                {
                    if (towers[i].Faction == towers[j].Faction && towers[i].Level == towers[j].Level)
                    {
                        return MergeTowers(towers[i], towers[j]);
                    }
                }
            }

            return false;
        }

        public TowerDefinition GetDefinition(TowerInstance tower)
        {
            return ChaosDiceDefaults.FindTower(definitions, tower.Faction);
        }

        public TowerDefinition GetDefinition(TowerFaction faction)
        {
            return ChaosDiceDefaults.FindTower(definitions, faction);
        }

        public Vector2 BoardToWorld(BoardPosition position)
        {
            return new Vector2(origin.x + (position.X + width / 2f) * cellSize.x, origin.y + position.Depth * cellSize.y);
        }

        public Vector2 GetTowerWorldPosition(TowerInstance tower)
        {
            return tower != null ? tower.WorldPosition : Vector2.zero;
        }

        public Rect GetPlacementWorldBounds()
        {
            return Rect.MinMaxRect(
                freePlacementBounds.xMin,
                freePlacementBounds.yMin,
                freePlacementBounds.xMax,
                freePlacementBounds.yMax);
        }

        public float GetBaseBoundaryY()
        {
            return GetPlacementWorldBounds().yMax;
        }

        public bool IsInsidePlacementArea(Vector2 worldPosition)
        {
            return GetPlacementWorldBounds().Contains(worldPosition);
        }

        private void AddTower(TowerFaction faction, int level, Vector2 worldPosition)
        {
            var tower = new TowerInstance
            {
                Id = nextTowerId++,
                Faction = faction,
                Level = level,
                Position = WorldToBoardPosition(worldPosition),
                WorldPosition = worldPosition,
                Cooldown = UnityEngine.Random.value * 0.3f
            };
            towers.Add(tower);
            GameCueBus.Emit(CueKind.TowerSpawn, worldPosition, variant: (int)faction);
            CreateTowerView(tower);
            Changed?.Invoke();
        }

        private bool TryGetFreeWorldPosition(out Vector2 worldPosition)
        {
            var bounds = GetPlacementWorldBounds();
            var attempts = Mathf.Max(1, randomPlacementAttempts);
            for (var i = 0; i < attempts; i++)
            {
                var candidate = new Vector2(
                    UnityEngine.Random.Range(bounds.xMin, bounds.xMax),
                    UnityEngine.Random.Range(bounds.yMin, bounds.yMax));
                if (!IsWorldPositionBlocked(candidate, null))
                {
                    worldPosition = candidate;
                    return true;
                }
            }

            for (var y = 0; y < depth; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var candidate = BoardToWorld(new BoardPosition(x - width / 2, y));
                    if (IsInsidePlacementArea(candidate) && !IsWorldPositionBlocked(candidate, null))
                    {
                        worldPosition = candidate;
                        return true;
                    }
                }
            }

            worldPosition = default;
            return false;
        }

        private void CreateTowerView(TowerInstance tower)
        {
            var view = objectPool != null
                ? objectPool.GetTowerView(transform, $"Tower_{tower.Faction}_{tower.Id}")
                : new GameObject($"Tower_{tower.Faction}_{tower.Id}");
            if (objectPool == null)
            {
                view.transform.SetParent(transform, false);
                view.AddComponent<SpriteRenderer>();
            }

            tower.View = view;
            ApplyTowerView(tower);
        }

        private void ApplyTowerView(TowerInstance tower)
        {
            if (tower.View == null)
            {
                return;
            }

            var sprite = GetTowerSprite(tower.Faction) ?? ChaosVisuals.SquareSprite;
            var color = GetTowerSprite(tower.Faction) != null ? Color.white : GetDefinition(tower).Color;
            var height = 1.15f + tower.Level * 0.13f;
            if (objectPool != null)
            {
                objectPool.ApplyView(tower.View, sprite, color, tower.Level.ToString(), GetTowerWorldPosition(tower), height, 3.2f, 20);
                objectPool.ConfigureTowerAnimator(tower.View, tower.Faction);
                ConfigureTowerDrag(tower);
                objectPool.SetViewSelected(tower.View, tower.Id == selectedTowerId);
                return;
            }

            tower.View.transform.position = GetTowerWorldPosition(tower);
            var renderer = tower.View.GetComponent<SpriteRenderer>() ?? tower.View.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = 20;
            FitViewHeight(tower.View.transform, renderer, height);

            var label = tower.View.GetComponentInChildren<TextMeshPro>();
            if (label == null)
            {
                var labelObject = new GameObject("LevelLabel");
                labelObject.transform.SetParent(tower.View.transform, false);
                labelObject.transform.localPosition = new Vector3(0f, 0f, -0.1f);
                label = labelObject.AddComponent<TextMeshPro>();
            }

            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 3.2f;
            label.color = new Color(1f, 0.92f, 0.08f, 1f);
            label.text = tower.Level.ToString();
            var labelRenderer = label.GetComponent<MeshRenderer>();
            if (labelRenderer != null)
            {
                labelRenderer.sortingOrder = 21;
            }
        }

        private void RefreshTowerView(TowerInstance tower)
        {
            if (tower.View == null)
            {
                CreateTowerView(tower);
                return;
            }

            ApplyTowerView(tower);
        }

        private void ConfigureTowerDrag(TowerInstance tower)
        {
            var pooled = tower.View != null ? tower.View.GetComponent<PooledView>() : null;
            if (pooled != null)
            {
                pooled.ConfigureDrag(HandleTowerDropped, HandleTowerDragStarted, HandleTowerDragged, HandleTowerDragEnded);
                pooled.ConfigureClick(HandleTowerClicked);
            }
        }

        private void HandleTowerClicked(PooledView view)
        {
            var tower = FindTowerByView(view != null ? view.gameObject : null);
            if (tower == null || objectPool == null)
            {
                return;
            }

            if (tower.Id == selectedTowerId)
            {
                ClearSelectedTower();
                return;
            }

            SelectTower(tower);
        }

        private void HandleTowerDragStarted(PooledView view)
        {
            var tower = FindTowerByView(view != null ? view.gameObject : null);
            if (tower == null || objectPool == null)
            {
                return;
            }

            ClearSelectedTower();
            ShowRangeForTower(tower, GetTowerWorldPosition(tower));
        }

        private void HandleTowerDragged(PooledView view, Vector2 localPosition)
        {
            var tower = FindTowerByView(view != null ? view.gameObject : null);
            if (tower == null || objectPool == null)
            {
                return;
            }

            ShowRangeForTower(tower, ObjectPoolManager.UiToWorldPosition(localPosition));
        }

        private void HandleTowerDragEnded(PooledView view)
        {
            if (objectPool != null)
            {
                objectPool.HideTowerRange();
            }
        }

        private void SelectTower(TowerInstance tower)
        {
            ClearSelectedTower();
            selectedTowerId = tower.Id;
            if (objectPool != null)
            {
                objectPool.SetViewSelected(tower.View, true);
                ShowRangeForTower(tower, GetTowerWorldPosition(tower));
            }
        }

        public void ClearSelectedTower()
        {
            if (objectPool != null)
            {
                for (var i = 0; i < towers.Count; i++)
                {
                    objectPool.SetViewSelected(towers[i].View, false);
                }

                objectPool.HideTowerRange();
            }

            selectedTowerId = -1;
        }

        private void ShowRangeForTower(TowerInstance tower, Vector2 worldPosition)
        {
            if (!showTowerRangePreview)
            {
                objectPool?.HideTowerRange();
                return;
            }

            var definition = GetDefinition(tower);
            if (definition != null && objectPool != null)
            {
                objectPool.ShowTowerRange(worldPosition, definition.Range);
            }
        }

        private bool HandleTowerDropped(PooledView view, Vector2 localPosition)
        {
            var tower = FindTowerByView(view != null ? view.gameObject : null);
            if (tower == null)
            {
                return false;
            }

            var targetWorldPosition = ObjectPoolManager.UiToWorldPosition(localPosition);
            if (!IsInsidePlacementArea(targetWorldPosition))
            {
                return false;
            }

            var targetTower = FindOverlappingTower(targetWorldPosition, tower);
            if (targetTower == null)
            {
                tower.WorldPosition = targetWorldPosition;
                UpdateBoardIndexFromWorldPosition(tower);
                RefreshTowerView(tower);
                Changed?.Invoke();
                return true;
            }

            if (targetTower.Faction == tower.Faction && targetTower.Level == tower.Level)
            {
                return MergeTowers(targetTower, tower);
            }

            return false;
        }

        private bool MergeTowers(TowerInstance resultTower, TowerInstance materialTower)
        {
            if (resultTower == null || materialTower == null || resultTower == materialTower)
            {
                return false;
            }

            ClearSelectedTower();
            mergeFrame.Reset();
            GameCueBus.Emit(CueKind.TowerMerge, resultTower.WorldPosition, variant: (int)resultTower.Faction);
            rules?.FireTrigger(
                RuleTrigger.OnMerge,
                new RuleTriggerArgs(
                    sourceId: materialTower.Id,
                    targetId: resultTower.Id,
                    worldPosition: resultTower.WorldPosition,
                    mergeFrame: mergeFrame));

            resultTower.Level++;
            RefreshTowerView(resultTower);
            if (mergeFrame.PreserveMaterial)
            {
                RefreshTowerView(materialTower);
            }
            else
            {
                rules?.RemoveTowerRuntime(materialTower.Id);
                ReleaseTowerView(materialTower);
                towers.Remove(materialTower);
            }

            Changed?.Invoke();
            return true;
        }

        private void ReleaseTowerView(TowerInstance tower)
        {
            if (tower == null || tower.View == null)
            {
                return;
            }

            if (objectPool != null)
            {
                objectPool.SetViewSelected(tower.View, false);
                objectPool.ReleaseView(tower.View);
            }
            else
            {
                ChaosVisuals.DestroyView(tower.View);
            }

            tower.View = null;
        }

        private TowerInstance FindTowerByView(GameObject view)
        {
            if (view == null)
            {
                return null;
            }

            for (var i = 0; i < towers.Count; i++)
            {
                if (towers[i].View == view)
                {
                    return towers[i];
                }
            }

            return null;
        }

        private TowerInstance FindOverlappingTower(Vector2 worldPosition, TowerInstance ignored)
        {
            TowerInstance closest = null;
            var radiusSq = towerDropRadius * towerDropRadius;
            var closestSq = float.PositiveInfinity;
            for (var i = 0; i < towers.Count; i++)
            {
                var tower = towers[i];
                if (tower == ignored)
                {
                    continue;
                }

                var sqr = (tower.WorldPosition - worldPosition).sqrMagnitude;
                if (sqr <= radiusSq && sqr < closestSq)
                {
                    closest = tower;
                    closestSq = sqr;
                }
            }

            return closest;
        }

        private bool IsWorldPositionBlocked(Vector2 worldPosition, TowerInstance ignored)
        {
            return FindOverlappingTower(worldPosition, ignored) != null;
        }

        private void UpdateBoardIndexFromWorldPosition(TowerInstance tower)
        {
            if (tower == null)
            {
                return;
            }

            tower.Position = WorldToBoardPosition(tower.WorldPosition);
        }

        private BoardPosition WorldToBoardPosition(Vector2 worldPosition)
        {
            var minX = -width / 2;
            var maxX = minX + width - 1;
            var x = Mathf.Clamp(Mathf.RoundToInt((worldPosition.x - origin.x) / cellSize.x - width / 2f), minX, maxX);
            var boardDepth = Mathf.Clamp(Mathf.RoundToInt((worldPosition.y - origin.y) / cellSize.y), 0, depth - 1);
            return new BoardPosition(x, boardDepth);
        }

        private Sprite GetTowerSprite(TowerFaction faction)
        {
            switch (faction)
            {
                case TowerFaction.Alley:
                    return alleyTowerSprite;
                case TowerFaction.Sniper:
                    return GetTowerIdleSprite(TowerFaction.Sniper) ?? sniperTowerSprite;
                case TowerFaction.Witch:
                    return GetTowerIdleSprite(TowerFaction.Witch) ?? witchTowerSprite;
                default:
                    return null;
            }
        }

        private Sprite GetTowerIdleSprite(TowerFaction faction)
        {
            return objectPool != null ? objectPool.GetTowerIdleSprite(faction) : null;
        }

        private static void FitViewHeight(Transform target, SpriteRenderer renderer, float desiredHeight)
        {
            var spriteHeight = renderer.sprite != null ? renderer.sprite.bounds.size.y : 1f;
            var scale = spriteHeight > 0.001f ? desiredHeight / spriteHeight : desiredHeight;
            target.localScale = Vector3.one * scale;
        }
    }
}
