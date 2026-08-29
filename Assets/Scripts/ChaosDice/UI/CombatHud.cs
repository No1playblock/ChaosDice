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

        private readonly Func<ChaosDiceUiSkin> skinAccessor;
        private readonly Func<GameLoopManager> managerAccessor;
        private readonly Func<Canvas> canvasAccessor;
        private readonly Func<GameObject> runPanelAccessor;
        private readonly Func<GameObject> entityLayerPanelAccessor;
        private readonly Func<Image> baseHpFillAccessor;
        private ChaosDiceUiSkin skin => skinAccessor();
        private GameLoopManager manager => managerAccessor();
        private Canvas canvas => canvasAccessor();
        private GameObject runPanel => runPanelAccessor();
        private GameObject entityLayerPanel => entityLayerPanelAccessor();
        private Image baseHpFill => baseHpFillAccessor();
        private readonly UltimateRingWidget ultimateRingWidget;
        private readonly CombatScreenVfx screenVfx;
        private readonly CombatRuleFeedback ruleFeedback;
        private TextMeshProUGUI burstAmount;
        private bool dangerVisible;
        private readonly Func<RectTransform> retrofitRunInfoVisuals;
        private readonly Action retrofitDiceOverlayVisuals;

        private GameObject gameplayBackgroundPanel;

        internal CombatHud(
            Func<ChaosDiceUiSkin> skinAccessor,
            Func<GameLoopManager> managerAccessor,
            Func<Canvas> canvasAccessor,
            Func<GameObject> runPanelAccessor,
            Func<GameObject> entityLayerPanelAccessor,
            Func<Image> baseHpFillAccessor,
            UltimateRingWidget ultimateRingWidget,
            CombatScreenVfx screenVfx,
            CombatRuleFeedback ruleFeedback,
            Func<RectTransform> retrofitRunInfoVisuals,
            Action retrofitDiceOverlayVisuals)
        {
            this.skinAccessor = skinAccessor ?? throw new ArgumentNullException(nameof(skinAccessor));
            this.managerAccessor = managerAccessor ?? throw new ArgumentNullException(nameof(managerAccessor));
            this.canvasAccessor = canvasAccessor ?? throw new ArgumentNullException(nameof(canvasAccessor));
            this.runPanelAccessor = runPanelAccessor ?? throw new ArgumentNullException(nameof(runPanelAccessor));
            this.entityLayerPanelAccessor = entityLayerPanelAccessor ?? throw new ArgumentNullException(nameof(entityLayerPanelAccessor));
            this.baseHpFillAccessor = baseHpFillAccessor ?? throw new ArgumentNullException(nameof(baseHpFillAccessor));
            this.ultimateRingWidget = ultimateRingWidget;
            this.screenVfx = screenVfx;
            this.ruleFeedback = ruleFeedback;
            this.retrofitRunInfoVisuals = retrofitRunInfoVisuals;
            this.retrofitDiceOverlayVisuals = retrofitDiceOverlayVisuals;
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

        internal GameObject DangerVignetteLayerPanel => screenVfx.DangerVignetteLayerPanel;
        internal GameObject ScreenVfxLayerPanel => screenVfx.ScreenVfxLayerPanel;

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

        internal static readonly Color DangerRed = new Color32(0xD8, 0x20, 0x00, 0xFF);


        internal static CombatScreenVfx.SettlementVfxProfile GetSettlementVfxProfile(YahtzeeRank rank)
        {
            return CombatScreenVfx.GetSettlementVfxProfile(rank);
        }

        internal void BindScreenVfxEvents()
        {
            screenVfx.BindScreenVfxEvents(HandleGambleSettlementVfx, HandleScreenVfxCue);
        }

        internal void UnbindScreenVfxEvents()
        {
            screenVfx.UnbindScreenVfxEvents(HandleGambleSettlementVfx, HandleScreenVfxCue);
        }

        internal void EnsureScreenVfxLayers()
        {
            screenVfx.EnsureScreenVfxLayers();
            burstAmount = screenVfx.BurstAmount;
        }

        internal void UpdateDangerVignette()
        {
            screenVfx.UpdateDangerVignette();
        }

        internal void StartSettlementBurst(YahtzeeRank rank, int stake, int payout)
        {
            screenVfx.StartSettlementBurst(rank, stake, payout);
        }

        internal void CancelScreenVfx()
        {
            screenVfx.CancelScreenVfx();
        }

        internal static int GetSettlementDisplayAmount(int stake, int payout, float progress, bool countUp)
        {
            return CombatScreenVfx.GetSettlementDisplayAmount(stake, payout, progress, countUp);
        }

        private void SetDangerColor(float alpha)
        {
            screenVfx.SetDangerColor(alpha);
        }

        private void ConfigureSettlementLabels(YahtzeeRank rank, int stake, int payout)
        {
            screenVfx.ConfigureSettlementLabels(rank, stake, payout);
            burstAmount = screenVfx.BurstAmount;
        }

        private void HandleGambleSettlementVfx(YahtzeeRank rank, int stake, int payout, bool isLive)
        {
            screenVfx.ForwardGambleSettlementVfx(rank, stake, payout, isLive);
        }

        private void HandleScreenVfxCue(in GameCueSignal signal)
        {
            screenVfx.ForwardScreenVfxCue(in signal);
        }

        private void HideDangerVfx()
        {
            screenVfx.SetDangerVisibleForRelay(dangerVisible);
            screenVfx.HideDangerVfxForRelay();
            dangerVisible = screenVfx.DangerVisible;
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


        internal void RetrofitIngameVisuals()
        {
            retrofitDiceOverlayVisuals();
            ultimateRingWidget.SetInGameProfileReadyRect(retrofitRunInfoVisuals());
            RetrofitInGameHudActionBarLayout();
            ultimateRingWidget.RetrofitUltimateRingVisuals();
        }


        private void RetrofitInGameHudActionBarLayout()
        {
            var actionBar = FindChild(runPanel != null ? runPanel.transform : null, "Buttons");
            if (actionBar == null)
            {
                return;
            }

            for (var i = 0; i < ChaosDiceRuntimeUI.InGameHudActionSlots.Length; i++)
            {
                var slot = ChaosDiceRuntimeUI.InGameHudActionSlots[i];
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

        internal void RefreshUltimateRingVisuals(bool ready)
        {
            ultimateRingWidget.RefreshUltimateRingVisuals(ready);
        }

        internal void UpdateUltimateReadyPulse()
        {
            ultimateRingWidget.UpdateUltimateReadyPulse();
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
            ruleFeedback.EnsureAugmentChip(slot, name, x, y, width, color, label);
        }

        internal void BindRuleFeedbackEvents()
        {
            ruleFeedback.BindRuleFeedbackEvents();
        }

        internal void UnbindRuleFeedbackEvents()
        {
            ruleFeedback.UnbindRuleFeedbackEvents();
        }

        internal void HandleRuleFeedbackStateChanged(GameState state)
        {
            ruleFeedback.HandleRuleFeedbackStateChanged(state);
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



        internal static T GetOrAddComponent<T>(GameObject target) where T : Component
        {
            if (target == null)
            {
                return null;
            }

            var component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }


















        internal void Update()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            ruleFeedback.UpdateRuleTelCoalescing(Time.unscaledTime);
            ruleFeedback.UpdateRuleFeedbackItems(Time.unscaledDeltaTime);
            ruleFeedback.UpdateRuleActivationFeedback(Time.deltaTime);
            ruleFeedback.UpdateRuleBoardMarkers(Time.deltaTime);
        }

    }
}
