using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ChaosDice
{
    public enum DropResult
    {
        Swapped,
        Moved,
        Cancelled
    }

    public static class SlotLayout
    {
        public const int Count = 6;
        private static Vector2 origin = new Vector2(0f, -3.2f);
        private static readonly Vector2[] worldPositions = new Vector2[Count];
        private static readonly Vector2[] offsets =
        {
            new Vector2(-2.531f, 0f), new Vector2(-1.519f, 0f), new Vector2(-0.506f, 0f),
            new Vector2(0.506f, 0f), new Vector2(1.519f, 0f), new Vector2(2.531f, 0f)
        };

        public static void Configure(Vector2 boardOrigin, Vector2[] slotOffsets)
        {
            origin = boardOrigin;
            if (slotOffsets == null || slotOffsets.Length != Count)
            {
                return;
            }

            for (var i = 0; i < Count; i++)
            {
                offsets[i] = slotOffsets[i];
                worldPositions[i] = origin + offsets[i];
            }
        }

        public static bool ConfigureWorldPositions(IReadOnlyList<Vector2> positions)
        {
            if (positions == null || positions.Count != Count)
            {
                return false;
            }

            var changed = false;
            for (var i = 0; i < Count; i++)
            {
                if ((worldPositions[i] - positions[i]).sqrMagnitude > 0.000001f)
                {
                    changed = true;
                }

                worldPositions[i] = positions[i];
            }

            return changed;
        }


        public static BoardPosition PositionOf(int slot)
        {
            var value = offsets[Mathf.Clamp(slot, 0, Count - 1)];
            return new BoardPosition(Mathf.RoundToInt(value.x * 1000f), Mathf.RoundToInt(value.y * 1000f));
        }

        public static int? SlotAt(BoardPosition position)
        {
            for (var i = 0; i < Count; i++)
            {
                if (PositionOf(i).Equals(position)) return i;
            }

            return null;
        }

        public static Vector2 WorldOf(int slot)
        {
            return worldPositions[Mathf.Clamp(slot, 0, Count - 1)];
        }

        public static int? SlotAtWorld(Vector2 worldPosition, float maxDistance)
        {
            var best = -1;
            var bestSqr = maxDistance * maxDistance;
            for (var i = 0; i < Count; i++)
            {
                var sqr = (WorldOf(i) - worldPosition).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    best = i;
                    bestSqr = sqr;
                }
            }

            return best >= 0 ? best : (int?)null;
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            origin = new Vector2(0f, -3.2f);
        }
    }

    public sealed class BoardSystem : MonoBehaviour
    {
        private static readonly Vector2[] DefaultOffsets =
        {
            new Vector2(-2.531f, 0f), new Vector2(-1.519f, 0f), new Vector2(-0.506f, 0f),
            new Vector2(0.506f, 0f), new Vector2(1.519f, 0f), new Vector2(2.531f, 0f)
        };

        [SerializeField] private Vector2 origin = new Vector2(0f, -3.2f);
        [SerializeField]
        private Vector2[] slotOffsets =
        {
            new Vector2(-2.531f, 0f), new Vector2(-1.519f, 0f), new Vector2(-0.506f, 0f),
            new Vector2(0.506f, 0f), new Vector2(1.519f, 0f), new Vector2(2.531f, 0f)
        };
        [SerializeField] private float slotSnapRadius = 0.5f;
        [SerializeField] private Sprite alleyTowerSprite;
        [SerializeField] private Sprite sniperTowerSprite;
        [SerializeField] private Sprite witchTowerSprite;
        [SerializeField] private ObjectPoolManager objectPool;
        [SerializeField] private RuleDraftSystem rules;
        [SerializeField] private EconomySystem economy;
        [SerializeField, Tooltip("탭/드래그 중 타워 사거리를 표시합니다.")]
        private bool showTowerRangePreview;

        private readonly TowerInstance[] slots = new TowerInstance[SlotLayout.Count];
        private readonly List<TowerInstance> towers = new List<TowerInstance>(SlotLayout.Count);
        private TowerDefinition[] definitions;
        private int nextTowerId = 1;
        private int upgradingSlot = -1;
        private float upgradeStartRange;

        public static event Action Changed;
        public static event Action<TowerInstance> TowerSpawned;
        public static event Action<TowerInstance> TowerRemoved;
        public static event Action<TowerInstance> TowerUpgraded;

        public IReadOnlyList<TowerInstance> Towers => towers;
        public int Count => towers.Count;
        public int Capacity => SlotLayout.Count;
        public bool IsFull => Count == SlotLayout.Count;
        public int UpgradingSlot => upgradingSlot;

        private void Awake()
        {
            EnsureSlotLayout();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            EnsureSlotLayout();
        }
#endif

        public void Configure(TowerDefinition[] towerDefinitions, ObjectPoolManager poolManager)
        {
            Configure(towerDefinitions, poolManager, rules, economy);
        }

        public void Configure(TowerDefinition[] towerDefinitions, ObjectPoolManager poolManager, RuleDraftSystem ruleSystem)
        {
            Configure(towerDefinitions, poolManager, ruleSystem, economy);
        }

        public void Configure(TowerDefinition[] towerDefinitions, ObjectPoolManager poolManager, RuleDraftSystem ruleSystem, EconomySystem economySystem)
        {
            definitions = towerDefinitions;
            objectPool = poolManager;
            objectPool?.ConfigureTowerDefinitions(definitions);
            rules = ruleSystem;
            economy = economySystem;
            EnsureSlotLayout();
        }

        public void ResetRun()
        {
            upgradingSlot = -1;
            objectPool?.HideTowerRange();
            for (var i = 0; i < towers.Count; i++) ReleaseTowerView(towers[i]);
            towers.Clear();
            Array.Clear(slots, 0, slots.Length);
            nextTowerId = 1;
            Changed?.Invoke();
        }

        public bool TryFindEmptySlot(out int slot)
        {
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                {
                    slot = i;
                    return true;
                }
            }

            slot = -1;
            return false;
        }

        public bool RollRandomTower(int actualCost = 0)
        {
            if (!TryFindEmptySlot(out var slot)) return false;
            GameCueBus.Emit(CueKind.GachaRoll, GetPlacementWorldBounds().center, variant: 0);
            var faction = definitions != null && definitions.Length > 0
                ? definitions[UnityEngine.Random.Range(0, definitions.Length)].Faction
                : (TowerFaction)UnityEngine.Random.Range(0, Enum.GetValues(typeof(TowerFaction)).Length);
            AddTower(faction, slot, Mathf.Max(0, actualCost));
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool DebugPlaceTower(TowerFaction faction)
        {
            if (!TryFindEmptySlot(out var slot)) return false;
            AddTower(faction, slot, 0);
            return true;
        }
#endif

        public TowerInstance GetTowerAtSlot(int slot)
        {
            return slot >= 0 && slot < slots.Length ? slots[slot] : null;
        }

        public TowerDefinition GetDefinition(TowerInstance tower)
        {
            return tower != null ? ChaosDiceDefaults.FindTower(definitions, tower.Faction) : null;
        }

        public TowerDefinition GetDefinition(TowerFaction faction)
        {
            return ChaosDiceDefaults.FindTower(definitions, faction);
        }

        public Vector2 GetTowerWorldPosition(TowerInstance tower)
        {
            return tower != null ? SlotLayout.WorldOf(tower.Slot) : Vector2.zero;
        }

        public bool ConfigureSlotWorldPositions(IReadOnlyList<Vector2> worldPositions)
        {
            if (worldPositions == null || worldPositions.Count != SlotLayout.Count)
            {
                Debug.LogError($"[BoardSystem] Tower slot layout requires exactly {SlotLayout.Count} positions.", this);
                return false;
            }

            if (!SlotLayout.ConfigureWorldPositions(worldPositions))
            {
                return true;
            }

            for (var i = 0; i < towers.Count; i++)
            {
                RefreshTowerView(towers[i]);
            }

            Changed?.Invoke();
            return true;
        }


        public Rect GetPlacementWorldBounds()
        {
            var min = SlotLayout.WorldOf(0);
            var max = min;
            for (var i = 1; i < SlotLayout.Count; i++)
            {
                var point = SlotLayout.WorldOf(i);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            const float padding = 0.62f;
            return Rect.MinMaxRect(min.x - padding, min.y - padding, max.x + padding, max.y + padding);
        }

        public float GetBaseBoundaryY()
        {
            return GetPlacementWorldBounds().yMax;
        }

        public float GetLaneLength(float spawnY = WaveSystem.DefaultSpawnY)
        {
            return Mathf.Max(0f, spawnY - GetBaseBoundaryY());
        }

        public bool IsInsidePlacementArea(Vector2 worldPosition)
        {
            return SlotLayout.SlotAtWorld(worldPosition, slotSnapRadius).HasValue;
        }

        public int GetSellRefund(TowerInstance tower)
        {
            if (tower == null) return 0;
            var rate = UpgradeTuning.SellRefundRate + (rules != null ? rules.SellRefundRateAdd : 0f);
            var refund = Mathf.FloorToInt(Mathf.Max(0f, rate) * Mathf.Max(0, tower.TotalInvested));

            // E7 / AC17: the effective sell refund must remain below the effective tower roll cost.
            var rollCost = rules != null ? rules.CurrentTowerRollCost : 0;
            if (rollCost > 0)
            {
                refund = Mathf.Min(refund, rollCost - 1);
            }

            return Mathf.Max(0, refund);
        }

        public bool TrySellTower(int towerId)
        {
            return SellTower(FindTower(towerId));
        }


        public DropResult ResolveDrop(int towerId, Vector2 dropWorldPosition)
        {
            var tower = FindTower(towerId);
            if (tower == null || upgradingSlot == tower.Slot) return DropResult.Cancelled;

            var targetSlot = SlotLayout.SlotAtWorld(dropWorldPosition, slotSnapRadius);
            if (!targetSlot.HasValue || targetSlot.Value == tower.Slot) return DropResult.Cancelled;

            var from = tower.Slot;
            var to = targetSlot.Value;
            var other = slots[to];
            if (other != null)
            {
                slots[from] = other;
                slots[to] = tower;
                other.Slot = from;
                tower.Slot = to;
                RefreshTowerView(other);
                RefreshTowerView(tower);
                Changed?.Invoke();
                return DropResult.Swapped;
            }

            slots[from] = null;
            slots[to] = tower;
            tower.Slot = to;
            RefreshTowerView(tower);
            Changed?.Invoke();
            return DropResult.Moved;
        }

        public bool TryBeginUpgrade(int slot)
        {
            if (upgradingSlot >= 0 || GetTowerAtSlot(slot) == null) return false;
            upgradingSlot = slot;
            upgradeStartRange = GetTowerRange(slots[slot]);
            objectPool?.SetViewSelected(slots[slot].View, true);
            Changed?.Invoke();
            return true;
        }

        public void EndUpgrade(int slot, bool confirmed, int paidCost)
        {
            if (slot != upgradingSlot) return;
            var tower = GetTowerAtSlot(slot);
            if (tower != null)
            {
                if (confirmed)
                {
                    tower.Tier++;
                    tower.TotalInvested += Mathf.Max(0, paidCost);
                    RefreshTowerView(tower);
                    objectPool?.PlayTierBadgePulse(tower.View);
                    TowerUpgraded?.Invoke(tower);
                }

                objectPool?.SetViewSelected(tower.View, false);
            }

            upgradingSlot = -1;
            Changed?.Invoke();
            if (confirmed && tower != null)
            {
                var upgradedRange = GetTowerRange(tower);
                if (!Mathf.Approximately(upgradeStartRange, upgradedRange))
                {
                    objectPool?.PlayTowerRangeTransition(
                        GetBaseBoundaryY(),
                        upgradeStartRange,
                        upgradedRange,
                        WaveSystem.DefaultLaneHalfWidth,
                        GetLaneLength());
                }
            }

            objectPool?.HideTowerRangeUpgradePreview();
            upgradeStartRange = 0f;
        }

        private void EnsureSlotLayout()
        {
            if (slotOffsets == null || slotOffsets.Length != SlotLayout.Count)
            {
                slotOffsets = (Vector2[])DefaultOffsets.Clone();
            }
            SlotLayout.Configure(origin, slotOffsets);
        }

        private void AddTower(TowerFaction faction, int slot, int actualCost)
        {
            var tower = new TowerInstance
            {
                Id = nextTowerId++,
                Faction = faction,
                Tier = 0,
                Slot = slot,
                TotalInvested = actualCost,
                Upgrade = new UpgradeState(),
                Cooldown = UnityEngine.Random.value * 0.3f
            };
            slots[slot] = tower;
            towers.Add(tower);
            var worldPosition = SlotLayout.WorldOf(slot);
            CreateTowerView(tower);
            GameCueBus.Emit(CueKind.TowerSpawn, worldPosition, 1f, (int)faction);
            TowerSpawned?.Invoke(tower);
            Changed?.Invoke();
        }

        private bool SellTower(TowerInstance tower)
        {
            if (tower == null || tower.Slot < 0 || tower.Slot >= slots.Length || slots[tower.Slot] != tower) return false;
            var refund = GetSellRefund(tower);
            slots[tower.Slot] = null;
            towers.Remove(tower);
            rules?.RemoveTowerRuntime(tower.Id);
            ReleaseTowerView(tower);
            economy?.AddGold(refund);
            rules?.NotifyTowerSold(SlotLayout.WorldOf(tower.Slot));
            TowerRemoved?.Invoke(tower);
            Changed?.Invoke();
            return true;
        }

        private void CreateTowerView(TowerInstance tower)
        {
            if (objectPool == null)
            {
                if (Application.isPlaying) Debug.LogError("[BoardSystem] ObjectPoolManager must be configured before creating tower views.", this);
                tower.View = null;
                return;
            }

            var view = objectPool.GetTowerView(transform, $"Tower_{tower.Faction}_{tower.Id}", tower.Faction);
            if (view == null) return;
            tower.View = view;
            ApplyTowerView(tower);
        }

        private void ApplyTowerView(TowerInstance tower)
        {
            if (tower == null || tower.View == null) return;
            var factionSprite = GetTowerSprite(tower.Faction);
            var sprite = factionSprite != null ? factionSprite : ChaosVisuals.SquareSprite;
            var definition = GetDefinition(tower);
            var color = factionSprite != null ? Color.white : definition != null ? definition.Color : Color.white;
            var height = 0.90f;
            var labelText = $"Lv{tower.Tier + 1}";
            if (objectPool == null)
            {
                if (Application.isPlaying) Debug.LogError("[BoardSystem] ObjectPoolManager must be configured before applying tower views.", this);
                return;
            }

            objectPool.ApplyView(tower.View, sprite, color, labelText, GetTowerWorldPosition(tower), height, 3.2f, 20);
            objectPool.ConfigureTowerAnimator(tower.View, tower.Faction);
            ConfigureTowerInput(tower);
            objectPool.SetViewSelected(tower.View, tower.Slot == upgradingSlot);
        }

        private void RefreshTowerView(TowerInstance tower)
        {
            if (tower.View == null) CreateTowerView(tower); else ApplyTowerView(tower);
        }

        private void ConfigureTowerInput(TowerInstance tower)
        {
            var pooled = tower.View != null ? tower.View.GetComponent<PooledView>() : null;
            if (pooled == null) return;
            pooled.ConfigureDrag(HandleTowerDropped, HandleTowerDragStarted, HandleTowerDragged, HandleTowerDragEnded);
            pooled.ConfigureClick(HandleTowerClicked);
        }

        private void HandleTowerClicked(PooledView view)
        {
            var tower = FindTowerByView(view != null ? view.gameObject : null);
            if (tower != null) GameLoopRequestBus.RequestUpgrade(tower.Slot);
        }

        private void HandleTowerDragStarted(PooledView view)
        {
            var tower = FindTowerByView(view != null ? view.gameObject : null);
            if (tower != null && tower.Slot != upgradingSlot)
            {
                ShowRangeForTower(tower);
                Changed?.Invoke();
            }
        }

        private void HandleTowerDragged(PooledView view, Vector2 localPosition)
        {
            var tower = FindTowerByView(view != null ? view.gameObject : null);
            if (tower != null && tower.Slot != upgradingSlot) ShowRangeForTower(tower);
        }

        private void HandleTowerDragEnded(PooledView view)
        {
            objectPool?.HideTowerRange();
            Changed?.Invoke();
        }

        private bool HandleTowerDropped(PooledView view, Vector2 localPosition)
        {
            var tower = FindTowerByView(view != null ? view.gameObject : null);
            if (tower == null) return false;
            return ResolveDrop(tower.Id, ObjectPoolManager.UiToWorldPosition(localPosition)) != DropResult.Cancelled;
        }

        internal static bool UpgradeOptionAffectsRange(UpgradeOption option)
        {
            return option != null && (option.GainAxis == AxisKind.R || option.LossAxis == AxisKind.R);
        }

        internal void ShowUpgradeRangePreview(UpgradeOption option, Color gainColor, Color lossColor)
        {
            var tower = upgradingSlot >= 0 ? GetTowerAtSlot(upgradingSlot) : null;
            var definition = GetDefinition(tower);
            if (tower == null || definition == null)
            {
                objectPool?.HideTowerRange();
                return;
            }

            var currentRange = GetTowerRange(tower);
            if (!UpgradeOptionAffectsRange(option))
            {
                objectPool?.ShowTowerRangeSemicircle(
                    GetBaseBoundaryY(),
                    currentRange,
                    WaveSystem.DefaultLaneHalfWidth,
                    GetLaneLength());
                objectPool?.HideTowerRangeUpgradePreview();
                return;
            }

            var preview = new UpgradeState
            {
                DGain = tower.Upgrade.DGain,
                SGain = tower.Upgrade.SGain,
                MGain = tower.Upgrade.MGain,
                RGain = tower.Upgrade.RGain,
                DCut = tower.Upgrade.DCut,
                SCut = tower.Upgrade.SCut,
                MCut = tower.Upgrade.MCut,
                RCut = tower.Upgrade.RCut,
                DPicks = tower.Upgrade.DPicks,
                SPicks = tower.Upgrade.SPicks,
                MPicks = tower.Upgrade.MPicks,
                RPicks = tower.Upgrade.RPicks,
                Branch1 = tower.Upgrade.Branch1,
                Branch2 = tower.Upgrade.Branch2
            };
            preview.AddGain(option.GainAxis, option.GainAmount);
            if (option.HasLoss)
            {
                preview.AddCut(option.LossAxis);
            }

            objectPool?.ShowTowerRangeUpgradePreview(
                GetBaseBoundaryY(),
                currentRange,
                GetTowerRange(tower, preview),
                WaveSystem.DefaultLaneHalfWidth,
                GetLaneLength(),
                option.LossAxis == AxisKind.R ? lossColor : gainColor);
        }

        internal void HideUpgradeRangePreview()
        {
            objectPool?.HideTowerRange();
        }


        private void ShowRangeForTower(TowerInstance tower)
        {
            if (!showTowerRangePreview)
            {
                objectPool?.HideTowerRange();
                return;
            }
            var definition = GetDefinition(tower);
            if (definition == null)
            {
                return;
            }

            objectPool?.ShowTowerRangeSemicircle(
                GetBaseBoundaryY(),
                GetTowerRange(tower),
                WaveSystem.DefaultLaneHalfWidth,
                GetLaneLength());
        }

        private float GetTowerRange(TowerInstance tower)
        {
            return GetTowerRange(tower, tower != null ? tower.Upgrade : null);
        }

        private float GetTowerRange(TowerInstance tower, UpgradeState upgrade)
        {
            var towerDefinition = GetDefinition(tower);
            return towerDefinition == null || upgrade == null
                ? 0f
                : UpgradeTuning.TowerRange(towerDefinition.Range, upgrade)
                  * (rules != null ? rules.TowerRangeMultiplier : 1f);
        }


        private TowerInstance FindTower(int towerId)
        {
            for (var i = 0; i < towers.Count; i++) if (towers[i].Id == towerId) return towers[i];
            return null;
        }

        private TowerInstance FindTowerByView(GameObject view)
        {
            if (view == null) return null;
            for (var i = 0; i < towers.Count; i++) if (towers[i].View == view) return towers[i];
            return null;
        }

        private void ReleaseTowerView(TowerInstance tower)
        {
            if (tower == null || tower.View == null) return;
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

        private Sprite GetTowerSprite(TowerFaction faction)
        {
            switch (faction)
            {
                case TowerFaction.Alley: return alleyTowerSprite;
                case TowerFaction.Sniper: return GetTowerIdleSprite(TowerFaction.Sniper) ?? sniperTowerSprite;
                case TowerFaction.Witch: return GetTowerIdleSprite(TowerFaction.Witch) ?? witchTowerSprite;
                default: return null;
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


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
            TowerSpawned = null;
            TowerRemoved = null;
            TowerUpgraded = null;
        }
    }
}