using System.Collections.Generic;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ChaosDice
{
    public enum PooledViewKind
    {
        Tower,
        Enemy
    }

    public sealed class RangeDismissSurface : MonoBehaviour, IPointerClickHandler
    {
        private Action handleClick;

        public void Configure(Action clickHandler)
        {
            handleClick = clickHandler;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            handleClick?.Invoke();
        }
    }

    internal enum CurrencyVfxKind
    {
        None,
        GoldIcon,
        GoldText,
        BellIcon
    }

    internal sealed class CombatVfxItem
    {
        public GameObject View;
        public RectTransform RectTransform;
        public Graphic Graphic;
        public TextMeshProUGUI Text;
        public Vector2 Start;
        public Vector2 End;
        public Vector2 Control;
        public Vector2 StartSize;
        public Vector2 EndSize;
        public Color StartColor;
        public float Duration;
        public float Elapsed;
        public float Delay;
        public bool Move;
        public bool Resize;
        public bool TextItem;
        public bool Arc;
        public bool Fade;
        public CurrencyVfxKind CurrencyKind;
    }

    internal sealed class EnemyHealthBarWidget
    {
        public GameObject View;
        public RectTransform RectTransform;
        public Image Background;
        public Image Fill;
    }

    public sealed class PooledView : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public PooledViewKind Kind;
        public Transform VisualRoot;
        public SpriteRenderer SpriteRenderer;
        public Animator Animator;
        public TowerAttackNotifyRelay AttackNotifyRelay;
        public TextMeshPro Label;
        public Image UiImage;
        public Image UiBaseImage;
        public Image UiVisualImage;
        public RectTransform UiVisualRectTransform;
        public TowerFaction TowerFaction;
        public Sprite TowerIdleSprite;
        public RuntimeAnimatorController TowerAnimatorController;
        public TextMeshProUGUI UiLabel;
        public RectTransform RectTransform;

        private Func<PooledView, Vector2, bool> handleDrop;
        private Action<PooledView> handleClick;
        private Action<PooledView> handleBeginDrag;
        private Action<PooledView, Vector2> handleDrag;
        private Action<PooledView> handleEndDrag;
        private Vector2 dragOrigin;
        private Vector2 dragOffset;
        private bool isDragging;
        private bool dragPickedUp;
        private bool suppressNextClick;

        public bool UsesUi => UiImage != null;

        private void LateUpdate()
        {
            if (Kind != PooledViewKind.Tower || UiVisualImage == null || SpriteRenderer == null)
            {
                return;
            }

            UiVisualImage.sprite = SpriteRenderer.sprite;
            UiVisualImage.color = SpriteRenderer.color;
            UiVisualImage.enabled = SpriteRenderer.sprite != null;
        }

        public void ConfigureDrag(Func<PooledView, Vector2, bool> dropHandler)
        {
            handleDrop = dropHandler;
        }

        public void ConfigureDrag(Func<PooledView, Vector2, bool> dropHandler, Action<PooledView> beginDragHandler, Action<PooledView, Vector2> dragHandler, Action<PooledView> endDragHandler)
        {
            handleDrop = dropHandler;
            handleBeginDrag = beginDragHandler;
            handleDrag = dragHandler;
            handleEndDrag = endDragHandler;
        }

        public void ConfigureClick(Action<PooledView> clickHandler)
        {
            handleClick = clickHandler;
        }

        public void ClearDrag()
        {
            handleDrop = null;
            handleClick = null;
            handleBeginDrag = null;
            handleDrag = null;
            handleEndDrag = null;
            isDragging = false;
            suppressNextClick = false;
            dragOrigin = Vector2.zero;
            dragOffset = Vector2.zero;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!CanDrag(eventData, out var localPoint))
            {
                return;
            }

            isDragging = true;
            dragPickedUp = false;
            dragOrigin = RectTransform.anchoredPosition;
            dragOffset = RectTransform.anchoredPosition - localPoint;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isDragging || RectTransform == null || RectTransform.parent == null)
            {
                return;
            }

            if (!dragPickedUp)
            {
                if ((eventData.position - eventData.pressPosition).sqrMagnitude < UpgradeTuning.DragPickupThreshold * UpgradeTuning.DragPickupThreshold)
                {
                    return;
                }

                dragPickedUp = true;
                suppressNextClick = true;
                transform.SetAsLastSibling();
                handleBeginDrag?.Invoke(this);
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)RectTransform.parent, eventData.position, eventData.pressEventCamera, out var localPoint))
            {
                RectTransform.anchoredPosition = localPoint + dragOffset;
                handleDrag?.Invoke(this, RectTransform.anchoredPosition);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!isDragging)
            {
                return;
            }

            isDragging = false;
            if (!dragPickedUp)
            {
                return;
            }

            dragPickedUp = false;
            var accepted = handleDrop != null && handleDrop(this, RectTransform != null ? RectTransform.anchoredPosition : dragOrigin);
            if (!accepted && RectTransform != null)
            {
                RectTransform.anchoredPosition = dragOrigin;
            }

            handleEndDrag?.Invoke(this);
        }
        public void OnPointerClick(PointerEventData eventData)
        {
            if (suppressNextClick)
            {
                suppressNextClick = false;
                return;
            }

            if (Kind == PooledViewKind.Tower && handleClick != null)
            {
                handleClick(this);
            }
        }

        private bool CanDrag(PointerEventData eventData, out Vector2 localPoint)
        {
            localPoint = Vector2.zero;
            return Kind == PooledViewKind.Tower
                && UsesUi
                && UiImage != null
                && UiImage.raycastTarget
                && RectTransform != null
                && RectTransform.parent is RectTransform parent
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position, eventData.pressEventCamera, out localPoint);
        }
    }

    public sealed class ObjectPoolManager : MonoBehaviour
    {
        private const string InactiveRootName = "InactivePooledViews";
        private const float DamageNumberSpawnRadius = 64f;
        private static readonly Vector2 DamageNumberBaseOffset = new Vector2(0f, 46f);
        internal const float CURRENCY_COALESCE_WINDOW = 0.16f;
        internal const int CURRENCY_DROP_MAX_ACTIVE = 12;
        internal const float CURRENCY_FLIGHT_DURATION = 1f;
        internal const float CURRENCY_ARC_HEIGHT = 150f;
        internal const float CURRENCY_MIN_FLIGHT = 120f;
        private const float CurrencyBellArcHeight = 190f;
        private const float CurrencyBellDurationMultiplier = 1.15f;

        [SerializeField] private int initialTowerCapacity = 32;
        [SerializeField] private int initialEnemyCapacity = 48;
        [SerializeField] private Material towerLevelFontMaterial;
        [SerializeField] private Sprite enemyHpBarEmptySprite;
        [SerializeField] private Sprite enemyHpBarFullSprite;
        [SerializeField] private Sprite[] alleyAttackFrames;
        [SerializeField] private Sprite[] sniperAttackFrames;
        [SerializeField] private Sprite[] witchAttackFrames;
        [SerializeField] private RuntimeAnimatorController alleyAnimatorController;
        [SerializeField] private RuntimeAnimatorController sniperAnimatorController;
        [SerializeField] private RuntimeAnimatorController witchAnimatorController;

        private readonly Queue<GameObject> towerPool = new Queue<GameObject>();
        private readonly Queue<GameObject> enemyPool = new Queue<GameObject>();
        private readonly Queue<EnemyHealthBarWidget> enemyHealthBarPool = new Queue<EnemyHealthBarWidget>();
        private readonly Dictionary<GameObject, EnemyHealthBarWidget> activeEnemyHealthBars = new Dictionary<GameObject, EnemyHealthBarWidget>();
        private readonly Queue<GameObject> combatImagePool = new Queue<GameObject>();
        private readonly Queue<GameObject> combatTextPool = new Queue<GameObject>();
        private readonly List<CombatVfxItem> activeCombatVfx = new List<CombatVfxItem>();
        private GameObject alleyTowerPrefab;
        private GameObject sniperTowerPrefab;
        private GameObject witchTowerPrefab;
        private Sprite currencyGoldIcon;
        private Sprite currencyBellIcon;
        private Vector2 currencyGoldHudAnchor;
        private Vector2 currencyBellHudAnchor;
        private bool currencyHudAnchorsSet;
        private int pendingGold;
        private Vector2 pendingGoldWorldPosition;
        private float goldFlushAt = -1f;
        private Func<float> unscaledTimeProvider = () => Time.unscaledTime;
        private readonly List<GameObject> ruleMarkerViews = new List<GameObject>();
        private Transform inactiveRoot;
        private RectTransform activeUiRoot;
        private RectTransform currencyVfxRoot;
        private RectTransform enemyOverlayRoot;
        private RectTransform dismissSurface;
        private Image dismissSurfaceImage;
        private RectTransform rangeIndicator;
        private RectTransform rangeIndicatorDisc;
        private bool rangeTransitionActive;
        private float rangeTransitionElapsed;
        private float rangeTransitionDuration;
        private float rangeTransitionBoundaryY;
        private float rangeTransitionFrom;
        private float rangeTransitionTo;
        private float rangeTransitionLaneHalfWidth;
        private float rangeTransitionLaneLength;
        private Image rangeIndicatorImage;
        private Action dismissHandler;
        private const string RangeDismissSurfaceName = "TowerRangeDismissSurface";
        private const int EnemyHealthBarCapacity = 24;
        private const float EnemyHealthBarHeight = 10f;
        private const float EnemyHealthBarHeadOffset = 12f;
        private static readonly int AttackTriggerHash = Animator.StringToHash("Attack");
        private const string AlleyTowerPrefabResourcePath = "Towers/FactionPrefabs/AlleyTower";
        private const string SniperTowerPrefabResourcePath = "Towers/FactionPrefabs/SniperTower";
        private const string WitchTowerPrefabResourcePath = "Towers/FactionPrefabs/WitchTower";
        private static readonly Color TowerLevelLabelColor = new Color(1f, 0.92f, 0.08f, 1f);
#if UNITY_EDITOR
        private const string TowerLevelFontMaterialPath = "Assets/Fonts/BMJUA_ttf Atlas Material_Outline.mat";
        private const string EnemyHpBarEmptySpritePath = "Assets/Art/UIAssets/InGameHUD/HpBar/monster_hp_bar_empty.png";
        private const string EnemyHpBarFullSpritePath = "Assets/Art/UIAssets/InGameHUD/HpBar/monster_hp_bar_full.png";
        private const string AlleyAttackFramesFolder = "Assets/Resources/Towers/Alley_Anim2";
        private const string AlleyAnimatorControllerPath = "Assets/Resources/Towers/Alley_Anim2/AlleyTower.controller";
        private const string SniperAttackFramesFolder = "Assets/Resources/Towers/Sniper_Anim2";
        private const string SniperAnimatorControllerPath = "Assets/Resources/Towers/Sniper_Anim2/SniperTower.controller";
        private const string WitchAttackFramesFolder = "Assets/Resources/Towers/Witch_Anim2";
        private const string WitchAnimatorControllerPath = "Assets/Resources/Towers/Witch_Anim2/WitchTower.controller";

        private void Reset()
        {
            AutoAssignAssets();
        }

        private void OnValidate()
        {
            AutoAssignAssets();
        }

        private void AutoAssignAssets()
        {
            var changed = false;
            if (towerLevelFontMaterial == null)
            {
                towerLevelFontMaterial = AssetDatabase.LoadAssetAtPath<Material>(TowerLevelFontMaterialPath);
                changed |= towerLevelFontMaterial != null;
            }

            if (enemyHpBarEmptySprite == null)
            {
                enemyHpBarEmptySprite = AssetDatabase.LoadAssetAtPath<Sprite>(EnemyHpBarEmptySpritePath);
                changed |= enemyHpBarEmptySprite != null;
            }

            if (enemyHpBarFullSprite == null)
            {
                enemyHpBarFullSprite = AssetDatabase.LoadAssetAtPath<Sprite>(EnemyHpBarFullSpritePath);
                changed |= enemyHpBarFullSprite != null;
            }

            if (alleyAttackFrames == null || alleyAttackFrames.Length == 0)
            {
                alleyAttackFrames = LoadTowerFrames(AlleyAttackFramesFolder);
                changed |= alleyAttackFrames.Length > 0;
            }

            if (sniperAttackFrames == null || sniperAttackFrames.Length == 0)
            {
                sniperAttackFrames = LoadTowerFrames(SniperAttackFramesFolder);
                changed |= sniperAttackFrames.Length > 0;
            }

            if (witchAttackFrames == null || witchAttackFrames.Length == 0)
            {
                witchAttackFrames = LoadTowerFrames(WitchAttackFramesFolder);
                changed |= witchAttackFrames.Length > 0;
            }

            if (alleyAnimatorController == null)
            {
                alleyAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AlleyAnimatorControllerPath);
                changed |= alleyAnimatorController != null;
            }

            if (sniperAnimatorController == null)
            {
                sniperAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(SniperAnimatorControllerPath);
                changed |= sniperAnimatorController != null;
            }

            if (witchAnimatorController == null)
            {
                witchAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(WitchAnimatorControllerPath);
                changed |= witchAnimatorController != null;
            }

            if (changed)
            {
                EditorUtility.SetDirty(this);
            }
        }

        private static Sprite[] LoadTowerFrames(string folder)
        {
            var guids = AssetDatabase.FindAssets("t:Sprite", new[] { folder });
            var frames = new List<Sprite>(guids.Length);
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                {
                    frames.Add(sprite);
                }
            }

            frames.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return SelectSingleTowerFramePerIndex(frames.ToArray());
        }
#endif

        private void Awake()
        {
#if UNITY_EDITOR
            AutoAssignAssets();
#endif
            if (!Application.isPlaying)
            {
                return;
            }

            EnsureRoots();
            Prewarm(PooledViewKind.Tower, initialTowerCapacity);
            Prewarm(PooledViewKind.Enemy, initialEnemyCapacity);
        }

        private void Update()
        {
            UpdateCombatVfx(Time.deltaTime);
            UpdateTowerRangeTransition(Time.unscaledDeltaTime);
        }

        public void SetUiRoot(RectTransform uiRoot)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (activeUiRoot == uiRoot)
            {
                EnsureEnemyHealthBarPool();
                return;
            }

            ClearEnemyHealthBars(true);
            activeUiRoot = uiRoot;
            currencyHudAnchorsSet = false;
            dismissSurface = null;
            dismissSurfaceImage = null;
            rangeIndicator = null;
            rangeIndicatorDisc = null;
            rangeTransitionActive = false;
            rangeIndicatorImage = null;
            ClearCombatVfx();
            ClearRuleMarkers();
            ClearInactivePool(towerPool);
            ClearInactivePool(enemyPool);
            ClearPlainPool(combatImagePool);
            ClearPlainPool(combatTextPool);
            Prewarm(PooledViewKind.Tower, initialTowerCapacity);
            Prewarm(PooledViewKind.Enemy, initialEnemyCapacity);
            EnsureEnemyHealthBarPool();
        }

        public GameObject GetTowerView(Transform parent, string viewName, TowerFaction faction)
        {
            EnsureRoots();
            var prefab = GetTowerPrefab(faction);
            if (prefab == null)
            {
                return GetView(PooledViewKind.Tower, parent, viewName);
            }

            var view = Instantiate(prefab);
            view.name = viewName;
            view.transform.SetParent(activeUiRoot != null ? activeUiRoot : parent, false);
            view.transform.localPosition = Vector3.zero;
            view.transform.localRotation = Quaternion.identity;
            view.transform.localScale = Vector3.one;

            var prefabView = view.GetComponent<FactionTowerPrefabView>();
            var pooled = prefabView != null ? prefabView.BindRuntime() : view.GetComponent<PooledView>();
            if (pooled != null)
            {
                pooled.Kind = PooledViewKind.Tower;
                pooled.TowerFaction = faction;
                pooled.RectTransform = pooled.RectTransform != null ? pooled.RectTransform : view.GetComponent<RectTransform>();
                pooled.AttackNotifyRelay?.ClearPendingHits();
            }

            view.SetActive(true);
            return view;
        }

        public GameObject GetEnemyView(Transform parent, string viewName)
        {
            return GetView(PooledViewKind.Enemy, parent, viewName);
        }

        public bool IsTowerAttackPending(GameObject towerView)
        {
            var pooled = towerView != null ? towerView.GetComponent<PooledView>() : null;
            return pooled != null
                && pooled.AttackNotifyRelay != null
                && pooled.AttackNotifyRelay.HasPendingHit;
        }

        public void ReleaseView(GameObject view)
        {
            if (view == null)
            {
                return;
            }

            HideEnemyHealthBar(view);
            var pooled = view.GetComponent<PooledView>();
            if (pooled == null)
            {
                ChaosVisuals.DestroyView(view);
                return;
            }

            if (pooled.Kind == PooledViewKind.Tower && pooled.UiBaseImage != null && pooled.TowerIdleSprite != null)
            {
                pooled.AttackNotifyRelay?.ClearPendingHits();
                ChaosVisuals.DestroyView(view);
                return;
            }

            ResetPooledView(view, pooled);
            view.SetActive(false);
            view.transform.SetParent(inactiveRoot, false);

            if (pooled.Kind == PooledViewKind.Tower)
            {
                towerPool.Enqueue(view);
            }
            else
            {
                enemyPool.Enqueue(view);
            }
        }

        public void ApplyView(GameObject view, Sprite sprite, Color color, string label, Vector2 worldPosition, float visualHeight, float labelFontSize, int sortingOrder)
        {
            if (view == null)
            {
                return;
            }

            var pooled = view.GetComponent<PooledView>();
            if (pooled != null && pooled.UsesUi)
            {
                var rect = pooled.RectTransform != null ? pooled.RectTransform : view.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchoredPosition = WorldToUiPosition(worldPosition);
                    var pixelHeight = Mathf.Max(48f, visualHeight * PixelsPerWorldUnit);
                    rect.sizeDelta = new Vector2(pixelHeight, pixelHeight);

                    if (pooled.Kind == PooledViewKind.Tower)
                    {
                        EnsureTowerUiVisual(pooled);
                    }

                    if (pooled.Kind == PooledViewKind.Tower && pooled.SpriteRenderer != null)
                    {
                        pooled.SpriteRenderer.sprite = sprite;
                        pooled.SpriteRenderer.color = color;
                        pooled.SpriteRenderer.sortingOrder = sortingOrder;
                        pooled.SpriteRenderer.enabled = pooled.UiVisualImage == null;
                        if (pooled.UiVisualRectTransform != null)
                        {
                            pooled.UiVisualRectTransform.anchorMin = Vector2.zero;
                            pooled.UiVisualRectTransform.anchorMax = Vector2.one;
                            pooled.UiVisualRectTransform.offsetMin = Vector2.zero;
                            pooled.UiVisualRectTransform.offsetMax = Vector2.zero;
                        }

                        if (pooled.UiVisualImage != null)
                        {
                            pooled.UiVisualImage.sprite = sprite;
                            pooled.UiVisualImage.color = color;
                            pooled.UiVisualImage.enabled = sprite != null;
                            pooled.UiVisualImage.preserveAspect = true;
                            pooled.UiVisualImage.raycastTarget = false;
                        }
                        else
                        {
                            FitViewHeight(pooled.VisualRoot != null ? pooled.VisualRoot : pooled.SpriteRenderer.transform, pooled.SpriteRenderer, pixelHeight);
                        }
                    }
                }

                if (pooled.UiImage != null)
                {
                    if (pooled.Kind == PooledViewKind.Tower)
                    {
                        pooled.UiImage.sprite = ChaosVisuals.SquareSprite;
                        pooled.UiImage.color = Color.clear;
                        pooled.UiImage.enabled = true;
                        pooled.UiImage.preserveAspect = false;
                        pooled.UiImage.raycastTarget = true;
                    }
                    else
                    {
                        pooled.UiImage.sprite = sprite;
                        pooled.UiImage.color = color;
                        pooled.UiImage.enabled = sprite != null;
                        pooled.UiImage.preserveAspect = true;
                        pooled.UiImage.raycastTarget = false;
                    }
                }

                if (pooled.UiLabel != null)
                {
                    var showLabel = pooled.Kind == PooledViewKind.Tower && !string.IsNullOrEmpty(label);
                    pooled.UiLabel.gameObject.SetActive(showLabel);
                    pooled.UiLabel.text = label;
                    pooled.UiLabel.fontSize = labelFontSize * 10f;
                    if (pooled.Kind == PooledViewKind.Tower)
                    {
                        ApplyTowerLevelLabelStyle(pooled.UiLabel);
                    }
                    else
                    {
                        pooled.UiLabel.color = Color.black;
                    }

                    pooled.UiLabel.raycastTarget = false;
                }

                return;
            }

            view.transform.position = worldPosition;
            if (pooled != null && pooled.SpriteRenderer != null)
            {
                pooled.SpriteRenderer.sprite = sprite;
                pooled.SpriteRenderer.color = color;
                pooled.SpriteRenderer.sortingOrder = sortingOrder;
                FitViewHeight(view.transform, pooled.SpriteRenderer, visualHeight);
            }

            var textLabel = pooled != null && pooled.Label != null ? pooled.Label : view.GetComponentInChildren<TextMeshPro>();
            if (textLabel != null)
            {
                var showLabel = pooled != null && pooled.Kind == PooledViewKind.Tower && !string.IsNullOrEmpty(label);
                textLabel.gameObject.SetActive(showLabel);
                textLabel.text = label;
                textLabel.fontSize = labelFontSize;
                if (pooled != null && pooled.Kind == PooledViewKind.Tower)
                {
                    ApplyTowerLevelLabelStyle(textLabel);
                }
                else
                {
                    textLabel.color = Color.black;
                }

                var labelRenderer = textLabel.GetComponent<MeshRenderer>();
                if (labelRenderer != null)
                {
                    labelRenderer.sortingOrder = sortingOrder + 1;
                }
            }
        }

        public void ApplyEnemyHealthBar(GameObject enemyView, Vector2 worldPosition, float visualHeight, float width, float fillAmount)
        {
            if (enemyView == null || activeUiRoot == null || enemyHpBarEmptySprite == null || enemyHpBarFullSprite == null)
            {
                HideEnemyHealthBar(enemyView);
                return;
            }

            EnsureEnemyHealthBarPool();
            if (!activeEnemyHealthBars.TryGetValue(enemyView, out var widget))
            {
                if (enemyHealthBarPool.Count == 0)
                {
                    return;
                }

                widget = enemyHealthBarPool.Dequeue();
                activeEnemyHealthBars.Add(enemyView, widget);
            }

            var enemyPixelHeight = Mathf.Max(48f, visualHeight * PixelsPerWorldUnit);
            widget.RectTransform.anchoredPosition = WorldToUiPosition(worldPosition)
                + new Vector2(0f, enemyPixelHeight * 0.5f + EnemyHealthBarHeadOffset + EnemyHealthBarHeight * 0.5f);
            widget.RectTransform.sizeDelta = new Vector2(Mathf.Max(48f, width), EnemyHealthBarHeight);
            widget.Background.sprite = enemyHpBarEmptySprite;
            widget.Fill.sprite = enemyHpBarFullSprite;
            widget.Fill.fillAmount = Mathf.Clamp01(fillAmount);
            widget.View.SetActive(true);
            widget.View.transform.SetAsLastSibling();
            enemyOverlayRoot.SetAsLastSibling();
        }

        public void HideEnemyHealthBar(GameObject enemyView)
        {
            if (enemyView == null || !activeEnemyHealthBars.TryGetValue(enemyView, out var widget))
            {
                return;
            }

            activeEnemyHealthBars.Remove(enemyView);
            widget.View.SetActive(false);
            enemyHealthBarPool.Enqueue(widget);
        }

        public void ShowTowerRangeSemicircle(float boundaryY, float range, float laneHalfWidth, float laneLength)
        {
            rangeTransitionActive = false;
            ApplyTowerRangeSemicircle(boundaryY, range, laneHalfWidth, laneLength);
        }

        public void PlayTowerRangeTransition(
            float boundaryY,
            float fromRange,
            float toRange,
            float laneHalfWidth,
            float laneLength,
            float duration = 0.35f)
        {
            if (activeUiRoot == null
                || fromRange <= 0f
                || toRange <= 0f
                || laneHalfWidth <= 0f
                || laneLength <= 0f)
            {
                return;
            }

            rangeTransitionBoundaryY = boundaryY;
            rangeTransitionFrom = fromRange;
            rangeTransitionTo = toRange;
            rangeTransitionLaneHalfWidth = laneHalfWidth;
            rangeTransitionLaneLength = laneLength;
            rangeTransitionElapsed = 0f;
            rangeTransitionDuration = Mathf.Max(0.01f, duration);
            rangeTransitionActive = true;
            ApplyTowerRangeSemicircle(boundaryY, fromRange, laneHalfWidth, laneLength);
        }


        public void HideTowerRange()
        {
            rangeTransitionActive = false;
            if (rangeIndicator != null)
            {
                rangeIndicator.gameObject.SetActive(false);
            }
        }

        private void UpdateTowerRangeTransition(float unscaledDeltaTime)
        {
            if (!rangeTransitionActive)
            {
                return;
            }

            rangeTransitionElapsed += Mathf.Max(0f, unscaledDeltaTime);
            var progress = Mathf.Clamp01(rangeTransitionElapsed / rangeTransitionDuration);
            ApplyTowerRangeSemicircle(
                rangeTransitionBoundaryY,
                Mathf.Lerp(rangeTransitionFrom, rangeTransitionTo, progress),
                rangeTransitionLaneHalfWidth,
                rangeTransitionLaneLength);
            if (progress >= 1f)
            {
                rangeTransitionActive = false;
                if (rangeIndicator != null)
                {
                    rangeIndicator.gameObject.SetActive(false);
                }
            }
        }

        private void ApplyTowerRangeSemicircle(float boundaryY, float range, float laneHalfWidth, float laneLength)
        {
            if (activeUiRoot == null || range <= 0f || laneHalfWidth <= 0f || laneLength <= 0f)
            {
                return;
            }

            EnsureRangeIndicator();
            var maskPosition = WorldToUiPosition(new Vector2(0f, boundaryY + laneLength * 0.5f));
            var diameter = range * 2f * PixelsPerWorldUnit;
            rangeIndicator.gameObject.SetActive(true);
            rangeIndicator.anchoredPosition = maskPosition;
            rangeIndicator.sizeDelta = new Vector2(
                Mathf.Max(activeUiRoot.rect.width, diameter),
                laneLength * PixelsPerWorldUnit);

            var discCenter = WorldToUiPosition(new Vector2(0f, boundaryY));
            rangeIndicatorDisc.anchoredPosition = discCenter - maskPosition;
            rangeIndicatorDisc.sizeDelta = new Vector2(diameter, diameter);

            var desiredIndex = dismissSurface != null
                ? Mathf.Min(2, activeUiRoot.childCount - 1)
                : Mathf.Min(1, activeUiRoot.childCount - 1);
            rangeIndicator.SetSiblingIndex(desiredIndex);
        }



        public void RefreshRuleBoardMarkers(RuleDraftSystem rules, BoardSystem board, WaveSystem wave)
        {
            if (activeUiRoot == null || rules == null || !rules.HasAnyActiveBoardMarker)
            {
                ClearRuleMarkers();
                return;
            }

            var used = 0;
            if (rules.HasActiveBoardMarker(RuleVisualMarker.AreaRing) && board != null)
            {
                var towers = board.Towers;
                for (var i = 0; i < towers.Count; i++)
                {
                    var tower = towers[i];
                    var definition = board.GetDefinition(tower);
                    var baseRadius = definition != null && definition.SplashRadius > 0f ? definition.SplashRadius : 0.72f;
                    var radius = Mathf.Max(0.58f, baseRadius * Mathf.Max(1f, rules.TowerAreaMultiplier));
                    var marker = GetRuleMarkerView(used++, "RuleAreaRing");
                    ApplyRuleImageMarker(marker, WorldToUiPosition(board.GetTowerWorldPosition(tower)), radius * 2f * PixelsPerWorldUnit, new Color(0.45f, 0.92f, 1f, 0.18f), ChaosVisuals.CircleSprite);
                }
            }

            if (wave != null && wave.Enemies != null)
            {
                var enemies = wave.Enemies;
                if (rules.HasActiveBoardMarker(RuleVisualMarker.DotAura))
                {
                    for (var i = 0; i < enemies.Count; i++)
                    {
                        var marker = GetRuleMarkerView(used++, "RuleDotAura");
                        ApplyRuleImageMarker(marker, WorldToUiPosition(enemies[i].Position) + new Vector2(0f, -18f), 78f, new Color(1f, 0.44f, 0.16f, 0.30f), ChaosVisuals.CircleSprite);
                    }
                }

                if (rules.HasActiveBoardMarker(RuleVisualMarker.Curse))
                {
                    for (var i = 0; i < enemies.Count; i++)
                    {
                        var marker = GetRuleMarkerView(used++, "RuleCurseMarker");
                        ApplyRuleTextMarker(marker, WorldToUiPosition(enemies[i].Position) + new Vector2(0f, 54f), "X", new Color(0.84f, 0.36f, 1f, 0.92f));
                    }
                }
            }

            for (var i = used; i < ruleMarkerViews.Count; i++)
            {
                if (ruleMarkerViews[i] != null)
                {
                    ruleMarkerViews[i].SetActive(false);
                }
            }
        }

        public void ConfigureRangeDismissArea(Vector2 anchoredPosition, Vector2 sizeDelta, Action clickHandler)
        {
            if (activeUiRoot == null)
            {
                return;
            }

            dismissHandler = clickHandler;
            EnsureDismissSurface();
            dismissSurface.anchoredPosition = anchoredPosition;
            dismissSurface.sizeDelta = sizeDelta;
            dismissSurface.SetSiblingIndex(Mathf.Min(1, activeUiRoot.childCount - 1));
            var clickSurface = dismissSurface.GetComponent<RangeDismissSurface>();
            if (clickSurface != null)
            {
                clickSurface.Configure(dismissHandler);
            }
        }

        public void SetViewSelected(GameObject view, bool selected)
        {
            if (view == null)
            {
                return;
            }

            var image = view.GetComponent<Image>();
            if (image != null)
            {
                var outline = view.GetComponent<Outline>();
                if (outline == null && selected)
                {
                    outline = view.AddComponent<Outline>();
                }

                if (outline != null)
                {
                    outline.enabled = selected;
                    outline.effectColor = new Color(1f, 0.78f, 0.18f, 0.95f);
                    outline.effectDistance = new Vector2(5f, -5f);
                    outline.useGraphicAlpha = false;
                }
            }
        }

        public void PlayTowerAttack(TowerFaction faction, Vector2 fromWorld, Vector2 toWorld, float areaRadius, GameObject towerView, Action hitHandler)
        {
            if (faction == TowerFaction.Alley || faction == TowerFaction.Sniper || faction == TowerFaction.Witch)
            {
                var impactHandler = CreateAnimatedTowerImpactHandler(faction, fromWorld, toWorld, areaRadius, hitHandler);
                if (PlayTowerAnimatorAttack(towerView, faction, impactHandler))
                {
                    return;
                }
            }

            if (activeUiRoot != null)
            {
                if (faction == TowerFaction.Sniper)
                {
                    PlayBeam(fromWorld, toWorld);
                }
                else if (faction == TowerFaction.Witch)
                {
                    PlayAreaPulse(toWorld, Mathf.Max(0.35f, areaRadius));
                }
                else
                {
                    PlayProjectile(fromWorld, toWorld);
                }
            }

            hitHandler?.Invoke();
        }

        private Action CreateAnimatedTowerImpactHandler(TowerFaction faction, Vector2 fromWorld, Vector2 toWorld, float areaRadius, Action hitHandler)
        {
            return () =>
            {
                if (activeUiRoot != null && faction == TowerFaction.Sniper)
                {
                    PlayBeam(fromWorld, toWorld);
                }
                else if (activeUiRoot != null && faction == TowerFaction.Witch)
                {
                    PlayAreaPulse(toWorld, Mathf.Max(0.35f, areaRadius));
                }
                else if (activeUiRoot != null)
                {
                    PlayProjectile(fromWorld, toWorld);
                }


                hitHandler?.Invoke();
            };
        }

        public void ConfigureTowerAnimator(GameObject towerView, TowerFaction faction)
        {
            if (towerView == null)
            {
                return;
            }

            var pooled = towerView.GetComponent<PooledView>();
            if (pooled == null || pooled.Animator == null || (pooled.SpriteRenderer == null && pooled.UiVisualImage == null))
            {
                return;
            }

            if (pooled.AttackNotifyRelay == null)
            {
                pooled.AttackNotifyRelay = pooled.Animator.GetComponent<TowerAttackNotifyRelay>()
                    ?? pooled.Animator.gameObject.AddComponent<TowerAttackNotifyRelay>();
            }

            EnsureTowerUiVisual(pooled);

            if (faction != TowerFaction.Alley && faction != TowerFaction.Sniper && faction != TowerFaction.Witch)
            {
                pooled.AttackNotifyRelay.ClearPendingHits();
                pooled.Animator.runtimeAnimatorController = null;
                pooled.Animator.enabled = false;
                return;
            }

            var idleSprite = pooled.TowerIdleSprite != null ? pooled.TowerIdleSprite : GetTowerIdleSprite(faction);
            if (pooled.SpriteRenderer != null)
            {
                pooled.SpriteRenderer.sprite = idleSprite != null ? idleSprite : pooled.SpriteRenderer.sprite;
            }

            if (pooled.UiVisualImage != null)
            {
                pooled.UiVisualImage.sprite = idleSprite != null ? idleSprite : pooled.UiVisualImage.sprite;
                pooled.UiVisualImage.color = Color.white;
                pooled.UiVisualImage.enabled = pooled.UiVisualImage.sprite != null;
            }

            var controller = pooled.TowerAnimatorController != null
                ? pooled.TowerAnimatorController
                : GetTowerAnimatorController(faction);
            pooled.Animator.runtimeAnimatorController = controller;
            pooled.Animator.enabled = controller != null;
            if (pooled.Animator.enabled)
            {
                pooled.AttackNotifyRelay.ClearPendingHits();
                pooled.Animator.Play("Idle", 0, 0f);
            }
        }

        public void ShowDamageNumber(Vector2 worldPosition, float amount, float delay = 0f)
        {
            if (activeUiRoot == null || amount <= 0f)
            {
                return;
            }

            var view = GetCombatTextView("DamageNumber");
            var rect = view.GetComponent<RectTransform>();
            var text = view.GetComponent<TextMeshProUGUI>();
            var outline = view.GetComponent<Outline>() ?? view.AddComponent<Outline>();
            var randomOffset = UnityEngine.Random.insideUnitCircle * DamageNumberSpawnRadius;
            var start = WorldToUiPosition(worldPosition) + DamageNumberBaseOffset + randomOffset;
            var end = start + new Vector2(0f, 72f);
            var color = new Color(1f, 0.95f, 0.72f, 1f);

            text.text = Mathf.RoundToInt(amount).ToString();
            text.fontSize = 34f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
            outline.effectColor = new Color(0.08f, 0.05f, 0.05f, 0.92f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);
            outline.useGraphicAlpha = false;

            rect.anchoredPosition = start;
            rect.sizeDelta = new Vector2(132f, 64f);
            AddCombatVfx(view, rect, text, text, start, end, rect.sizeDelta, rect.sizeDelta, color, 0.82f, true, false, true, delay);
        }

        private GameObject GetView(PooledViewKind kind, Transform parent, string viewName)
        {
            EnsureRoots();
            var pool = kind == PooledViewKind.Tower ? towerPool : enemyPool;
            var view = pool.Count > 0 ? pool.Dequeue() : CreatePooledView(kind);
            view.name = viewName;
            view.transform.SetParent(activeUiRoot != null ? activeUiRoot : parent, false);
            view.transform.localPosition = Vector3.zero;
            view.transform.localRotation = Quaternion.identity;
            view.transform.localScale = Vector3.one;
            view.SetActive(true);
            return view;
        }

        private void Prewarm(PooledViewKind kind, int count)
        {
            if (kind == PooledViewKind.Tower
                && GetTowerPrefab(TowerFaction.Alley) != null
                && GetTowerPrefab(TowerFaction.Sniper) != null
                && GetTowerPrefab(TowerFaction.Witch) != null)
            {
                return;
            }

            count = Mathf.Max(0, count);
            for (var i = 0; i < count; i++)
            {
                var view = CreatePooledView(kind);
                view.SetActive(false);
                if (kind == PooledViewKind.Tower)
                {
                    towerPool.Enqueue(view);
                }
                else
                {
                    enemyPool.Enqueue(view);
                }
            }
        }

        private GameObject CreatePooledView(PooledViewKind kind)
        {
            EnsureRoots();
            var view = activeUiRoot != null
                ? new GameObject(kind == PooledViewKind.Tower ? "PooledTower" : "PooledEnemy", typeof(RectTransform), typeof(Image))
                : new GameObject(kind == PooledViewKind.Tower ? "PooledTower" : "PooledEnemy");
#if UNITY_EDITOR
            view.hideFlags = HideFlags.DontSaveInEditor;
#endif
            view.transform.SetParent(inactiveRoot, false);

            var pooled = view.AddComponent<PooledView>();
            pooled.Kind = kind;
            pooled.RectTransform = view.GetComponent<RectTransform>();
            if (activeUiRoot != null)
            {
                pooled.UiImage = view.GetComponent<Image>();
                pooled.UiImage.raycastTarget = false;
                pooled.UiImage.preserveAspect = true;

                if (kind == PooledViewKind.Tower)
                {
                    var visualObject = new GameObject("SpriteVisual", typeof(RectTransform), typeof(Image));
                    visualObject.transform.SetParent(view.transform, false);
                    pooled.UiVisualRectTransform = visualObject.GetComponent<RectTransform>();
                    pooled.UiVisualRectTransform.anchorMin = Vector2.zero;
                    pooled.UiVisualRectTransform.anchorMax = Vector2.one;
                    pooled.UiVisualRectTransform.offsetMin = Vector2.zero;
                    pooled.UiVisualRectTransform.offsetMax = Vector2.zero;
                    pooled.UiVisualImage = visualObject.GetComponent<Image>();
                    pooled.UiVisualImage.raycastTarget = false;
                    pooled.UiVisualImage.preserveAspect = true;
                    pooled.VisualRoot = visualObject.transform;

                    var animatorObject = new GameObject("SpriteAnimatorSource", typeof(SpriteRenderer), typeof(Animator), typeof(TowerAttackNotifyRelay));
                    animatorObject.transform.SetParent(view.transform, false);
                    animatorObject.transform.localPosition = Vector3.zero;
                    animatorObject.transform.localRotation = Quaternion.identity;
                    animatorObject.transform.localScale = Vector3.one;
                    pooled.SpriteRenderer = animatorObject.GetComponent<SpriteRenderer>();
                    pooled.SpriteRenderer.enabled = false;
                    pooled.Animator = animatorObject.GetComponent<Animator>();
                    pooled.AttackNotifyRelay = animatorObject.GetComponent<TowerAttackNotifyRelay>();
                    pooled.Animator.enabled = false;
                }

                var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelObject.transform.SetParent(view.transform, false);
                var labelRect = labelObject.GetComponent<RectTransform>();
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
                pooled.UiLabel = labelObject.GetComponent<TextMeshProUGUI>();
                pooled.UiLabel.alignment = TextAlignmentOptions.Center;
                if (kind == PooledViewKind.Tower)
                {
                    ApplyTowerLevelLabelStyle(pooled.UiLabel);
                }
                else
                {
                    pooled.UiLabel.color = Color.black;
                }

                pooled.UiLabel.raycastTarget = false;
            }
            else
            {
                pooled.SpriteRenderer = view.AddComponent<SpriteRenderer>();
                if (kind == PooledViewKind.Tower)
                {
                    pooled.VisualRoot = view.transform;
                    pooled.Animator = view.AddComponent<Animator>();
                    pooled.AttackNotifyRelay = view.AddComponent<TowerAttackNotifyRelay>();
                    pooled.Animator.enabled = false;
                }

                var labelObject = new GameObject("Label");
                labelObject.transform.SetParent(view.transform, false);
                labelObject.transform.localPosition = new Vector3(0f, 0f, -0.1f);
                pooled.Label = labelObject.AddComponent<TextMeshPro>();
                pooled.Label.alignment = TextAlignmentOptions.Center;
                if (kind == PooledViewKind.Tower)
                {
                    ApplyTowerLevelLabelStyle(pooled.Label);
                }
                else
                {
                    pooled.Label.color = Color.black;
                }
            }

            ResetPooledView(view, pooled);
            return view;
        }

        private void EnsureEnemyHealthBarPool()
        {
            if (activeUiRoot == null)
            {
                return;
            }

            if (enemyOverlayRoot != null)
            {
                for (var i = activeUiRoot.childCount - 1; i >= 0; i--)
                {
                    var child = activeUiRoot.GetChild(i);
                    if (child.name == "EnemyOverlayCanvas" && child != enemyOverlayRoot)
                    {
                        ChaosVisuals.DestroyView(child.gameObject);
                    }
                }
            }

            if (enemyOverlayRoot == null)
            {
                for (var i = activeUiRoot.childCount - 1; i >= 0; i--)
                {
                    var child = activeUiRoot.GetChild(i);
                    if (child.name != "EnemyOverlayCanvas")
                    {
                        continue;
                    }

                    if (enemyOverlayRoot == null)
                    {
                        enemyOverlayRoot = child as RectTransform;
                    }
                    else
                    {
                        ChaosVisuals.DestroyView(child.gameObject);
                    }
                }

                if (enemyOverlayRoot == null)
                {
                    var overlayObject = new GameObject("EnemyOverlayCanvas", typeof(RectTransform), typeof(Canvas));
                    overlayObject.transform.SetParent(activeUiRoot, false);
                    enemyOverlayRoot = overlayObject.GetComponent<RectTransform>();
                }

                enemyOverlayRoot.anchorMin = Vector2.zero;
                enemyOverlayRoot.anchorMax = Vector2.one;
                enemyOverlayRoot.offsetMin = Vector2.zero;
                enemyOverlayRoot.offsetMax = Vector2.zero;
                var overlayCanvas = enemyOverlayRoot.GetComponent<Canvas>() ?? enemyOverlayRoot.gameObject.AddComponent<Canvas>();
                overlayCanvas.overrideSorting = false;
                enemyOverlayRoot.SetAsLastSibling();
            }

            var totalCount = enemyHealthBarPool.Count + activeEnemyHealthBars.Count;
            if (totalCount == 0 && enemyOverlayRoot.childCount > 0)
            {
                for (var i = enemyOverlayRoot.childCount - 1; i >= 0; i--)
                {
                    var child = enemyOverlayRoot.GetChild(i);
                    if (enemyHealthBarPool.Count < EnemyHealthBarCapacity && TryGetEnemyHealthBarWidget(child.gameObject, out var widget))
                    {
                        widget.View.SetActive(false);
                        enemyHealthBarPool.Enqueue(widget);
                    }
                    else
                    {
                        ChaosVisuals.DestroyView(child.gameObject);
                    }
                }

                totalCount = enemyHealthBarPool.Count;
            }

            while (totalCount < EnemyHealthBarCapacity)
            {
                enemyHealthBarPool.Enqueue(CreateEnemyHealthBarWidget(totalCount));
                totalCount++;
            }
        }

        private static bool TryGetEnemyHealthBarWidget(GameObject view, out EnemyHealthBarWidget widget)
        {
            widget = null;
            if (view == null)
            {
                return false;
            }

            var rect = view.GetComponent<RectTransform>();
            var background = view.GetComponent<Image>();
            var fillTransform = view.transform.Find("Fill");
            var fill = fillTransform != null ? fillTransform.GetComponent<Image>() : null;
            if (rect == null || background == null || fill == null)
            {
                return false;
            }

            background.raycastTarget = false;
            fill.raycastTarget = false;
            widget = new EnemyHealthBarWidget
            {
                View = view,
                RectTransform = rect,
                Background = background,
                Fill = fill
            };
            return true;
        }

        private EnemyHealthBarWidget CreateEnemyHealthBarWidget(int index)
        {
            var view = new GameObject($"EnemyHpBar_{index:00}", typeof(RectTransform), typeof(Image));
            view.transform.SetParent(enemyOverlayRoot, false);
            var rect = view.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            var background = view.GetComponent<Image>();
            background.sprite = enemyHpBarEmptySprite;
            background.type = Image.Type.Simple;
            background.preserveAspect = false;
            background.raycastTarget = false;

            var fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(view.transform, false);
            var fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            var fill = fillObject.GetComponent<Image>();
            fill.sprite = enemyHpBarFullSprite;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillClockwise = true;
            fill.fillAmount = 1f;
            fill.preserveAspect = false;
            fill.raycastTarget = false;

            view.SetActive(false);
            return new EnemyHealthBarWidget
            {
                View = view,
                RectTransform = rect,
                Background = background,
                Fill = fill
            };
        }

        private void ClearEnemyHealthBars(bool destroyRoot)
        {
            activeEnemyHealthBars.Clear();
            enemyHealthBarPool.Clear();
            if (!destroyRoot || enemyOverlayRoot == null)
            {
                return;
            }

            ChaosVisuals.DestroyView(enemyOverlayRoot.gameObject);
            enemyOverlayRoot = null;
        }

        private void EnsureRangeIndicator()
        {
            if (rangeIndicator != null && rangeIndicatorDisc != null)
            {
                return;
            }
            for (var i = 0; i < activeUiRoot.childCount; i++)
            {
                var child = activeUiRoot.GetChild(i);
                if (child.name != "TowerRangeMask")
                {
                    continue;
                }

                var existingDisc = child.Find("TowerRangeDisc") as RectTransform;
                if (existingDisc == null || child.GetComponent<RectMask2D>() == null)
                {
                    continue;
                }

                rangeIndicator = child as RectTransform;
                rangeIndicatorDisc = existingDisc;
                rangeIndicatorImage = existingDisc.GetComponent<Image>();
                if (rangeIndicator != null && rangeIndicatorImage != null)
                {
                    return;
                }
            }

            var maskObject = new GameObject("TowerRangeMask", typeof(RectTransform), typeof(RectMask2D));
            maskObject.transform.SetParent(activeUiRoot, false);
            rangeIndicator = maskObject.GetComponent<RectTransform>();
            rangeIndicator.anchorMin = new Vector2(0.5f, 0.5f);
            rangeIndicator.anchorMax = new Vector2(0.5f, 0.5f);
            rangeIndicator.pivot = new Vector2(0.5f, 0.5f);

            var discObject = new GameObject("TowerRangeDisc", typeof(RectTransform), typeof(Image));
            discObject.transform.SetParent(rangeIndicator, false);
            rangeIndicatorDisc = discObject.GetComponent<RectTransform>();
            rangeIndicatorDisc.anchorMin = new Vector2(0.5f, 0.5f);
            rangeIndicatorDisc.anchorMax = new Vector2(0.5f, 0.5f);
            rangeIndicatorDisc.pivot = new Vector2(0.5f, 0.5f);
            rangeIndicatorImage = discObject.GetComponent<Image>();
            rangeIndicatorImage.sprite = ChaosVisuals.CircleSprite;
            rangeIndicatorImage.color = new Color(0.2f, 0.75f, 1f, 0.22f);
            rangeIndicatorImage.raycastTarget = false;
            rangeIndicatorImage.preserveAspect = false;
            maskObject.SetActive(false);
        }

        private void EnsureDismissSurface()
        {
            if (dismissSurface != null)
            {
                return;
            }

            var existing = FindExistingRangeDismissSurface();
            var go = existing != null
                ? existing.gameObject
                : new GameObject(RangeDismissSurfaceName, typeof(RectTransform), typeof(Image), typeof(RangeDismissSurface));
            go.transform.SetParent(activeUiRoot, false);
            dismissSurface = go.GetComponent<RectTransform>();
            dismissSurfaceImage = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            dismissSurfaceImage.sprite = ChaosVisuals.SquareSprite;
            dismissSurfaceImage.color = new Color(0f, 0f, 0f, 0f);
            dismissSurfaceImage.raycastTarget = true;
            var clickSurface = go.GetComponent<RangeDismissSurface>() ?? go.AddComponent<RangeDismissSurface>();
            clickSurface.Configure(dismissHandler);
            RemoveDuplicateRangeDismissSurfaces(go);
        }

        private RectTransform FindExistingRangeDismissSurface()
        {
            if (activeUiRoot == null)
            {
                return null;
            }

            for (var i = 0; i < activeUiRoot.childCount; i++)
            {
                var child = activeUiRoot.GetChild(i);
                if (child.name == RangeDismissSurfaceName)
                {
                    return child.GetComponent<RectTransform>();
                }
            }

            return null;
        }

        private void RemoveDuplicateRangeDismissSurfaces(GameObject keep)
        {
            if (activeUiRoot == null)
            {
                return;
            }

            for (var i = activeUiRoot.childCount - 1; i >= 0; i--)
            {
                var child = activeUiRoot.GetChild(i);
                if (child == null || child.gameObject == keep || child.name != RangeDismissSurfaceName)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }

        private void PlayProjectile(Vector2 fromWorld, Vector2 toWorld)
        {
            var view = GetCombatImageView("AlleyPebbleProjectile");
            var rect = view.GetComponent<RectTransform>();
            var image = view.GetComponent<Image>();
            var start = WorldToUiPosition(fromWorld) + new Vector2(0f, 24f);
            var end = WorldToUiPosition(toWorld) + new Vector2(0f, 18f);
            var color = new Color(0.98f, 0.76f, 0.35f, 1f);

            image.sprite = ChaosVisuals.CircleSprite;
            image.color = color;
            image.raycastTarget = false;
            rect.anchoredPosition = start;
            rect.sizeDelta = new Vector2(22f, 22f);
            rect.localRotation = Quaternion.identity;
            AddCombatVfx(view, rect, image, null, start, end, rect.sizeDelta, new Vector2(14f, 14f), color, 0.18f, true, true, false);
        }

        private void PlayBeam(Vector2 fromWorld, Vector2 toWorld, float delay = 0f)
        {
            var view = GetCombatImageView("SniperLaserBeam");
            var rect = view.GetComponent<RectTransform>();
            var image = view.GetComponent<Image>();
            var start = WorldToUiPosition(fromWorld) + new Vector2(0f, 28f);
            var end = WorldToUiPosition(toWorld) + new Vector2(0f, 18f);
            var delta = end - start;
            var length = Mathf.Max(8f, delta.magnitude);
            var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            var color = new Color(0.42f, 0.94f, 1f, 0.86f);

            image.sprite = ChaosVisuals.SquareSprite;
            image.color = color;
            image.raycastTarget = false;
            rect.anchoredPosition = (start + end) * 0.5f;
            rect.sizeDelta = new Vector2(length, 10f);
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            AddCombatVfx(view, rect, image, null, rect.anchoredPosition, rect.anchoredPosition, rect.sizeDelta, new Vector2(length, 4f), color, 0.14f, false, true, false, delay);
        }

        private void PlayAreaPulse(Vector2 worldPosition, float radius, float delay = 0f)
        {
            var view = GetCombatImageView("WitchMagicField");
            var rect = view.GetComponent<RectTransform>();
            var image = view.GetComponent<Image>();
            var center = WorldToUiPosition(worldPosition);
            var diameter = radius * 2f * PixelsPerWorldUnit;
            var color = new Color(0.92f, 0.22f, 1f, 0.38f);

            image.sprite = ChaosVisuals.CircleSprite;
            image.color = color;
            image.raycastTarget = false;
            rect.anchoredPosition = center;
            rect.sizeDelta = new Vector2(diameter * 0.55f, diameter * 0.55f);
            rect.localRotation = Quaternion.identity;
            AddCombatVfx(view, rect, image, null, center, center, rect.sizeDelta, new Vector2(diameter, diameter), color, 0.46f, false, true, false, delay);
        }

        private void AddCombatVfx(GameObject view, RectTransform rect, Graphic graphic, TextMeshProUGUI text, Vector2 start, Vector2 end, Vector2 startSize, Vector2 endSize, Color startColor, float duration, bool move, bool resize, bool textItem, float delay = 0f, Vector2? control = null, bool arc = false, bool fade = true, CurrencyVfxKind currencyKind = CurrencyVfxKind.None)
        {
            if (currencyKind != CurrencyVfxKind.None)
            {
                ReserveCurrencyVfxSlot();
            }

            view.transform.SetAsLastSibling();
            delay = Mathf.Max(0f, delay);
            if (delay > 0f && graphic != null)
            {
                var hidden = startColor;
                hidden.a = 0f;
                graphic.color = hidden;
            }
            if (delay > 0f)
            {
                view.SetActive(false);
            }

            activeCombatVfx.Add(new CombatVfxItem
            {
                View = view,
                RectTransform = rect,
                Graphic = graphic,
                Text = text,
                Start = start,
                End = end,
                Control = control ?? Vector2.Lerp(start, end, 0.5f),
                StartSize = startSize,
                EndSize = endSize,
                StartColor = startColor,
                Duration = Mathf.Max(0.01f, duration),
                Delay = delay,
                Move = move,
                Resize = resize,
                TextItem = textItem,
                Arc = arc,
                Fade = fade,
                CurrencyKind = currencyKind
            });
        }

        private Sprite[] GetTowerAttackFrames(TowerFaction faction)
        {
            switch (faction)
            {
                case TowerFaction.Alley:
                    return alleyAttackFrames;
                case TowerFaction.Witch:
                    return witchAttackFrames;
                default:
                    return sniperAttackFrames;
            }
        }

        public Sprite GetTowerIdleSprite(TowerFaction faction)
        {
            var prefab = GetTowerPrefab(faction);
            var prefabView = prefab != null ? prefab.GetComponent<FactionTowerPrefabView>() : null;
            if (prefabView != null && prefabView.IdleSprite != null)
            {
                return prefabView.IdleSprite;
            }

            var frames = GetTowerAttackFrames(faction);
            return frames != null && frames.Length > 0 ? frames[0] : null;
        }

        private RuntimeAnimatorController GetTowerAnimatorController(TowerFaction faction)
        {
            var prefab = GetTowerPrefab(faction);
            var prefabView = prefab != null ? prefab.GetComponent<FactionTowerPrefabView>() : null;
            if (prefabView != null && prefabView.AnimatorController != null)
            {
                return prefabView.AnimatorController;
            }

            switch (faction)
            {
                case TowerFaction.Alley:
                    return alleyAnimatorController;
                case TowerFaction.Witch:
                    return witchAnimatorController;
                default:
                    return sniperAnimatorController;
            }
        }

        private GameObject GetTowerPrefab(TowerFaction faction)
        {
            switch (faction)
            {
                case TowerFaction.Alley:
                    if (alleyTowerPrefab == null) alleyTowerPrefab = Resources.Load<GameObject>(AlleyTowerPrefabResourcePath);
                    return alleyTowerPrefab;
                case TowerFaction.Witch:
                    if (witchTowerPrefab == null) witchTowerPrefab = Resources.Load<GameObject>(WitchTowerPrefabResourcePath);
                    return witchTowerPrefab;
                default:
                    if (sniperTowerPrefab == null) sniperTowerPrefab = Resources.Load<GameObject>(SniperTowerPrefabResourcePath);
                    return sniperTowerPrefab;
            }
        }

        private bool PlayTowerAnimatorAttack(GameObject towerView, TowerFaction faction, Action hitHandler)
        {
            if (towerView == null)
            {
                return false;
            }

            var pooled = towerView.GetComponent<PooledView>();
            var animator = pooled != null ? pooled.Animator : towerView.GetComponentInChildren<Animator>();
            var relay = pooled != null ? pooled.AttackNotifyRelay : animator?.GetComponent<TowerAttackNotifyRelay>();
            if (relay == null && animator != null)
            {
                relay = animator.gameObject.AddComponent<TowerAttackNotifyRelay>();
                if (pooled != null)
                {
                    pooled.AttackNotifyRelay = relay;
                }
            }

            if (animator == null || relay == null)
            {
                return false;
            }

            if (animator.runtimeAnimatorController == null)
            {
                animator.runtimeAnimatorController = pooled != null && pooled.TowerAnimatorController != null
                    ? pooled.TowerAnimatorController
                    : GetTowerAnimatorController(faction);
            }

            if (animator.runtimeAnimatorController == null)
            {
                return false;
            }

            relay.QueueHit(hitHandler);
            animator.enabled = true;
            animator.ResetTrigger(AttackTriggerHash);
            animator.SetTrigger(AttackTriggerHash);
            return true;
        }

        private static Sprite[] SelectSingleTowerFramePerIndex(Sprite[] frames)
        {
            if (frames == null || frames.Length == 0)
            {
                return frames;
            }

            var byFrameNumber = new SortedDictionary<int, Sprite>();
            for (var i = 0; i < frames.Length; i++)
            {
                var frame = frames[i];
                var frameNumber = ExtractTowerFrameNumber(frame != null ? frame.name : string.Empty);
                if (frameNumber <= 0)
                {
                    continue;
                }

                if (!byFrameNumber.ContainsKey(frameNumber))
                {
                    byFrameNumber.Add(frameNumber, frame);
                }
            }

            if (byFrameNumber.Count == 0)
            {
                return frames;
            }

            var selected = new Sprite[byFrameNumber.Count];
            var index = 0;
            foreach (var frame in byFrameNumber.Values)
            {
                selected[index++] = frame;
            }

            return selected;
        }

        private static int ExtractTowerFrameNumber(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName))
            {
                return -1;
            }

            var marker = spriteName.LastIndexOf("-f", StringComparison.OrdinalIgnoreCase);
            if (marker < 0 || marker + 3 >= spriteName.Length)
            {
                return -1;
            }

            var tens = spriteName[marker + 2];
            var ones = spriteName[marker + 3];
            if (tens < '0' || tens > '9' || ones < '0' || ones > '9')
            {
                return -1;
            }

            return (tens - '0') * 10 + (ones - '0');
        }

        private void UpdateCombatVfx(float deltaTime)
        {
            FlushPendingGoldIfReady();
            for (var i = activeCombatVfx.Count - 1; i >= 0; i--)
            {
                var item = activeCombatVfx[i];
                if (item.Delay > 0f)
                {
                    item.Delay -= deltaTime;
                    if (item.Delay > 0f)
                    {
                        continue;
                    }

                    item.Elapsed = 0f;
                    if (item.View != null)
                    {
                        item.View.SetActive(true);
                    }

                    if (item.Graphic != null)
                    {
                        item.Graphic.color = item.StartColor;
                    }
                }

                item.Elapsed += deltaTime;
                var t = Mathf.Clamp01(item.Elapsed / item.Duration);
                var eased = 1f - Mathf.Pow(1f - t, 2f);

                if (item.Move && item.RectTransform != null)
                {
                    item.RectTransform.anchoredPosition = item.Arc
                        ? QuadraticBezier(item.Start, item.Control, item.End, eased)
                        : Vector2.Lerp(item.Start, item.End, eased);
                }

                if (item.Resize && item.RectTransform != null)
                {
                    item.RectTransform.sizeDelta = Vector2.Lerp(item.StartSize, item.EndSize, eased);
                }

                if (item.Graphic != null)
                {
                    var color = item.StartColor;
                    color.a *= item.Fade
                        ? 1f - t
                        : 1f - Mathf.InverseLerp(0.85f, 1f, t);
                    item.Graphic.color = color;
                }

                if (t >= 1f)
                {
                    activeCombatVfx.RemoveAt(i);
                    ReleaseCombatVfx(item);
                }
            }
        }

        private GameObject GetRuleMarkerView(int index, string viewName)
        {
            while (ruleMarkerViews.Count <= index)
            {
                var view = new GameObject("RuleBoardMarker", typeof(RectTransform), typeof(Image));
                view.transform.SetParent(activeUiRoot, false);
                var image = view.GetComponent<Image>();
                image.raycastTarget = false;
                image.preserveAspect = false;

                var textView = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                textView.transform.SetParent(view.transform, false);
                var textRect = textView.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;
                var text = textView.GetComponent<TextMeshProUGUI>();
                text.raycastTarget = false;
                text.alignment = TextAlignmentOptions.Center;
                text.enabled = false;
                ruleMarkerViews.Add(view);
            }

            var marker = ruleMarkerViews[index];
            marker.name = viewName;
            marker.transform.SetParent(activeUiRoot, false);
            marker.transform.SetAsLastSibling();
            marker.SetActive(true);
            return marker;
        }

        private static void ApplyRuleImageMarker(GameObject marker, Vector2 position, float size, Color color, Sprite sprite)
        {
            if (marker == null)
            {
                return;
            }

            var rect = marker.GetComponent<RectTransform>();
            var image = marker.GetComponent<Image>();
            var text = marker.GetComponentInChildren<TextMeshProUGUI>(true);
            if (rect != null)
            {
                rect.anchoredPosition = position;
                rect.sizeDelta = new Vector2(size, size);
                rect.localRotation = Quaternion.identity;
            }

            if (image != null)
            {
                image.enabled = true;
                image.sprite = sprite;
                image.color = color;
                image.raycastTarget = false;
                image.preserveAspect = false;
            }

            if (text != null)
            {
                text.enabled = false;
            }
        }

        private static void ApplyRuleTextMarker(GameObject marker, Vector2 position, string value, Color color)
        {
            if (marker == null)
            {
                return;
            }

            var rect = marker.GetComponent<RectTransform>();
            var image = marker.GetComponent<Image>();
            var text = marker.GetComponentInChildren<TextMeshProUGUI>(true);
            if (rect != null)
            {
                rect.anchoredPosition = position;
                rect.sizeDelta = new Vector2(64f, 64f);
                rect.localRotation = Quaternion.identity;
            }

            if (image != null)
            {
                image.enabled = true;
                image.sprite = ChaosVisuals.CircleSprite;
                image.color = new Color(color.r, color.g, color.b, 0.18f);
                image.raycastTarget = false;
                image.preserveAspect = false;
            }

            if (text != null)
            {
                text.enabled = true;
                text.text = value;
                text.fontSize = 42f;
                text.color = color;
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;
            }
        }

        private GameObject GetCombatImageView(string viewName)
        {
            var view = combatImagePool.Count > 0 ? combatImagePool.Dequeue() : new GameObject(viewName, typeof(RectTransform), typeof(Image));
            view.name = viewName;
            view.transform.SetParent(activeUiRoot, false);
            view.transform.localScale = Vector3.one;
            view.SetActive(true);
            return view;
        }

        private GameObject GetCombatTextView(string viewName)
        {
            var view = combatTextPool.Count > 0 ? combatTextPool.Dequeue() : new GameObject(viewName, typeof(RectTransform), typeof(TextMeshProUGUI));
            view.name = viewName;
            view.transform.SetParent(activeUiRoot, false);
            view.transform.localScale = Vector3.one;
            view.SetActive(true);
            return view;
        }

        private void ReleaseCombatVfx(CombatVfxItem item)
        {
            if (item == null || item.View == null)
            {
                return;
            }

            item.View.SetActive(false);
            item.View.transform.SetParent(inactiveRoot, false);
            if (item.TextItem)
            {
                combatTextPool.Enqueue(item.View);
            }
            else
            {
                combatImagePool.Enqueue(item.View);
            }
        }

        private void ClearCombatVfx()
        {
            for (var i = activeCombatVfx.Count - 1; i >= 0; i--)
            {
                ReleaseCombatVfx(activeCombatVfx[i]);
            }

            activeCombatVfx.Clear();
            pendingGold = 0;
            pendingGoldWorldPosition = Vector2.zero;
            goldFlushAt = -1f;
        }

        private void ClearRuleMarkers()
        {
            for (var i = 0; i < ruleMarkerViews.Count; i++)
            {
                if (ruleMarkerViews[i] != null)
                {
                    ruleMarkerViews[i].SetActive(false);
                    ruleMarkerViews[i].transform.SetParent(inactiveRoot, false);
                }
            }
        }

        private void ResetPooledView(GameObject view, PooledView pooled)
        {
            view.transform.localPosition = Vector3.zero;
            view.transform.localRotation = Quaternion.identity;
            view.transform.localScale = Vector3.one;

            if (pooled.VisualRoot != null)
            {
                pooled.VisualRoot.localPosition = Vector3.zero;
                pooled.VisualRoot.localRotation = Quaternion.identity;
                pooled.VisualRoot.localScale = Vector3.one;
            }

            if (pooled.Animator != null)
            {
                pooled.Animator.runtimeAnimatorController = null;
                pooled.Animator.enabled = false;
            }

            pooled.AttackNotifyRelay?.ClearPendingHits();

            if (pooled.SpriteRenderer != null)
            {
                pooled.SpriteRenderer.sprite = null;
                pooled.SpriteRenderer.color = Color.white;
                pooled.SpriteRenderer.sortingOrder = 0;
                pooled.SpriteRenderer.enabled = pooled.UiVisualImage == null;
            }

            if (pooled.UiVisualImage != null)
            {
                pooled.UiVisualImage.sprite = null;
                pooled.UiVisualImage.color = Color.white;
                pooled.UiVisualImage.enabled = false;
                pooled.UiVisualImage.raycastTarget = false;
                pooled.UiVisualImage.preserveAspect = true;
            }

            if (pooled.RectTransform != null)
            {
                pooled.RectTransform.anchoredPosition = Vector2.zero;
                pooled.RectTransform.sizeDelta = Vector2.zero;
            }

            if (pooled.UiImage != null)
            {
                pooled.UiImage.sprite = null;
                pooled.UiImage.color = Color.white;
                pooled.UiImage.enabled = false;
                pooled.UiImage.raycastTarget = false;
            }

            SetViewSelected(view, false);

            pooled.ClearDrag();

            if (pooled.Label != null)
            {
                pooled.Label.gameObject.SetActive(false);
                pooled.Label.text = string.Empty;
                pooled.Label.fontSize = 2f;
                if (pooled.Kind == PooledViewKind.Tower)
                {
                    ApplyTowerLevelLabelStyle(pooled.Label);
                }
                else
                {
                    pooled.Label.color = Color.black;
                }

                var labelRenderer = pooled.Label.GetComponent<MeshRenderer>();
                if (labelRenderer != null)
                {
                    labelRenderer.sortingOrder = 1;
                }
            }

            if (pooled.UiLabel != null)
            {
                pooled.UiLabel.gameObject.SetActive(false);
                pooled.UiLabel.text = string.Empty;
                pooled.UiLabel.fontSize = 20f;
                if (pooled.Kind == PooledViewKind.Tower)
                {
                    ApplyTowerLevelLabelStyle(pooled.UiLabel);
                }
                else
                {
                    pooled.UiLabel.color = Color.black;
                }

                pooled.UiLabel.raycastTarget = false;
            }
        }

        private void ApplyTowerLevelLabelStyle(TMP_Text label)
        {
            if (label == null)
            {
                return;
            }

            label.color = TowerLevelLabelColor;
            if (towerLevelFontMaterial != null)
            {
                label.fontSharedMaterial = towerLevelFontMaterial;
                label.UpdateMeshPadding();
            }
        }

        private void EnsureTowerUiVisual(PooledView pooled)
        {
            if (pooled == null || pooled.Kind != PooledViewKind.Tower || !pooled.UsesUi)
            {
                return;
            }

            if (pooled.UiVisualImage != null && pooled.UiVisualRectTransform != null)
            {
                return;
            }

            var visualObject = new GameObject("SpriteVisual", typeof(RectTransform), typeof(Image));
            visualObject.transform.SetParent(pooled.transform, false);
            visualObject.transform.SetAsFirstSibling();
            pooled.UiVisualRectTransform = visualObject.GetComponent<RectTransform>();
            pooled.UiVisualRectTransform.anchorMin = Vector2.zero;
            pooled.UiVisualRectTransform.anchorMax = Vector2.one;
            pooled.UiVisualRectTransform.offsetMin = Vector2.zero;
            pooled.UiVisualRectTransform.offsetMax = Vector2.zero;

            pooled.UiVisualImage = visualObject.GetComponent<Image>();
            pooled.UiVisualImage.raycastTarget = false;
            pooled.UiVisualImage.preserveAspect = true;
            pooled.UiVisualImage.sprite = pooled.SpriteRenderer != null ? pooled.SpriteRenderer.sprite : null;
            pooled.UiVisualImage.color = pooled.SpriteRenderer != null ? pooled.SpriteRenderer.color : Color.white;
            pooled.UiVisualImage.enabled = pooled.UiVisualImage.sprite != null;
            pooled.VisualRoot = visualObject.transform;

            if (pooled.SpriteRenderer != null)
            {
                pooled.SpriteRenderer.enabled = false;
            }
        }

        private void ClearInactivePool(Queue<GameObject> pool)
        {
            while (pool.Count > 0)
            {
                ChaosVisuals.DestroyView(pool.Dequeue());
            }
        }

        private void ClearPlainPool(Queue<GameObject> pool)
        {
            while (pool.Count > 0)
            {
                ChaosVisuals.DestroyView(pool.Dequeue());
            }
        }

        public static Vector2 WorldToUiPosition(Vector2 worldPosition)
        {
            return worldPosition * PixelsPerWorldUnit;
        }

        public static Vector2 UiToWorldPosition(Vector2 uiPosition)
        {
            return uiPosition / PixelsPerWorldUnit;
        }

        /// <summary>논리 월드 유닛을 캔버스 픽셀로 환산하는 등방 계수. SampleScene 카메라 ortho 5.4 기준이며 x·y 공통이다.</summary>
        public const float PixelsPerWorldUnit = 177.78f;

        private static void FitViewHeight(Transform target, SpriteRenderer renderer, float desiredHeight)
        {
            var spriteHeight = renderer.sprite != null ? renderer.sprite.bounds.size.y : 1f;
            var scale = spriteHeight > 0.001f ? desiredHeight / spriteHeight : desiredHeight;
            target.localScale = Vector3.one * scale;
        }

        private void EnsureRoots()
        {
            if (inactiveRoot != null)
            {
                return;
            }

            inactiveRoot = transform.Find(InactiveRootName);
            if (inactiveRoot == null)
            {
                var root = new GameObject(InactiveRootName);
                root.transform.SetParent(transform, false);
                inactiveRoot = root.transform;
            }

#if UNITY_EDITOR
            inactiveRoot.gameObject.hideFlags = HideFlags.DontSaveInEditor;
#endif
            inactiveRoot.gameObject.SetActive(false);
        }


        internal static Vector2 QuadraticBezier(Vector2 start, Vector2 control, Vector2 end, float t)
        {
            t = Mathf.Clamp01(t);
            var oneMinusT = 1f - t;
            return oneMinusT * oneMinusT * start
                + 2f * oneMinusT * t * control
                + t * t * end;
        }

        internal static Vector2 CurrencyControlPoint(Vector2 start, Vector2 end, float arcHeight)
        {
            var minimumHeight = Vector2.Distance(start, end) < CURRENCY_MIN_FLIGHT
                ? CURRENCY_MIN_FLIGHT
                : 0f;
            return start + Vector2.up * Mathf.Max(arcHeight, minimumHeight);
        }


        private void ReserveCurrencyVfxSlot()
        {
            var activeCurrencyCount = 0;
            var oldestCurrencyIndex = -1;
            for (var i = 0; i < activeCombatVfx.Count; i++)
            {
                if (activeCombatVfx[i].CurrencyKind == CurrencyVfxKind.None)
                {
                    continue;
                }

                if (oldestCurrencyIndex < 0)
                {
                    oldestCurrencyIndex = i;
                }

                activeCurrencyCount++;
            }

            if (activeCurrencyCount < CURRENCY_DROP_MAX_ACTIVE || oldestCurrencyIndex < 0)
            {
                return;
            }

            var oldest = activeCombatVfx[oldestCurrencyIndex];
            activeCombatVfx.RemoveAt(oldestCurrencyIndex);
            ReleaseCombatVfx(oldest);
        }


        private void AddCurrencyText(string viewName, string value, Vector2 start, Vector2 control, Vector2 end, float duration)
        {
            var view = GetCombatTextView(viewName);
            if (currencyVfxRoot != null)
            {
                view.transform.SetParent(currencyVfxRoot, false);
            }

            var rect = view.GetComponent<RectTransform>();
            var text = view.GetComponent<TextMeshProUGUI>();
            var color = new Color(1f, 0.84f, 0.16f, 1f);
            text.text = value;
            text.fontSize = 32f;
            text.enableAutoSizing = false;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
            rect.anchoredPosition = start;
            rect.sizeDelta = new Vector2(132f, 64f);
            rect.localRotation = Quaternion.identity;
            AddCombatVfx(view, rect, text, text, start, end, rect.sizeDelta, rect.sizeDelta, color, duration, true, false, true,
                control: control, arc: true, fade: false, currencyKind: CurrencyVfxKind.GoldText);
        }


        private void AddCurrencyImage(string viewName, Sprite sprite, Vector2 start, Vector2 control, Vector2 end, Vector2 size, float duration, CurrencyVfxKind kind)
        {
            if (sprite == null)
            {
                return;
            }

            var view = GetCombatImageView(viewName);
            if (currencyVfxRoot != null)
            {
                view.transform.SetParent(currencyVfxRoot, false);
            }

            var rect = view.GetComponent<RectTransform>();
            var image = view.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            rect.anchoredPosition = start;
            rect.sizeDelta = size;
            rect.localRotation = Quaternion.identity;
            AddCombatVfx(view, rect, image, null, start, end, size, size, Color.white, duration, true, false, false,
                control: control, arc: true, fade: false, currencyKind: kind);
        }


        private void PlayBellDrop(Vector2 worldPosition)
        {
            var start = WorldToUiPosition(worldPosition) + new Vector2(UnityEngine.Random.Range(-40f, 40f), 0f);
            var end = currencyBellHudAnchor;
            var control = CurrencyControlPoint(start, end, CurrencyBellArcHeight);
            AddCurrencyImage("SilverBellDropIcon", currencyBellIcon, start, control, end, new Vector2(44f, 54f),
                CURRENCY_FLIGHT_DURATION * CurrencyBellDurationMultiplier, CurrencyVfxKind.BellIcon);
        }


        private void PlayGoldDrop(Vector2 worldPosition, int amount)
        {
            var start = WorldToUiPosition(worldPosition) + new Vector2(UnityEngine.Random.Range(-40f, 40f), 0f);
            var end = currencyGoldHudAnchor;
            var control = CurrencyControlPoint(start, end, CURRENCY_ARC_HEIGHT);
            AddCurrencyImage("GoldDropIcon", currencyGoldIcon, start, control, end, new Vector2(48f, 50f), CURRENCY_FLIGHT_DURATION, CurrencyVfxKind.GoldIcon);
            AddCurrencyText("GoldDropAmount", $"+{amount}", start + new Vector2(38f, 0f), control, end, CURRENCY_FLIGHT_DURATION);
        }



        private void FlushPendingGold()
        {
            if (pendingGold <= 0)
            {
                return;
            }

            var amount = pendingGold;
            var worldPosition = pendingGoldWorldPosition;
            pendingGold = 0;
            pendingGoldWorldPosition = Vector2.zero;
            goldFlushAt = -1f;
            PlayGoldDrop(worldPosition, amount);
        }


        private void FlushPendingGoldIfReady()
        {
            if (pendingGold > 0 && GetUnscaledTime() >= goldFlushAt)
            {
                FlushPendingGold();
            }
        }


        private float GetUnscaledTime()
        {
            return unscaledTimeProvider != null ? unscaledTimeProvider() : Time.unscaledTime;
        }


        public void PlayCurrencyDrop(Vector2 worldPosition, int goldAmount, bool bellDropped)
        {
            if (activeUiRoot == null || !currencyHudAnchorsSet)
            {
                return;
            }

            if (bellDropped)
            {
                PlayBellDrop(worldPosition);
            }

            if (goldAmount <= 0)
            {
                return;
            }

            var now = GetUnscaledTime();
            if (pendingGold > 0 && now >= goldFlushAt)
            {
                FlushPendingGold();
            }

            if (pendingGold == 0)
            {
                goldFlushAt = now + CURRENCY_COALESCE_WINDOW;
            }

            pendingGold += goldAmount;
            pendingGoldWorldPosition = worldPosition;
        }


        public void SetCurrencyHudAnchors(Vector2 goldAnchor, Vector2 bellAnchor)
        {
            currencyGoldHudAnchor = goldAnchor;
            currencyBellHudAnchor = bellAnchor;
            currencyHudAnchorsSet = true;
        }


        public void SetCurrencyDropIcons(Sprite goldIcon, Sprite bellIcon)
        {
            currencyGoldIcon = goldIcon;
            currencyBellIcon = bellIcon;
        }


        internal Vector2 EvaluateCurrencyPathForTest(bool bell, Vector2 start, Vector2 control, float t)
        {
            return QuadraticBezier(start, control, bell ? currencyBellHudAnchor : currencyGoldHudAnchor, t);
        }


        internal string GoldAmountTextForTest()
        {
            for (var i = 0; i < activeCombatVfx.Count; i++)
            {
                if (activeCombatVfx[i].CurrencyKind == CurrencyVfxKind.GoldText && activeCombatVfx[i].Text != null)
                {
                    return activeCombatVfx[i].Text.text;
                }
            }

            return string.Empty;
        }


        internal int ActiveCurrencyVfxCountForTest()
        {
            var count = 0;
            for (var i = 0; i < activeCombatVfx.Count; i++)
            {
                if (activeCombatVfx[i].CurrencyKind != CurrencyVfxKind.None)
                {
                    count++;
                }
            }

            return count;
        }


        internal int CountCurrencyVfxForTest(CurrencyVfxKind kind)
        {
            var count = 0;
            for (var i = 0; i < activeCombatVfx.Count; i++)
            {
                if (activeCombatVfx[i].CurrencyKind == kind)
                {
                    count++;
                }
            }

            return count;
        }


        internal void TickCombatVfxForTest(float deltaTime)
        {
            UpdateCombatVfx(deltaTime);
        }


        internal void SetUnscaledTimeProviderForTest(Func<float> provider)
        {
            unscaledTimeProvider = provider ?? (() => Time.unscaledTime);
        }


        internal void SetUiRootForTest(RectTransform uiRoot)
        {
            ClearCombatVfx();
            activeUiRoot = uiRoot;
            currencyVfxRoot = null;
            currencyHudAnchorsSet = false;
            EnsureRoots();
        }


        public void SetCurrencyVfxRoot(RectTransform uiRoot)
        {
            currencyVfxRoot = uiRoot;
        }
    }
}
