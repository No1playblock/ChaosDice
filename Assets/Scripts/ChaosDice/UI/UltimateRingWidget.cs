using System;
using ChaosDice.UI;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;
using static ChaosDice.CombatHud;

namespace ChaosDice
{
    internal sealed class UltimateRingWidget
    {
        private readonly Func<GameObject> runPanelAccessor;
        private GameObject runPanel => runPanelAccessor();
        private Image ultimateRingFill;
        private Image ultimateRingBackground;
        private Image ultimateReadyGlow;
        private RectTransform inGameProfileReadyRect;
        private RectTransform ultimateButtonRect;
        private Outline ultimateReadyOutline;
        private bool ultimateReadyForVisuals;

        internal UltimateRingWidget(
            Func<GameObject> runPanelAccessor,
            Image ultimateRingFill,
            Image ultimateRingBackground,
            Image ultimateReadyGlow,
            RectTransform inGameProfileReadyRect)
        {
            this.runPanelAccessor = runPanelAccessor ?? throw new ArgumentNullException(nameof(runPanelAccessor));
            this.ultimateRingFill = ultimateRingFill;
            this.ultimateRingBackground = ultimateRingBackground;
            this.ultimateReadyGlow = ultimateReadyGlow;
            this.inGameProfileReadyRect = inGameProfileReadyRect;
        }

        internal void SetInGameProfileReadyRect(RectTransform value)
        {
            inGameProfileReadyRect = value;
        }

        /// <summary>
        /// 궁극 버튼 RectTransform을 지연 해석한다. 리트로핏에서만 채우면 CombatHud가
        /// 재생성될 때(CacheGeneratedReferences) 사라져 펄스가 멈춘다.
        /// </summary>
        private RectTransform ResolveUltimateButtonRect()
        {
            if (ultimateButtonRect != null)
            {
                return ultimateButtonRect;
            }

            var actionBar = FindChild(runPanel != null ? runPanel.transform : null, "Buttons");
            var ultimate = FindChild(actionBar != null ? actionBar.transform : null, "ULTIMATE");
            ultimateButtonRect = ultimate != null ? ultimate.GetComponent<RectTransform>() : null;
            return ultimateButtonRect;
        }

        /// <summary>
        /// READY 외곽선을 지연 해석한다. 리트로핏에서만 채우면 CombatHud가
        /// 재생성될 때(CacheGeneratedReferences) 사라져 발광이 켜지지 않는다.
        /// </summary>
        private Outline ResolveUltimateReadyOutline()
        {
            if (ultimateReadyOutline != null)
            {
                return ultimateReadyOutline;
            }

            if (ultimateRingBackground == null)
            {
                return null;
            }

            ultimateReadyOutline = GetOrAddComponent<Outline>(ultimateRingBackground.gameObject);
            ConfigureOutline(ultimateReadyOutline, ChaosDiceUiPalette.UltReady, 8f);
            ultimateReadyOutline.enabled = false;
            return ultimateReadyOutline;
        }

        internal void RetrofitUltimateRingVisuals()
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

            var readyOutline = ResolveUltimateReadyOutline();
            if (readyOutline != null)
            {
                readyOutline.enabled = ready;
            }

            var buttonRect = ResolveUltimateButtonRect();
            if (!ready && buttonRect != null)
            {
                buttonRect.localScale = Vector3.one;
            }
        }

        internal void UpdateUltimateReadyPulse()
        {
            var buttonRect = ResolveUltimateButtonRect();
            if (buttonRect != null && ultimateReadyForVisuals)
            {
                var scale = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.035f;
                buttonRect.localScale = new Vector3(scale, scale, 1f);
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
    }
}
