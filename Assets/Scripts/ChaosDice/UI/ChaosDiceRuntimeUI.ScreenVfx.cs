using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUiKit;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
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


        private void BindScreenVfxEvents()
        {
            YahtzeeGambleSystem.OnGambleResolved -= HandleGambleSettlementVfx;
            YahtzeeGambleSystem.OnGambleResolved += HandleGambleSettlementVfx;
            GameCueBus.OnGameCue -= HandleScreenVfxCue;
            GameCueBus.OnGameCue += HandleScreenVfxCue;
        }

        private void UnbindScreenVfxEvents()
        {
            YahtzeeGambleSystem.OnGambleResolved -= HandleGambleSettlementVfx;
            GameCueBus.OnGameCue -= HandleScreenVfxCue;
        }

        private void EnsureScreenVfxLayers()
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
            var instance = Instantiate(prefab, screenVfxLayerPanel.transform, false);
            instance.name = "YahtzeeConfettiParticles";
            yahtzeeConfettiParticles = instance.GetComponent<ParticleSystem>();
        }

        private void UpdateDangerVignette()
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
                    settlementBurstCoroutine = StartCoroutine(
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
                    position = new Vector3(Random.Range(rect.xMin * 0.9f, rect.xMax * 0.9f),
                        Random.Range(rect.yMax - 80f, rect.yMax + 40f), 0f),
                    velocity = new Vector3(Random.Range(-85f, 85f), Random.Range(-260f, -140f), 0f),
                    startColor = Color.Lerp(SettlementGold, Color.white, Random.value),
                    startLifetime = Random.Range(0.7f, 1.6f),
                    startSize = Random.Range(18f, 42f),
                    rotation = Random.Range(0f, 360f)
                };
                yahtzeeConfettiParticles.Emit(emit, 1);
            }
        }

        private void HandleScreenVfxCue(in GameCueSignal signal)
        {
            if (signal.Kind == CueKind.UltimateActivate) StartUltimateCutIn(signal.Variant);
        }

        internal void StartUltimateCutIn(int commanderId)
        {
            EnsureScreenVfxLayersIfMissing();
            StopTransientScreenVfx();
            lastUltimateCommanderId = commanderId;
            ultimateCutInCoroutine = StartCoroutine(RunUltimateCutIn(commanderId));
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
                StopCoroutine(settlementBurstCoroutine);
                settlementBurstCoroutine = null;
            }
            if (ultimateCutInCoroutine != null)
            {
                StopCoroutine(ultimateCutInCoroutine);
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
    

        internal static bool IsLosingSettlement(int stake, int payout)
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
}
}
