using System;
using System.Collections.Generic;
using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    internal sealed class CombatRuleFeedback
    {
        private readonly Func<string, Sprite> augmentFamilySprite;
        private readonly Func<Canvas> canvasAccessor;
        private readonly Func<int, GameObject> findRuleCard;
        private readonly Func<GameLoopManager> managerAccessor;
        private readonly Action markOwnerDirty;
        private readonly Func<GameObject> rulePanelAccessor;
        private readonly Func<ChaosDiceUiSkin> skinAccessor;
        private readonly Func<Image> commanderPortraitImageAccessor;
        private Canvas canvas => canvasAccessor();
        private GameLoopManager manager => managerAccessor();
        private GameObject rulePanel => rulePanelAccessor();
        private ChaosDiceUiSkin skin => skinAccessor();
        private Image commanderPortraitImage => commanderPortraitImageAccessor();

        internal CombatRuleFeedback(
            Func<string, Sprite> augmentFamilySprite,
            Func<Canvas> canvasAccessor,
            Func<int, GameObject> findRuleCard,
            Func<GameLoopManager> managerAccessor,
            Action markOwnerDirty,
            Func<GameObject> rulePanelAccessor,
            Func<ChaosDiceUiSkin> skinAccessor,
            Func<Image> commanderPortraitImageAccessor)
        {
            this.augmentFamilySprite = augmentFamilySprite;
            this.canvasAccessor = canvasAccessor ?? throw new ArgumentNullException(nameof(canvasAccessor));
            this.findRuleCard = findRuleCard;
            this.managerAccessor = managerAccessor ?? throw new ArgumentNullException(nameof(managerAccessor));
            this.markOwnerDirty = markOwnerDirty;
            this.rulePanelAccessor = rulePanelAccessor ?? throw new ArgumentNullException(nameof(rulePanelAccessor));
            this.skinAccessor = skinAccessor ?? throw new ArgumentNullException(nameof(skinAccessor));
            this.commanderPortraitImageAccessor = commanderPortraitImageAccessor ?? throw new ArgumentNullException(nameof(commanderPortraitImageAccessor));
        }

        private enum RuleFeedbackPoolKind
        {
            Image,
            TelVfx,
            DraftVfx,
            ToastVfx,
            Destroy
        }

        private sealed class RuleFeedbackItem
        {
            public GameObject View;
            public RuleFeedbackVfxView VfxView;
            public RectTransform Rect;
            public Graphic Graphic;
            public CanvasGroup CanvasGroup;
            public Vector2 Start;
            public Vector2 End;
            public Vector2 StartSize;
            public Vector2 EndSize;
            public Color StartColor;
            public float StartScale;
            public float EndScale;
            public float Delay;
            public float Duration;
            public float Elapsed;
            public int PoolIndex;
            public RuleFeedbackPoolKind PoolKind;
            public bool Move;
            public bool Resize;
            public bool Scale;
            public bool Started;
        }

        private const float RULE_GLOW_DURATION = 0.50f;
        private const float RULE_CLAIM_FLY_DURATION = 0.40f;
        private const float RULE_TRIGGER_TOAST_DURATION = 1.20f;
        internal const float RULE_ICON_GLOW_DURATION = 0.50f;

        private const float PROFILE_PULSE_DURATION = 0.32f;
        private const int BASE_RULE_PARTICLES = 20;
        private const int RULE_TEL_KIND_COUNT = 10;
        private const int RULE_TEL_RULE_CAPACITY = 73;
        private const int RULE_TEL_KEY_COUNT = RULE_TEL_KIND_COUNT * RULE_TEL_RULE_CAPACITY;
        private const int RULE_TEL_PREWARM_PER_KIND = 6;

        private static readonly Vector2 PROFILE_ANCHOR_FALLBACK = new Vector2(-421f, -852f);
        private static readonly Vector2 AUGMENT_TOAST_OFFSET = new Vector2(82f, 146f);
        private static readonly string[] RULE_TEL_PREFAB_PATHS =
        {
            null,
            "AugmentVFX/Tel/StrikeVfx",
            "AugmentVFX/Tel/BurstVfx",
            "AugmentVFX/Tel/StatusVfx",
            "AugmentVFX/Tel/ChainVfx",
            "AugmentVFX/Tel/GoldVfx",
            "AugmentVFX/Tel/PayoutVfx",
            "AugmentVFX/Tel/SpawnVfx",
            "AugmentVFX/Tel/EmpowerVfx",
            "AugmentVFX/Tel/GuardVfx"
        };
        private static readonly string[] RULE_DRAFT_PREFAB_PATHS =
        {
            "AugmentVFX/Draft/RuleDraftSilverVfx",
            "AugmentVFX/Draft/RuleDraftGoldVfx",
            "AugmentVFX/Draft/RuleDraftPlatinumVfx"
        };
        private const string RULE_TOAST_PREFAB_PATH = "AugmentVFX/RuleActivationToastVfx";

        private readonly List<RuleFeedbackItem> ruleFeedbackItems = new List<RuleFeedbackItem>(128);
        private readonly Queue<RuleFeedbackItem> ruleFeedbackItemPool = new Queue<RuleFeedbackItem>(128);
        private readonly Queue<GameObject> ruleFeedbackImagePool = new Queue<GameObject>(24);
        private readonly Queue<RuleFeedbackVfxView>[] ruleTelVfxPools = CreateVfxPoolArray(RULE_TEL_KIND_COUNT);
        private readonly Queue<RuleFeedbackVfxView>[] ruleDraftVfxPools = CreateVfxPoolArray(3);
        private readonly Queue<RuleFeedbackVfxView> ruleToastVfxPool = new Queue<RuleFeedbackVfxView>(4);
        private readonly GameObject[] ruleTelVfxPrefabs = new GameObject[RULE_TEL_KIND_COUNT];
        private readonly GameObject[] ruleDraftVfxPrefabs = new GameObject[3];
        private readonly float[] ruleActivationToastUntil = new float[RULE_TEL_RULE_CAPACITY];
        private readonly float[] ruleTelCooldownUntil = new float[RULE_TEL_KEY_COUNT];
        private readonly float[] ruleTelPendingMagnitude = new float[RULE_TEL_KEY_COUNT];
        private readonly Vector2[] ruleTelPendingWorldPos = new Vector2[RULE_TEL_KEY_COUNT];
        private readonly bool[] ruleTelPending = new bool[RULE_TEL_KEY_COUNT];
        private readonly Vector3[] ruleFeedbackCorners = new Vector3[4];

        private GameObject ruleFeedbackLayer;
        private GameObject ruleToastVfxPrefab;
        private Transform ruleFeedbackPoolRoot;
        private bool ruleFeedbackEventsBound;
        private bool ruleVfxPoolsPrewarmed;
        private float ruleFeedbackPollTimer;
        private float ruleBoardMarkerTimer;

        internal void EnsureAugmentChip(
            Transform slot,
            string name,
            float x,
            float y,
            float width,
            Color color,
            string label)
        {
            var height = name == "NextWaveChip" ? 48f : 44f;
            var chip = FindChild(slot, name);
            if (chip == null)
            {
                chip = AddPixelPanel(slot, name, x, y, width, height, color,
                    skin != null ? skin.InGameProfilePassivePanel : null);
                AddPixelText(chip.transform, "Text", label, 0f, 0f, width - 12f, height - 8f, 20f,
                    name == "RarityChip" ? ChaosDiceUiPalette.TextBody : ChaosDiceUiPalette.TextOnDark,
                    TextAlignmentOptions.Center);
                chip.SetActive(false);
            }
            else
            {
                Place(chip.GetComponent<RectTransform>(), x, y, width, height);
                PlaceNamed(chip.transform, "Text", 0f, 0f, width - 12f, height - 8f);
            }

            var image = chip.GetComponent<Image>();
            if (image != null)
            {
                if (skin != null && skin.InGameProfilePassivePanel != null)
                    image.sprite = skin.InGameProfilePassivePanel;
                image.color = color;
            }
        }

        private static Queue<RuleFeedbackVfxView>[] CreateVfxPoolArray(int count)
        {
            var result = new Queue<RuleFeedbackVfxView>[count];
            for (var i = 0; i < count; i++)
            {
                result[i] = new Queue<RuleFeedbackVfxView>(RULE_TEL_PREWARM_PER_KIND);
            }

            return result;
        }

        internal void BindRuleFeedbackEvents()
        {
            UnbindRuleFeedbackEvents();
            if (manager == null || manager.Rules == null)
            {
                return;
            }

            RuleDraftSystem.DraftOpened += HandleRuleDraftOpened;
            RuleDraftSystem.RuleSelected += HandleRuleSelected;
            RuleDraftSystem.RuleActivationChanged += HandleRuleActivationChanged;
            RuleEffectDispatcher.OnRuleTel += HandleRuleTel;
            ruleFeedbackEventsBound = true;
            EnsureRuleFeedbackLayer();
        }

        internal void UnbindRuleFeedbackEvents()
        {
            if (ruleFeedbackEventsBound)
            {
                RuleDraftSystem.DraftOpened -= HandleRuleDraftOpened;
                RuleDraftSystem.RuleSelected -= HandleRuleSelected;
                RuleDraftSystem.RuleActivationChanged -= HandleRuleActivationChanged;
                RuleEffectDispatcher.OnRuleTel -= HandleRuleTel;
                ruleFeedbackEventsBound = false;
            }
        }

        internal void HandleRuleFeedbackStateChanged(GameState state)
        {
            if (state == GameState.GameOver || state == GameState.CommanderSelect)
            {
                ClearRuleFeedbackItems();
                if (manager != null && manager.ObjectPool != null)
                {
                    manager.ObjectPool.RefreshRuleBoardMarkers(null, null, null);
                }
            }
        }

        private void HandleRuleDraftOpened(RuleTier tier)
        {
            EnsureRuleFeedbackLayer();
            var poolIndex = RuleTierPoolIndex(tier);
            var view = AcquireDraftVfx(poolIndex);
            if (view == null)
            {
                return;
            }

            var color = RuleFeedbackTierColor(tier);
            view.Configure(color);
            var expectedParticles = BASE_RULE_PARTICLES << poolIndex;
            if (view.ParticleCount != expectedParticles)
            {
                Debug.LogWarning($"Rule draft VFX particle count mismatch: {tier} expected {expectedParticles}, got {view.ParticleCount}.");
            }

            AddRuleFeedback(view.gameObject, Vector2.zero, Vector2.zero, new Vector2(1080f, 1080f), new Vector2(1080f, 1080f), RULE_GLOW_DURATION, false, false, RuleFeedbackPoolKind.DraftVfx, poolIndex, view, view.Rect, view.CanvasGroup, true, 0.74f, 1.16f);
        }

        private void HandleRuleSelected(RuleDefinition rule)
        {
            if (rule == null)
            {
                return;
            }

            EnsureRuleFeedbackLayer();
            if (SaveManager.LoadReducedMotion())
            {
                PulseProfile(0f);
                return;
            }

            var sourceCard = FindSelectedRuleCard(rule);
            if (sourceCard == null)
            {
                Debug.LogWarning($"Selected rule card view not found for RuleId {rule.RuleId} ({rule.RuleName}).");
                PulseProfile(0f);
                return;
            }

            var sourceRect = sourceCard.GetComponent<RectTransform>();
            var start = GetCanvasLocalCenter(sourceRect);
            var color = RuleFeedbackTierColor(rule.Tier);
            var glow = CreateRuleFeedbackImage("RuleSelectedGlow", ChaosVisuals.CircleSprite, new Color(color.r, color.g, color.b, 0.38f));
            AddRuleFeedback(glow, start, start, new Vector2(330f, 330f), new Vector2(470f, 470f), RULE_GLOW_DURATION, false, true, RuleFeedbackPoolKind.Image);

            var clone = UnityEngine.Object.Instantiate(sourceCard, ruleFeedbackLayer.transform, false);
            clone.name = "RuleClaimCardFlight";
            clone.SetActive(true);
            var cloneRect = clone.GetComponent<RectTransform>();
            cloneRect.anchorMin = new Vector2(0.5f, 0.5f);
            cloneRect.anchorMax = new Vector2(0.5f, 0.5f);
            cloneRect.pivot = new Vector2(0.5f, 0.5f);
            cloneRect.anchoredPosition = start;
            cloneRect.localScale = Vector3.one;
            cloneRect.localRotation = Quaternion.identity;

            var startSize = sourceRect != null ? sourceRect.rect.size : new Vector2(360f, 480f);
            if (startSize.x < 1f || startSize.y < 1f)
            {
                startSize = new Vector2(360f, 480f);
            }
            var endHeight = 112f;
            var endWidth = Mathf.Clamp(endHeight * startSize.x / startSize.y, 76f, 150f);
            var group = clone.GetComponent<CanvasGroup>();
            if (group == null) group = clone.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = false;
            group.blocksRaycasts = false;

            var selectables = clone.GetComponentsInChildren<Selectable>(true);
            for (var i = 0; i < selectables.Length; i++) selectables[i].interactable = false;
            var graphics = clone.GetComponentsInChildren<Graphic>(true);
            for (var i = 0; i < graphics.Length; i++) graphics[i].raycastTarget = false;

            GameCueBus.Emit(CueKind.RuleClaim, Vector2.zero);
            AddRuleFeedback(clone, start, GetProfileAnchorCenter(), startSize,
                new Vector2(endWidth, endHeight), RULE_CLAIM_FLY_DURATION, true, true,
                RuleFeedbackPoolKind.Destroy, 0, null, cloneRect, group, true, 1f, 0.92f);
            PulseProfile(RULE_CLAIM_FLY_DURATION * 0.78f);
        }

        private void HandleRuleActivationChanged(RuleDefinition rule, bool active)
        {
            // Condition availability is not an effect activation. Chips are refreshed separately.
        }

        private bool ShowAppliedRuleToast(RuleTelSignal signal)
        {
            if (manager == null || manager.Rules == null || signal.RuleId <= 0 || signal.RuleId >= RULE_TEL_RULE_CAPACITY) return false;
            var rule = manager.Rules.GetRuleById(signal.RuleId);
            if (rule == null) return false;
            var suppressActivationVfx = ShouldSuppressTowerEmpowerVfx(rule, signal.Kind);
            if (Time.unscaledTime < ruleActivationToastUntil[signal.RuleId]) return suppressActivationVfx;
            ruleActivationToastUntil[signal.RuleId] = Time.unscaledTime + 2f;
            if (!suppressActivationVfx) EnsureRuleFeedbackLayer();
            GameCueBus.Emit(CueKind.RuleTrigger, Vector2.zero, variant: rule.RuleId);
            if (!suppressActivationVfx) GlowTriggeredRuleIcon(rule);
            // Combat outcome numbers replace activation-name and generic activation toasts.
            return suppressActivationVfx;
        }

        internal static bool ShouldSuppressTowerEmpowerVfx(RuleDefinition rule, TelKind kind)
        {
            return rule != null && rule.Domain == RuleDomain.Tower && kind == TelKind.Empower;
        }

        private void HandleRuleTel(RuleTelSignal signal)
        {
            // These cues are now emitted from successful damage/state results, never from generic activation.
            switch (signal.RuleId)
            {
                case 6: case 11: case 13: case 16: case 18: case 33: case 35: case 58: case 68: case 71: case 72: return;
                case 5: manager?.ObjectPool?.ShowAppliedDoubleHitMarker(signal.WorldPos); return;
            }
            if (AugmentPresentationPolicy.ShouldSuppressGenericCombatTel(signal.RuleId)) return;
            if (signal.Kind == TelKind.None)
            {
                return;
            }

            if (ShowAppliedRuleToast(signal)) return;
            var key = RuleTelKey(signal.RuleId, signal.Kind);
            if (key < 0)
            {
                return;
            }

            var now = Time.unscaledTime;
            if (now < ruleTelCooldownUntil[key])
            {
                ruleTelPending[key] = true;
                ruleTelPendingMagnitude[key] = Mathf.Max(ruleTelPendingMagnitude[key], Mathf.Abs(signal.Magnitude));
                ruleTelPendingWorldPos[key] = signal.WorldPos;
                return;
            }

            PlayRuleTelVfx(signal.Kind, signal.WorldPos, signal.Magnitude, signal.RuleId);
            ruleTelCooldownUntil[key] = now + RuleTelCooldown(signal.Kind);
        }

        internal void UpdateRuleTelCoalescing(float now)
        {
            for (var key = 0; key < RULE_TEL_KEY_COUNT; key++)
            {
                if (!ruleTelPending[key] || now < ruleTelCooldownUntil[key])
                {
                    continue;
                }

                ruleTelPending[key] = false;
                var kind = (TelKind)(key % RULE_TEL_KIND_COUNT);
                var magnitude = ruleTelPendingMagnitude[key];
                var worldPos = ruleTelPendingWorldPos[key];
                ruleTelPendingMagnitude[key] = 0f;
                ruleTelPendingWorldPos[key] = Vector2.zero;
                PlayRuleTelVfx(kind, worldPos, magnitude, key / RULE_TEL_KIND_COUNT);
                ruleTelCooldownUntil[key] = now + RuleTelCooldown(kind);
            }
        }

        private void PlayRuleTelVfx(TelKind kind, Vector2 worldPos, float magnitude, int ruleId = 0)
        {
            if (AugmentPresentationPolicy.ShouldSuppressGenericCombatTel(ruleId)) return;
            EnsureRuleFeedbackLayer();
            var kindIndex = (int)kind;
            var view = AcquireTelVfx(kindIndex);
            if (view == null)
            {
                return;
            }

            var strength = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0.25f, Mathf.Abs(magnitude))), 0.72f, 2.1f);
            var scale = Mathf.Clamp(0.78f + strength * 0.18f, 0.86f, 1.42f);
            var start = worldPos.sqrMagnitude > 0.0001f ? ObjectPoolManager.WorldToUiPosition(worldPos) : RuleTelScreenAnchor(kind);
            var end = start + RuleTelDrift(kind) * Mathf.Clamp(strength, 0.8f, 1.6f);
            var baseSize = RuleTelBaseSize(kind);
            if (ruleId == 71) baseSize = new Vector2(760f, 760f);
            var duration = Mathf.Clamp(0.34f + strength * 0.06f, 0.38f, 0.52f);
            var color = ruleId == 34 ? new Color(0.35f,0.85f,1f) : ruleId == 68 ? new Color(0.8f,0.65f,0.35f) : RuleTelColor(kind);
            view.Configure(color);
            AddRuleFeedback(view.gameObject, start, end, baseSize, baseSize, duration, true, false, RuleFeedbackPoolKind.TelVfx, kindIndex, view, view.Rect, view.CanvasGroup, true, 0.66f * scale, 1.14f * scale);
        }

        private static int RuleTelKey(int ruleId, TelKind kind)
        {
            var kindIndex = (int)kind;
            if (kindIndex <= 0 || kindIndex >= RULE_TEL_KIND_COUNT)
            {
                return -1;
            }

            return Mathf.Clamp(ruleId, 0, RULE_TEL_RULE_CAPACITY - 1) * RULE_TEL_KIND_COUNT + kindIndex;
        }

        private static float RuleTelCooldown(TelKind kind)
        {
            switch (kind)
            {
                case TelKind.Strike: return 0.08f;
                case TelKind.Chain: return 0.10f;
                case TelKind.Burst: return 0.16f;
                case TelKind.Gold: return 0.16f;
                case TelKind.Status: return 0.22f;
                case TelKind.Payout: return 0.22f;
                case TelKind.Spawn: return 0.26f;
                case TelKind.Empower: return 0.26f;
                case TelKind.Guard: return 0.28f;
                default: return 0.20f;
            }
        }

        private static Vector2 RuleTelScreenAnchor(TelKind kind)
        {
            switch (kind)
            {
                case TelKind.Gold:
                case TelKind.Payout:
                    return new Vector2(0f, 260f);
                case TelKind.Empower:
                case TelKind.Guard:
                    return new Vector2(0f, -96f);
                case TelKind.Spawn:
                    return new Vector2(0f, 28f);
                default:
                    return new Vector2(0f, 124f);
            }
        }

        private static Vector2 RuleTelDrift(TelKind kind)
        {
            switch (kind)
            {
                case TelKind.Strike: return new Vector2(0f, 18f);
                case TelKind.Burst: return Vector2.zero;
                case TelKind.Status: return new Vector2(0f, 26f);
                case TelKind.Chain: return new Vector2(24f, 12f);
                case TelKind.Gold: return new Vector2(0f, 34f);
                case TelKind.Payout: return new Vector2(0f, 42f);
                case TelKind.Spawn: return new Vector2(0f, 18f);
                case TelKind.Empower: return new Vector2(0f, 30f);
                case TelKind.Guard: return new Vector2(0f, 10f);
                default: return Vector2.zero;
            }
        }

        private static Vector2 RuleTelBaseSize(TelKind kind)
        {
            switch (kind)
            {
                case TelKind.Strike: return new Vector2(180f, 180f);
                case TelKind.Burst: return new Vector2(238f, 238f);
                case TelKind.Status: return new Vector2(190f, 190f);
                case TelKind.Chain: return new Vector2(230f, 150f);
                case TelKind.Gold: return new Vector2(190f, 160f);
                case TelKind.Payout: return new Vector2(240f, 180f);
                case TelKind.Spawn: return new Vector2(220f, 220f);
                case TelKind.Empower: return new Vector2(190f, 230f);
                case TelKind.Guard: return new Vector2(210f, 210f);
                default: return new Vector2(190f, 190f);
            }
        }

        private static Color RuleTelColor(TelKind kind)
        {
            switch (kind)
            {
                case TelKind.Strike: return new Color(1f, 0.28f, 0.20f, 1f);
                case TelKind.Burst: return new Color(1f, 0.55f, 0.12f, 1f);
                case TelKind.Status: return new Color(0.72f, 0.30f, 1f, 1f);
                case TelKind.Chain: return new Color(0.28f, 0.82f, 1f, 1f);
                case TelKind.Gold: return new Color(1f, 0.84f, 0.16f, 1f);
                case TelKind.Payout: return new Color(0.40f, 1f, 0.52f, 1f);
                case TelKind.Spawn: return new Color(0.20f, 0.94f, 0.74f, 1f);
                case TelKind.Empower: return new Color(0.38f, 0.62f, 1f, 1f);
                case TelKind.Guard: return new Color(0.68f, 0.84f, 1f, 1f);
                default: return Color.white;
            }
        }

        private void EnsureRuleFeedbackLayer()
        {
            if (canvas == null)
            {
                return;
            }

            if (ruleFeedbackLayer == null)
            {
                ruleFeedbackLayer = FindChild(canvas.transform, "RuleFeedbackLayer");
            }

            if (ruleFeedbackLayer == null)
            {
                ruleFeedbackLayer = new GameObject("RuleFeedbackLayer", typeof(RectTransform));
                ruleFeedbackLayer.transform.SetParent(canvas.transform, false);
                Stretch(ruleFeedbackLayer.GetComponent<RectTransform>());
                ruleFeedbackLayer.transform.SetAsLastSibling();
            }

            // Feedback renders above modal canvases without participating in raycasts.
            ConfigureLayerCanvas(ruleFeedbackLayer, 60, false);

            EnsureRuleFeedbackPoolRoot();
            if (Application.isPlaying)
            {
                EnsureRuleVfxPools();
            }
            else
            {
                ClearSerializedRuleFeedbackPool();
            }
        }

        private void EnsureRuleFeedbackPoolRoot()
        {
            if (ruleFeedbackPoolRoot != null)
            {
                return;
            }

            var poolObject = FindChild(canvas != null ? canvas.transform : null, "RuleFeedbackPool");
            if (poolObject == null)
            {
                poolObject = new GameObject("RuleFeedbackPool", typeof(RectTransform));
                if (canvas != null)
                {
                    poolObject.transform.SetParent(canvas.transform, false);
                }

                var rect = poolObject.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.zero;
                    rect.sizeDelta = Vector2.zero;
                }
            }

            ruleFeedbackPoolRoot = poolObject.transform;
            poolObject.SetActive(false);
        }

        private void ClearSerializedRuleFeedbackPool()
        {
            if (ruleFeedbackPoolRoot == null)
            {
                return;
            }

            var removedAny = ruleFeedbackPoolRoot.childCount > 0;
            for (var i = ruleFeedbackPoolRoot.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(ruleFeedbackPoolRoot.GetChild(i).gameObject);
            }

            ruleFeedbackItems.Clear();
            ruleFeedbackItemPool.Clear();
            ruleFeedbackImagePool.Clear();
            for (var i = 0; i < ruleTelVfxPools.Length; i++)
            {
                ruleTelVfxPools[i].Clear();
            }
            for (var i = 0; i < ruleDraftVfxPools.Length; i++)
            {
                ruleDraftVfxPools[i].Clear();
            }
            ruleToastVfxPool.Clear();
            ruleVfxPoolsPrewarmed = false;

#if UNITY_EDITOR
            if (removedAny)
            {
                markOwnerDirty?.Invoke();
            }
#endif
        }

        private void EnsureRuleVfxPools()
        {
            if (ruleVfxPoolsPrewarmed || ruleFeedbackPoolRoot == null)
            {
                return;
            }

            ruleVfxPoolsPrewarmed = true;
            for (var i = 0; i < 128; i++)
            {
                ruleFeedbackItemPool.Enqueue(new RuleFeedbackItem());
            }

            for (var kindIndex = 1; kindIndex < RULE_TEL_KIND_COUNT; kindIndex++)
            {
                ruleTelVfxPrefabs[kindIndex] = Resources.Load<GameObject>(RULE_TEL_PREFAB_PATHS[kindIndex]);
                for (var count = 0; count < RULE_TEL_PREWARM_PER_KIND; count++)
                {
                    var view = InstantiateVfx(ruleTelVfxPrefabs[kindIndex]);
                    if (view != null)
                    {
                        ruleTelVfxPools[kindIndex].Enqueue(view);
                    }
                }
            }

            for (var tierIndex = 0; tierIndex < ruleDraftVfxPrefabs.Length; tierIndex++)
            {
                ruleDraftVfxPrefabs[tierIndex] = Resources.Load<GameObject>(RULE_DRAFT_PREFAB_PATHS[tierIndex]);
                for (var count = 0; count < 2; count++)
                {
                    var view = InstantiateVfx(ruleDraftVfxPrefabs[tierIndex]);
                    if (view != null)
                    {
                        ruleDraftVfxPools[tierIndex].Enqueue(view);
                    }
                }
            }

            ruleToastVfxPrefab = Resources.Load<GameObject>(RULE_TOAST_PREFAB_PATH);
            for (var count = 0; count < 4; count++)
            {
                var view = InstantiateVfx(ruleToastVfxPrefab);
                if (view != null)
                {
                    ruleToastVfxPool.Enqueue(view);
                }
            }
        }

        private RuleFeedbackVfxView InstantiateVfx(GameObject prefab)
        {
            if (prefab == null || ruleFeedbackPoolRoot == null)
            {
                return null;
            }

            var instance = UnityEngine.Object.Instantiate(prefab, ruleFeedbackPoolRoot, false);
            var view = instance.GetComponent<RuleFeedbackVfxView>();
            instance.SetActive(false);
            return view;
        }

        private RuleFeedbackVfxView AcquireTelVfx(int kindIndex)
        {
            if (kindIndex <= 0 || kindIndex >= ruleTelVfxPools.Length)
            {
                return null;
            }

            var pool = ruleTelVfxPools[kindIndex];
            var view = pool.Count > 0 ? pool.Dequeue() : InstantiateVfx(ruleTelVfxPrefabs[kindIndex]);
            return ActivateVfx(view);
        }

        private RuleFeedbackVfxView AcquireDraftVfx(int tierIndex)
        {
            var pool = ruleDraftVfxPools[tierIndex];
            var view = pool.Count > 0 ? pool.Dequeue() : InstantiateVfx(ruleDraftVfxPrefabs[tierIndex]);
            return ActivateVfx(view);
        }

        private RuleFeedbackVfxView AcquireToastVfx()
        {
            var view = ruleToastVfxPool.Count > 0 ? ruleToastVfxPool.Dequeue() : InstantiateVfx(ruleToastVfxPrefab);
            return ActivateVfx(view);
        }

        private RuleFeedbackVfxView ActivateVfx(RuleFeedbackVfxView view)
        {
            if (view == null || ruleFeedbackLayer == null)
            {
                return null;
            }

            view.transform.SetParent(ruleFeedbackLayer.transform, false);
            view.gameObject.SetActive(true);
            view.ResetForPool();
            return view;
        }

        private void PulseProfile(float delay)
        {
            var center = GetProfileAnchorCenter();
            var pulse = CreateRuleFeedbackImage("ProfilePulse", ChaosVisuals.CircleSprite, new Color(1f, 0.86f, 0.24f, 0.30f));
            AddRuleFeedback(pulse, center, center, new Vector2(100f, 100f), new Vector2(178f, 178f), PROFILE_PULSE_DURATION, false, true, RuleFeedbackPoolKind.Image, 0, null, null, null, false, 1f, 1f, delay);
        }

        private void GlowTriggeredRuleIcon(RuleDefinition rule)
        {
            var icon = FindActiveRuleIcon(rule);
            if (icon == null)
            {
                PulseProfile(0f);
                return;
            }

            var center = GetCanvasLocalCenter(icon);
            var color = RuleFeedbackTierColor(rule.Tier);
            var glow = CreateRuleFeedbackImage(
                "RuleIconGlow",
                ChaosVisuals.CircleSprite,
                new Color(color.r, color.g, color.b, 0.38f));
            var duration = RuleIconGlowDuration(manager != null ? manager.GameSpeed : 1);
            AddRuleFeedback(
                glow,
                center,
                center,
                new Vector2(104f, 104f),
                new Vector2(176f, 176f),
                duration,
                false,
                true,
                RuleFeedbackPoolKind.Image,
                scale: true,
                startScale: 0.92f,
                endScale: 1f);
        }

        private RectTransform FindActiveRuleIcon(RuleDefinition rule)
        {
            if (rule == null || canvas == null || manager == null || manager.Rules == null)
            {
                return null;
            }

            var augmentContent = FindChild(canvas.transform, "AugmentContent");
            if (augmentContent == null || !augmentContent.activeInHierarchy)
            {
                return null;
            }

            var rules = manager.Rules.ActiveRules;
            if (rules == null)
            {
                return null;
            }

            for (var i = 0; i < rules.Count; i++)
            {
                if (rules[i] == null || rules[i].RuleId != rule.RuleId)
                {
                    continue;
                }

                var slot = FindChild(augmentContent.transform, "AugmentSlot" + i);
                var icon = FindChild(slot != null ? slot.transform : null, "Icon");
                return slot != null && slot.activeInHierarchy && icon != null && icon.activeInHierarchy
                    ? icon.GetComponent<RectTransform>()
                    : null;
            }

            return null;
        }

        internal static float RuleIconGlowDuration(int gameSpeed)
        {
            return ObjectPoolManager.ReadableDuration(
                RULE_ICON_GLOW_DURATION,
                ObjectPoolManager.MIN_READABLE_FLASH,
                gameSpeed);
        }

        private GameObject CreateRuleFeedbackImage(string name, Sprite sprite, Color color)
        {
            EnsureRuleFeedbackLayer();
            var go = ruleFeedbackImagePool.Count > 0 ? ruleFeedbackImagePool.Dequeue() : new GameObject(name, typeof(RectTransform), typeof(Image));
            go.name = name;
            go.transform.SetParent(ruleFeedbackLayer.transform, false);
            go.transform.localScale = Vector3.one;
            go.SetActive(true);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return go;
        }

        private void AddRuleFeedback(GameObject view, Vector2 start, Vector2 end, Vector2 startSize, Vector2 endSize, float duration, bool move, bool resize, RuleFeedbackPoolKind poolKind, int poolIndex = 0, RuleFeedbackVfxView vfxView = null, RectTransform rect = null, CanvasGroup canvasGroup = null, bool scale = false, float startScale = 1f, float endScale = 1f, float delay = 0f)
        {
            if (view == null)
            {
                return;
            }

            rect = rect != null ? rect : view.GetComponent<RectTransform>();
            var graphic = canvasGroup == null ? view.GetComponent<Graphic>() : null;
            rect.anchoredPosition = start;
            rect.sizeDelta = startSize;
            rect.localScale = Vector3.one * startScale;

            var item = ruleFeedbackItemPool.Count > 0 ? ruleFeedbackItemPool.Dequeue() : new RuleFeedbackItem();
            item.View = view;
            item.VfxView = vfxView;
            item.Rect = rect;
            item.Graphic = graphic;
            item.CanvasGroup = canvasGroup;
            item.Start = start;
            item.End = end;
            item.StartSize = startSize;
            item.EndSize = endSize;
            item.StartColor = graphic != null ? graphic.color : Color.white;
            item.StartScale = startScale;
            item.EndScale = endScale;
            item.Delay = Mathf.Max(0f, delay);
            item.Duration = Mathf.Max(0.01f, duration);
            item.Elapsed = 0f;
            item.PoolIndex = poolIndex;
            item.PoolKind = poolKind;
            item.Move = move;
            item.Resize = resize;
            item.Scale = scale;
            item.Started = delay <= 0f;
            SetRuleFeedbackAlpha(item, item.Started ? 1f : 0f);
            ruleFeedbackItems.Add(item);
        }

        internal void UpdateRuleFeedbackItems(float deltaTime)
        {
            for (var i = ruleFeedbackItems.Count - 1; i >= 0; i--)
            {
                var item = ruleFeedbackItems[i];
                if (item == null || item.View == null)
                {
                    ruleFeedbackItems.RemoveAt(i);
                    ReturnRuleFeedbackItem(item);
                    continue;
                }

                item.Elapsed += deltaTime;
                if (!item.Started)
                {
                    if (item.Elapsed < item.Delay)
                    {
                        continue;
                    }

                    item.Started = true;
                    item.Elapsed -= item.Delay;
                    SetRuleFeedbackAlpha(item, 1f);
                }

                var t = Mathf.Clamp01(item.Elapsed / item.Duration);
                var eased = 1f - Mathf.Pow(1f - t, 2f);
                if (item.Move && item.Rect != null)
                {
                    item.Rect.anchoredPosition = Vector2.Lerp(item.Start, item.End, eased);
                }

                if (item.Resize && item.Rect != null)
                {
                    item.Rect.sizeDelta = Vector2.Lerp(item.StartSize, item.EndSize, eased);
                }

                if (item.Scale && item.Rect != null)
                {
                    item.Rect.localScale = Vector3.one * Mathf.Lerp(item.StartScale, item.EndScale, eased);
                }

                SetRuleFeedbackAlpha(item, 1f - t);
                if (t >= 1f)
                {
                    ruleFeedbackItems.RemoveAt(i);
                    ReleaseRuleFeedbackItem(item);
                }
            }
        }

        private static void SetRuleFeedbackAlpha(RuleFeedbackItem item, float alpha)
        {
            if (item.CanvasGroup != null)
            {
                item.CanvasGroup.alpha = alpha;
                return;
            }

            if (item.Graphic != null)
            {
                var color = item.StartColor;
                color.a *= alpha;
                item.Graphic.color = color;
            }
        }

        private void ClearRuleFeedbackItems()
        {
            for (var i = ruleFeedbackItems.Count - 1; i >= 0; i--)
            {
                ReleaseRuleFeedbackItem(ruleFeedbackItems[i]);
            }

            ruleFeedbackItems.Clear();
            Array.Clear(ruleTelPending, 0, ruleTelPending.Length);
            Array.Clear(ruleTelPendingMagnitude, 0, ruleTelPendingMagnitude.Length);
            Array.Clear(ruleTelPendingWorldPos, 0, ruleTelPendingWorldPos.Length);
            Array.Clear(ruleTelCooldownUntil, 0, ruleTelCooldownUntil.Length);
            Array.Clear(ruleActivationToastUntil, 0, ruleActivationToastUntil.Length);
        }

        private void ReleaseRuleFeedbackItem(RuleFeedbackItem item)
        {
            if (item == null)
            {
                return;
            }

            if (item.View != null)
            {
                EnsureRuleFeedbackPoolRoot();
                if (item.PoolKind == RuleFeedbackPoolKind.Destroy)
                {
                    UnityEngine.Object.Destroy(item.View);
                }
                else
                {
                    item.View.SetActive(false);
                    item.View.transform.SetParent(ruleFeedbackPoolRoot != null ? ruleFeedbackPoolRoot : ruleFeedbackLayer != null ? ruleFeedbackLayer.transform : null, false);
                    item.View.transform.localScale = Vector3.one;
                    if (item.VfxView != null)
                    {
                        item.VfxView.ResetForPool();
                    }

                    switch (item.PoolKind)
                    {
                        case RuleFeedbackPoolKind.TelVfx:
                            ruleTelVfxPools[item.PoolIndex].Enqueue(item.VfxView);
                            break;
                        case RuleFeedbackPoolKind.DraftVfx:
                            ruleDraftVfxPools[item.PoolIndex].Enqueue(item.VfxView);
                            break;
                        case RuleFeedbackPoolKind.ToastVfx:
                            ruleToastVfxPool.Enqueue(item.VfxView);
                            break;
                        default:
                            ruleFeedbackImagePool.Enqueue(item.View);
                            break;
                    }
                }
            }

            ReturnRuleFeedbackItem(item);
        }

        private void ReturnRuleFeedbackItem(RuleFeedbackItem item)
        {
            if (item == null)
            {
                return;
            }

            item.View = null;
            item.VfxView = null;
            item.Rect = null;
            item.Graphic = null;
            item.CanvasGroup = null;
            item.Elapsed = 0f;
            item.Delay = 0f;
            item.Started = false;
            ruleFeedbackItemPool.Enqueue(item);
        }

        internal void UpdateRuleActivationFeedback(float deltaTime)
        {
            ruleFeedbackPollTimer -= deltaTime;
            if (ruleFeedbackPollTimer > 0f || manager == null || manager.Rules == null || manager.Economy == null || manager.BaseHp == null)
            {
                return;
            }

            ruleFeedbackPollTimer = 0.20f;
            manager.Rules.RefreshActivationFeedback(manager.Economy.Gold, manager.BaseHp.Hp, manager.BaseHp.MaxHp, false);
        }

        internal void UpdateRuleBoardMarkers(float deltaTime)
        {
            ruleBoardMarkerTimer -= deltaTime;
            if (ruleBoardMarkerTimer > 0f || manager == null || manager.ObjectPool == null)
            {
                return;
            }

            ruleBoardMarkerTimer = 0.08f;
            manager.ObjectPool.RefreshRuleBoardMarkers(manager.Rules, manager.Board, manager.Wave);
        }

        private GameObject FindSelectedRuleCard(RuleDefinition rule)
        {
            if (rulePanel == null || rule == null)
            {
                return null;
            }

            for (var i = 0; i < 3; i++)
            {
                var card = findRuleCard(i);
                var title = FindFirstLabel(FindChild(card != null ? card.transform : null, "Title"))
                    ?? FindLabel(card, 0);
                if (title != null && title.text == rule.RuleName)
                {
                    return card;
                }
            }

            return null;
        }

        private Vector2 GetProfileAnchorCenter()
        {
            return commanderPortraitImage != null ? GetCanvasLocalCenter(commanderPortraitImage.rectTransform) : PROFILE_ANCHOR_FALLBACK;
        }

        private Vector2 GetCanvasLocalCenter(RectTransform target)
        {
            if (target == null || canvas == null)
            {
                return Vector2.zero;
            }

            target.GetWorldCorners(ruleFeedbackCorners);
            var center = (ruleFeedbackCorners[0] + ruleFeedbackCorners[2]) * 0.5f;
            return ((RectTransform)canvas.transform).InverseTransformPoint(center);
        }

        private static int RuleTierPoolIndex(RuleTier tier)
        {
            switch (tier)
            {
                case RuleTier.Gold: return 1;
                case RuleTier.Platinum: return 2;
                default: return 0;
            }
        }

        private static Color RuleFeedbackTierColor(RuleTier tier)
        {
            switch (tier)
            {
                case RuleTier.Platinum: return new Color(0.72f, 0.44f, 1f, 1f);
                case RuleTier.Gold: return new Color(1f, 0.73f, 0.18f, 1f);
                default: return new Color(0.72f, 0.78f, 0.84f, 1f);
            }
        }
    }
}
