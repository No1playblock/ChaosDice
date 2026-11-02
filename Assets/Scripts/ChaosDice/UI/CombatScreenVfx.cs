using BigInteger = System.Numerics.BigInteger;
using System;
using System.Collections;
using System.Collections.Generic;
using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;
using static ChaosDice.CombatHud;

namespace ChaosDice
{
    internal sealed class CombatScreenVfx
    {
        internal const float BOUNDARY_LABEL_OUTLINE = 2.0f;

        internal static void ApplyBaseBoundaryLabelOutline(GameObject panel)
        {
            if (panel == null) return;
            foreach (var label in panel.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                // TMP bypasses UGUI IMeshModifier. Use its supported pre-render hook.
                // Draw four ink copies behind the untouched face, like UGUI Outline.
                label.OnPreRenderText -= OutlineBaseBoundaryMesh;
                label.OnPreRenderText += OutlineBaseBoundaryMesh;
                label.SetVerticesDirty();
            }
        }

        private static void OutlineBaseBoundaryMesh(TMP_TextInfo textInfo)
        {
            for (var m = 0; m < textInfo.materialCount; m++)
            {
                var info = textInfo.meshInfo[m];
                var count = info.vertexCount;
                if (count == 0 || count * 5 > 65532) continue;
                if (info.vertices.Length < count * 5) info.ResizeMeshInfo(count * 5 / 4);
                // Preserve the original face as the last layer, so ink never covers it.
                Array.Copy(info.vertices, 0, info.vertices, count * 4, count);
                Array.Copy(info.uvs0, 0, info.uvs0, count * 4, count);
                Array.Copy(info.uvs2, 0, info.uvs2, count * 4, count);
                Array.Copy(info.colors32, 0, info.colors32, count * 4, count);
                for (var copy = 0; copy < 4; copy++)
                {
                    var offset = new Vector3((copy % 2 == 0 ? -1f : 1f) * BOUNDARY_LABEL_OUTLINE,
                        (copy < 2 ? -1f : 1f) * BOUNDARY_LABEL_OUTLINE, 0f);
                    for (var i = 0; i < count; i++)
                    {
                        var source = count * 4 + i;
                        var target = count * copy + i;
                        info.vertices[target] = info.vertices[source] + offset;
                        info.uvs0[target] = info.uvs0[source];
                        info.uvs2[target] = info.uvs2[source];
                        Color32 ink = ChaosDiceUiPalette.Ink;
                        ink.a = info.colors32[source].a;
                        info.colors32[target] = ink;
                    }
                }
                info.vertexCount = count * 5;
                textInfo.meshInfo[m] = info;
            }
        }

        internal const float BOUNDARY_FLASH_DURATION = 0.22f;
        private readonly Func<GameObject> baseBoundaryPanelAccessor;
        private GameObject boundaryTarget;
        private Graphic[] boundaryGraphics = Array.Empty<Graphic>();
        private Color[] boundaryRestColors = Array.Empty<Color>();
        private int boundaryChildCount;
        private Coroutine boundaryFlashCoroutine;
        private bool boundaryFlashing;
        private float boundaryElapsed;
        private float boundaryDuration;

        internal static float GetBoundaryFlashDuration(int gameSpeed)
        {
            return ObjectPoolManager.ReadableDuration(
                BOUNDARY_FLASH_DURATION, ObjectPoolManager.MIN_READABLE_FLASH, gameSpeed);
        }

        private void CacheBaseBoundaryGraphics(GameObject panel)
        {
            if (panel == boundaryTarget && panel != null && panel.transform.childCount == boundaryChildCount
                && boundaryGraphics.Length > 0)
            {
                var valid = true;
                foreach (var graphic in boundaryGraphics)
                    if (graphic == null || !graphic.transform.IsChildOf(panel.transform)) { valid = false; break; }
                if (valid) return;
            }

            boundaryTarget = panel;
            boundaryChildCount = panel != null ? panel.transform.childCount : 0;
            var graphics = new List<Graphic>();
            if (panel != null && boundaryChildCount > 0)
            {
                foreach (var child in panel.GetComponentsInChildren<Image>(true))
                    if (child.gameObject != panel) graphics.Add(child);
                foreach (var child in panel.GetComponentsInChildren<TextMeshProUGUI>(true))
                    if (child.gameObject != panel) graphics.Add(child);
            }
            boundaryGraphics = graphics.ToArray();
            boundaryRestColors = new Color[boundaryGraphics.Length];
            for (var i = 0; i < boundaryGraphics.Length; i++)
                boundaryRestColors[i] = boundaryGraphics[i].color;
        }

        internal void StartBaseBoundaryFlash(int gameSpeed)
        {
            StopBaseBoundaryFlash();
            CacheBaseBoundaryGraphics(baseBoundaryPanelAccessor?.Invoke());
            if (boundaryGraphics.Length == 0) return;
            boundaryElapsed = 0f;
            boundaryDuration = GetBoundaryFlashDuration(gameSpeed);
            boundaryFlashing = true;
            ApplyBaseBoundaryFlash(0f);
            boundaryFlashCoroutine = startCoroutine?.Invoke(RunBaseBoundaryFlash());
        }

        private IEnumerator RunBaseBoundaryFlash()
        {
            while (boundaryFlashing)
            {
                yield return null;
                AdvanceBaseBoundaryFlash(Time.deltaTime);
            }
            boundaryFlashCoroutine = null;
        }

        internal void AdvanceBaseBoundaryFlash(float deltaTime)
        {
            if (!boundaryFlashing) return;
            if (boundaryTarget == null || baseBoundaryPanelAccessor?.Invoke() != boundaryTarget)
            {
                ApplyBaseBoundaryFlash(1f);
                boundaryFlashing = false;
                return;
            }
            boundaryElapsed += Mathf.Max(0f, deltaTime);
            var progress = Mathf.Clamp01(boundaryElapsed / boundaryDuration);
            ApplyBaseBoundaryFlash(progress);
            if (progress >= 1f) boundaryFlashing = false;
        }

        private void ApplyBaseBoundaryFlash(float progress)
        {
            for (var i = 0; i < boundaryGraphics.Length; i++)
                if (boundaryGraphics[i] != null)
                    boundaryGraphics[i].color = Color.Lerp(ChaosDiceUiPalette.Red, boundaryRestColors[i], progress);
        }

        internal void StopBaseBoundaryFlash()
        {
            if (boundaryFlashCoroutine != null)
            {
                stopCoroutine?.Invoke(boundaryFlashCoroutine);
                boundaryFlashCoroutine = null;
            }
            if (boundaryFlashing) ApplyBaseBoundaryFlash(1f);
            boundaryFlashing = false;
        }

        private const string YahtzeeConfettiResourcePath = "Combat/YahtzeeConfettiParticles";
        private static readonly Color SettlementGray = new Color32(0x91, 0x91, 0x91, 0xFF);
        private static readonly Color SettlementGold = new Color32(0xFF, 0xC3, 0x34, 0xFF);
        private const float HP_BAR_PUNCH_SCALE = 1.12f;
        
        internal const float SETTLEMENT_INTENSITY_CAP = 1.0f;
        internal const float SETTLEMENT_INTENSITY_GAIN = 1.0f;
        internal const float SETTLEMENT_SIZE_GAIN = 0.35f;
        internal const float WAVE_BANNER_DURATION = 0.65f;
        internal const float BOSS_WARN_DURATION = 1.0f;
        internal const float BOSS_INTRO_DURATION = 1.2f;
        internal const string BOSS_DISPLAY_NAME = "코요테 두목";
private const float HP_BAR_PUNCH_DURATION = 0.18f;

        private readonly Func<ChaosDiceUiSkin> skinAccessor;
        private readonly Func<GameLoopManager> managerAccessor;
        private readonly Func<Canvas> canvasAccessor;
        private readonly Func<GameObject> runPanelAccessor;
        private readonly Func<Image> baseHpFillAccessor;
        private readonly Func<YahtzeeRank, string> rankDisplayName;
        private ChaosDiceUiSkin skin => skinAccessor();
        private GameLoopManager manager => managerAccessor();
        private Canvas canvas => canvasAccessor();
        private GameObject runPanel => runPanelAccessor();
        private Image baseHpFill => baseHpFillAccessor();
        private RectTransform baseHpGauge =>
            baseHpFill != null ? baseHpFill.rectTransform.parent as RectTransform : null;
        private readonly Func<IEnumerator, Coroutine> startCoroutine;
        
        private Action requestDrawReadyGlow;
private readonly Action<Coroutine> stopCoroutine;

        private GameObject screenVfxLayerPanel;
        private GameObject dangerVignetteLayerPanel;
        private Image dangerVignetteImage;
        private Image dangerWarningIcon;
        private Image screenFlashImage;
        private TextMeshProUGUI burstLabel;
        
        
        private Vector3 burstAmountRestScale;
        private bool hasBurstAmountRestScale;
private TextMeshProUGUI burstDetail;
private TextMeshProUGUI burstAmount;
        private TextMeshProUGUI waveBanner;
        private Image waveWarningIcon;
        private Image bossSpawnImpact;
        private Image ultimateIdentityImage;
        private ParticleSystem yahtzeeConfettiParticles;
        private YahtzeeSettlementBanner yahtzeeBanner;
        private Coroutine settlementBurstCoroutine;
        private Coroutine ultimateCutInCoroutine;
        private Coroutine baseHpPunchCoroutine;
        private Coroutine waveBannerCoroutine;
        private RectTransform baseHpPunchTarget;
        private float dangerPulseTime;
        private float dangerRecoveryTime;
        private bool dangerVisible;
        private int lastUltimateCommanderId = -1;

        internal CombatScreenVfx(
            Func<ChaosDiceUiSkin> skinAccessor,
            Func<GameLoopManager> managerAccessor,
            Func<Canvas> canvasAccessor,
            Func<GameObject> runPanelAccessor,
            Func<Image> baseHpFillAccessor,
            Func<IEnumerator, Coroutine> startCoroutine,
            Action<Coroutine> stopCoroutine,
            Func<YahtzeeRank, string> rankDisplayName = null, Func<GameObject> baseBoundaryPanelAccessor = null)
        {
            this.skinAccessor = skinAccessor ?? throw new ArgumentNullException(nameof(skinAccessor));
            this.managerAccessor = managerAccessor ?? throw new ArgumentNullException(nameof(managerAccessor));
            this.canvasAccessor = canvasAccessor ?? throw new ArgumentNullException(nameof(canvasAccessor));
            this.runPanelAccessor = runPanelAccessor ?? throw new ArgumentNullException(nameof(runPanelAccessor));
            this.baseHpFillAccessor = baseHpFillAccessor ?? throw new ArgumentNullException(nameof(baseHpFillAccessor));
            this.startCoroutine = startCoroutine;
            this.stopCoroutine = stopCoroutine;
            this.rankDisplayName = rankDisplayName;
            this.baseBoundaryPanelAccessor = baseBoundaryPanelAccessor;
        }

        internal GameObject DangerVignetteLayerPanel => dangerVignetteLayerPanel;
        internal GameObject ScreenVfxLayerPanel => screenVfxLayerPanel;
        internal TextMeshProUGUI BurstAmount => burstAmount;
        internal TextMeshProUGUI WaveBanner => waveBanner;
        internal Image WaveWarningIcon => waveWarningIcon;
        internal Image BossSpawnImpact => bossSpawnImpact;
        internal bool DangerVisible => dangerVisible;

        internal void SetDangerVisibleForRelay(bool value)
        {
            dangerVisible = value;
        }

        internal void HideDangerVfxForRelay()
        {
            HideDangerVfx();
        }

        internal void ForwardGambleSettlementVfx(YahtzeeRank rank, BigInteger stake, BigInteger payout, bool isLive)
        {
            HandleGambleSettlementVfx(rank, stake, payout, isLive);
        }

        internal void ForwardScreenVfxCue(in GameCueSignal signal)
        {
            HandleScreenVfxCue(in signal);
        }

internal void SetDrawReadyGlowRequester(Action requester)
        {
            requestDrawReadyGlow = requester;
        }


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

        internal static SettlementVfxProfile GetSettlementVfxProfile(YahtzeeRank rank)
        {
            return SettlementProfiles.TryGetValue(rank, out var profile)
                ? profile
                : SettlementProfiles[YahtzeeRank.None];
        }

        internal void BindScreenVfxEvents(Action<YahtzeeRank, BigInteger, BigInteger, bool> handleGambleSettlementVfx, GameCueHandler handleScreenVfxCue)
        {
            YahtzeeGambleSystem.OnGambleResolved -= handleGambleSettlementVfx;
            YahtzeeGambleSystem.OnGambleResolved += handleGambleSettlementVfx;
            GameCueBus.OnGameCue -= handleScreenVfxCue;
            GameCueBus.OnGameCue += handleScreenVfxCue;
        }

        internal void UnbindScreenVfxEvents(Action<YahtzeeRank, BigInteger, BigInteger, bool> handleGambleSettlementVfx, GameCueHandler handleScreenVfxCue)
        {
            YahtzeeGambleSystem.OnGambleResolved -= handleGambleSettlementVfx;
            GameCueBus.OnGameCue -= handleScreenVfxCue;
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
                
                burstDetail = CreateScreenText("BurstDetail", screenVfxLayerPanel.transform, 34f, -70f);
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

            ConfigureLayerCanvas(dangerVignetteLayerPanel, 44, false);
            ConfigureLayerCanvas(screenVfxLayerPanel, 54, false);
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
            
            var detail = FindChild(root, "BurstDetail");
var amount = FindChild(root, "BurstAmount");
            var identity = FindChild(root, "UltIdentity");
            screenFlashImage = flash != null ? flash.GetComponent<Image>() : null;
            burstLabel = label != null ? label.GetComponent<TextMeshProUGUI>() : null;
            
            burstDetail = detail != null ? detail.GetComponent<TextMeshProUGUI>() : null;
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
            if (screenVfxLayerPanel == null || dangerVignetteLayerPanel == null)
                EnsureScreenVfxLayers();
            EnsureRuntimeBurstDetail();
            EnsureRuntimeWaveBanner();
        }

private void EnsureRuntimeBurstDetail()
        {
            if (!Application.isPlaying || screenVfxLayerPanel == null || burstDetail != null)
            {
                return;
            }

            var existing = FindChild(screenVfxLayerPanel.transform, "BurstDetail");
            burstDetail = existing != null
                ? existing.GetComponent<TextMeshProUGUI>()
                : CreateScreenText("BurstDetail", screenVfxLayerPanel.transform, 34f, -70f);
        }

        private void EnsureRuntimeWaveBanner()
        {
            if (!Application.isPlaying || screenVfxLayerPanel == null)
            {
                return;
            }

            if (waveBanner == null)
            {
                var existingBanner = FindChild(screenVfxLayerPanel.transform, "WaveBanner");
                waveBanner = existingBanner != null
                    ? existingBanner.GetComponent<TextMeshProUGUI>()
                    : CreateScreenText("WaveBanner", screenVfxLayerPanel.transform, 56f, 260f);
            }

            if (waveWarningIcon == null)
            {
                var existingWarning = FindChild(screenVfxLayerPanel.transform, "WaveAnnouncementIcon");
                if (existingWarning != null)
                {
                    waveWarningIcon = existingWarning.GetComponent<Image>();
                }
                else
                {
                    waveWarningIcon = CreateScreenImage(
                        "WaveAnnouncementIcon",
                        screenVfxLayerPanel.transform,
                        skin != null ? skin.TowerUpgradeWarningIcon : null,
                        Color.clear,
                        false);
                    var warningRect = waveWarningIcon.rectTransform;
                    warningRect.anchorMin = warningRect.anchorMax = warningRect.pivot =
                        new Vector2(0.5f, 0.5f);
                    warningRect.anchoredPosition = new Vector2(-330f, 215f);
                    warningRect.sizeDelta = new Vector2(52f, 52f);
                }
            }

            if (bossSpawnImpact == null)
            {
                var existingImpact = FindChild(screenVfxLayerPanel.transform, "BossSpawnImpact");
                if (existingImpact != null)
                {
                    bossSpawnImpact = existingImpact.GetComponent<Image>();
                }
                else
                {
                    bossSpawnImpact = CreateScreenImage(
                        "BossSpawnImpact",
                        screenVfxLayerPanel.transform,
                        ChaosVisuals.CircleSprite,
                        Color.clear,
                        false);
                    var impactRect = bossSpawnImpact.rectTransform;
                    impactRect.anchorMin = impactRect.anchorMax = impactRect.pivot =
                        new Vector2(0.5f, 0.5f);
                    impactRect.sizeDelta = new Vector2(170f, 170f);
                }
            }
        }



        internal void SetDangerColor(float alpha)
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

        private void HandleGambleSettlementVfx(YahtzeeRank rank, BigInteger stake, BigInteger payout, bool isLive)
                {
                    if (GameLoopManager.IsOpenGambleResolutionInProgress) return;
                    // The manual DiceOverlay presents its confirmed result after GameLoopManager
                    // applies rewards. This earlier gamble event must not start a second celebration.
                    var manualOverlay = canvas != null ? FindChild(canvas.transform, "DiceOverlay") : null;
                    if (manualOverlay != null && manualOverlay.activeInHierarchy) return;
                    StartSettlementBurst(rank, stake, payout);
                }

        internal void StartSettlementBurst(YahtzeeRank rank, BigInteger stake, BigInteger payout)
                {
                    EnsureScreenVfxLayersIfMissing();
                    StopTransientScreenVfx();
                    settlementBurstCoroutine = startCoroutine(
                        RunSettlementBurst(rank, BigInteger.Max(0, stake), BigInteger.Max(0, payout)));
                }

private IEnumerator RunSettlementBurst(YahtzeeRank rank, BigInteger stake, BigInteger payout)
        {
            var lossYahtzee = rank == YahtzeeRank.Yahtzee && payout <= stake;
            var profile = GetSettlementVfxProfile(lossYahtzee ? YahtzeeRank.None : rank);
            var reducedMotion = SaveManager.LoadReducedMotion();
            var duration = profile.Duration * (reducedMotion ? 0.7f : 1f);
            var flashAlpha = reducedMotion ? 0f : profile.FlashAlpha;
            var currentGold = manager != null && manager.Economy != null ? manager.Economy.Gold : 0;
            var goldBefore = GetSettlementGoldBefore(stake, currentGold);
            var intensity = GetSettlementIntensity(stake, payout, currentGold);
            var particleCount = GetSettlementParticleCount(profile.ParticleCount, intensity, reducedMotion);
            var net = payout - stake;
            var isLoss = IsLosingSettlement(stake, payout);
            ConfigureSettlementLabels(rank, stake, payout);
            ApplySettlementAmountScale(intensity);
            if (YahtzeeSettlementBanner.ShouldCelebrate(rank, stake, payout) && screenVfxLayerPanel != null)
            {
                yahtzeeBanner = YahtzeeSettlementBanner.CreateIfMissing(screenVfxLayerPanel.transform,
                    burstLabel != null ? burstLabel.font : null);
                if (yahtzeeBanner != null)
                {
                    yahtzeeBanner.Show(stake, payout);
                    if (burstLabel != null) burstLabel.gameObject.SetActive(false);
                    if (burstAmount != null) burstAmount.gameObject.SetActive(false);
                    if (burstDetail != null) burstDetail.gameObject.SetActive(false);
                }
            }
            EmitYahtzeeConfetti(particleCount);
            if (net > 0 && manager != null)
            {
                if (manager.ObjectPool != null)
                    manager.ObjectPool.PlaySettlementGoldFlight(net, intensity);
                if (ShouldGlowDrawButton(goldBefore, net, manager.GetTowerRollCost()))
                    requestDrawReadyGlow?.Invoke();
            }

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
                    burstAmount.text = FormatSigned(amount);
                    var fade = 1f - Mathf.Clamp01((elapsed - duration + 0.25f) / 0.25f);
                    if (yahtzeeBanner != null && yahtzeeBanner.gameObject.activeSelf)
                        yahtzeeBanner.Present(reducedMotion ? net : amount, elapsed, fade, reducedMotion);
                    var amountColor = burstAmount.color;
                    amountColor.a = fade;
                    burstAmount.color = amountColor;
                    if (burstLabel != null)
                    {
                        var labelColor = burstLabel.color;
                        labelColor.a = fade;
                        burstLabel.color = labelColor;
                    }
                    if (burstDetail != null)
                    {
                        var detailColor = burstDetail.color;
                        detailColor.a = fade;
                        burstDetail.color = detailColor;
                    }
                }
                yield return null;
                elapsed += Time.deltaTime;
            }

            HideTransientScreenVfx();
            settlementBurstCoroutine = null;
        }

internal void ConfigureSettlementLabels(YahtzeeRank rank, BigInteger stake, BigInteger payout)
        {
            if (burstLabel == null || burstAmount == null) return;
            var net = payout - stake;
            burstLabel.gameObject.SetActive(true);
            burstAmount.gameObject.SetActive(true);
            burstLabel.text = GetSettlementLabel(rank, stake, payout);
            burstAmount.text = FormatSigned(net);
            var accent = rank == YahtzeeRank.None ? SettlementGray
                : rank == YahtzeeRank.FourOfAKind || rank == YahtzeeRank.Yahtzee ? SettlementGold : Color.white;
            burstLabel.color = net < 0 ? DangerRed : accent;
            burstAmount.color = net >= 0 ? accent : DangerRed;

            if (burstDetail != null)
            {
                burstDetail.gameObject.SetActive(true);
                burstDetail.text = GetSettlementDetailText(stake, payout);
                burstDetail.color = ChaosDiceUiPalette.TextBody;
            }
        }

        internal string GetSettlementLabel(YahtzeeRank rank, BigInteger stake, BigInteger payout)
        {
            if (rank == YahtzeeRank.None) return "꽝";
            if (rank == YahtzeeRank.Yahtzee) return payout > stake ? "야추!" : "야추";

            var displayName = rankDisplayName != null
                ? rankDisplayName(rank)
                : YahtzeeGambleSystem.GetPatternName(rank);
            return displayName
                   + "  x" + GetEffectiveMultiplier(stake, payout).ToString("0.0#");
        }

        /// <summary>
        /// 실제 반환액을 베팅액으로 나눈 실효 배율이다. 증강과 커맨더 보정을 포함한다.
        /// </summary>
        internal static float GetEffectiveMultiplier(BigInteger stake, BigInteger payout)
        {
            return stake > 0 ? GoldMath.Ratio(payout, stake) : 0f;
        }


internal static string GetSettlementDetailText(BigInteger stake, BigInteger payout)
        {
            return $"정산 {BigInteger.Max(0, payout):N0} - 베팅 {BigInteger.Max(0, stake):N0}";
        }

internal static BigInteger GetSettlementGoldBefore(BigInteger stake, BigInteger currentGold)
        {
            return BigInteger.Max(1, BigInteger.Max(0, currentGold) + BigInteger.Max(0, stake));
        }

internal static bool ShouldGlowDrawButton(BigInteger goldBefore, BigInteger net, BigInteger rollCost)
        {
            return rollCost > 0
                && net > 0
                && goldBefore < rollCost
                && goldBefore + net >= rollCost;
        }


        /// <summary>정산 직전 재산 대비 순이익 비율. 족보(배율)와 독립된 두 번째 강도 축이다.</summary>
        internal static float GetSettlementIntensity(BigInteger stake, BigInteger payout, BigInteger currentGold)
        {
            var net = payout - stake;
            if (net <= 0) return 0f;

            var goldBefore = GetSettlementGoldBefore(stake, currentGold);
            return Mathf.Clamp(GoldMath.Ratio(net, goldBefore), 0f, SETTLEMENT_INTENSITY_CAP);
        }

        internal static int GetSettlementParticleCount(int baseCount, float intensity, bool reducedMotion)
        {
            var scaled = Mathf.RoundToInt(Mathf.Max(0, baseCount)
                * (1f + Mathf.Clamp(intensity, 0f, SETTLEMENT_INTENSITY_CAP) * SETTLEMENT_INTENSITY_GAIN));
            scaled = Mathf.Min(scaled, YAHTZEE_MAX_PARTICLES);
            return reducedMotion ? Mathf.CeilToInt(scaled * 0.25f) : scaled;
        }

        internal static float GetSettlementAmountScale(float intensity)
        {
            return 1f + Mathf.Clamp(intensity, 0f, SETTLEMENT_INTENSITY_CAP) * SETTLEMENT_SIZE_GAIN;
        }

        private void ApplySettlementAmountScale(float intensity)
        {
            if (burstAmount == null) return;
            if (!hasBurstAmountRestScale)
            {
                burstAmountRestScale = burstAmount.rectTransform.localScale;
                hasBurstAmountRestScale = true;
            }

            burstAmount.rectTransform.localScale =
                burstAmountRestScale * GetSettlementAmountScale(intensity);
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
            switch (signal.Kind)
            {
                case CueKind.WaveStart:
                    StartWaveBanner(
                        $"WAVE {signal.WaveNumber}",
                        ChaosDiceDefaults.IsSpikeWave(signal.WaveNumber) ? DangerRed : Color.white);
                    break;
                case CueKind.WaveClear:
                    var clearedWave = manager != null ? manager.CurrentWave : 1;
                    StartWaveBanner($"웨이브 {clearedWave} 방어 성공", SettlementGold);
                    break;
                case CueKind.SpikeWarn:
                    var spikeWave = manager != null ? manager.CurrentWave : 1;
                    StartWaveBanner(
                        $"WAVE {spikeWave}\n위험! 대형 적 출현",
                        DangerRed,
                        BOSS_WARN_DURATION,
                        true);
                    break;
                case CueKind.BossSpawn:
                    var bossWave = manager != null ? manager.CurrentWave : 1;
                    StartWaveBanner(
                        $"WAVE {bossWave}\n{BOSS_DISPLAY_NAME}",
                        SettlementGold,
                        BOSS_INTRO_DURATION,
                        false,
                        signal.WorldPos);
                    break;
                case CueKind.UltimateActivate:
                    StartUltimateCutIn(signal.Variant);
                    break;
                case CueKind.LeakDamage:
                    StartBaseBoundaryFlash(manager != null ? manager.GameSpeed : 1);
                    StartBaseHpPunch();
                    break;
            }
        }

        private void StartWaveBanner(
            string text,
            Color color,
            float nominalDuration = WAVE_BANNER_DURATION,
            bool showWarningIcon = false,
            Vector2? bossWorldPosition = null)
        {
            EnsureScreenVfxLayersIfMissing();
            StopWaveBanner();
            if (waveBanner == null || startCoroutine == null) return;

            waveBannerCoroutine = startCoroutine(RunWaveBanner(
                text,
                color,
                nominalDuration,
                showWarningIcon,
                bossWorldPosition));
        }

        private IEnumerator RunWaveBanner(
            string text,
            Color color,
            float nominalDuration,
            bool showWarningIcon,
            Vector2? bossWorldPosition)
        {
            waveBanner.text = text;
            waveBanner.gameObject.SetActive(true);

            if (waveWarningIcon != null)
            {
                waveWarningIcon.color = showWarningIcon ? color : Color.clear;
                waveWarningIcon.rectTransform.localScale = Vector3.one;
                waveWarningIcon.gameObject.SetActive(showWarningIcon);
            }

            var showBossImpact = bossWorldPosition.HasValue && bossSpawnImpact != null;
            if (showBossImpact)
            {
                bossSpawnImpact.rectTransform.anchoredPosition =
                    ObjectPoolManager.WorldToUiPosition(bossWorldPosition.Value);
                bossSpawnImpact.rectTransform.localScale = Vector3.one * 0.35f;
                bossSpawnImpact.color = new Color(color.r, color.g, color.b, 0.6f);
                bossSpawnImpact.gameObject.SetActive(true);
            }

            var gameSpeed = manager != null ? manager.GameSpeed : 1;
            var duration = ObjectPoolManager.ReadableDuration(
                nominalDuration, ObjectPoolManager.MIN_READABLE_TEXT, gameSpeed);
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var progress = Mathf.Clamp01(elapsed / duration);
                var fadeIn = Mathf.Clamp01(elapsed / 0.1f);
                var fadeOut = 1f - Mathf.Clamp01((elapsed - duration + 0.2f) / 0.2f);
                var alpha = Mathf.Min(fadeIn, fadeOut);
                var visibleColor = color;
                visibleColor.a = alpha;
                waveBanner.color = visibleColor;

                if (showWarningIcon && waveWarningIcon != null)
                {
                    var iconColor = color;
                    iconColor.a = alpha;
                    waveWarningIcon.color = iconColor;
                    waveWarningIcon.rectTransform.localScale =
                        Vector3.one * (1f + 0.08f * Mathf.Sin(progress * Mathf.PI * 4f));
                }

                if (showBossImpact)
                {
                    bossSpawnImpact.rectTransform.localScale =
                        Vector3.one * Mathf.Lerp(0.35f, 1.45f, progress);
                    var impactColor = bossSpawnImpact.color;
                    impactColor.a = 0.6f * (1f - progress);
                    bossSpawnImpact.color = impactColor;
                }

                yield return null;
            }

            HideWaveBannerVisuals();
            waveBannerCoroutine = null;
        }

        private void StopWaveBanner()
        {
            if (waveBannerCoroutine != null)
            {
                stopCoroutine?.Invoke(waveBannerCoroutine);
                waveBannerCoroutine = null;
            }

            HideWaveBannerVisuals();
        }

        private void HideWaveBannerVisuals()
        {
            if (waveBanner != null)
            {
                waveBanner.color = Color.clear;
                waveBanner.gameObject.SetActive(false);
            }

            if (waveWarningIcon != null)
            {
                waveWarningIcon.color = Color.clear;
                waveWarningIcon.rectTransform.localScale = Vector3.one;
                waveWarningIcon.gameObject.SetActive(false);
            }

            if (bossSpawnImpact != null)
            {
                bossSpawnImpact.color = Color.clear;
                bossSpawnImpact.rectTransform.localScale = Vector3.one;
                bossSpawnImpact.gameObject.SetActive(false);
            }
        }



        private void StartBaseHpPunch()
        {
            StopBaseHpPunch();

            var gauge = baseHpGauge;
            if (gauge == null || SaveManager.LoadReducedMotion()) return;

            baseHpPunchTarget = gauge;
            gauge.localScale = Vector3.one * HP_BAR_PUNCH_SCALE;
            baseHpPunchCoroutine = startCoroutine(RunBaseHpPunch(gauge));
        }

        private IEnumerator RunBaseHpPunch(RectTransform gauge)
        {
            var gameSpeed = manager != null ? manager.GameSpeed : 1;
            var duration = ObjectPoolManager.ReadableDuration(
                HP_BAR_PUNCH_DURATION, ObjectPoolManager.MIN_READABLE_FLASH, gameSpeed);
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (gauge == null)
                {
                    baseHpPunchCoroutine = null;
                    baseHpPunchTarget = null;
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                gauge.localScale = Vector3.one * Mathf.Lerp(HP_BAR_PUNCH_SCALE, 1f, t);
                yield return null;
            }

            if (gauge != null) gauge.localScale = Vector3.one;
            baseHpPunchCoroutine = null;
            baseHpPunchTarget = null;
        }

        private void StopBaseHpPunch()
        {
            if (baseHpPunchCoroutine != null)
            {
                stopCoroutine(baseHpPunchCoroutine);
                baseHpPunchCoroutine = null;
            }

            if (baseHpPunchTarget != null)
            {
                baseHpPunchTarget.localScale = Vector3.one;
                baseHpPunchTarget = null;
            }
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
            if (yahtzeeBanner != null) yahtzeeBanner.Hide();
            SetScreenFlashAlpha(0f);
            if (burstLabel != null)
            {
                burstLabel.color = Color.clear;
                burstLabel.gameObject.SetActive(false);
            }
            
                if (hasBurstAmountRestScale && burstAmount != null)
                    burstAmount.rectTransform.localScale = burstAmountRestScale;
if (burstAmount != null)
            {
                burstAmount.color = Color.clear;
                burstAmount.gameObject.SetActive(false);
            }
            if (burstDetail != null)
            {
                burstDetail.color = Color.clear;
                burstDetail.gameObject.SetActive(false);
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
            StopWaveBanner();
            StopBaseHpPunch();
            StopBaseBoundaryFlash();
            HideDangerVfx();
        }

        private static bool IsLosingSettlement(BigInteger stake, BigInteger payout)
                {
                    return stake > 0 && payout < stake;
                }

internal static BigInteger GetSettlementDisplayAmount(BigInteger stake, BigInteger payout, float progress, bool countUp)
        {
            var net = payout - stake;
            if (!countUp) return net;

            var eased = 1f - Mathf.Pow(1f - Mathf.Clamp01(progress), 3f);
            return GoldMath.RoundProduct(net, eased);
        }
    }
}
