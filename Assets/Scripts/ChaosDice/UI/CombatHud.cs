using System;
using System.Collections;
using System.Collections.Generic;
using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    internal sealed class CombatHud
    {
        private const string GameplayBackgroundName = "GameplayBackground";

        private readonly ChaosDiceUiSkin skin;
        private readonly GameLoopManager manager;
        private readonly Canvas canvas;
        private readonly GameObject runPanel;
        private readonly GameObject rulePanel;
        private readonly GameObject entityLayerPanel;
        private readonly Image baseHpFill;
        private readonly Image commanderPortraitImage;
        private Image ultimateRingFill;
        private Image ultimateRingBackground;
        private Image ultimateReadyGlow;
        private readonly ChaosDiceRuntimeUI.HudActionSlot[] inGameHudActionSlots;
        private readonly Func<RectTransform> retrofitRunInfoVisuals;
        private readonly Action retrofitDiceOverlayVisuals;
        private readonly Func<IEnumerator, Coroutine> startCoroutine;
        private readonly Action<Coroutine> stopCoroutine;
        private readonly Action<GameObject, int, bool> configureLayerCanvas;
        private readonly Action markOwnerDirty;
        private readonly Func<string, Sprite> augmentFamilySprite;
        private readonly Func<int, GameObject> findRuleCard;

        private GameObject gameplayBackgroundPanel;
        private RectTransform inGameProfileReadyRect;

        internal CombatHud(
            ChaosDiceUiSkin skin,
            GameLoopManager manager,
            Canvas canvas,
            GameObject runPanel,
            GameObject rulePanel,
            GameObject entityLayerPanel,
            Image baseHpFill,
            Image commanderPortraitImage,
            Image ultimateRingFill,
            Image ultimateRingBackground,
            Image ultimateReadyGlow,
            ChaosDiceRuntimeUI.HudActionSlot[] inGameHudActionSlots,
            Func<RectTransform> retrofitRunInfoVisuals,
            Action retrofitDiceOverlayVisuals,
            Func<IEnumerator, Coroutine> startCoroutine,
            Action<Coroutine> stopCoroutine,
            Action<GameObject, int, bool> configureLayerCanvas,
            Action markOwnerDirty,
            Func<string, Sprite> augmentFamilySprite,
            Func<int, GameObject> findRuleCard)
        {
            this.skin = skin;
            this.manager = manager;
            this.canvas = canvas;
            this.runPanel = runPanel;
            this.rulePanel = rulePanel;
            this.entityLayerPanel = entityLayerPanel;
            this.baseHpFill = baseHpFill;
            this.commanderPortraitImage = commanderPortraitImage;
            this.ultimateRingFill = ultimateRingFill;
            this.ultimateRingBackground = ultimateRingBackground;
            this.ultimateReadyGlow = ultimateReadyGlow;
            this.inGameHudActionSlots = inGameHudActionSlots;
            this.retrofitRunInfoVisuals = retrofitRunInfoVisuals;
            this.retrofitDiceOverlayVisuals = retrofitDiceOverlayVisuals;
            this.startCoroutine = startCoroutine;
            this.stopCoroutine = stopCoroutine;
            this.configureLayerCanvas = configureLayerCanvas;
            this.markOwnerDirty = markOwnerDirty;
            this.augmentFamilySprite = augmentFamilySprite;
            this.findRuleCard = findRuleCard;
        }

        /// <summary>
        /// Keeps the opaque battlefield art below pooled enemy/tower views while
        /// leaving the interactive HUD above the entity layer.
        /// </summary>
        private void EnsureGameplayEntityVisibilityLayer()
        {
            if (entityLayerPanel == null || runPanel == null)
            {
                return;
            }

            gameplayBackgroundPanel = FindChild(entityLayerPanel.transform, GameplayBackgroundName);
            if (gameplayBackgroundPanel == null)
            {
                gameplayBackgroundPanel = new GameObject(
                    GameplayBackgroundName,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                gameplayBackgroundPanel.transform.SetParent(entityLayerPanel.transform, false);
            }

            var backgroundRect = gameplayBackgroundPanel.GetComponent<RectTransform>();
            Stretch(backgroundRect);
            gameplayBackgroundPanel.transform.SetAsFirstSibling();

            var backgroundImage = gameplayBackgroundPanel.GetComponent<Image>();
            ApplySprite(
                backgroundImage,
                skin != null ? skin.InGameHudBackground : null,
                Color.clear);
            backgroundImage.raycastTarget = false;

            var hudRootImage = runPanel.GetComponent<Image>();
            if (hudRootImage != null)
            {
                hudRootImage.sprite = null;
                hudRootImage.color = Color.clear;
                hudRootImage.raycastTarget = false;
            }
        }

        internal GameObject DangerVignetteLayerPanel => dangerVignetteLayerPanel;
        internal GameObject ScreenVfxLayerPanel => screenVfxLayerPanel;

        internal const float BASE_HP_DANGER_THRESHOLD = 0.30f;
        internal const float BASE_HP_DANGER_PULSE = 0.8f;
        internal const float BASE_HP_DANGER_MAX_ALPHA = 0.22f;
        internal const float BASE_HP_DANGER_REDUCED_MOTION_ALPHA = 0.18f;
        internal const float BASE_HP_DANGER_FADE_DELAY = 0.2f;
        internal const float YAHTZEE_FLASH_DURATION = 0.3f;
        internal const int YAHTZEE_MAX_PARTICLES = 200;
        internal const float ULT_SCREEN_FLASH_ALPHA = 0.25f;
        internal const int GOLD_PER_TICK = 50;
        internal const int TICK_MIN = 4;
        internal const int TICK_MAX = 40;

        private const string YahtzeeConfettiResourcePath = "Combat/YahtzeeConfettiParticles";
        private static readonly Color DangerRed = new Color32(0xD8, 0x20, 0x00, 0xFF);
        private static readonly Color SettlementGray = new Color32(0x91, 0x91, 0x91, 0xFF);
        private static readonly Color SettlementGold = new Color32(0xFF, 0xC3, 0x34, 0xFF);

        internal readonly struct SettlementVfxProfile
        {
            internal SettlementVfxProfile(float flashAlpha, int particleCount, float duration, bool countUp)
            {
                FlashAlpha = flashAlpha;
                ParticleCount = particleCount;
                Duration = duration;
                CountUp = countUp;
            }

            internal float FlashAlpha { get; }
            internal int ParticleCount { get; }
            internal float Duration { get; }
            internal bool CountUp { get; }
        }

        private static readonly IReadOnlyDictionary<YahtzeeRank, SettlementVfxProfile> SettlementProfiles =
            new Dictionary<YahtzeeRank, SettlementVfxProfile>
            {
                { YahtzeeRank.None,        new SettlementVfxProfile(0f, 0, 0.6f, false) },
                { YahtzeeRank.OnePair,     new SettlementVfxProfile(0f, 0, 0.8f, false) },
                { YahtzeeRank.TwoPair,     new SettlementVfxProfile(0f, 0, 0.8f, false) },
                { YahtzeeRank.Triple,      new SettlementVfxProfile(0f, 12, 1.0f, true) },
                { YahtzeeRank.FullHouse,   new SettlementVfxProfile(0.08f, 24, 1.2f, true) },
                { YahtzeeRank.Straight,    new SettlementVfxProfile(0.10f, 36, 1.4f, true) },
                { YahtzeeRank.FourOfAKind, new SettlementVfxProfile(0.18f, 80, 2.0f, true) },
                { YahtzeeRank.Yahtzee,     new SettlementVfxProfile(0.35f, YAHTZEE_MAX_PARTICLES, 3.5f, true) }
            };

        private GameObject screenVfxLayerPanel;
        private GameObject dangerVignetteLayerPanel;
        private Image dangerVignetteImage;
        private Image dangerWarningIcon;
        private Image screenFlashImage;
        private TextMeshProUGUI burstLabel;
        private TextMeshProUGUI burstAmount;
        private Image ultimateIdentityImage;
        private ParticleSystem yahtzeeConfettiParticles;
        private Coroutine settlementBurstCoroutine;
        private Coroutine ultimateCutInCoroutine;
        private float dangerPulseTime;
        private float dangerRecoveryTime;
        private bool dangerVisible;
        private int lastUltimateCommanderId = -1;

        internal static SettlementVfxProfile GetSettlementVfxProfile(YahtzeeRank rank)
        {
            return SettlementProfiles.TryGetValue(rank, out var profile)
                ? profile
                : SettlementProfiles[YahtzeeRank.None];
        }
        internal static int GetPayoutTickCount(int payout)
        {
            return payout > 0
                ? Mathf.Clamp(Mathf.RoundToInt(payout / (float)GOLD_PER_TICK), TICK_MIN, TICK_MAX)
                : 0;
        }

        internal static float GetPayoutTickInterval(int payout, float duration)
        {
            var tickCount = GetPayoutTickCount(payout);
            return tickCount > 0 ? Mathf.Max(0f, duration) * 0.6f / tickCount : 0f;
        }


        internal void BindScreenVfxEvents()
        {
            YahtzeeGambleSystem.OnGambleResolved -= HandleGambleSettlementVfx;
            YahtzeeGambleSystem.OnGambleResolved += HandleGambleSettlementVfx;
            GameCueBus.OnGameCue -= HandleScreenVfxCue;
            GameCueBus.OnGameCue += HandleScreenVfxCue;
        }

        internal void UnbindScreenVfxEvents()
        {
            YahtzeeGambleSystem.OnGambleResolved -= HandleGambleSettlementVfx;
            GameCueBus.OnGameCue -= HandleScreenVfxCue;
        }

        internal void EnsureScreenVfxLayers()
        {
            var root = runPanel != null ? runPanel.transform.parent : canvas != null ? canvas.transform : null;
            if (root == null) return;

            if (dangerVignetteLayerPanel == null)
                dangerVignetteLayerPanel = FindChild(root, "DangerVignetteLayer");
            if (dangerVignetteLayerPanel == null)
            {
                dangerVignetteLayerPanel = CreateNonBlockingLayer("DangerVignetteLayer", root);
                dangerVignetteImage = CreateScreenImage("DangerVignette", dangerVignetteLayerPanel.transform,
                    ChaosVisuals.DangerVignetteSprite, Color.clear, true);
                dangerWarningIcon = CreateScreenImage("DangerWarningIcon", dangerVignetteLayerPanel.transform,
                    skin != null ? skin.TowerUpgradeWarningIcon : null, Color.clear, false);
                var warningRect = dangerWarningIcon.rectTransform;
                warningRect.anchorMin = warningRect.anchorMax = warningRect.pivot = new Vector2(0.5f, 0.5f);
                warningRect.sizeDelta = new Vector2(24f, 24f);
            }
            else
            {
                CacheDangerVfxReferences();
            }

            if (screenVfxLayerPanel == null)
                screenVfxLayerPanel = FindChild(root, "ScreenVfxLayer");
            if (screenVfxLayerPanel == null)
            {
                screenVfxLayerPanel = CreateNonBlockingLayer("ScreenVfxLayer", root);
                screenFlashImage = CreateScreenImage("ScreenFlash", screenVfxLayerPanel.transform, null, Color.clear, true);
                burstLabel = CreateScreenText("BurstLabel", screenVfxLayerPanel.transform, 74f, 160f);
                burstAmount = CreateScreenText("BurstAmount", screenVfxLayerPanel.transform, 54f, -10f);
                ultimateIdentityImage = CreateScreenImage("UltIdentity", screenVfxLayerPanel.transform, null, Color.clear, false);
                var identityRect = ultimateIdentityImage.rectTransform;
                identityRect.anchorMin = identityRect.anchorMax = identityRect.pivot = new Vector2(0.5f, 0.5f);
                identityRect.sizeDelta = new Vector2(420f, 420f);
                ultimateIdentityImage.preserveAspect = true;
            }
            else
            {
                CacheTransientVfxReferences();
            }

            configureLayerCanvas(dangerVignetteLayerPanel, 44, false);
            configureLayerCanvas(screenVfxLayerPanel, 54, false);
            EnsureYahtzeeConfettiParticles();
            HideDangerVfx();
            HideTransientScreenVfx();
        }

        private static GameObject CreateNonBlockingLayer(string name, Transform parent)
        {
            var layer = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            layer.transform.SetParent(parent, false);
            Stretch(layer.GetComponent<RectTransform>());
            var group = layer.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.ignoreParentGroups = false;
            return layer;
        }

        private static Image CreateScreenImage(string name, Transform parent, Sprite sprite, Color color, bool stretch)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = !stretch;
            if (stretch) Stretch(image.rectTransform);
            return image;
        }

        private static TextMeshProUGUI CreateScreenText(string name, Transform parent, float fontSize, float y)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(920f, 150f);
            var label = go.GetComponent<TextMeshProUGUI>();
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.clear;
            label.raycastTarget = false;
            label.enableWordWrapping = false;
            return label;
        }

        private void CacheDangerVfxReferences()
        {
            var vignette = FindChild(dangerVignetteLayerPanel != null ? dangerVignetteLayerPanel.transform : null, "DangerVignette");
            var warning = FindChild(dangerVignetteLayerPanel != null ? dangerVignetteLayerPanel.transform : null, "DangerWarningIcon");
            dangerVignetteImage = vignette != null ? vignette.GetComponent<Image>() : null;
            dangerWarningIcon = warning != null ? warning.GetComponent<Image>() : null;
        }

        private void CacheTransientVfxReferences()
        {
            var root = screenVfxLayerPanel != null ? screenVfxLayerPanel.transform : null;
            var flash = FindChild(root, "ScreenFlash");
            var label = FindChild(root, "BurstLabel");
            var amount = FindChild(root, "BurstAmount");
            var identity = FindChild(root, "UltIdentity");
            screenFlashImage = flash != null ? flash.GetComponent<Image>() : null;
            burstLabel = label != null ? label.GetComponent<TextMeshProUGUI>() : null;
            burstAmount = amount != null ? amount.GetComponent<TextMeshProUGUI>() : null;
            ultimateIdentityImage = identity != null ? identity.GetComponent<Image>() : null;
        }

        private void EnsureYahtzeeConfettiParticles()
        {
            if (yahtzeeConfettiParticles != null || screenVfxLayerPanel == null) return;
            var prefab = Resources.Load<GameObject>(YahtzeeConfettiResourcePath);
            if (prefab == null) return;
            var instance = UnityEngine.Object.Instantiate(prefab, screenVfxLayerPanel.transform, false);
            instance.name = "YahtzeeConfettiParticles";
            yahtzeeConfettiParticles = instance.GetComponent<ParticleSystem>();
        }

        internal void UpdateDangerVignette()
        {
            if (manager == null || manager.BaseHp == null || manager.IsPaused
                || (manager.State != GameState.PrepPhase && manager.State != GameState.WaveCombat
                    && manager.State != GameState.RuleDraft))
            {
                HideDangerVfx();
                return;
            }

            EnsureScreenVfxLayersIfMissing();
            if (dangerVignetteImage == null || dangerWarningIcon == null) return;

            var maxHp = manager.BaseHp.MaxHp;
            var ratio = maxHp > 0 ? Mathf.Clamp01((float)manager.BaseHp.Hp / maxHp) : 0f;
            if (ratio <= BASE_HP_DANGER_THRESHOLD)
            {
                if (!dangerVisible)
                {
                    GameCueBus.Emit(CueKind.DangerState, Vector2.zero, variant: 1);
                }
                dangerVisible = true;
                dangerRecoveryTime = 0f;
            }
            else if (dangerVisible)
            {
                dangerRecoveryTime += Time.deltaTime;
                if (dangerRecoveryTime >= BASE_HP_DANGER_FADE_DELAY)
                {
                    HideDangerVfx();
                    return;
                }
            }
            else
            {
                HideDangerVfx();
                return;
            }

            dangerPulseTime += Time.deltaTime;
            var alpha = SaveManager.LoadReducedMotion()
                ? BASE_HP_DANGER_REDUCED_MOTION_ALPHA
                : BASE_HP_DANGER_MAX_ALPHA
                  * (0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * dangerPulseTime / BASE_HP_DANGER_PULSE));
            if (ratio > BASE_HP_DANGER_THRESHOLD)
                alpha *= 1f - Mathf.Clamp01(dangerRecoveryTime / BASE_HP_DANGER_FADE_DELAY);
            SetDangerColor(alpha);
            PositionDangerWarningIcon();
        }

        private void EnsureScreenVfxLayersIfMissing()
        {
            if (screenVfxLayerPanel == null || dangerVignetteLayerPanel == null) EnsureScreenVfxLayers();
        }

        private void SetDangerColor(float alpha)
                {
                    if (dangerVignetteImage == null || dangerWarningIcon == null) return;

                    if (dangerVignetteImage.sprite == null)
                        dangerVignetteImage.sprite = ChaosVisuals.DangerVignetteSprite;

                    var color = DangerRed;
                    color.a = Mathf.Clamp01(alpha);
                    dangerVignetteImage.color = color;
                    dangerWarningIcon.color = color;
                    dangerVignetteImage.gameObject.SetActive(color.a > 0f);
                    dangerWarningIcon.gameObject.SetActive(color.a > 0f);
                }

        private void PositionDangerWarningIcon()
        {
            if (baseHpFill == null || dangerWarningIcon == null) return;
            var fillRect = baseHpFill.rectTransform;
            var corners = new Vector3[4];
            fillRect.GetWorldCorners(corners);
            var leftCenter = (corners[0] + corners[1]) * 0.5f;
            var canvasScale = canvas != null ? canvas.transform.lossyScale.x : fillRect.lossyScale.x;
            dangerWarningIcon.rectTransform.position = leftCenter - fillRect.right * (16f * canvasScale);
        }

        private void HideDangerVfx()
        {
            if (dangerVisible)
            {
                GameCueBus.Emit(CueKind.DangerState, Vector2.zero, variant: 0);
            }
            dangerVisible = false;
            dangerRecoveryTime = 0f;
            dangerPulseTime = 0f;
            if (dangerVignetteImage != null)
            {
                dangerVignetteImage.color = Color.clear;
                dangerVignetteImage.gameObject.SetActive(false);
            }
            if (dangerWarningIcon != null)
            {
                dangerWarningIcon.color = Color.clear;
                dangerWarningIcon.gameObject.SetActive(false);
            }
        }

        private void HandleGambleSettlementVfx(YahtzeeRank rank, int stake, int payout, bool isLive)
                {
                    StartSettlementBurst(rank, stake, payout);
                }

        internal void StartSettlementBurst(YahtzeeRank rank, int stake, int payout)
                {
                    EnsureScreenVfxLayersIfMissing();
                    StopTransientScreenVfx();
                    settlementBurstCoroutine = startCoroutine(
                        RunSettlementBurst(rank, Mathf.Max(0, stake), Mathf.Max(0, payout)));
                }

        private IEnumerator RunSettlementBurst(YahtzeeRank rank, int stake, int payout)
                {
                    var profile = GetSettlementVfxProfile(rank);
                    var reducedMotion = SaveManager.LoadReducedMotion();
                    var duration = profile.Duration * (reducedMotion ? 0.7f : 1f);
                    var flashAlpha = reducedMotion ? 0f : profile.FlashAlpha;
                    var particleCount = reducedMotion ? Mathf.CeilToInt(profile.ParticleCount * 0.25f) : profile.ParticleCount;
                    var isLoss = IsLosingSettlement(stake, payout);
                    ConfigureSettlementLabels(rank, stake, payout);
                    EmitYahtzeeConfetti(particleCount);

                    var payoutTickCount = !isLoss ? GetPayoutTickCount(payout) : 0;
                    var payoutTickInterval = GetPayoutTickInterval(payout, duration);
                    var emittedPayoutTicks = 0;
                    var nextPayoutTickTime = payoutTickInterval;
                    var elapsed = 0f;
                    while (elapsed < duration)
                    {
                        while (emittedPayoutTicks < payoutTickCount && elapsed >= nextPayoutTickTime)
                        {
                            GameCueBus.Emit(CueKind.PayoutTick, Vector2.zero);
                            emittedPayoutTicks++;
                            nextPayoutTickTime = payoutTickInterval * (emittedPayoutTicks + 1);
                        }

                        var flashT = Mathf.Clamp01(elapsed / YAHTZEE_FLASH_DURATION);
                        SetScreenFlashAlpha(flashAlpha * Mathf.Sin(flashT * Mathf.PI));
                        if (burstAmount != null)
                        {
                            var countT = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration * 0.6f));
                            var amount = GetSettlementDisplayAmount(stake, payout, countT, profile.CountUp);
                            burstAmount.text = isLoss
                                ? amount.ToString("N0")
                                : payout > 0 ? "+" + amount.ToString("N0") : string.Empty;
                            var fade = 1f - Mathf.Clamp01((elapsed - duration + 0.25f) / 0.25f);
                            var amountColor = burstAmount.color;
                            amountColor.a = fade;
                            burstAmount.color = amountColor;
                            if (burstLabel != null)
                            {
                                var labelColor = burstLabel.color;
                                labelColor.a = fade;
                                burstLabel.color = labelColor;
                            }
                        }
                        yield return null;
                        elapsed += Time.deltaTime;
                    }

                    HideTransientScreenVfx();
                    settlementBurstCoroutine = null;
                }

        private void ConfigureSettlementLabels(YahtzeeRank rank, int stake, int payout)
                {
                    if (burstLabel == null || burstAmount == null) return;
                    var isLoss = IsLosingSettlement(stake, payout);
                    burstLabel.gameObject.SetActive(true);
                    burstAmount.gameObject.SetActive(true);
                    burstLabel.text = GetSettlementLabel(rank);
                    burstAmount.text = isLoss
                        ? stake.ToString("N0")
                        : payout > 0 ? "+" + payout.ToString("N0") : string.Empty;
                    var accent = rank == YahtzeeRank.None ? SettlementGray
                        : rank == YahtzeeRank.FourOfAKind || rank == YahtzeeRank.Yahtzee ? SettlementGold : Color.white;
                    burstLabel.color = accent;
                    burstAmount.color = isLoss ? DangerRed : accent;
                }

        private static string GetSettlementLabel(YahtzeeRank rank)
        {
            if (rank == YahtzeeRank.None) return "꽝";
            if (rank == YahtzeeRank.Yahtzee) return "YAHTZEE!";
            return YahtzeeGambleSystem.GetPatternName(rank)
                   + "  ×" + YahtzeeGambleSystem.GetMultiplier(rank).ToString("0.0#");
        }

        private void EmitYahtzeeConfetti(int count)
        {
            EnsureYahtzeeConfettiParticles();
            if (yahtzeeConfettiParticles == null || count <= 0 || screenVfxLayerPanel == null) return;
            yahtzeeConfettiParticles.Clear(true);
            var rect = screenVfxLayerPanel.GetComponent<RectTransform>().rect;
            for (var i = 0; i < Mathf.Min(count, YAHTZEE_MAX_PARTICLES); i++)
            {
                var emit = new ParticleSystem.EmitParams
                {
                    position = new Vector3(UnityEngine.Random.Range(rect.xMin * 0.9f, rect.xMax * 0.9f),
                        UnityEngine.Random.Range(rect.yMax - 80f, rect.yMax + 40f), 0f),
                    velocity = new Vector3(UnityEngine.Random.Range(-85f, 85f), UnityEngine.Random.Range(-260f, -140f), 0f),
                    startColor = Color.Lerp(SettlementGold, Color.white, UnityEngine.Random.value),
                    startLifetime = UnityEngine.Random.Range(0.7f, 1.6f),
                    startSize = UnityEngine.Random.Range(18f, 42f),
                    rotation = UnityEngine.Random.Range(0f, 360f)
                };
                yahtzeeConfettiParticles.Emit(emit, 1);
            }
        }

        private void HandleScreenVfxCue(in GameCueSignal signal)
        {
            if (signal.Kind == CueKind.UltimateActivate) StartUltimateCutIn(signal.Variant);
        }

        private void StartUltimateCutIn(int commanderId)
        {
            EnsureScreenVfxLayersIfMissing();
            StopTransientScreenVfx();
            lastUltimateCommanderId = commanderId;
            ultimateCutInCoroutine = startCoroutine(RunUltimateCutIn(commanderId));
        }

        private IEnumerator RunUltimateCutIn(int commanderId)
        {
            var reducedMotion = SaveManager.LoadReducedMotion();
            var sprite = GetUltimateIdentitySprite(commanderId);
            if (ultimateIdentityImage != null)
            {
                ultimateIdentityImage.sprite = sprite;
                ultimateIdentityImage.color = sprite != null ? Color.white : Color.clear;
                ultimateIdentityImage.gameObject.SetActive(sprite != null);
                ultimateIdentityImage.rectTransform.localScale = Vector3.one * 1.4f;
            }

            var elapsed = 0f;
            const float scaleDuration = 0.18f;
            const float holdDuration = 0.4f;
            const float fadeDuration = 0.25f;
            var total = scaleDuration + holdDuration + fadeDuration;
            while (elapsed < total)
            {
                elapsed += Time.deltaTime;
                if (!reducedMotion)
                {
                    var flashT = Mathf.Clamp01(elapsed / 0.1f);
                    SetScreenFlashAlpha(ULT_SCREEN_FLASH_ALPHA * (1f - flashT));
                }
                if (ultimateIdentityImage != null)
                {
                    var scaleT = Mathf.Clamp01(elapsed / scaleDuration);
                    var eased = 1f - Mathf.Pow(1f - scaleT, 3f);
                    ultimateIdentityImage.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, eased);
                    var fadeT = Mathf.Clamp01((elapsed - scaleDuration - holdDuration) / fadeDuration);
                    var color = ultimateIdentityImage.color;
                    color.a = 1f - fadeT;
                    ultimateIdentityImage.color = color;
                }
                yield return null;
            }

            HideTransientScreenVfx();
            ultimateCutInCoroutine = null;
        }

        private Sprite GetUltimateIdentitySprite(int commanderId)
        {
            return skin != null && manager != null
                ? skin.GetCommanderPortraitSprite(manager.SelectedCommander)
                : null;
        }

        private void SetScreenFlashAlpha(float alpha)
        {
            if (screenFlashImage == null) return;
            var color = Color.white;
            color.a = Mathf.Clamp01(alpha);
            screenFlashImage.color = color;
            screenFlashImage.gameObject.SetActive(color.a > 0f);
        }

        private void StopTransientScreenVfx()
        {
            if (settlementBurstCoroutine != null)
            {
                stopCoroutine(settlementBurstCoroutine);
                settlementBurstCoroutine = null;
            }
            if (ultimateCutInCoroutine != null)
            {
                stopCoroutine(ultimateCutInCoroutine);
                ultimateCutInCoroutine = null;
            }
            HideTransientScreenVfx();
        }

        private void HideTransientScreenVfx()
        {
            SetScreenFlashAlpha(0f);
            if (burstLabel != null)
            {
                burstLabel.color = Color.clear;
                burstLabel.gameObject.SetActive(false);
            }
            if (burstAmount != null)
            {
                burstAmount.color = Color.clear;
                burstAmount.gameObject.SetActive(false);
            }
            if (ultimateIdentityImage != null)
            {
                ultimateIdentityImage.color = Color.clear;
                ultimateIdentityImage.rectTransform.localScale = Vector3.one;
                ultimateIdentityImage.gameObject.SetActive(false);
            }
            if (yahtzeeConfettiParticles != null)
                yahtzeeConfettiParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        internal void CancelScreenVfx()
        {
            StopTransientScreenVfx();
            HideDangerVfx();
        }
    

        private static bool IsLosingSettlement(int stake, int payout)
                {
                    return stake > 0 && payout < stake;
                }

        internal static int GetSettlementDisplayAmount(int stake, int payout, float progress, bool countUp)
        {
            var eased = 1f - Mathf.Pow(1f - Mathf.Clamp01(progress), 3f);
            if (IsLosingSettlement(stake, payout))
            {
                return Mathf.RoundToInt(Mathf.Lerp(stake, payout, eased));
            }

            return countUp ? Mathf.RoundToInt(Mathf.Max(0, payout) * eased) : Mathf.Max(0, payout);
        }
        internal void RefreshBaseHpFill()
        {
            if (baseHpFill == null)
            {
                return;
            }

            var hpRatio = manager.BaseHp.MaxHp > 0 ? Mathf.Clamp01((float)manager.BaseHp.Hp / manager.BaseHp.MaxHp) : 0f;
            baseHpFill.fillAmount = hpRatio;
            baseHpFill.color = hpRatio <= BASE_HP_DANGER_THRESHOLD ? DangerRed : new Color(0.30f, 0.84f, 0.52f, 0.92f);
        }


        private RectTransform ultimateButtonRect;
        private Outline ultimateReadyOutline;
        private bool ultimateReadyForVisuals;

        internal void RetrofitIngameVisuals()
        {
            retrofitDiceOverlayVisuals();
            inGameProfileReadyRect = retrofitRunInfoVisuals();
            RetrofitInGameHudActionBarLayout();
            RetrofitUltimateRingVisuals();
        }


        private void RetrofitInGameHudActionBarLayout()
        {
            var actionBar = FindChild(runPanel != null ? runPanel.transform : null, "Buttons");
            if (actionBar == null)
            {
                return;
            }

            for (var i = 0; i < inGameHudActionSlots.Length; i++)
            {
                var slot = inGameHudActionSlots[i];
                var target = FindChild(actionBar.transform, slot.Name);
                if (target == null)
                {
                    continue;
                }

                Place(target.GetComponent<RectTransform>(), slot.X, 0f, slot.Width, slot.Height);
            }

            RetrofitInGameHudActionBarChildren(actionBar.transform);
        }

        private static void RetrofitInGameHudActionBarChildren(Transform actionBar)
        {
            var drawButton = FindChild(actionBar, "ROLL TOWER");
            PlaceChild(drawButton != null ? drawButton.transform : null, "DrawLabel", 0f, -13f, 140f, 38f);

            var gambleButton = FindChild(actionBar, "GAMBLE 40");
            var gambleRoot = gambleButton != null ? gambleButton.transform : null;
            PlaceChild(gambleRoot, "GambleIcon", 0f, 20f, 62f, 50f);
            PlaceChild(gambleRoot, "GambleLabel", 0f, -34f, 108f, 32f);
            SetChildFontSize(gambleRoot, "GambleLabel", 22f);
        }

        private static void PlaceChild(Transform parent, string childName, float x, float y, float width, float height)
        {
            var child = FindChild(parent, childName);
            if (child != null)
            {
                Place(child.GetComponent<RectTransform>(), x, y, width, height);
            }
        }

        private static void SetChildFontSize(Transform parent, string childName, float fontSize)
        {
            var child = FindChild(parent, childName);
            var label = FindFirstLabel(child);
            if (label == null)
            {
                return;
            }

            label.fontSize = fontSize;
            label.fontSizeMin = Mathf.Max(12f, fontSize * 0.55f);
            label.fontSizeMax = fontSize;
        }

        private void RetrofitUltimateRingVisuals()
        {
            var actionBar = FindChild(runPanel != null ? runPanel.transform : null, "Buttons");
            var ultimate = FindChild(actionBar != null ? actionBar.transform : null, "ULTIMATE");
            if (ultimate == null)
            {
                return;
            }

            var glow = FindChild(ultimate.transform, "UltimateReadyGlow");
            if (glow != null)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(glow);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(glow);
                }
            }

            ultimateReadyGlow = null;
            ultimateButtonRect = ultimate.GetComponent<RectTransform>();
            var backgroundObject = FindChild(ultimate.transform, "UltimateRingBackground");
            ultimateRingBackground = backgroundObject != null ? backgroundObject.GetComponent<Image>() : null;
            if (ultimateRingBackground != null)
            {
                ultimateRingBackground.color = ChaosDiceUiPalette.BgWallSlot;
                ultimateReadyOutline = GetOrAddComponent<Outline>(backgroundObject);
                ConfigureOutline(ultimateReadyOutline, ChaosDiceUiPalette.UltReady, 8f);
                ultimateReadyOutline.enabled = false;
            }

            var fillObject = FindChild(ultimate.transform, "UltimateRingFill");
            ultimateRingFill = fillObject != null ? fillObject.GetComponent<Image>() : null;
            if (ultimateRingFill != null)
            {
                ultimateRingFill.color = ChaosDiceUiPalette.UltGaugeFill;
            }

            var badge = FindChild(ultimate.transform, "UltimateChargeBadge");
            if (badge != null)
            {
                SetImageColor(badge, ChaosDiceUiPalette.PanelCream);
                SetFirstLabelColor(badge, ChaosDiceUiPalette.TextBody);
            }

            SetTextColor(ultimate.transform, "UltimateChargeText", ChaosDiceUiPalette.TextBody);
        }

        internal void RefreshUltimateRingVisuals(bool ready)
        {
            ultimateReadyForVisuals = ready;
            if (ultimateRingFill != null)
            {
                ultimateRingFill.color = ready
                    ? ChaosDiceUiPalette.UltReady
                    : ChaosDiceUiPalette.UltGaugeFill;
            }

            if (ultimateRingBackground != null)
            {
                ultimateRingBackground.color = ChaosDiceUiPalette.BgWallSlot;
            }

            if (ultimateReadyOutline != null)
            {
                ultimateReadyOutline.enabled = ready;
            }

            if (!ready && ultimateButtonRect != null)
            {
                ultimateButtonRect.localScale = Vector3.one;
            }
        }

        internal void UpdateUltimateReadyPulse()
        {
            if (ultimateButtonRect != null && ultimateReadyForVisuals)
            {
                var scale = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.035f;
                ultimateButtonRect.localScale = new Vector3(scale, scale, 1f);
            }

            if (inGameProfileReadyRect != null)
            {
                if (inGameProfileReadyRect.gameObject.activeInHierarchy)
                {
                    var scale = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.035f;
                    inGameProfileReadyRect.localScale = new Vector3(scale, scale, 1f);
                }
                else
                {
                    inGameProfileReadyRect.localScale = Vector3.one;
                }
            }
        }

        internal static Color RankColor(YahtzeeRank rank)
        {
            switch (rank)
            {
                case YahtzeeRank.Yahtzee:
                    return ChaosDiceUiPalette.RankYahtzee;
                case YahtzeeRank.FourOfAKind:
                case YahtzeeRank.Straight:
                case YahtzeeRank.FullHouse:
                    return ChaosDiceUiPalette.RankMid;
                case YahtzeeRank.Triple:
                case YahtzeeRank.TwoPair:
                case YahtzeeRank.OnePair:
                    return ChaosDiceUiPalette.RankLow;
                default:
                    return ChaosDiceUiPalette.RankNone;
            }
        }

        internal static Color HandBarColor(HandRank rank)
        {
            switch (rank)
            {
                case HandRank.Yacht:
                    return ChaosDiceUiPalette.RankYahtzee;
                case HandRank.FourKind:
                case HandRank.Straight:
                case HandRank.FullHouse:
                    return ChaosDiceUiPalette.RankMid;
                case HandRank.Triple:
                case HandRank.TwoPair:
                case HandRank.OnePair:
                    return ChaosDiceUiPalette.RankLow;
                default:
                    return ChaosDiceUiPalette.RankNone;
            }
        }

        internal static void ConfigureOutline(Outline outline, Color color, float thickness)
        {
            if (outline == null)
            {
                return;
            }

            outline.effectColor = color;
            outline.effectDistance = new Vector2(thickness, -thickness);
            outline.useGraphicAlpha = false;
        }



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

        private void EnsureSummaryHeader(Transform summary, string name, string icon, float x)
        {
            var header = FindChild(summary, name);
            if (header == null)
            {
                header = AddPixelPanel(summary, name, x, 48f, 250f, 42f,
                    ChaosDiceUiPalette.PanelBrownDeep, null);
                // TODO(color): 통산 카드 전용 픽토 에셋이 확정되면 텍스트 아이콘을 교체한다.
                AddPixelText(header.transform, "Icon", icon, 0f, 0f, 220f, 34f, 22f,
                    ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
            }
        }

        internal TextMeshProUGUI EnsureText(
            Transform parent,
            string name,
            string text,
            float x,
            float y,
            float width,
            float height,
            float size,
            Color color,
            TextAlignmentOptions alignment)
        {
            var existing = FindChild(parent, name);
            var label = FindFirstLabel(existing);
            if (label == null)
            {
                label = AddPixelText(parent, name, text, x, y, width, height, size, color, alignment);
            }
            else
            {
                label.text = text;
                label.color = color;
            }

            return label;
        }

        internal static T GetOrAddComponent<T>(GameObject target) where T : Component
        {
            if (target == null)
            {
                return null;
            }

            var component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        internal static void SetButtonTransitionNone(GameObject target)
        {
            var button = target != null ? target.GetComponent<Button>() : null;
            if (button != null)
            {
                button.transition = Selectable.Transition.None;
            }
        }

        internal static void SetInvisibleGraphic(GameObject target)
        {
            var image = target != null ? target.GetComponent<Image>() : null;
            if (image == null)
            {
                return;
            }

            image.color = ChaosDiceUiPalette.Ink;
            image.canvasRenderer.SetAlpha(0f);
        }

        internal static void SetImageFallback(Transform root, string name, Color fallback)
        {
            SetImageFallback(FindChild(root, name), fallback);
        }

        internal static void SetImageFallback(GameObject target, Color fallback)
        {
            var image = target != null ? target.GetComponent<Image>() : null;
            if (image != null)
            {
                image.color = image.sprite != null ? Color.white : fallback;
            }
        }

        internal static void SetImageColor(Transform root, string name, Color color)
        {
            SetImageColor(FindChild(root, name), color);
        }

        internal static void SetImageColor(GameObject target, Color color)
        {
            var image = target != null ? target.GetComponent<Image>() : null;
            if (image != null)
            {
                image.color = color;
            }
        }

        internal static void SetFirstLabelColor(GameObject target, Color color)
        {
            var label = FindFirstLabel(target);
            if (label != null)
            {
                label.color = color;
            }
        }

        internal static void SetRectHeight(Transform root, string name, float height)
        {
            var target = FindChild(root, name);
            var rect = target != null ? target.GetComponent<RectTransform>() : null;
            if (rect != null)
            {
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            }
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

        internal void Update()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            UpdateRuleTelCoalescing(Time.unscaledTime);
            UpdateRuleFeedbackItems(Time.unscaledDeltaTime);
            UpdateRuleActivationFeedback(Time.deltaTime);
            UpdateRuleBoardMarkers(Time.deltaTime);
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
            if (group == null)
            {
                group = clone.AddComponent<CanvasGroup>();
            }
            group.alpha = 1f;
            group.interactable = false;
            group.blocksRaycasts = false;

            var selectables = clone.GetComponentsInChildren<Selectable>(true);
            for (var i = 0; i < selectables.Length; i++)
            {
                selectables[i].interactable = false;
            }

            var graphics = clone.GetComponentsInChildren<Graphic>(true);
            for (var i = 0; i < graphics.Length; i++)
            {
                graphics[i].raycastTarget = false;
            }

            GameCueBus.Emit(CueKind.RuleClaim, Vector2.zero);
            AddRuleFeedback(clone, start, GetProfileAnchorCenter(), startSize, new Vector2(endWidth, endHeight), RULE_CLAIM_FLY_DURATION, true, true, RuleFeedbackPoolKind.Destroy, 0, null, cloneRect, group, true, 1f, 0.92f);
            PulseProfile(RULE_CLAIM_FLY_DURATION * 0.78f);
        }

        private void HandleRuleActivationChanged(RuleDefinition rule, bool active)
        {
            if (rule == null)
            {
                return;
            }

            EnsureRuleFeedbackLayer();
            var view = AcquireToastVfx();
            if (view == null)
            {
                return;
            }

            var start = GetProfileAnchorCenter() + AUGMENT_TOAST_OFFSET;
            var end = start + new Vector2(0f, 82f);
            var color = active ? RuleFeedbackTierColor(rule.Tier) : new Color(0.52f, 0.54f, 0.60f, 0.92f);
            var message = rule.RuleName + (active ? " \uBC1C\uB3D9" : " \uD574\uC81C");
            view.Configure(color, augmentFamilySprite(rule.IconId), message);
            if (active)
            {
                GameCueBus.Emit(CueKind.RuleTrigger, Vector2.zero);
            }
            AddRuleFeedback(view.gameObject, start, end, new Vector2(430f, 112f), new Vector2(430f, 112f), RULE_TRIGGER_TOAST_DURATION, true, false, RuleFeedbackPoolKind.ToastVfx, 0, view, view.Rect, view.CanvasGroup, true, 0.92f, 1f);
        }

        private void HandleRuleTel(RuleTelSignal signal)
        {
            if (signal.Kind == TelKind.None)
            {
                return;
            }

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

            PlayRuleTelVfx(signal.Kind, signal.WorldPos, signal.Magnitude);
            ruleTelCooldownUntil[key] = now + RuleTelCooldown(signal.Kind);
        }

        private void UpdateRuleTelCoalescing(float now)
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
                PlayRuleTelVfx(kind, worldPos, magnitude);
                ruleTelCooldownUntil[key] = now + RuleTelCooldown(kind);
            }
        }

        private void PlayRuleTelVfx(TelKind kind, Vector2 worldPos, float magnitude)
        {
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
            var duration = Mathf.Clamp(0.34f + strength * 0.06f, 0.38f, 0.52f);
            view.Configure(RuleTelColor(kind));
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
            configureLayerCanvas(ruleFeedbackLayer, 60, false);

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

        private void UpdateRuleFeedbackItems(float deltaTime)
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

        private void UpdateRuleActivationFeedback(float deltaTime)
        {
            ruleFeedbackPollTimer -= deltaTime;
            if (ruleFeedbackPollTimer > 0f || manager == null || manager.Rules == null || manager.Economy == null || manager.BaseHp == null)
            {
                return;
            }

            ruleFeedbackPollTimer = 0.20f;
            manager.Rules.RefreshActivationFeedback(manager.Economy.Gold, manager.BaseHp.Hp, manager.BaseHp.MaxHp, false);
        }

        private void UpdateRuleBoardMarkers(float deltaTime)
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
