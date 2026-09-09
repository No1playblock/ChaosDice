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

    public sealed partial class RangeDismissSurface : MonoBehaviour, IPointerClickHandler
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
        public bool TwoLeg;
        public Vector2 LegBreak;
        public Vector2 LegBreakControl;
        public float LegBreakDuration;
    }

    internal sealed class FieldVfxItem
    {
        public GameObject View;
        public RectTransform RectTransform;
        public Image Image;
        public TowerCombat.AreaDotField Field;
        public float FadeRemaining;
        public float LastAlpha;
        public float LastSize;
    }

    internal sealed class EnemyDeathVfxItem
    {
        public GameObject View;
        public RectTransform RectTransform;
        public Image Image;
        public Sprite[] Frames;
        public float AnimationDuration;
        public float FadeDuration;
        public float HitFlashDuration;
        public float HitFlashStrength;
        public float Elapsed;
    }

    internal enum TowerImpactVfxKind
    {
        Shard,
        Pierce,
        Splash
    }

    internal struct PendingProjectileVfx
    {
        public ParticleSystem ParticleSystem;
        public Vector2 Start;
        public Vector2 End;
        public Color Color;
        public float Size;
        public float Delay;
        public float Duration;
        public bool Rotate;
    }

    internal struct PendingImpactVfx
    {
        public ParticleSystem ParticleSystem;
        public Vector2 Position;
        public Color Color;
        public float Size;
        public float Lifetime;
        public float Delay;
        public int Count;
    }

    internal sealed class TierBadgePulseItem
    {
        public GameObject View;
        public Transform LabelTransform;
        public float Elapsed;
    }

    internal sealed class EnemyHealthBarWidget
    {
        public GameObject View;
        public RectTransform RectTransform;
        public Image Background;
        public Image Fill;
    }

    public sealed partial class PooledView : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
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
        public RectTransform MuzzleAnchor;
        public TowerFaction TowerFaction;
        public Sprite TowerIdleSprite;
        public float FireFlashRotation;
        public Color VfxColor = Color.white;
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
        internal bool IsPickedUp => isDragging && dragPickedUp;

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

    public sealed partial class ObjectPoolManager : MonoBehaviour
    {
        private const string InactiveRootName = "InactivePooledViews";
        private const float RULE_DOT_AURA_ALPHA = 0.35f;
        internal const float RANGE_PREVIEW_ALPHA = 0.45f;
        private const int UPGRADE_RANGE_DOT_COUNT = 32;
        private const float UPGRADE_RANGE_DOT_SIZE = 14f;
        private const float DamageNumberSpawnRadius = 64f;
        private const string CombatDamageTextPrefabResourcePath = "Combat/CombatDamageText";
        private const string CombatVfxImagePrefabResourcePath = "Combat/CombatVfxImage";
        private const string EnemyHpBarPrefabResourcePath = "Combat/EnemyHpBar";
        private const string RuleBoardMarkerPrefabResourcePath = "Combat/RuleBoardMarker";
        private const string EnemyViewPrefabResourcePath = "Combat/EnemyView";
        private const string TowerRangeIndicatorPrefabResourcePath = "Combat/TowerRangeIndicator";
        private const string RangeDismissSurfacePrefabResourcePath = "Combat/RangeDismissSurface";
        private const string EnemyOverlayCanvasPrefabResourcePath = "Combat/EnemyOverlayCanvas";
        private const float DAMAGE_NUM_LAYOUT_REFERENCE_SIZE = 34f;
        private const float CRIT_NUM_SCALE = 1.6f;
        private const float CRIT_NUM_SCALE_STACKED = 2.4f;
        private static readonly Color DAMAGE_NUM_COLOR = new Color(1f, 0.95f, 0.72f, 1f);
        private static readonly Color CRIT_NUM_COLOR = new Color32(0xD8, 0x20, 0x00, 0xFF);
        private static readonly Color BASE_HIT_IMPACT_COLOR = new Color32(0x90, 0x90, 0x90, 0xFF);
        private static readonly Color BASE_HIT_NUM_COLOR = new Color32(0xD8, 0x20, 0x00, 0xFF);

        private static readonly Vector2 DAMAGE_NUM_BASE_BOX_SIZE = new Vector2(132f, 64f);
        private static readonly Vector2 DamageNumberBaseOffset = new Vector2(0f, 46f);
        internal const float CURRENCY_COALESCE_WINDOW = 0.16f;
        internal const int CURRENCY_DROP_MAX_ACTIVE = 24;
        internal const float CURRENCY_FLIGHT_DURATION = 1f;
        internal const float CURRENCY_ARC_HEIGHT = 150f;
        internal const float CURRENCY_MIN_FLIGHT = 120f;
        internal const int COIN_COUNT_MIN = 3;
        internal const int COIN_COUNT_MAX = 6;
        internal const int COIN_AMOUNT_STEP = 20;
        internal const float COIN_HOP_DURATION = 0.28f;
        internal const float COIN_HOP_HEIGHT = 62f;
        internal const float COIN_SCATTER_X = 46f;
        internal const float COIN_SCATTER_FALL = 18f;
        internal const float COIN_STAGGER = 0.035f;
        private static readonly Vector2 COIN_ICON_SIZE = new Vector2(38f, 40f);
        private const float CurrencyBellArcHeight = 190f;
        private const float CurrencyBellDurationMultiplier = 1.15f;
        internal const float FIELD_BASE_ALPHA = 0.55f;
        internal const float FIELD_TICK_PULSE = 0.06f;
        internal const float FIELD_FADE_OUT = 0.16f;
        internal const int COMBAT_PARTICLE_SORTING_ORDER = 25;
        private const int CRIT_PARTICLE_SORTING_ORDER = COMBAT_PARTICLE_SORTING_ORDER - 1;
        internal const float BULLET_TRAIL_LIFETIME = 0.22f;
        internal const float BULLET_TRAIL_WIDTH = 0.32f;
        
        internal const float UPGRADE_VFX_DURATION = 0.3f;
        internal const float SPAWN_ANIM_SEC = 0.3f;
        internal const float UPGRADE_GLOW_DELAY = 0.06f;
        internal const float BADGE_PULSE_DURATION = 0.2f;
        internal const float BADGE_PULSE_SCALE = 1.35f;
        internal const float CURSE_MARK_SIZE = 54f;
        private static readonly Color CurseMarkColor = new Color32(0x6B, 0x3F, 0xA0, 0xEB);

        private const string FieldSpriteResourcePath = "VFX/Tower/vfx_field";
        internal const float PROJECTILE_FLIGHT_TIME = 0.18f;
        internal const float BULLET_FLIGHT_TIME = 0.14f;
        internal const float MUZZLE_FLASH_DURATION = 0.08f;
        internal const float DAMAGE_NUM_DURATION = 0.80f;
        // §10-공통 크기 규약: 값은 월드 유닛, 판단은 적 그런트 시각 높이(0.92) 대비 비율.
        internal const float PROJECTILE_SIZE_PEBBLE = 0.28f;
        internal const float PROJECTILE_SIZE_BULLET = 0.44f;
        internal const float MUZZLE_FLASH_SIZE = 0.52f;
        internal const float IMPACT_SIZE = 0.48f;
        internal const float IMPACT_SIZE_SPLASH = 0.72f;
        internal const float BASE_HIT_IMPACT_SIZE = 0.62f;
        internal const float BASE_HIT_MAGNITUDE_GAIN = 6.0f;
        internal const float BASE_HIT_MAGNITUDE_CAP = 0.10f;
        internal const float SNIPER_SCREEN_EXIT_PADDING = 48f;
        internal const float MULTISHOT_STAGGER = 0.03f;
        internal const float HIT_IMPACT_DURATION = 0.12f;
        internal const float MIN_READABLE_FLASH = 0.15f;
        internal const float MIN_READABLE_TEXT = 0.25f;
        internal const int PROJECTILE_MAX_ACTIVE = 40;
        internal const float DEATH_ANIM_FPS = 15f;
        internal const float DEATH_FADE_DURATION = 0.15f;
        internal const int DEATH_MAX_ACTIVE = 12;
        private const int PigeonDeathFrameCount = 4;
        private const int SquirrelDeathFrameCount = 6;
        private const int RaccoonDeathFrameCount = 6;
        private const int CoyoteDeathFrameCount = 6;
        internal const float DEATH_BRUTE_TIME_MULTIPLIER = 1.2f;
        internal const float DEATH_BOSS_TIME_MULTIPLIER = 1.5f;
        
        
        private const float CRIT_IMPACT_BASE_SIZE = 0.48f;
        private static readonly Color CRIT_IMPACT_COLOR = new Color(1f, 0.72f, 0.18f, 1f);
        
        
        private static readonly Color BulletTrailColor = new Color32(0x48, 0x6C, 0x9C, 0x80);
        private const string CombatVfxRootName = "TowerCombatVfxRoot";
        private const string AlleyPebbleParticlesPrefabResourcePath = "Combat/AlleyPebbleParticles";
        private const string SniperBulletParticlesPrefabResourcePath = "Combat/SniperBulletParticles";
        private const string TowerMuzzleParticlesPrefabResourcePath = "Combat/TowerMuzzleParticles";
        private const string ImpactShardParticlesPrefabResourcePath = "Combat/ImpactShardParticles";
        private const string ImpactPierceParticlesPrefabResourcePath = "Combat/ImpactPierceParticles";
        private const string ImpactSplashParticlesPrefabResourcePath = "Combat/ImpactSplashParticles";
        private const string CritImpactParticlesPrefabResourcePath = "Combat/CritImpactParticles";
        private const string UpgradeBurstParticlesPrefabResourcePath = "Combat/UpgradeBurstParticles";
        private const string SpawnPopParticlesPrefabResourcePath = "Combat/SpawnPopParticles";
        private const string CurseMarkSpriteResourcePath = "VFX/Tower/vfx_curse_mark";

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

        private readonly Dictionary<string, GameObject> towerPrefabsById = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        private readonly Dictionary<string, ParticleSystem> combatParticleSystemsById = new Dictionary<string, ParticleSystem>(StringComparer.Ordinal);
        private TowerDefinition[] towerDefinitions;
        private readonly Queue<GameObject> towerPool = new Queue<GameObject>();
        private readonly Queue<GameObject> enemyPool = new Queue<GameObject>();
        private readonly Queue<EnemyHealthBarWidget> enemyHealthBarPool = new Queue<EnemyHealthBarWidget>();
        private readonly Dictionary<GameObject, EnemyHealthBarWidget> activeEnemyHealthBars = new Dictionary<GameObject, EnemyHealthBarWidget>();
        private readonly Queue<GameObject> combatImagePool = new Queue<GameObject>();
        private readonly Queue<GameObject> combatTextPool = new Queue<GameObject>();
        private GameObject combatDamageTextPrefab;
        private GameObject combatVfxImagePrefab;
        private GameObject enemyHpBarPrefab;
        private GameObject ruleBoardMarkerPrefab;
        private GameObject enemyViewPrefab;
        private GameObject towerRangeIndicatorPrefab;
        private GameObject rangeDismissSurfacePrefab;
        private GameObject enemyOverlayCanvasPrefab;
        private float damageNumberBaseFontSize;

        private readonly List<TierBadgePulseItem> activeTierBadgePulses = new List<TierBadgePulseItem>();
        private readonly List<CombatVfxItem> activeCombatVfx = new List<CombatVfxItem>();
        private readonly List<EnemyDeathVfxItem> activeEnemyDeathVfx = new List<EnemyDeathVfxItem>(DEATH_MAX_ACTIVE);
        private readonly Queue<FieldVfxItem> fieldVfxPool = new Queue<FieldVfxItem>();
        private readonly List<FieldVfxItem> activeFieldVfx = new List<FieldVfxItem>();
        private readonly Dictionary<TowerCombat.AreaDotField, FieldVfxItem> fieldVfxByField = new Dictionary<TowerCombat.AreaDotField, FieldVfxItem>();
        private readonly HashSet<TowerCombat.AreaDotField> seenAreaDotFields = new HashSet<TowerCombat.AreaDotField>();
        private readonly List<PendingProjectileVfx> pendingProjectiles = new List<PendingProjectileVfx>(64);
        private readonly List<PendingImpactVfx> pendingImpacts = new List<PendingImpactVfx>(64);
        private readonly ParticleSystem.Particle[] projectileCullBuffer = new ParticleSystem.Particle[PROJECTILE_MAX_ACTIVE];
        private Transform combatVfxRoot;
        private ParticleSystem pebbleParticles;
        private ParticleSystem bulletParticles;
        private ParticleSystem muzzleParticles;
        private ParticleSystem impactShardParticles;
        private ParticleSystem impactPierceParticles;
        private ParticleSystem impactSplashParticles;
        private ParticleSystem critParticles;
        private ParticleSystem upgradeBurstParticles;
        private ParticleSystem spawnPopParticles;
        private GameObject alleyPebbleParticlesPrefab;
        private GameObject sniperBulletParticlesPrefab;
        private GameObject towerMuzzleParticlesPrefab;
        private GameObject impactShardParticlesPrefab;
        private GameObject impactPierceParticlesPrefab;
        private GameObject impactSplashParticlesPrefab;
        private GameObject critImpactParticlesPrefab;
        
        private GameObject upgradeBurstParticlesPrefab;
        private GameObject spawnPopParticlesPrefab;
        private Sprite[] pigeonDeathSprites;
        private Sprite[] squirrelDeathSprites;
        private Sprite[] raccoonDeathSprites;
        private Sprite[] coyoteDeathSprites;
        private Sprite curseMarkSprite;
        private bool curseMarkSpriteLoadAttempted;
        private Sprite fieldSprite;
        private bool fieldSpriteLoadAttempted;
        private Sprite currencyGoldIcon;
        private Sprite currencyBellIcon;
        private Vector2 currencyGoldHudAnchor;
        private Vector2 currencyBellHudAnchor;
        private bool currencyHudAnchorsSet;
        private int pendingGold;
        private Vector2 pendingGoldWorldPosition;
        private float goldFlushAt = -1f;
        private Func<float> unscaledTimeProvider = () => Time.unscaledTime;
        private Func<int> gameSpeedProvider = () => 1;
        private readonly List<GameObject> ruleMarkerViews = new List<GameObject>();
        private Transform inactiveRoot;
        private TowerCombat areaDotFieldSource;
        
        
        private RectTransform activeUiRoot;
        private readonly List<PooledView> activeTowerViews = new List<PooledView>(SlotLayout.Count);
        private GameState towerGameState = GameState.CommanderSelect;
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
        private RectTransform upgradeRangeIndicator;
        private RectTransform upgradeRangeIndicatorDisc;
        private Image[] upgradeRangeDots;
        private Action dismissHandler;
        private const string RangeDismissSurfaceName = "TowerRangeDismissSurface";
        private const int EnemyHealthBarCapacity = 24;
        private const float EnemyHealthBarHeight = 10f;
        private const float EnemyHealthBarHeadOffset = 12f;
        private static readonly int AttackTriggerHash = Animator.StringToHash("Attack");
        private static readonly Color TowerLevelLabelColor = Color.white;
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

        private void OnEnable()
        {
            if (Application.isPlaying)
            {
                GameCueBus.OnGameCue += HandleCombatVfxCue;
                WaveSystem.EnemyKilled += HandleEnemyKilledForVfx;
                GameLoopManager.OnStateChanged += HandleGameStateChanged;
            }
        }

        private void OnDisable()
        {
            if (Application.isPlaying)
            {
                GameCueBus.OnGameCue -= HandleCombatVfxCue;
                WaveSystem.EnemyKilled -= HandleEnemyKilledForVfx;
                GameLoopManager.OnStateChanged -= HandleGameStateChanged;
            }
        }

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
            EnsureCombatParticleSystems();
            Prewarm(PooledViewKind.Tower, initialTowerCapacity);
            Prewarm(PooledViewKind.Enemy, initialEnemyCapacity);
        }

        private void Update()
        {
            UpdatePendingCombatParticles(Time.deltaTime);
            UpdateCombatVfx(Time.deltaTime);
            UpdateEnemyDeathVfx(Time.deltaTime);
            UpdatePersistentFieldVfx(Time.deltaTime);
            UpdateTierBadgePulses(Time.deltaTime);
            UpdateTowerRangeTransition(Time.unscaledDeltaTime);
        }

        internal void ConfigureTowerDefinitions(TowerDefinition[] definitions)
        {
            towerDefinitions = definitions;
            towerPrefabsById.Clear();
        }

        private TowerDefinition FindTowerDefinition(TowerFaction faction)
        {
            if (towerDefinitions == null)
            {
                return null;
            }

            for (var i = 0; i < towerDefinitions.Length; i++)
            {
                var definition = towerDefinitions[i];
                if (definition != null && definition.Faction == faction)
                {
                    return definition;
                }
            }

            return null;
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

            ClearGroundShadows();
            ClearEnemyHealthBars(true);
            activeUiRoot = uiRoot;
            currencyHudAnchorsSet = false;
            dismissSurface = null;
            dismissSurfaceImage = null;
            rangeIndicator = null;
            rangeIndicatorDisc = null;
            rangeTransitionActive = false;
            rangeIndicatorImage = null;
            upgradeRangeIndicator = null;
            upgradeRangeIndicatorDisc = null;
            upgradeRangeDots = null;
            ClearEnemyDeathVfx();
            ClearCombatVfx();
            ClearCombatParticles();
            ClearRuleMarkers();
            ClearInactivePool(towerPool);
            ClearInactivePool(enemyPool);
            ClearPlainPool(combatImagePool);
            ClearPlainPool(combatTextPool);
            Prewarm(PooledViewKind.Tower, initialTowerCapacity);
            Prewarm(PooledViewKind.Enemy, initialEnemyCapacity);
            EnsureEnemyHealthBarPool();
        }

        public void SetAreaDotFieldSource(TowerCombat source)
        {
            if (areaDotFieldSource == source)
            {
                return;
            }

            ClearPersistentFieldVfx();
            areaDotFieldSource = source;
        }

        private void UpdatePersistentFieldVfx(float deltaTime)
                {
                    if (!Application.isPlaying || areaDotFieldSource == null || activeUiRoot == null)
                    {
                        return;
                    }

                    var fields = areaDotFieldSource.ActiveAreaDotFields;
                    var reducedMotion = SaveManager.LoadReducedMotion();
                    seenAreaDotFields.Clear();
                    for (var i = 0; i < fields.Count; i++)
                    {
                        var field = fields[i];
                        if (field == null)
                        {
                            continue;
                        }

                        seenAreaDotFields.Add(field);
                        if (!fieldVfxByField.TryGetValue(field, out var item))
                        {
                            item = AcquireFieldVfx();
                            if (item == null)
                            {
                                continue;
                            }

                            item.Field = field;
                            item.FadeRemaining = 0f;
                            fieldVfxByField.Add(field, item);
                            activeFieldVfx.Add(item);
                        }

                        ApplyFieldVfx(item, field, reducedMotion);
                    }

                    deltaTime = Mathf.Max(0f, deltaTime);
                    for (var i = activeFieldVfx.Count - 1; i >= 0; i--)
                    {
                        var item = activeFieldVfx[i];
                        if (item.Field != null && !seenAreaDotFields.Contains(item.Field))
                        {
                            fieldVfxByField.Remove(item.Field);
                            item.Field = null;
                            item.FadeRemaining = FIELD_FADE_OUT;
                        }

                        if (item.Field != null)
                        {
                            continue;
                        }

                        item.FadeRemaining -= deltaTime;
                        if (item.FadeRemaining <= 0f)
                        {
                            activeFieldVfx.RemoveAt(i);
                            ReleaseFieldVfx(item);
                            continue;
                        }

                        SetFieldImage(item, item.LastSize, item.LastAlpha * Mathf.Clamp01(item.FadeRemaining / FIELD_FADE_OUT));
                    }

                    var background = activeUiRoot.Find("GameplayBackground");
                    var baseIndex = background != null ? background.GetSiblingIndex() + 1 : 0;
                    for (var i = 0; i < activeFieldVfx.Count; i++)
                    {
                        var view = activeFieldVfx[i].View;
                        if (view == null || !view.activeSelf)
                        {
                            continue;
                        }

                        view.transform.SetSiblingIndex(Mathf.Clamp(baseIndex + i, 0, activeUiRoot.childCount - 1));
                    }
                }

        private FieldVfxItem AcquireFieldVfx()
                {
                    if (activeUiRoot == null)
                    {
                        return null;
                    }

                    var item = fieldVfxPool.Count > 0 ? fieldVfxPool.Dequeue() : CreateFieldVfx();
                    if (item == null)
                    {
                        return null;
                    }

                    item.View.transform.SetParent(activeUiRoot, false);
                    item.RectTransform.localScale = Vector3.one;
                    item.RectTransform.localRotation = Quaternion.identity;
                    item.Image.sprite = LoadFieldSprite() ?? ChaosVisuals.CircleSprite;
                    item.Image.raycastTarget = false;
                    item.Image.preserveAspect = true;
                    item.Image.type = Image.Type.Simple;
                    item.View.SetActive(true);
                    return item;
                }

        private FieldVfxItem CreateFieldVfx()
                {
                    var prefab = LoadRequiredCombatPrefab(ref combatVfxImagePrefab, CombatVfxImagePrefabResourcePath);
                    if (prefab == null)
                    {
                        return null;
                    }

                    var view = Instantiate(prefab);
                    view.name = "WitchFieldVfx";
                    var rect = view.GetComponent<RectTransform>();
                    var image = view.GetComponent<Image>();
                    if (rect == null || image == null)
                    {
                        Debug.LogError("[ObjectPoolManager] CombatVfxImage prefab must contain RectTransform and Image.");
                        ChaosVisuals.DestroyView(view);
                        return null;
                    }

                    view.transform.SetParent(activeUiRoot, false);
                    return new FieldVfxItem
                    {
                        View = view,
                        RectTransform = rect,
                        Image = image
                    };
                }

        private void ApplyFieldVfx(FieldVfxItem item, TowerCombat.AreaDotField field, bool reducedMotion)
                {
                    item.RectTransform.anchoredPosition = WorldToUiPosition(field.Position);
                    var interval = Mathf.Max(0.01f, field.TickInterval);
                    var timeUntilTick = Mathf.Clamp(field.NextTickAt - field.Elapsed, 0f, interval);
                    var progress = 1f - timeUntilTick / interval;
                    var pulse = reducedMotion ? 0f : Mathf.Sin(progress * Mathf.PI * 2f) * FIELD_TICK_PULSE;
                    var alpha = Mathf.Clamp01(FIELD_BASE_ALPHA + pulse);
                    var diameter = Mathf.Max(0f, field.Radius) * 2f * PixelsPerWorldUnit;
                    item.LastAlpha = alpha;
                    item.LastSize = diameter;
                    SetFieldImage(item, diameter, alpha);
                }

        private static void SetFieldImage(FieldVfxItem item, float size, float alpha)
        {
            if (item == null || item.RectTransform == null || item.Image == null)
            {
                return;
            }

            item.RectTransform.sizeDelta = new Vector2(size, size);
            item.Image.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
        }

        private void ReleaseFieldVfx(FieldVfxItem item)
                {
                    if (item == null)
                    {
                        return;
                    }

                    item.Field = null;
                    item.FadeRemaining = 0f;
                    item.LastAlpha = 0f;
                    item.LastSize = 0f;
                    if (item.View != null)
                    {
                        item.View.SetActive(false);
                        item.View.transform.SetParent(inactiveRoot, false);
                    }
                    fieldVfxPool.Enqueue(item);
                }

        private void ClearPersistentFieldVfx()
        {
            fieldVfxByField.Clear();
            seenAreaDotFields.Clear();
            for (var i = activeFieldVfx.Count - 1; i >= 0; i--)
            {
                ReleaseFieldVfx(activeFieldVfx[i]);
            }
            activeFieldVfx.Clear();
        }





        private void OnDestroy()
        {
            ClearGroundShadows();
            GameCueBus.OnGameCue -= HandleCombatVfxCue;
            WaveSystem.EnemyKilled -= HandleEnemyKilledForVfx;
            GameLoopManager.OnStateChanged -= HandleGameStateChanged;
            activeTowerViews.Clear();
            ClearEnemyDeathVfx();
            ClearPersistentFieldVfx();
        }

        public GameObject GetTowerView(Transform parent, string viewName, TowerFaction faction)
        {
            EnsureRoots();
            var prefab = GetTowerPrefab(faction);
            if (prefab == null)
            {
                Debug.LogError($"[ObjectPoolManager] Missing required tower prefab for faction {faction}.", this);
                return null;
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
                if (!activeTowerViews.Contains(pooled))
                {
                    activeTowerViews.Add(pooled);
                }
            }

            view.SetActive(true);
            return view;
        }

        public GameObject GetEnemyView(Transform parent, string viewName)
        {
            return CheckoutEnemyView(parent, viewName);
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

            ReleaseGroundShadow(view);
            HideEnemyHealthBar(view);
            var pooled = view.GetComponent<PooledView>();
            if (pooled == null)
            {
                ChaosVisuals.DestroyView(view);
                return;
            }

            StopTierBadgePulse(view, pooled);
            if (pooled.Kind == PooledViewKind.Tower)
            {
                activeTowerViews.Remove(pooled);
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
                    ApplyGroundShadow(pooled, rect, pixelHeight, SHADOW_ENABLED);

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
                    if (pooled.Kind == PooledViewKind.Tower) ApplyTowerLevelLabelStyle(pooled.UiLabel);

                    pooled.UiLabel.raycastTarget = false;
                }

                return;
            }

            Debug.LogError("[ObjectPoolManager] Pooled combat views must use a UI prefab.", view);
        }

        public void ApplyEnemyHealthBar(GameObject enemyView, Vector2 worldPosition, float visualHeight, float width, float fillAmount)
        {
            if (enemyView == null || activeUiRoot == null)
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
            HideTowerRangeUpgradePreview();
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



        public void ShowTowerRangeUpgradePreview(
            float boundaryY,
            float currentRange,
            float previewRange,
            float laneHalfWidth,
            float laneLength,
            Color previewColorToken)
        {
            ShowTowerRangeSemicircle(boundaryY, currentRange, laneHalfWidth, laneLength);
            if (activeUiRoot == null || previewRange <= 0f || laneHalfWidth <= 0f || laneLength <= 0f)
            {
                HideTowerRangeUpgradePreview();
                return;
            }

            EnsureUpgradeRangeIndicator();
            if (upgradeRangeIndicator == null || upgradeRangeIndicatorDisc == null || upgradeRangeDots == null)
            {
                return;
            }

            var maskPosition = WorldToUiPosition(new Vector2(0f, boundaryY + laneLength * 0.5f));
            var diameter = previewRange * 2f * PixelsPerWorldUnit;
            upgradeRangeIndicator.gameObject.SetActive(true);
            upgradeRangeIndicator.anchoredPosition = maskPosition;
            upgradeRangeIndicator.sizeDelta = new Vector2(
                Mathf.Max(activeUiRoot.rect.width, diameter),
                laneLength * PixelsPerWorldUnit);

            var discCenter = WorldToUiPosition(new Vector2(0f, boundaryY));
            upgradeRangeIndicatorDisc.anchoredPosition = discCenter - maskPosition;
            upgradeRangeIndicatorDisc.sizeDelta = new Vector2(diameter, diameter);
            var previewColor = new Color(
                previewColorToken.r,
                previewColorToken.g,
                previewColorToken.b,
                RANGE_PREVIEW_ALPHA);
            for (var i = 0; i < upgradeRangeDots.Length; i++)
            {
                if (upgradeRangeDots[i] != null)
                {
                    upgradeRangeDots[i].color = previewColor;
                }
            }

            var desiredIndex = rangeIndicator != null
                ? Mathf.Min(rangeIndicator.GetSiblingIndex() + 1, activeUiRoot.childCount - 1)
                : Mathf.Min(1, activeUiRoot.childCount - 1);
            upgradeRangeIndicator.SetSiblingIndex(desiredIndex);
        }

        public void HideTowerRangeUpgradePreview()
        {
            if (upgradeRangeIndicator != null)
            {
                upgradeRangeIndicator.gameObject.SetActive(false);
            }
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
                    if (definition == null)
                    {
                        continue;
                    }

                    // 링은 "타워에 붙어 있는 고정 장판"만 그린다.
                    // 확산(18)이 단일 타워에 주는 스플래시는 '맞은 적' 중심이라 상시 링으로 표현할 수 없다
                    // (WaveAndCombat.AppendSpreadHits — primary.HitPosition 기준). 그쪽 피드백은 타격 순간 파문이 담당한다.
                    if (definition.SplashRadius <= 0f)
                    {
                        continue;
                    }

                    var radius = definition.SplashRadius * rules.TowerAreaMultiplier;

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
                        var enemy = enemies[i];
                        if (enemy == null || !rules.HasRuleDot(enemy.Id))
                        {
                            continue;
                        }

                        var marker = GetRuleMarkerView(used++, "RuleDotAura");
                        ApplyRuleImageMarker(marker, WorldToUiPosition(enemy.Position) + new Vector2(0f, -18f), 78f, new Color(1f, 0.44f, 0.16f, RULE_DOT_AURA_ALPHA), ChaosVisuals.CircleSprite);
                    }
                }

                if (rules.HasActiveBoardMarker(RuleVisualMarker.Curse))
                {
                    for (var i = 0; i < enemies.Count; i++)
                    {
                        var enemy = enemies[i];
                        if (enemy == null || !rules.HasRuleDot(enemy.Id))
                        {
                            continue;
                        }

                        var marker = GetRuleMarkerView(used++, "RuleCurseMarker");
                        var curseSprite = LoadCurseMarkSprite();
                        var anchor = WorldToUiPosition(enemy.Position) + new Vector2(0f, 54f);
                        if (curseSprite != null)
                            ApplyRuleImageMarker(marker, anchor, CURSE_MARK_SIZE, CurseMarkColor, curseSprite);
                        else
                            ApplyRuleTextMarker(marker, anchor, "X", CurseMarkColor);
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
            PlayTowerAttack(faction, fromWorld, toWorld, new[] { toWorld }, areaRadius, towerView, hitHandler);
        }

        public void PlayTowerAttack(TowerFaction faction, Vector2 fromWorld, Vector2 toWorld, IReadOnlyList<Vector2> projectileTargets, float areaRadius, GameObject towerView, Action hitHandler)
        {
            PlayTowerAttack(faction, fromWorld, toWorld, projectileTargets, null, areaRadius, towerView, hitHandler);
        }

        public void PlayTowerAttack(TowerFaction faction, Vector2 fromWorld, Vector2 toWorld, IReadOnlyList<Vector2> projectileTargets, IReadOnlyList<bool> continuePastTargets, float areaRadius, GameObject towerView, Action hitHandler)
        {
            if (faction == TowerFaction.Alley || faction == TowerFaction.Sniper || faction == TowerFaction.Witch)
            {
                var impactHandler = CreateAnimatedTowerImpactHandler(faction, fromWorld, projectileTargets, continuePastTargets, towerView, hitHandler);
                if (PlayTowerAnimatorAttack(towerView, faction, impactHandler))
                {
                    return;
                }
            }

            if (activeUiRoot != null)
            {
                PlayFactionProjectiles(faction, fromWorld, projectileTargets, continuePastTargets, towerView);
            }

            hitHandler?.Invoke();
        }

        private Action CreateAnimatedTowerImpactHandler(TowerFaction faction, Vector2 fromWorld, IReadOnlyList<Vector2> projectileTargets, IReadOnlyList<bool> continuePastTargets, GameObject towerView, Action hitHandler)
        {
            return () =>
            {
                if (activeUiRoot != null)
                {
                    PlayFactionProjectiles(faction, fromWorld, projectileTargets, continuePastTargets, towerView);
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

            var controller = pooled.TowerAnimatorController != null
                ? pooled.TowerAnimatorController
                : GetTowerAnimatorController(faction);
            pooled.Animator.runtimeAnimatorController = controller;
            ApplyTowerPose(pooled);
        }

        private void HandleGameStateChanged(GameState state)
        {
            towerGameState = state;
            for (var i = activeTowerViews.Count - 1; i >= 0; i--)
            {
                var pooled = activeTowerViews[i];
                if (pooled == null)
                {
                    activeTowerViews.RemoveAt(i);
                    continue;
                }

                ApplyTowerPose(pooled);
            }
        }

        private void ApplyTowerPose(PooledView pooled)
        {
            if (pooled == null || pooled.Animator == null)
            {
                return;
            }

            pooled.AttackNotifyRelay?.ClearPendingHits();
            pooled.Animator.ResetTrigger(AttackTriggerHash);

            if (towerGameState == GameState.PrepPhase)
            {
                pooled.Animator.enabled = false;
                var idleSprite = pooled.TowerIdleSprite != null
                    ? pooled.TowerIdleSprite
                    : GetTowerIdleSprite(pooled.TowerFaction);
                if (pooled.SpriteRenderer != null && idleSprite != null)
                {
                    pooled.SpriteRenderer.sprite = idleSprite;
                }

                if (pooled.UiVisualImage != null)
                {
                    if (idleSprite != null)
                    {
                        pooled.UiVisualImage.sprite = idleSprite;
                    }
                    pooled.UiVisualImage.color = Color.white;
                    pooled.UiVisualImage.enabled = pooled.UiVisualImage.sprite != null;
                }
                return;
            }

            pooled.Animator.enabled = pooled.Animator.runtimeAnimatorController != null;
            if (pooled.Animator.enabled)
            {
                pooled.Animator.Play("Idle", 0, 0f);
                pooled.Animator.Update(0f);
            }
        }


        public void ShowDamageNumber(Vector2 worldPosition, float amount, float delay = 0f, int critStacks = 0)
                {
                    if (activeUiRoot == null || amount <= 0f) return;
                    var view = GetCombatTextView("DamageNumber");
                    if (view == null) return;
                    var rect = view.GetComponent<RectTransform>();
                    var text = view.GetComponent<TextMeshProUGUI>();
                    var outline = view.GetComponent<Outline>();
                    if (rect == null || text == null || outline == null)
                    {
                        Debug.LogError("[ObjectPoolManager] CombatDamageText prefab is missing RectTransform, TextMeshProUGUI, or Outline.");
                        return;
                    }

                    var randomOffset = UnityEngine.Random.insideUnitCircle * DamageNumberSpawnRadius;
                    var start = WorldToUiPosition(worldPosition) + DamageNumberBaseOffset + randomOffset;
                    var end = start + new Vector2(0f, 72f);
                    var color = critStacks > 0 ? CRIT_NUM_COLOR : DAMAGE_NUM_COLOR;
                    var visualScale = GetCritVisualScale(critStacks);
                    var fontSize = damageNumberBaseFontSize * visualScale;

                    text.text = Mathf.RoundToInt(amount).ToString();
                    text.fontSize = fontSize;
                    text.color = color;
                    outline.effectDistance = new Vector2(2.5f, -2.5f) * visualScale;

                    rect.anchoredPosition = start;
                    rect.sizeDelta = DAMAGE_NUM_BASE_BOX_SIZE * (fontSize / DAMAGE_NUM_LAYOUT_REFERENCE_SIZE);
                    if (critStacks > 0) ShowCriticalImpact(start, critStacks, delay);
                    AddCombatVfx(view, rect, text, text, start, end, rect.sizeDelta, rect.sizeDelta, color,
                        ReadableDuration(DAMAGE_NUM_DURATION, MIN_READABLE_TEXT, GetGameSpeed()), true, false, true, delay);
                }

        private GameObject CheckoutEnemyView(Transform parent, string viewName)
        {
            EnsureRoots();
            var view = enemyPool.Count > 0 ? enemyPool.Dequeue() : CreateEnemyView();
            if (view == null) return null;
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
            if (kind == PooledViewKind.Tower)
            {
                return;
            }

            count = Mathf.Max(0, count);
            for (var i = 0; i < count; i++)
            {
                var view = CreateEnemyView();
                if (view == null) break;
                view.SetActive(false);
                enemyPool.Enqueue(view);
            }
        }

        private GameObject CreateEnemyView()
        {
            EnsureRoots();
            var prefab = LoadRequiredCombatPrefab(ref enemyViewPrefab, EnemyViewPrefabResourcePath);
            if (prefab == null) return null;

            var view = Instantiate(prefab);
#if UNITY_EDITOR
            view.hideFlags = HideFlags.DontSaveInEditor;
#endif
            view.transform.SetParent(inactiveRoot, false);
            var pooled = view.GetComponent<PooledView>();
            if (pooled == null
                || pooled.Kind != PooledViewKind.Enemy
                || pooled.RectTransform == null
                || pooled.UiImage == null)
            {
                Debug.LogError("[ObjectPoolManager] EnemyView prefab is missing its Enemy PooledView bindings.", view);
                ChaosVisuals.DestroyView(view);
                return null;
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
                    var prefab = LoadRequiredCombatPrefab(ref enemyOverlayCanvasPrefab, EnemyOverlayCanvasPrefabResourcePath);
                    if (prefab == null) return;
                    var overlayObject = Instantiate(prefab);
                    overlayObject.name = "EnemyOverlayCanvas";
                    overlayObject.transform.SetParent(activeUiRoot, false);
                    enemyOverlayRoot = overlayObject.GetComponent<RectTransform>();
                    if (enemyOverlayRoot == null || overlayObject.GetComponent<Canvas>() == null)
                    {
                        Debug.LogError("[ObjectPoolManager] EnemyOverlayCanvas prefab is missing RectTransform or Canvas.", overlayObject);
                        ChaosVisuals.DestroyView(overlayObject);
                        enemyOverlayRoot = null;
                        return;
                    }
                }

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
                var widget = CreateEnemyHealthBarWidget(totalCount);
                if (widget == null) break;
                enemyHealthBarPool.Enqueue(widget);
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
                    var prefab = LoadRequiredCombatPrefab(ref enemyHpBarPrefab, EnemyHpBarPrefabResourcePath);
                    if (prefab == null) return null;

                    var view = Instantiate(prefab);
                    view.name = $"EnemyHpBar_{index:00}";
                    view.transform.SetParent(enemyOverlayRoot, false);
                    if (!TryGetEnemyHealthBarWidget(view, out var widget))
                    {
                        Debug.LogError("[ObjectPoolManager] EnemyHpBar prefab is missing its root Image or Fill child Image.");
                        ChaosVisuals.DestroyView(view);
                        return null;
                    }

                    view.SetActive(false);
                    return widget;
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

        private void EnsureUpgradeRangeIndicator()
        {
            if (upgradeRangeIndicator != null && upgradeRangeIndicatorDisc != null && upgradeRangeDots != null)
            {
                return;
            }
            if (activeUiRoot == null) return;

            var maskObject = new GameObject(
                "TowerUpgradeRangePreviewMask",
                typeof(RectTransform),
                typeof(RectMask2D));
            maskObject.transform.SetParent(activeUiRoot, false);
            upgradeRangeIndicator = maskObject.GetComponent<RectTransform>();
            upgradeRangeIndicator.anchorMin = new Vector2(0.5f, 0.5f);
            upgradeRangeIndicator.anchorMax = new Vector2(0.5f, 0.5f);
            upgradeRangeIndicator.pivot = new Vector2(0.5f, 0.5f);

            var discObject = new GameObject("TowerUpgradeRangePreviewDisc", typeof(RectTransform));
            discObject.transform.SetParent(upgradeRangeIndicator, false);
            upgradeRangeIndicatorDisc = discObject.GetComponent<RectTransform>();
            upgradeRangeIndicatorDisc.anchorMin = new Vector2(0.5f, 0.5f);
            upgradeRangeIndicatorDisc.anchorMax = new Vector2(0.5f, 0.5f);
            upgradeRangeIndicatorDisc.pivot = new Vector2(0.5f, 0.5f);

            upgradeRangeDots = new Image[UPGRADE_RANGE_DOT_COUNT];
            for (var i = 0; i < upgradeRangeDots.Length; i++)
            {
                var angle = Mathf.PI * 2f * i / upgradeRangeDots.Length;
                var anchor = new Vector2(
                    0.5f + Mathf.Cos(angle) * 0.5f,
                    0.5f + Mathf.Sin(angle) * 0.5f);
                var dotObject = new GameObject(
                    $"Dot_{i:00}",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                dotObject.transform.SetParent(upgradeRangeIndicatorDisc, false);
                var dotRect = dotObject.GetComponent<RectTransform>();
                dotRect.anchorMin = anchor;
                dotRect.anchorMax = anchor;
                dotRect.pivot = new Vector2(0.5f, 0.5f);
                dotRect.anchoredPosition = Vector2.zero;
                dotRect.sizeDelta = new Vector2(UPGRADE_RANGE_DOT_SIZE, UPGRADE_RANGE_DOT_SIZE);
                var dot = dotObject.GetComponent<Image>();
                dot.sprite = ChaosVisuals.CircleSprite;
                dot.preserveAspect = true;
                dot.raycastTarget = false;
                upgradeRangeDots[i] = dot;
            }

            maskObject.SetActive(false);
        }


        private void EnsureRangeIndicator()
        {
            if (rangeIndicator != null && rangeIndicatorDisc != null)
            {
                return;
            }
            if (activeUiRoot == null) return;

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

            var prefab = LoadRequiredCombatPrefab(ref towerRangeIndicatorPrefab, TowerRangeIndicatorPrefabResourcePath);
            if (prefab == null) return;
            var maskObject = Instantiate(prefab);
            maskObject.name = "TowerRangeMask";
            maskObject.transform.SetParent(activeUiRoot, false);
            rangeIndicator = maskObject.GetComponent<RectTransform>();
            rangeIndicatorDisc = maskObject.transform.Find("TowerRangeDisc") as RectTransform;
            rangeIndicatorImage = rangeIndicatorDisc != null ? rangeIndicatorDisc.GetComponent<Image>() : null;
            if (rangeIndicator == null || rangeIndicatorImage == null || maskObject.GetComponent<RectMask2D>() == null)
            {
                Debug.LogError("[ObjectPoolManager] TowerRangeIndicator prefab is missing RectMask2D or TowerRangeDisc Image.", maskObject);
                ChaosVisuals.DestroyView(maskObject);
                rangeIndicator = null;
                rangeIndicatorDisc = null;
                rangeIndicatorImage = null;
            }
        }

        private void EnsureDismissSurface()
        {
            if (dismissSurface != null)
            {
                return;
            }

            var existing = FindExistingRangeDismissSurface();
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                var prefab = LoadRequiredCombatPrefab(ref rangeDismissSurfacePrefab, RangeDismissSurfacePrefabResourcePath);
                if (prefab == null) return;
                go = Instantiate(prefab);
                go.name = RangeDismissSurfaceName;
            }
            go.transform.SetParent(activeUiRoot, false);
            dismissSurface = go.GetComponent<RectTransform>();
            dismissSurfaceImage = go.GetComponent<Image>();
            var clickSurface = go.GetComponent<RangeDismissSurface>();
            if (dismissSurface == null || dismissSurfaceImage == null || clickSurface == null)
            {
                Debug.LogError("[ObjectPoolManager] RangeDismissSurface prefab is missing RectTransform, Image, or RangeDismissSurface.", go);
                if (existing == null) ChaosVisuals.DestroyView(go);
                dismissSurface = null;
                dismissSurfaceImage = null;
                return;
            }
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

        private void PlayFactionProjectiles(
            TowerFaction faction,
            Vector2 fromWorld,
            IReadOnlyList<Vector2> targets,
            IReadOnlyList<bool> continuePastTargets,
            GameObject towerView)
        {
            if (!EnsureCombatParticleSystems()) return;
            EmitFireFlash(fromWorld, towerView);
            if (faction == TowerFaction.Witch || targets == null || targets.Count == 0) return;

            var particles = GetParticleSystemById(GetProjectileVfxId(faction));
            if (particles == null) return;
            var isSniper = faction == TowerFaction.Sniper;
            var pooled = towerView != null ? towerView.GetComponent<PooledView>() : null;
            var startUi = GetFireFlashUiPosition(fromWorld, pooled);
            var color = Color.white;
            var size = isSniper ? PROJECTILE_SIZE_BULLET : PROJECTILE_SIZE_PEBBLE;
            var reducedMotion = SaveManager.LoadReducedMotion();
            if (isSniper)
            {
                var trails = particles.trails;
                trails.enabled = !reducedMotion;
            }

            for (var i = 0; i < targets.Count; i++)
            {
                var impactUi = WorldToUiPosition(targets[i]) + new Vector2(0f, 18f);
                var continueToEdge = isSniper
                    && continuePastTargets != null
                    && i < continuePastTargets.Count
                    && continuePastTargets[i];
                var endUi = continueToEdge
                    ? ExtendProjectileToUiEdge(activeUiRoot.rect, startUi, impactUi)
                    : impactUi;
                var impactDistance = Vector2.Distance(startUi, impactUi);
                var totalDistance = Vector2.Distance(startUi, endUi);
                var duration = isSniper ? BULLET_FLIGHT_TIME : PROJECTILE_FLIGHT_TIME;
                if (continueToEdge && impactDistance > 0.001f)
                {
                    duration *= Mathf.Max(1f, totalDistance / impactDistance);
                }

                var pending = new PendingProjectileVfx
                {
                    ParticleSystem = particles,
                    Start = UiToWorldPosition(startUi),
                    End = UiToWorldPosition(endUi),
                    Color = color,
                    Size = size,
                    Delay = i * MULTISHOT_STAGGER,
                    Duration = duration,
                    Rotate = !reducedMotion
                };
                if (pending.Delay <= 0f) EmitProjectile(pending);
                else pendingProjectiles.Add(pending);
            }
        }

        internal void ShowTowerHitImpact(Vector2 worldPosition, TowerImpactVfxKind kind, float delay = 0f, int critStacks = 0, GameObject towerView = null)
        {
            if (activeUiRoot == null || !EnsureCombatParticleSystems()) return;
            var particles = GetImpactParticles(kind);
            if (particles == null) return;
            ScheduleImpact(new PendingImpactVfx
            {
                ParticleSystem = particles,
                Position = UiToWorldPosition(WorldToUiPosition(worldPosition)),
                Color = GetTowerVfxColor(towerView),
                Size = (kind == TowerImpactVfxKind.Splash ? IMPACT_SIZE_SPLASH : IMPACT_SIZE) * GetCritVisualScale(critStacks),
                Lifetime = ReadableDuration(HIT_IMPACT_DURATION, MIN_READABLE_FLASH, GetGameSpeed()),
                Delay = Mathf.Max(0f, delay)
            });
        }

        public void ShowSpreadRipple(Vector2 worldPosition, float radius, float delay = 0f, GameObject towerView = null)
        {
            if (activeUiRoot == null || radius <= 0f || !EnsureCombatParticleSystems()) return;
            ScheduleImpact(new PendingImpactVfx
            {
                ParticleSystem = impactSplashParticles,
                Position = UiToWorldPosition(WorldToUiPosition(worldPosition)),
                Color = GetTowerVfxColor(towerView),
                Size = radius * 2f,
                Lifetime = ReadableDuration(HIT_IMPACT_DURATION, MIN_READABLE_FLASH, GetGameSpeed()),
                Delay = Mathf.Max(0f, delay)
            });
        }

        private void HandleCombatVfxCue(in GameCueSignal signal)
        {
            if (activeUiRoot == null) return;
            switch (signal.Kind)
            {
                case CueKind.TowerUpgrade:
                {
                    var faction = (TowerFaction)signal.Variant;
                    EmitUpgradeBurst(signal.WorldPos, FindActiveTowerView(faction, signal.WorldPos));
                    break;
                }
                case CueKind.TowerSpawn:
                {
                    var faction = (TowerFaction)signal.Variant;
                    EmitSpawnPop(signal.WorldPos, faction, FindActiveTowerView(faction, signal.WorldPos));
                    break;
                }
                case CueKind.LeakDamage:
                {
                    PlayBaseHitImpact(signal.WorldPos, signal.Magnitude, signal.Variant);
                    break;
                }
            }
        }

        private void HandleEnemyKilledForVfx(EnemyRuntime enemy)
        {
            if (enemy != null) ReleaseGroundShadow(enemy.View);
            if (enemy == null || enemy.Definition == null)
            {
                return;
            }

            var archetype = enemy.Definition.Archetype;
            var variant = archetype == EnemyArchetype.Boss
                ? 2
                : archetype == EnemyArchetype.Brute ? 1 : 0;
            PlayEnemyDeath(enemy.Position, archetype, variant);
        }

        private void PlayEnemyDeath(Vector2 worldPosition, EnemyArchetype archetype, int variant)
        {
            if (activeUiRoot == null)
            {
                return;
            }

            var frames = GetEnemyDeathSprites(archetype);
            if (!HasAllEnemyDeathFrames(frames, GetEnemyDeathFrameCount(archetype)))
            {
                Debug.LogError("[ObjectPoolManager] Missing enemy death sprite frames for " + archetype + ".");
                return;
            }

            ReserveEnemyDeathSlot();
            var view = GetCombatImageView("EnemyDeath_" + archetype);
            if (view == null)
            {
                return;
            }

            var rect = view.GetComponent<RectTransform>();
            var image = view.GetComponent<Image>();
            if (rect == null || image == null)
            {
                Debug.LogError("[ObjectPoolManager] CombatVfxImage prefab is missing RectTransform or Image.", view);
                view.SetActive(false);
                return;
            }

            var reducedMotion = SaveManager.LoadReducedMotion();
            var nominalAnimationDuration = GetEnemyDeathAnimationDuration(archetype, variant);
            var nominalDuration = reducedMotion
                ? DEATH_FADE_DURATION
                : nominalAnimationDuration + DEATH_FADE_DURATION;
            var readableDuration = ReadableDuration(nominalDuration, MIN_READABLE_TEXT, GetGameSpeed());
            var durationScale = readableDuration / nominalDuration;
            var item = new EnemyDeathVfxItem
            {
                View = view,
                RectTransform = rect,
                Image = image,
                Frames = frames,
                AnimationDuration = reducedMotion ? 0f : nominalAnimationDuration * durationScale,
                FadeDuration = DEATH_FADE_DURATION * durationScale,
                HitFlashDuration = ReadableDuration(
                    WaveSystem.HIT_FLASH_DURATION,
                    MIN_READABLE_FLASH,
                    GetGameSpeed()),
                HitFlashStrength = WaveSystem.HIT_FLASH_STRENGTH * (reducedMotion ? 0.5f : 1f),
                Elapsed = 0f
            };

            var pixelHeight = Mathf.Max(48f, WaveSystem.GetEnemyVisualHeight(archetype) * PixelsPerWorldUnit);
            rect.anchoredPosition = WorldToUiPosition(worldPosition);
            rect.sizeDelta = new Vector2(pixelHeight, pixelHeight);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            image.sprite = frames[0];
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = true;
            activeEnemyDeathVfx.Add(item);
            ApplyEnemyDeathVfx(item);

            // TODO(사망 파티클): GDD 11-B 3 - 전용 파티클 아트가 아직 없다(2026-09-06).
            // 아트가 나오면 사망 애니메이션 시작과 동시에 여기서 재생한다.
            // 피격 임팩트를 재사용하지 않는다.
        }

        private void ReserveEnemyDeathSlot()
        {
            while (activeEnemyDeathVfx.Count >= DEATH_MAX_ACTIVE)
            {
                var oldest = activeEnemyDeathVfx[0];
                activeEnemyDeathVfx.RemoveAt(0);
                ReleaseEnemyDeathVfx(oldest);
            }
        }

        private void UpdateEnemyDeathVfx(float deltaTime)
        {
            deltaTime = Mathf.Max(0f, deltaTime);
            for (var i = activeEnemyDeathVfx.Count - 1; i >= 0; i--)
            {
                var item = activeEnemyDeathVfx[i];
                if (item == null || item.View == null || item.Image == null)
                {
                    activeEnemyDeathVfx.RemoveAt(i);
                    ReleaseEnemyDeathVfx(item);
                    continue;
                }

                item.Elapsed += deltaTime;
                ApplyEnemyDeathVfx(item);
                if (item.Elapsed >= item.AnimationDuration + item.FadeDuration)
                {
                    activeEnemyDeathVfx.RemoveAt(i);
                    ReleaseEnemyDeathVfx(item);
                }
            }

            SortEnemyDeathViewsBelowLivingEnemies();
        }

        private static void ApplyEnemyDeathVfx(EnemyDeathVfxItem item)
        {
            if (item == null || item.Image == null || item.Frames == null || item.Frames.Length == 0)
            {
                return;
            }

            float alpha;
            if (item.AnimationDuration > 0f && item.Elapsed < item.AnimationDuration)
            {
                var animationProgress = Mathf.Clamp01(item.Elapsed / Mathf.Max(0.01f, item.AnimationDuration));
                var frameIndex = Mathf.Min(
                    item.Frames.Length - 1,
                    Mathf.FloorToInt(animationProgress * item.Frames.Length));
                item.Image.sprite = item.Frames[frameIndex];
                alpha = 1f;
            }
            else
            {
                item.Image.sprite = item.Frames[item.Frames.Length - 1];
                var fadeProgress = Mathf.Clamp01(
                    (item.Elapsed - item.AnimationDuration) / Mathf.Max(0.01f, item.FadeDuration));
                alpha = 1f - fadeProgress;
            }

            var color = Color.white;
            if (item.Elapsed < item.HitFlashDuration)
            {
                var flashProgress = Mathf.Clamp01(item.Elapsed / Mathf.Max(0.01f, item.HitFlashDuration));
                color = Color.Lerp(
                    Color.white,
                    WaveSystem.HIT_FLASH_COLOR,
                    item.HitFlashStrength * (1f - flashProgress));
            }

            color.a = alpha;
            item.Image.color = color;
        }

        private void SortEnemyDeathViewsBelowLivingEnemies()
        {
            if (activeUiRoot == null || activeEnemyDeathVfx.Count == 0)
            {
                return;
            }

            var firstLivingEnemyIndex = activeUiRoot.childCount;
            for (var i = 0; i < activeUiRoot.childCount; i++)
            {
                var child = activeUiRoot.GetChild(i);
                var pooled = child != null ? child.GetComponent<PooledView>() : null;
                if (child != null
                    && child.gameObject.activeSelf
                    && pooled != null
                    && pooled.Kind == PooledViewKind.Enemy)
                {
                    firstLivingEnemyIndex = i;
                    break;
                }
            }

            if (firstLivingEnemyIndex >= activeUiRoot.childCount && enemyOverlayRoot != null)
            {
                firstLivingEnemyIndex = enemyOverlayRoot.GetSiblingIndex();
            }

            for (var i = 0; i < activeEnemyDeathVfx.Count; i++)
            {
                var view = activeEnemyDeathVfx[i].View;
                if (view == null || !view.activeSelf || view.transform.parent != activeUiRoot)
                {
                    continue;
                }

                var targetIndex = Mathf.Clamp(firstLivingEnemyIndex + i, 0, activeUiRoot.childCount - 1);
                view.transform.SetSiblingIndex(targetIndex);
            }
        }

        private void ReleaseEnemyDeathVfx(EnemyDeathVfxItem item)
        {
            if (item == null || item.View == null)
            {
                return;
            }

            if (item.Image != null)
            {
                item.Image.sprite = null;
                item.Image.color = Color.white;
                item.Image.raycastTarget = false;
                item.Image.enabled = false;
            }

            item.View.SetActive(false);
            item.View.transform.SetParent(inactiveRoot, false);
            combatImagePool.Enqueue(item.View);
        }

        private void ClearEnemyDeathVfx()
        {
            for (var i = activeEnemyDeathVfx.Count - 1; i >= 0; i--)
            {
                ReleaseEnemyDeathVfx(activeEnemyDeathVfx[i]);
            }

            activeEnemyDeathVfx.Clear();
        }

        private Sprite[] GetEnemyDeathSprites(EnemyArchetype archetype)
        {
            switch (archetype)
            {
                case EnemyArchetype.Runner:
                    LoadEnemyDeathSprites(ref squirrelDeathSprites, "squirrel", SquirrelDeathFrameCount);
                    return squirrelDeathSprites;
                case EnemyArchetype.Brute:
                    LoadEnemyDeathSprites(ref raccoonDeathSprites, "raccoon", RaccoonDeathFrameCount);
                    return raccoonDeathSprites;
                case EnemyArchetype.Boss:
                    LoadEnemyDeathSprites(ref coyoteDeathSprites, "coyote", CoyoteDeathFrameCount);
                    return coyoteDeathSprites;
                default:
                    LoadEnemyDeathSprites(ref pigeonDeathSprites, "pigeon", PigeonDeathFrameCount);
                    return pigeonDeathSprites;
            }
        }

        private static void LoadEnemyDeathSprites(ref Sprite[] frames, string resourceName, int frameCount)
        {
            if (frames == null || frames.Length != frameCount)
            {
                frames = new Sprite[frameCount];
            }

            for (var i = 0; i < frames.Length; i++)
            {
                if (frames[i] == null)
                {
                    frames[i] = Resources.Load<Sprite>(
                        "EnemyDeath/" + resourceName + "/enemy_" + resourceName + "_death_f" + (i + 1).ToString("00"));
                }
            }
        }

        private static bool HasAllEnemyDeathFrames(Sprite[] frames, int expectedCount)
        {
            if (frames == null || frames.Length != expectedCount)
            {
                return false;
            }

            for (var i = 0; i < frames.Length; i++)
            {
                if (frames[i] == null)
                {
                    return false;
                }
            }

            return true;
        }

        internal static int GetEnemyDeathFrameCount(EnemyArchetype archetype)
        {
            switch (archetype)
            {
                case EnemyArchetype.Runner:
                    return SquirrelDeathFrameCount;
                case EnemyArchetype.Brute:
                    return RaccoonDeathFrameCount;
                case EnemyArchetype.Boss:
                    return CoyoteDeathFrameCount;
                default:
                    return PigeonDeathFrameCount;
            }
        }

        internal static float GetEnemyDeathNominalDuration(EnemyArchetype archetype, int variant)
        {
            return GetEnemyDeathAnimationDuration(archetype, variant) + DEATH_FADE_DURATION;
        }

        internal static float GetEnemyDeathAnimationDuration(EnemyArchetype archetype, int variant)
        {
            return GetEnemyDeathFrameCount(archetype) / DEATH_ANIM_FPS
                * GetEnemyDeathTierMultiplier(variant);
        }

        internal static float GetEnemyDeathTierMultiplier(int variant)
        {
            if (variant >= 2)
            {
                return DEATH_BOSS_TIME_MULTIPLIER;
            }

            return variant == 1 ? DEATH_BRUTE_TIME_MULTIPLIER : 1f;
        }

        internal static float GetEnemyDeathEffectiveDuration(
            EnemyArchetype archetype,
            int variant,
            int gameSpeed,
            bool reducedMotion)
        {
            var nominalDuration = reducedMotion
                ? DEATH_FADE_DURATION
                : GetEnemyDeathNominalDuration(archetype, variant);
            return ReadableDuration(nominalDuration, MIN_READABLE_TEXT, gameSpeed);
        }



        /// <summary>기지 피격 연출(유형 12). 위치는 성벽 크레스트, 강도는 잃은 HP 비율에 비례한다.</summary>
        private void PlayBaseHitImpact(Vector2 crestWorldPosition, float magnitude, int leakDamage)
        {
            if (activeUiRoot == null || !EnsureCombatParticleSystems()) return;

            var particles = GetImpactParticles(TowerImpactVfxKind.Splash);
            if (particles == null) return;

            var reducedMotion = SaveManager.LoadReducedMotion();
            ScheduleImpact(new PendingImpactVfx
            {
                ParticleSystem = particles,
                Position = UiToWorldPosition(WorldToUiPosition(crestWorldPosition)),
                Color = BASE_HIT_IMPACT_COLOR,
                Size = BASE_HIT_IMPACT_SIZE * GetBaseHitMagnitudeGain(magnitude),
                Lifetime = ReadableDuration(HIT_IMPACT_DURATION, MIN_READABLE_FLASH, GetGameSpeed()),
                Delay = 0f,
                Count = reducedMotion ? 1 : 2
            });

            ShowBaseHitNumber(crestWorldPosition, leakDamage);
        }

        private void ShowBaseHitNumber(Vector2 crestWorldPosition, int leakDamage)
        {
            if (activeUiRoot == null || leakDamage <= 0) return;

            var view = GetCombatTextView("BaseHitNumber");
            if (view == null) return;
            var rect = view.GetComponent<RectTransform>();
            var text = view.GetComponent<TextMeshProUGUI>();
            var outline = view.GetComponent<Outline>();
            if (rect == null || text == null || outline == null)
            {
                Debug.LogError("[ObjectPoolManager] CombatDamageText prefab is missing RectTransform, TextMeshProUGUI, or Outline.");
                return;
            }

            var start = WorldToUiPosition(crestWorldPosition) + DamageNumberBaseOffset;
            var end = start + new Vector2(0f, 72f);
            text.text = FormatBaseHitDamage(leakDamage);
            text.fontSize = damageNumberBaseFontSize;
            text.color = BASE_HIT_NUM_COLOR;
            outline.effectDistance = new Vector2(2.5f, -2.5f);

            rect.anchoredPosition = start;
            rect.sizeDelta = DAMAGE_NUM_BASE_BOX_SIZE;
            AddCombatVfx(view, rect, text, text, start, end, rect.sizeDelta, rect.sizeDelta, BASE_HIT_NUM_COLOR,
                ReadableDuration(DAMAGE_NUM_DURATION, MIN_READABLE_TEXT, GetGameSpeed()), true, false, true);
        }

        internal static float GetBaseHitMagnitudeGain(float magnitude)
        {
            return 1f + Mathf.Min(Mathf.Max(0f, magnitude), BASE_HIT_MAGNITUDE_CAP) * BASE_HIT_MAGNITUDE_GAIN;
        }

        internal static string FormatBaseHitDamage(int leakDamage)
        {
            return "-" + Mathf.Max(0, leakDamage);
        }

        private void EmitUpgradeBurst(Vector2 worldPosition, GameObject towerView)
        {
            if (!EnsureCombatParticleSystems() || upgradeBurstParticles == null) return;
            var position = UiToWorldPosition(WorldToUiPosition(worldPosition));
            var color = GetTowerVfxColor(towerView);
            ScheduleImpact(new PendingImpactVfx
            {
                ParticleSystem = upgradeBurstParticles,
                Position = position,
                Color = color,
                Size = 0.95f,
                Lifetime = UPGRADE_VFX_DURATION,
                Delay = 0f
            });

            if (SaveManager.LoadReducedMotion()) return;
            var glow = color;
            glow.a = 0.45f;
            ScheduleImpact(new PendingImpactVfx
            {
                ParticleSystem = upgradeBurstParticles,
                Position = position,
                Color = glow,
                Size = 1.5f,
                Lifetime = UPGRADE_VFX_DURATION * 0.8f,
                Delay = UPGRADE_GLOW_DELAY
            });
        }

        private void EmitSpawnPop(Vector2 worldPosition, TowerFaction faction, GameObject towerView)
        {
            if (!EnsureCombatParticleSystems() || spawnPopParticles == null) return;
            var position = UiToWorldPosition(WorldToUiPosition(worldPosition));
            var color = GetTowerVfxColor(towerView);
            ScheduleImpact(new PendingImpactVfx
            {
                ParticleSystem = spawnPopParticles,
                Position = position,
                Color = color,
                Size = 1.1f,
                Lifetime = SPAWN_ANIM_SEC,
                Delay = 0f
            });

            if (SaveManager.LoadReducedMotion()) return;
            var signatureParticles = GetParticleSystemById(GetImpactVfxId(faction));
            if (signatureParticles == null) return;
            ScheduleImpact(new PendingImpactVfx
            {
                ParticleSystem = signatureParticles,
                Position = position,
                Color = color,
                Size = 0.5f,
                Lifetime = SPAWN_ANIM_SEC * 0.7f,
                Delay = UPGRADE_GLOW_DELAY
            });
        }

        public void PlayTierBadgePulse(GameObject towerView)
        {
            if (towerView == null || SaveManager.LoadReducedMotion()) return;
            var pooled = towerView.GetComponent<PooledView>();
            var labelTransform = GetTierBadgeTransform(pooled);
            if (labelTransform == null) return;

            for (var i = 0; i < activeTierBadgePulses.Count; i++)
            {
                if (activeTierBadgePulses[i].View != towerView) continue;
                activeTierBadgePulses[i].Elapsed = 0f;
                labelTransform.localScale = Vector3.one;
                return;
            }

            labelTransform.localScale = Vector3.one;
            activeTierBadgePulses.Add(new TierBadgePulseItem
            {
                View = towerView,
                LabelTransform = labelTransform,
                Elapsed = 0f
            });
        }

        private void UpdateTierBadgePulses(float deltaTime)
        {
            deltaTime = Mathf.Max(0f, deltaTime);
            for (var i = activeTierBadgePulses.Count - 1; i >= 0; i--)
            {
                var pulse = activeTierBadgePulses[i];
                if (pulse.View == null || pulse.LabelTransform == null)
                {
                    activeTierBadgePulses.RemoveAt(i);
                    continue;
                }

                pulse.Elapsed += deltaTime;
                var t = Mathf.Clamp01(pulse.Elapsed / BADGE_PULSE_DURATION);
                var scale = 1f + (BADGE_PULSE_SCALE - 1f) * Mathf.Sin(t * Mathf.PI);
                pulse.LabelTransform.localScale = Vector3.one * scale;
                if (t < 1f) continue;
                pulse.LabelTransform.localScale = Vector3.one;
                activeTierBadgePulses.RemoveAt(i);
            }
        }

        private void StopTierBadgePulse(GameObject view, PooledView pooled)
        {
            for (var i = activeTierBadgePulses.Count - 1; i >= 0; i--)
            {
                if (activeTierBadgePulses[i].View == view)
                {
                    activeTierBadgePulses.RemoveAt(i);
                }
            }

            var labelTransform = GetTierBadgeTransform(pooled);
            if (labelTransform != null) labelTransform.localScale = Vector3.one;
        }

        private static Transform GetTierBadgeTransform(PooledView pooled)
        {
            if (pooled == null) return null;
            if (pooled.UiLabel != null) return pooled.UiLabel.transform;
            return pooled.Label != null ? pooled.Label.transform : null;
        }

        private void EmitFireFlash(Vector2 worldPosition, GameObject towerView)
        {
            if (!EnsureCombatParticleSystems()) return;
            var pooled = towerView != null ? towerView.GetComponent<PooledView>() : null;
            var particles = ResolveFlashParticles(pooled);
            if (particles == null) return;
            var emit = new ParticleSystem.EmitParams
            {
                position = UiToWorldPosition(GetFireFlashUiPosition(worldPosition, pooled)),
                startLifetime = ReadableDuration(MUZZLE_FLASH_DURATION, MIN_READABLE_FLASH, GetGameSpeed()),
                startSize = MUZZLE_FLASH_SIZE,
                rotation = pooled != null ? pooled.FireFlashRotation : 0f
            };
            particles.Emit(emit, 1);
        }

        private void ScheduleImpact(PendingImpactVfx pending)
        {
            if (pending.Delay <= 0f) EmitImpact(pending);
            else pendingImpacts.Add(pending);
        }

        private void UpdatePendingCombatParticles(float deltaTime)
        {
            deltaTime = Mathf.Max(0f, deltaTime);
            for (var i = pendingProjectiles.Count - 1; i >= 0; i--)
            {
                var pending = pendingProjectiles[i];
                pending.Delay -= deltaTime;
                if (pending.Delay > 0f) { pendingProjectiles[i] = pending; continue; }
                pendingProjectiles.RemoveAt(i);
                EmitProjectile(pending);
            }
            for (var i = pendingImpacts.Count - 1; i >= 0; i--)
            {
                var pending = pendingImpacts[i];
                pending.Delay -= deltaTime;
                if (pending.Delay > 0f) { pendingImpacts[i] = pending; continue; }
                pendingImpacts.RemoveAt(i);
                EmitImpact(pending);
            }
        }

        private void EmitProjectile(PendingProjectileVfx pending)
                {
                    if (pending.ParticleSystem == null) return;
                    ReserveProjectileSlot();
                    var duration = pending.Duration > 0f ? pending.Duration : PROJECTILE_FLIGHT_TIME;
                    duration = Mathf.Max(0.01f, duration);
                    var delta = pending.End - pending.Start;
                    var emit = new ParticleSystem.EmitParams
                    {
                        position = pending.Start,
                        velocity = delta / duration,
                        startColor = pending.Color,
                        startLifetime = duration,
                        startSize = pending.Size,
                        rotation = GetProjectileRotationDegrees(delta),
                        angularVelocity = pending.Rotate && pending.ParticleSystem == pebbleParticles ? 360f : 0f
                    };
                    pending.ParticleSystem.Emit(emit, 1);
                }

        private static void EmitImpact(PendingImpactVfx pending)
        {
            if (pending.ParticleSystem == null) return;
            var emit = new ParticleSystem.EmitParams
            {
                position = pending.Position,
                startColor = pending.Color,
                startLifetime = pending.Lifetime,
                startSize = pending.Size
            };
            pending.ParticleSystem.Emit(emit, Mathf.Max(1, pending.Count));
        }

        private void ReserveProjectileSlot()
        {
            var activeCount = (pebbleParticles != null ? pebbleParticles.particleCount : 0) + (bulletParticles != null ? bulletParticles.particleCount : 0);
            if (activeCount < PROJECTILE_MAX_ACTIVE) return;
            var pebbleRemaining = FindOldestRemainingLifetime(pebbleParticles, out var pebbleIndex);
            var bulletRemaining = FindOldestRemainingLifetime(bulletParticles, out var bulletIndex);
            if (pebbleIndex >= 0 && (bulletIndex < 0 || pebbleRemaining <= bulletRemaining)) RemoveParticleAt(pebbleParticles, pebbleIndex);
            else if (bulletIndex >= 0) RemoveParticleAt(bulletParticles, bulletIndex);
        }

        private float FindOldestRemainingLifetime(ParticleSystem particles, out int oldestIndex)
        {
            oldestIndex = -1;
            if (particles == null) return float.PositiveInfinity;
            var count = particles.GetParticles(projectileCullBuffer);
            var remaining = float.PositiveInfinity;
            for (var i = 0; i < count; i++)
            {
                if (projectileCullBuffer[i].remainingLifetime >= remaining) continue;
                remaining = projectileCullBuffer[i].remainingLifetime;
                oldestIndex = i;
            }
            return remaining;
        }

        private void RemoveParticleAt(ParticleSystem particles, int index)
        {
            if (particles == null || index < 0) return;
            var count = particles.GetParticles(projectileCullBuffer);
            if (index >= count) return;
            projectileCullBuffer[index] = projectileCullBuffer[count - 1];
            particles.SetParticles(projectileCullBuffer, count - 1);
        }

        private bool EnsureCombatParticleSystems()
        {
            EnsureCombatVfxRoot();
            InstantiateRequiredParticleSystem(ref pebbleParticles, ref alleyPebbleParticlesPrefab, AlleyPebbleParticlesPrefabResourcePath);
            InstantiateRequiredParticleSystem(ref bulletParticles, ref sniperBulletParticlesPrefab, SniperBulletParticlesPrefabResourcePath);
            InstantiateRequiredParticleSystem(ref muzzleParticles, ref towerMuzzleParticlesPrefab, TowerMuzzleParticlesPrefabResourcePath);
            InstantiateRequiredParticleSystem(ref impactShardParticles, ref impactShardParticlesPrefab, ImpactShardParticlesPrefabResourcePath);
            InstantiateRequiredParticleSystem(ref impactPierceParticles, ref impactPierceParticlesPrefab, ImpactPierceParticlesPrefabResourcePath);
            InstantiateRequiredParticleSystem(ref impactSplashParticles, ref impactSplashParticlesPrefab, ImpactSplashParticlesPrefabResourcePath);
            InstantiateRequiredParticleSystem(ref critParticles, ref critImpactParticlesPrefab, CritImpactParticlesPrefabResourcePath);
            InstantiateRequiredParticleSystem(ref upgradeBurstParticles, ref upgradeBurstParticlesPrefab, UpgradeBurstParticlesPrefabResourcePath);
            InstantiateRequiredParticleSystem(ref spawnPopParticles, ref spawnPopParticlesPrefab, SpawnPopParticlesPrefabResourcePath);

            combatParticleSystemsById.Clear();
            if (pebbleParticles != null) combatParticleSystemsById["pebble"] = pebbleParticles;
            if (bulletParticles != null) combatParticleSystemsById["bullet"] = bulletParticles;
            if (impactShardParticles != null) combatParticleSystemsById["shard"] = impactShardParticles;
            if (impactSplashParticles != null) combatParticleSystemsById["splash"] = impactSplashParticles;
            if (impactPierceParticles != null) combatParticleSystemsById["pierce"] = impactPierceParticles;
            if (muzzleParticles != null) combatParticleSystemsById["muzzle"] = muzzleParticles;

            return pebbleParticles != null && bulletParticles != null && muzzleParticles != null
                && impactShardParticles != null && impactPierceParticles != null
                && impactSplashParticles != null && critParticles != null
                && upgradeBurstParticles != null && spawnPopParticles != null;
        }

        private ParticleSystem GetParticleSystemById(string particleSystemId)
        {
            if (string.IsNullOrWhiteSpace(particleSystemId))
            {
                return null;
            }

            if (combatParticleSystemsById.TryGetValue(particleSystemId, out var particles))
            {
                return particles;
            }

            Debug.LogError("[ObjectPoolManager] Unknown tower particle VFX id '" + particleSystemId
                + "'. Expected one of: pebble, bullet, shard, splash, pierce, muzzle, or empty.");
            return null;
        }

        private ParticleSystem ResolveFlashParticles(PooledView pooled)
        {
            var particleSystemId = "muzzle";
            if (pooled != null)
            {
                var definition = FindTowerDefinition(pooled.TowerFaction);
                if (definition != null && !string.IsNullOrWhiteSpace(definition.FireFlashVfxId))
                {
                    particleSystemId = definition.FireFlashVfxId;
                }
            }

            return GetParticleSystemById(particleSystemId);
        }

        private string GetProjectileVfxId(TowerFaction faction)
        {
            var definition = FindTowerDefinition(faction);
            if (definition != null && !string.IsNullOrWhiteSpace(definition.ProjectileVfxId))
            {
                return definition.ProjectileVfxId;
            }

            if (faction == TowerFaction.Alley)
            {
                return "pebble";
            }

            return faction == TowerFaction.Sniper ? "bullet" : string.Empty;
        }

        private string GetImpactVfxId(TowerFaction faction)
        {
            var definition = FindTowerDefinition(faction);
            if (definition != null && !string.IsNullOrWhiteSpace(definition.ImpactVfxId))
            {
                return definition.ImpactVfxId;
            }

            if (faction == TowerFaction.Sniper)
            {
                return "bullet";
            }

            return faction == TowerFaction.Witch ? "splash" : string.Empty;
        }

        private GameObject FindActiveTowerView(TowerFaction faction, Vector2 worldPosition)
        {
            var targetUiPosition = WorldToUiPosition(worldPosition);
            for (var i = activeTowerViews.Count - 1; i >= 0; i--)
            {
                var pooled = activeTowerViews[i];
                if (pooled == null)
                {
                    activeTowerViews.RemoveAt(i);
                    continue;
                }

                if (pooled.TowerFaction == faction
                    && pooled.RectTransform != null
                    && (pooled.RectTransform.anchoredPosition - targetUiPosition).sqrMagnitude <= 1f)
                {
                    return pooled.gameObject;
                }
            }

            return null;
        }

        private void EnsureCombatVfxRoot()
        {
            if (combatVfxRoot != null) return;
            var existing = transform.Find(CombatVfxRootName);
            if (existing == null)
            {
                var root = new GameObject(CombatVfxRootName);
                root.transform.SetParent(transform, false);
                existing = root.transform;
            }
            combatVfxRoot = existing;
        }

        private void InstantiateRequiredParticleSystem(ref ParticleSystem particles, ref GameObject cachedPrefab, string resourcePath)
        {
            if (particles != null)
            {
                return;
            }

            var prefab = LoadRequiredCombatPrefab(ref cachedPrefab, resourcePath);
            if (prefab == null)
            {
                return;
            }

            var view = Instantiate(prefab);
            view.name = prefab.name;
            particles = view.GetComponent<ParticleSystem>();
            if (particles == null)
            {
                Debug.LogError("[ObjectPoolManager] Combat particle prefab at Resources/" + resourcePath + ".prefab must contain a ParticleSystem.");
                Destroy(view);
                return;
            }

            view.transform.SetParent(combatVfxRoot, false);
        }





        private ParticleSystem GetImpactParticles(TowerImpactVfxKind kind)
        {
            switch (kind)
            {
                case TowerImpactVfxKind.Shard: return impactShardParticles;
                case TowerImpactVfxKind.Pierce: return impactPierceParticles;
                default: return impactSplashParticles;
            }
        }

        internal static float GetProjectileRotationDegrees(Vector2 delta)
        {
            return -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
        }

        private static Vector2 GetFireFlashUiPosition(Vector2 worldPosition, PooledView pooled)
        {
            var uiPosition = WorldToUiPosition(worldPosition);
            var anchor = pooled != null ? pooled.MuzzleAnchor : null;
            var towerRect = pooled != null ? pooled.RectTransform : null;
            if (anchor != null && towerRect != null)
            {
                uiPosition += (Vector2)towerRect.InverseTransformPoint(anchor.position);
            }

            return uiPosition;
        }

        private static Color GetTowerVfxColor(GameObject towerView)
        {
            var pooled = towerView != null ? towerView.GetComponent<PooledView>() : null;
            return pooled != null ? pooled.VfxColor : Color.white;
        }

        private void ClearCombatParticles()
        {
            pendingProjectiles.Clear();
            pendingImpacts.Clear();
            pebbleParticles?.Clear(true);
            bulletParticles?.Clear(true);
            muzzleParticles?.Clear(true);
            impactShardParticles?.Clear(true);
            impactPierceParticles?.Clear(true);
            impactSplashParticles?.Clear(true);
            critParticles?.Clear(true);
            upgradeBurstParticles?.Clear(true);
            spawnPopParticles?.Clear(true);
        }

        private void AddCombatVfx(
            GameObject view,
            RectTransform rect,
            Graphic graphic,
            TextMeshProUGUI text,
            Vector2 start,
            Vector2 end,
            Vector2 startSize,
            Vector2 endSize,
            Color startColor,
            float duration,
            bool move,
            bool resize,
            bool textItem,
            float delay = 0f,
            Vector2? control = null,
            bool arc = false,
            bool fade = true,
            CurrencyVfxKind currencyKind = CurrencyVfxKind.None,
            bool twoLeg = false,
            Vector2 legBreak = default,
            Vector2 legBreakControl = default,
            float legBreakDuration = 0f)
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
                CurrencyKind = currencyKind,
                TwoLeg = twoLeg,
                LegBreak = legBreak,
                LegBreakControl = legBreakControl,
                LegBreakDuration = Mathf.Clamp(legBreakDuration, 0f, Mathf.Max(0.01f, duration))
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
            var definition = FindTowerDefinition(faction);
            var prefabId = definition != null && !string.IsNullOrWhiteSpace(definition.PrefabId)
                ? definition.PrefabId
                : faction + "Tower";
            if (towerPrefabsById.TryGetValue(prefabId, out var cachedPrefab))
            {
                return cachedPrefab;
            }

            var resourcePath = "Towers/FactionPrefabs/" + prefabId;
            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                Debug.LogError("[ObjectPoolManager] Tower prefab id '" + prefabId + "' was not found at Resources/" + resourcePath + ".prefab.");
                return null;
            }

            towerPrefabsById[prefabId] = prefab;
            return prefab;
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
                    if (item.TwoLeg && item.Elapsed < item.LegBreakDuration)
                    {
                        var t1 = Mathf.Clamp01(item.Elapsed / item.LegBreakDuration);
                        item.RectTransform.anchoredPosition =
                            QuadraticBezier(item.Start, item.LegBreakControl, item.LegBreak, t1);
                    }
                    else if (item.TwoLeg)
                    {
                        var leg2Duration = Mathf.Max(0.01f, item.Duration - item.LegBreakDuration);
                        var t2 = Mathf.Clamp01((item.Elapsed - item.LegBreakDuration) / leg2Duration);
                        var eased2 = 1f - Mathf.Pow(1f - t2, 2f);
                        item.RectTransform.anchoredPosition =
                            QuadraticBezier(item.LegBreak, item.Control, item.End, eased2);
                    }
                    else
                    {
                        item.RectTransform.anchoredPosition = item.Arc
                            ? QuadraticBezier(item.Start, item.Control, item.End, eased)
                            : Vector2.Lerp(item.Start, item.End, eased);
                    }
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

        private Sprite LoadCurseMarkSprite()
        {
            if (!curseMarkSpriteLoadAttempted)
            {
                curseMarkSprite = Resources.Load<Sprite>(CurseMarkSpriteResourcePath);
                curseMarkSpriteLoadAttempted = true;
            }

            return curseMarkSprite;
        }

        private Sprite LoadFieldSprite()
        {
            if (!fieldSpriteLoadAttempted)
            {
                fieldSprite = Resources.Load<Sprite>(FieldSpriteResourcePath);
                fieldSpriteLoadAttempted = true;
                if (fieldSprite == null)
                {
                    Debug.LogError("[ObjectPoolManager] Missing field sprite at Resources/" + FieldSpriteResourcePath);
                }
            }

            return fieldSprite;
        }


        private GameObject GetRuleMarkerView(int index, string viewName)
                {
                    while (ruleMarkerViews.Count <= index)
                    {
                        var prefab = LoadRequiredCombatPrefab(ref ruleBoardMarkerPrefab, RuleBoardMarkerPrefabResourcePath);
                        if (prefab == null) break;
                        var view = Instantiate(prefab);
                        view.transform.SetParent(activeUiRoot, false);
                        if (view.GetComponent<Canvas>() == null || view.GetComponent<Image>() == null
                            || view.GetComponentInChildren<TextMeshProUGUI>(true) == null)
                        {
                            Debug.LogError("[ObjectPoolManager] RuleBoardMarker prefab is missing Canvas, Image, or Text child.");
                            ChaosVisuals.DestroyView(view);
                            break;
                        }

                        view.SetActive(false);
                        ruleMarkerViews.Add(view);
                    }

                    if (index < 0 || index >= ruleMarkerViews.Count) return null;
                    var marker = ruleMarkerViews[index];
                    marker.name = viewName;
                    marker.transform.SetParent(activeUiRoot, false);
                    marker.transform.SetAsLastSibling();
                    marker.SetActive(true);
                    return marker;
                }

        private static void ApplyRuleImageMarker(GameObject marker, Vector2 position, float size, Color color, Sprite sprite)
                {
                    if (marker == null) return;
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
                    }

                    if (text != null) text.enabled = false;
                }

        private static void ApplyRuleTextMarker(GameObject marker, Vector2 position, string value, Color color)
                {
                    if (marker == null) return;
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
                    }

                    if (text != null)
                    {
                        text.enabled = true;
                        text.text = value;
                        text.fontSize = 42f;
                        text.color = color;
                    }
                }

        private GameObject GetCombatImageView(string viewName)
                {
                    GameObject view;
                    if (combatImagePool.Count > 0)
                    {
                        view = combatImagePool.Dequeue();
                    }
                    else
                    {
                        var prefab = LoadRequiredCombatPrefab(ref combatVfxImagePrefab, CombatVfxImagePrefabResourcePath);
                        if (prefab == null) return null;
                        view = Instantiate(prefab);
                    }

                    view.name = viewName;
                    view.transform.SetParent(activeUiRoot, false);
                    view.transform.localScale = Vector3.one;
                    view.SetActive(true);
                    return view;
                }

        private GameObject GetCombatTextView(string viewName)
                {
                    GameObject view;
                    if (combatTextPool.Count > 0)
                    {
                        view = combatTextPool.Dequeue();
                    }
                    else
                    {
                        var prefab = GetCombatDamageTextPrefab();
                        if (prefab == null) return null;
                        view = Instantiate(prefab);
                    }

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

            if (pooled.UiLabel != null)
            {
                pooled.UiLabel.gameObject.SetActive(false);
                pooled.UiLabel.text = string.Empty;
                pooled.UiLabel.fontSize = 20f;
                if (pooled.Kind == PooledViewKind.Tower) ApplyTowerLevelLabelStyle(pooled.UiLabel);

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


        private void AddCurrencyText(
            string viewName,
            string value,
            Vector2 start,
            Vector2 control,
            Vector2 end,
            float duration,
            float delay = 0f,
            bool twoLeg = false,
            Vector2 legBreak = default,
            Vector2 legBreakControl = default,
            float legBreakDuration = 0f)
        {
            var view = GetCombatTextView(viewName);
            if (view == null) return;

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
            text.color = color;
            rect.anchoredPosition = start;
            rect.sizeDelta = new Vector2(132f, 64f);
            rect.localRotation = Quaternion.identity;
            AddCombatVfx(view, rect, text, text, start, end, rect.sizeDelta, rect.sizeDelta, color,
                ReadableDuration(duration, MIN_READABLE_TEXT, GetGameSpeed()), true, false, true,
                delay: delay, control: control, arc: true, fade: false, currencyKind: CurrencyVfxKind.GoldText,
                twoLeg: twoLeg, legBreak: legBreak, legBreakControl: legBreakControl, legBreakDuration: legBreakDuration);
        }

        private void AddCurrencyTextStatic(string viewName, string value, Vector2 position)
        {
            var view = GetCombatTextView(viewName);
            if (view == null) return;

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
            text.color = color;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(132f, 64f);
            rect.localRotation = Quaternion.identity;
            AddCombatVfx(view, rect, text, text, position, position, rect.sizeDelta, rect.sizeDelta, color,
                ReadableDuration(CURRENCY_FLIGHT_DURATION, MIN_READABLE_TEXT, GetGameSpeed()), false, false, true, fade: true, currencyKind: CurrencyVfxKind.GoldText);
        }


        private void AddCurrencyImage(
            string viewName,
            Sprite sprite,
            Vector2 start,
            Vector2 control,
            Vector2 end,
            Vector2 size,
            float duration,
            CurrencyVfxKind kind,
            float delay = 0f,
            bool twoLeg = false,
            Vector2 legBreak = default,
            Vector2 legBreakControl = default,
            float legBreakDuration = 0f)
        {
            if (sprite == null)
            {
                return;
            }

            var view = GetCombatImageView(viewName);
            if (view == null) return;

            if (currencyVfxRoot != null)
            {
                view.transform.SetParent(currencyVfxRoot, false);
            }

            var rect = view.GetComponent<RectTransform>();
            var image = view.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            rect.anchoredPosition = start;
            rect.sizeDelta = size;
            rect.localRotation = Quaternion.identity;
            AddCombatVfx(view, rect, image, null, start, end, size, size, Color.white,
                ReadableDuration(duration, MIN_READABLE_TEXT, GetGameSpeed()), true, false, false,
                delay: delay, control: control, arc: true, fade: false, currencyKind: kind,
                twoLeg: twoLeg, legBreak: legBreak, legBreakControl: legBreakControl, legBreakDuration: legBreakDuration);
        }


        private void PlayBellDrop(Vector2 worldPosition)
        {
            var start = WorldToUiPosition(worldPosition) + new Vector2(UnityEngine.Random.Range(-40f, 40f), 0f);
            var end = currencyBellHudAnchor;
            var control = CurrencyControlPoint(start, end, CurrencyBellArcHeight);
            AddCurrencyImage("SilverBellDropIcon", currencyBellIcon, start, control, end, new Vector2(44f, 54f),
                CURRENCY_FLIGHT_DURATION * CurrencyBellDurationMultiplier, CurrencyVfxKind.BellIcon);
        }


        internal static int GoldCoinCount(int amount)
        {
            if (amount <= 0) return 0;
            var steps = Mathf.CeilToInt(amount / (float)COIN_AMOUNT_STEP);
            return Mathf.Clamp(2 + steps, COIN_COUNT_MIN, COIN_COUNT_MAX);
        }

internal static int SettlementGoldCoinCount(float intensity)
        {
            if (intensity <= 0f) return 0;
            return Mathf.Clamp(
                Mathf.CeilToInt(Mathf.Clamp01(intensity) * CURRENCY_DROP_MAX_ACTIVE),
                1,
                CURRENCY_DROP_MAX_ACTIVE);
        }


        private void PlayGoldDrop(Vector2 worldPosition, int amount)
        {
            var origin = WorldToUiPosition(worldPosition);
            var end = currencyGoldHudAnchor;
            var total = COIN_HOP_DURATION + CURRENCY_FLIGHT_DURATION;

            if (SaveManager.LoadReducedMotion())
            {
                AddCurrencyTextStatic("GoldDropAmount", $"+{amount}", origin);
                return;
            }

            var count = GoldCoinCount(amount);
            for (var i = 0; i < count; i++)
            {
                var spread = count == 1 ? 0.5f : i / (float)(count - 1);
                var landX = Mathf.Lerp(-COIN_SCATTER_X, COIN_SCATTER_X, spread)
                            + UnityEngine.Random.Range(-6f, 6f);
                var land = origin + new Vector2(landX, -COIN_SCATTER_FALL);
                var hopControl = origin + new Vector2(landX * 0.5f, COIN_HOP_HEIGHT);
                var absorbControl = CurrencyControlPoint(land, end, CURRENCY_ARC_HEIGHT);

                AddCurrencyImage("GoldDropIcon", currencyGoldIcon, origin, absorbControl, end,
                    COIN_ICON_SIZE, total, CurrencyVfxKind.GoldIcon,
                    delay: i * COIN_STAGGER,
                    twoLeg: true, legBreak: land, legBreakControl: hopControl,
                    legBreakDuration: COIN_HOP_DURATION);
            }

            var textStart = origin + new Vector2(38f, 0f);
            var textLand = textStart + new Vector2(0f, 26f);
            AddCurrencyText("GoldDropAmount", $"+{amount}", textStart,
                CurrencyControlPoint(textLand, end, CURRENCY_ARC_HEIGHT), end, total,
                twoLeg: true, legBreak: textLand,
                legBreakControl: textStart + new Vector2(0f, 13f),
                legBreakDuration: COIN_HOP_DURATION);
        }

public void PlaySettlementGoldFlight(int amount, float intensity)
        {
            if (activeUiRoot == null || !currencyHudAnchorsSet || amount <= 0 || intensity <= 0f)
            {
                return;
            }

            var origin = Vector2.zero;
            GameCueBus.Emit(CueKind.GoldBurst, origin);
            if (SaveManager.LoadReducedMotion())
            {
                AddCurrencyTextStatic("SettlementGoldAmount", $"+{amount:N0}", origin);
                return;
            }

            var count = SettlementGoldCoinCount(intensity);
            for (var i = 0; i < count; i++)
            {
                var centeredIndex = i - (count - 1) * 0.5f;
                var start = origin + new Vector2(centeredIndex * 4f, Mathf.Abs(centeredIndex) * 1.5f);
                var control = CurrencyControlPoint(start, currencyGoldHudAnchor, CURRENCY_ARC_HEIGHT);
                AddCurrencyImage(
                    "SettlementGoldIcon",
                    currencyGoldIcon,
                    start,
                    control,
                    currencyGoldHudAnchor,
                    COIN_ICON_SIZE,
                    CURRENCY_FLIGHT_DURATION,
                    CurrencyVfxKind.GoldIcon,
                    delay: i * COIN_STAGGER);
            }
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
            GameCueBus.Emit(CueKind.GoldBurst, worldPosition);
            PlayGoldDrop(worldPosition, amount);
        }


        private void FlushPendingGoldIfReady()
        {
            if (pendingGold > 0 && GetUnscaledTime() >= goldFlushAt)
            {
                FlushPendingGold();
            }
        }


        private int GetGameSpeed()
        {
            return Mathf.Max(1, gameSpeedProvider != null ? gameSpeedProvider() : 1);
        }

        /// <summary>판독 연출(B 부류)의 실효 지속시간. scaled 타이머로 D를 세면 실시간은 D/S이므로,
        /// 실시간 하한 M을 보장하려면 scaled 길이를 M×S로 잡아야 한다. (§배속 규약)</summary>
        internal static float ReadableDuration(float nominal, float minRealtime, int gameSpeed)
        {
            return Mathf.Max(nominal, minRealtime * Mathf.Max(1, gameSpeed));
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


        internal void TickCombatVfxForTest(float deltaTime)
        {
            UpdateCombatVfx(deltaTime);
        }


        internal void SetUnscaledTimeProviderForTest(Func<float> provider)
        {
            unscaledTimeProvider = provider ?? (() => Time.unscaledTime);
        }

        internal void SetGameSpeedProviderForTest(Func<int> provider)
        {
            gameSpeedProvider = provider ?? (() => 1);
        }


        internal void SetUiRootForTest(RectTransform uiRoot)
        {
            ClearGroundShadows();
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
    

        private static float GetCritVisualScale(int critStacks)
        {
            if (critStacks >= 2) return CRIT_NUM_SCALE_STACKED;
            return critStacks > 0 ? CRIT_NUM_SCALE : 1f;
        }

        private void ShowCriticalImpact(Vector2 uiPosition, int critStacks, float delay)
        {
            if (critStacks <= 0 || !EnsureCombatParticleSystems() || critParticles == null) return;
            ScheduleImpact(new PendingImpactVfx
            {
                ParticleSystem = critParticles,
                Position = UiToWorldPosition(uiPosition),
                Color = CRIT_IMPACT_COLOR,
                Size = CRIT_IMPACT_BASE_SIZE * GetCritVisualScale(critStacks),
                Lifetime = ReadableDuration(HIT_IMPACT_DURATION, MIN_READABLE_FLASH, GetGameSpeed()),
                Delay = Mathf.Max(0f, delay)
            });
        }


        private GameObject LoadRequiredCombatPrefab(ref GameObject cachedPrefab, string resourcePath)
                {
                    if (cachedPrefab == null)
                    {
                        cachedPrefab = Resources.Load<GameObject>(resourcePath);
                        if (cachedPrefab == null)
                        {
                            Debug.LogError("[ObjectPoolManager] Missing combat prefab at Resources/" + resourcePath + ".prefab");
                        }
                    }

                    return cachedPrefab;
                }

        private GameObject GetCombatDamageTextPrefab()
        {
            var prefab = LoadRequiredCombatPrefab(ref combatDamageTextPrefab, CombatDamageTextPrefabResourcePath);
            if (prefab == null) return null;
            if (damageNumberBaseFontSize <= 0f)
            {
                var text = prefab.GetComponent<TextMeshProUGUI>();
                var outline = prefab.GetComponent<Outline>();
                if (text == null || outline == null || text.font == null || text.fontSize <= 0f)
                {
                    Debug.LogError("[ObjectPoolManager] CombatDamageText prefab must contain a configured TextMeshProUGUI, font, and Outline.");
                    return null;
                }

                damageNumberBaseFontSize = text.fontSize;
            }

            return prefab;
        }


        internal static Vector2 ExtendProjectileToUiEdge(Rect bounds, Vector2 start, Vector2 impact)
                {
                    var offset = impact - start;
                    var distance = offset.magnitude;
                    if (distance <= 0.001f) return impact;

                    var direction = offset / distance;
                    var boundaryDistance = float.PositiveInfinity;
                    if (direction.x > 0.0001f) boundaryDistance = Mathf.Min(boundaryDistance, (bounds.xMax - start.x) / direction.x);
                    else if (direction.x < -0.0001f) boundaryDistance = Mathf.Min(boundaryDistance, (bounds.xMin - start.x) / direction.x);
                    if (direction.y > 0.0001f) boundaryDistance = Mathf.Min(boundaryDistance, (bounds.yMax - start.y) / direction.y);
                    else if (direction.y < -0.0001f) boundaryDistance = Mathf.Min(boundaryDistance, (bounds.yMin - start.y) / direction.y);

                    if (float.IsInfinity(boundaryDistance) || boundaryDistance < 0f) boundaryDistance = distance;
                    return start + direction * (Mathf.Max(distance, boundaryDistance) + SNIPER_SCREEN_EXIT_PADDING);
                }
}
}
