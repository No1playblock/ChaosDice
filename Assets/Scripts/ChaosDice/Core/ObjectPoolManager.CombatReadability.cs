using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ObjectPoolManager
    {
        private sealed class ReadableEffect
        {
            public CombatReadabilityGraphic Graphic;
            public RawImage[] Fragments;
            public Vector2 Start, End;
            public Color Tint;
            public float Elapsed, Duration, Delay, Size;
            public bool Busy, DotTick;
            public int TargetId;
        }
        private const int ReadableEffectCapacity = 32;
        private readonly ReadableEffect[] readableEffects = new ReadableEffect[ReadableEffectCapacity];

        private static CombatReadabilityGraphic CreateReadableFieldOutline(RectTransform parent)
        {
            var go=new GameObject("ReadableFieldOutline",typeof(RectTransform),typeof(CombatReadabilityGraphic));
            var rect=(RectTransform)go.transform;
            rect.SetParent(parent,false); rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            var graphic=go.GetComponent<CombatReadabilityGraphic>();
            graphic.raycastTarget=false; graphic.SetGlyph(CombatReadabilityGraphic.Glyph.Field);
            return graphic;
        }

        private void QueueReadableEffect(CombatReadabilityGraphic.Glyph glyph, Vector2 position,
            Vector2 end, float size, Color tint, float duration, float delay = 0f, int targetId = 0)
        {
            if (activeUiRoot == null) return;
            var dotTick = glyph == CombatReadabilityGraphic.Glyph.DotTick;
            var effectParent = activeUiRoot;
            if (dotTick)
            {
                // Share the ordinary hit layer and contact location, without emitting another star.
                if (!EnsureImpactUiFrames()) return;
                if(dotFragmentTexture==null) dotFragmentTexture=Resources.Load<Texture2D>("VFX/LegacyReplacement/vfx_impact_splash_v2");
                if(dotFragmentTexture==null) return;
                effectParent = impactUiFrameRoot;
                for (var i=0;i<readableEffects.Length;i++)
                {
                    var active=readableEffects[i];
                    if (active!=null && active.Busy && active.DotTick && active.TargetId==targetId) return;
                }
            }
            for (var i=0;i<readableEffects.Length;i++)
            {
                var item=readableEffects[i];
                if(item!=null && item.Busy) continue;
                if(item==null || item.Graphic==null)
                {
                    var go=new GameObject("ReadableCombatEffect",typeof(RectTransform),typeof(CombatReadabilityGraphic));
                    go.transform.SetParent(effectParent,false);
                    item=new ReadableEffect { Graphic=go.GetComponent<CombatReadabilityGraphic>() };
                    item.Graphic.raycastTarget=false;
                    item.Graphic.rectTransform.anchorMin=item.Graphic.rectTransform.anchorMax=new Vector2(.5f,.5f);
                    readableEffects[i]=item;
                }
                item.Graphic.transform.SetParent(effectParent,false);
                item.Graphic.enabled=!dotTick;
                if(!dotTick) item.Graphic.SetGlyph(glyph);
                item.DotTick=dotTick; item.TargetId=targetId;
                item.Start=position; item.End=SaveManager.LoadReducedMotion()?position:end;
                item.Size=size; item.Tint=tint; item.Elapsed=0; item.Duration=Mathf.Max(.01f,duration); item.Delay=Mathf.Max(0,delay); item.Busy=true;
                item.Graphic.rectTransform.anchoredPosition=position;
                item.Graphic.rectTransform.localScale=Vector3.one;
                item.Graphic.rectTransform.sizeDelta=Vector2.one*size;
                item.Graphic.color=tint;
                if(dotTick) PrepareDotFragments(item);
                if(item.Fragments!=null)
                    for(var f=0;f<item.Fragments.Length;f++) item.Fragments[f].gameObject.SetActive(dotTick);
                item.Graphic.gameObject.SetActive(item.Delay<=0);
                return;
            }
            // Saturation drops decoration only, never combat state or hit processing.
        }

        private void UpdateReadableEffects(float delta)
        {
            for(var i=0;i<readableEffects.Length;i++)
            {
                var item=readableEffects[i]; if(item==null || !item.Busy || item.Graphic==null) continue;
                item.Elapsed+=Mathf.Max(0,delta);
                var time=item.Elapsed-item.Delay;
                if(time<0) continue;
                if(time>=item.Duration) { item.Busy=false; item.Graphic.gameObject.SetActive(false); continue; }
                item.Graphic.gameObject.SetActive(true);
                var t=Mathf.Clamp01(time/item.Duration);
                item.Graphic.rectTransform.anchoredPosition=Vector2.Lerp(item.Start,item.End,t);
                if(item.DotTick) UpdateDotFragments(item,t);
                var tint=item.Tint; tint.a*=1f-t*t; item.Graphic.color=tint;
            }
        }

        private void ClearReadableEffects()
        {
            for(var i=0;i<readableEffects.Length;i++) {
                var item=readableEffects[i]; if(item==null) continue;
                item.Busy=false; if(item.Graphic!=null) item.Graphic.gameObject.SetActive(false);
            }
        }

        private void DisposeReadableEffects()
        {
            for(var i=0;i<readableEffects.Length;i++) {
                var item=readableEffects[i];
                if(item!=null && item.Graphic!=null) ChaosVisuals.DestroyView(item.Graphic.gameObject);
                readableEffects[i]=null;
            }
        }

        /// <summary>Display-only DOT tick, at the same lower-body contact point as ordinary hits.</summary>
        internal void ShowDotTickImpact(EnemyRuntime enemy, Vector2 fallback)
        {
            if(enemy==null) return;
            var ui=WorldToUiPosition(TowerCombat.GetOrdinaryImpactPosition(enemy,fallback));
            QueueReadableEffect(CombatReadabilityGraphic.Glyph.DotTick,ui,ui,44f,Color.white,
                ReadableDuration(.18f,.12f,GetGameSpeed()),0f,enemy.Id);
        }

        private void ShowReadableSplash(Vector2 position,float size,float delay,GameObject towerView)
        {
            var ui=WorldToUiPosition(position);
            // Fixed hollow contact response; spread radius is not represented by an opaque hit sprite.
            var tint=Color.white; // PNG includes its purple palette and dark outline.
            QueueReadableEffect(CombatReadabilityGraphic.Glyph.Splash,ui,ui,
                Mathf.Min(size,.85f)*PixelsPerWorldUnit,tint,
                ReadableDuration(.18f,MIN_READABLE_FLASH,GetGameSpeed()),delay);
        }
    }
}
