using System;
using System.Collections;
using ChaosDice.UI;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;
using static ChaosDice.CombatHud;

namespace ChaosDice
{
    internal sealed class UltimateRingWidget
    {
        private readonly GameObject runPanel;
        private Image ultimateRingFill;
        private Image ultimateRingBackground;
        private Image ultimateReadyGlow;
        private RectTransform inGameProfileReadyRect;
        private RectTransform ultimateButtonRect;
        private Outline ultimateReadyOutline;
        private bool ultimateReadyForVisuals;

        internal UltimateRingWidget(
            GameLoopManager manager,
            GameObject runPanel,
            ChaosDiceUiSkin skin,
            Func<IEnumerator, Coroutine> startCoroutine,
            Image ultimateRingFill,
            Image ultimateRingBackground,
            Image ultimateReadyGlow,
            RectTransform inGameProfileReadyRect)
        {
            this.runPanel = runPanel;
            this.ultimateRingFill = ultimateRingFill;
            this.ultimateRingBackground = ultimateRingBackground;
            this.ultimateReadyGlow = ultimateReadyGlow;
            this.inGameProfileReadyRect = inGameProfileReadyRect;
        }

        internal void SetInGameProfileReadyRect(RectTransform value)
        {
            inGameProfileReadyRect = value;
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
    }
}
