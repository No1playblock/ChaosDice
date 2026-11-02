using TMPro;
using UnityEngine;

namespace ChaosDice
{
    public sealed partial class ObjectPoolManager
    {
        private const int RuleImpactCapacity=24;
        // UI canvas widths calibrated at the readable 80ms phase against a native pigeon body.
        private const float ExecutionImpactWidth=142f, CarryImpactWidth=132f, ExtraPierceImpactWidth=120f;
        private const float ThornImpactWidth=84f, CoreImpactWidth=110f, ShieldImpactWidth=112f;
        private const float AugmentSharedHitScale=1.5f;
        [SerializeField] private AugmentCombatArt augmentCombatArt;
        public AugmentCombatArt CombatArt => augmentCombatArt;
        private readonly UnityEngine.UI.Image[] ruleImpactViews=new UnityEngine.UI.Image[RuleImpactCapacity];
        private readonly RuleCombatVisualSignal[] ruleImpactSignals=new RuleCombatVisualSignal[RuleImpactCapacity];
        private readonly float[] ruleImpactAge=new float[RuleImpactCapacity];
        private readonly long[] ruleRippleAttacks=new long[512];
        private int ruleRippleCount;
        private int ruleRippleCursor;
        private readonly UnityEngine.UI.Image[] doubleHitBackgrounds=new UnityEngine.UI.Image[8];
        private RectTransform ruleImpactRoot;
        private int ruleImpactCursor;
        private readonly TextMeshProUGUI[] doubleHitViews=new TextMeshProUGUI[8];
        private readonly float[] doubleHitAge=new float[8];
        private int doubleHitCursor;
        internal int ActiveRuleImpactCount
        {
            get { var count=0; for(var i=0;i<RuleImpactCapacity;i++) if(ruleImpactViews[i]!=null&&ruleImpactViews[i].enabled)count++;return count; }
        }
        private void EnsureRuleImpactPool()
        {
            if(ruleImpactRoot!=null||activeUiRoot==null||!activeUiRoot.gameObject.activeInHierarchy)return;
            var root=new GameObject("AugmentActualImpacts",typeof(RectTransform));
            root.layer=activeUiRoot.gameObject.layer;
            ruleImpactRoot=(RectTransform)root.transform;ruleImpactRoot.SetParent(activeUiRoot,false);
            ruleImpactRoot.anchorMin=Vector2.zero;ruleImpactRoot.anchorMax=Vector2.one;
            ruleImpactRoot.offsetMin=ruleImpactRoot.offsetMax=Vector2.zero;
            var layer=root.AddComponent<Canvas>();layer.overrideSorting=true;layer.sortingOrder=26;
            layer.additionalShaderChannels=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.Normal|AdditionalCanvasShaderChannels.Tangent;
            for(var i=0;i<RuleImpactCapacity;i++)
            {
                var go=new GameObject("RuleImpact"+i,typeof(RectTransform),typeof(UnityEngine.UI.Image));go.transform.SetParent(ruleImpactRoot,false);
                go.layer=root.layer;
                var image=go.GetComponent<UnityEngine.UI.Image>();image.raycastTarget=false;image.preserveAspect=true;image.enabled=false;
                image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,.5f);ruleImpactViews[i]=image;
            }
            if(augmentCombatArt != null && augmentCombatArt.NumericMarkerFont != null)
            for(var i=0;i<doubleHitViews.Length;i++)
            {
                var go=new GameObject("DoubleHitMarker"+i,typeof(RectTransform));
                go.layer=root.layer;go.transform.SetParent(ruleImpactRoot,false);
                var label=go.AddComponent<TextMeshProUGUI>();label.font=augmentCombatArt.NumericMarkerFont;
                label.fontSharedMaterial=augmentCombatArt.NumericMarkerFont.material;
                label.text="×2";label.fontSize=32;label.alignment=TextAlignmentOptions.Center;
                label.raycastTarget=false;label.enabled=false;label.rectTransform.sizeDelta=new Vector2(64,36);
                label.outlineWidth=.15f;label.outlineColor=Color.black;doubleHitViews[i]=label;
                var bg=new GameObject("DoubleHitBadge"+i,typeof(RectTransform),typeof(UnityEngine.UI.Image));bg.transform.SetParent(ruleImpactRoot,false);
                var image=bg.GetComponent<UnityEngine.UI.Image>();image.sprite=AugmentUnifiedArt.Load("badge_double_strike_blue");
                image.raycastTarget=false;image.preserveAspect=true;image.rectTransform.sizeDelta=new Vector2(66,42);
                go.transform.SetAsLastSibling();image.enabled=false;doubleHitBackgrounds[i]=image;
            }
        }
        private bool ConsumeRippleAttack(long attack)
        {
            for(var i=0;i<ruleRippleCount;i++)if(ruleRippleAttacks[i]==attack)return false;
            // Keep recent attack identities in a fixed sliding window. A long wave cannot exhaust it.
            ruleRippleAttacks[ruleRippleCursor]=attack;
            ruleRippleCursor=(ruleRippleCursor+1)%ruleRippleAttacks.Length;
            ruleRippleCount=Mathf.Min(ruleRippleCount+1,ruleRippleAttacks.Length);return true;
        }
        private void HandleActualRuleVisual(RuleCombatVisualSignal signal)
        {
            if(activeUiRoot==null)return;
            if(signal.RuleId==116){ShowSpreadRipple(signal.Position,signal.Radius,0);return;}
            if(signal.RuleId==18)
            {
                if(signal.Radius>0 && ConsumeRippleAttack(signal.AttackId))ShowSpreadRipple(signal.Position,signal.Radius,0);
                else if(signal.Radius<=0)ShowScaledTowerHitImpact(signal.Position,TowerImpactVfxKind.Shard,0,0,null,AugmentSharedHitScale);
                return;
            }
            if(signal.RuleId==33||signal.RuleId==35){ShowScaledTowerHitImpact(signal.Position,TowerImpactVfxKind.Shard,0,0,null,AugmentSharedHitScale);return;}
            if(signal.RuleId==71){ShowSpreadRipple(signal.Position,1.2f,0);return;}
            if(signal.RuleId==16)return; // Its actual additional victim already has the normal small hit.
            if(signal.RuleId==58) ShowSpreadRipple(signal.Position, .8f, 0);
            var art=augmentCombatArt;if(art==null)return;
            var sprite=signal.RuleId==6?art.Execution:signal.RuleId==11||signal.RuleId==13?art.Carry:
                signal.RuleId==68?art.ThornHit:signal.RuleId==72?art.Core:signal.RuleId==58?art.Shield:signal.RuleId==71?art.Impact:null;
            if(sprite==null)return;
            EnsureRuleImpactPool();
            for(var i=0;i<RuleImpactCapacity;i++)
            {
                if(!ruleImpactViews[i].enabled)continue;
                var old=ruleImpactSignals[i];
                if(signal.EnemyLifeId!=0&&old.WaveId==signal.WaveId&&old.EnemyLifeId==signal.EnemyLifeId
                    &&(old.AttackId==signal.AttackId||ruleImpactAge[i]<.06f))
                {
                    if (Priority(signal.RuleId) <= Priority(old.RuleId)) return;
                    ruleImpactViews[i].enabled=false;
                }
            }
            var index=-1;
            for(var i=0;i<RuleImpactCapacity;i++){var slot=(ruleImpactCursor+i)%RuleImpactCapacity;if(!ruleImpactViews[slot].enabled){index=slot;break;}}
            if(index<0)return;
            ruleImpactCursor=(index+1)%RuleImpactCapacity;ruleImpactSignals[index]=signal;ruleImpactAge[index]=0;
            var view=ruleImpactViews[index];view.sprite=sprite;view.rectTransform.anchoredPosition=WorldToUiPosition(signal.Position);
            var width=signal.RuleId==6?ExecutionImpactWidth:signal.RuleId==11?CarryImpactWidth:signal.RuleId==13?ExtraPierceImpactWidth:signal.RuleId==68?ThornImpactWidth:signal.RuleId==72?CoreImpactWidth:signal.RuleId==58?ShieldImpactWidth:120;
            view.rectTransform.sizeDelta=new Vector2(width,width*sprite.rect.height/sprite.rect.width);
            view.rectTransform.localRotation=Quaternion.identity;view.rectTransform.localScale=Vector3.one*.8f;view.color=Color.white;view.enabled=true;
        }
        private void UpdateRuleImpactPool(float deltaTime)
        {
            EnsureRuleImpactPool();
            for(var i=0;i<doubleHitViews.Length;i++)
            {
                var label=doubleHitViews[i];if(label==null||!label.enabled)continue;
                doubleHitAge[i]+=Mathf.Max(0,deltaTime);
                if(doubleHitAge[i]>=.3f){label.enabled=false;if(doubleHitBackgrounds[i]!=null)doubleHitBackgrounds[i].enabled=false;continue;}
                label.color=new Color(1,1,1,Mathf.Clamp01((.3f-doubleHitAge[i])/.12f));
                if(doubleHitBackgrounds[i]!=null)doubleHitBackgrounds[i].color=label.color;
            }
            for(var i=0;i<RuleImpactCapacity;i++)
            {
                var image=ruleImpactViews[i];if(image==null||!image.enabled)continue;
                ruleImpactAge[i]+=Mathf.Max(0,deltaTime);var u=ruleImpactAge[i]/.24f;
                if(u>=1){image.enabled=false;continue;}
                var id=ruleImpactSignals[i].RuleId;
                var scale=id==72?(u<.35f?Mathf.Lerp(1,.6f,u/.35f):Mathf.Lerp(.6f,1.12f,(u-.35f)/.65f)):
                    id==58?Mathf.Lerp(1,0,u*u):Mathf.Lerp(.8f,1.15f,u);
                image.rectTransform.localScale=Vector3.one*scale;
                image.color=new Color(1,1,1,u<.4f?1:Mathf.Clamp01((1-u)/.6f));
            }
        }
        private void ClearRuleImpactPool()
        {
            for(var i=0;i<RuleImpactCapacity;i++)if(ruleImpactViews[i]!=null)ruleImpactViews[i].enabled=false;
            for(var i=0;i<doubleHitViews.Length;i++)if(doubleHitViews[i]!=null)doubleHitViews[i].enabled=false;
            foreach(var bg in doubleHitBackgrounds)if(bg!=null)bg.enabled=false;
            ruleRippleCount=0;ruleRippleCursor=0;
        }
        private static int Priority(int id) => id==6?4:id==11?3:id==13||id==16?2:1;
        private void DisposeRuleImpactPool()
        {
            ClearRuleImpactPool();
            if(ruleImpactRoot != null) ChaosVisuals.DestroyView(ruleImpactRoot.gameObject);
            ruleImpactRoot=null;
        }
        public void ShowAppliedDoubleHitMarker(Vector2 position)
        {
            EnsureRuleImpactPool();
            for(var i=0;i<doubleHitViews.Length;i++)
            {
                var index=(doubleHitCursor+i)%doubleHitViews.Length;var label=doubleHitViews[index];
                if(label==null||label.enabled)continue;
                label.rectTransform.anchoredPosition=WorldToUiPosition(position)+new Vector2(0,80);
                if(doubleHitBackgrounds[index]!=null)doubleHitBackgrounds[index].rectTransform.anchoredPosition=label.rectTransform.anchoredPosition;
                label.color=Color.white;label.enabled=true;doubleHitAge[index]=0;
                if(doubleHitBackgrounds[index]!=null)doubleHitBackgrounds[index].enabled=true;
                doubleHitCursor=(index+1)%doubleHitViews.Length;return;
            }
        }
    }
}
