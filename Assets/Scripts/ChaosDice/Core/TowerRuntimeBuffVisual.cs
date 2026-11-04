using UnityEngine;
using UnityEngine.UI;
namespace ChaosDice
{
    public sealed class TowerRuntimeBuffVisual : MonoBehaviour
    {
        private Image arc;
        private static readonly int[] RuleIds={2,7};
        private RuleDraftSystem source;
        private int sourceTower;
        public void Render(RuleDraftSystem rules, int towerId)
        {
            source=rules;sourceTower=towerId;UpdateState();
        }
        private void LateUpdate()=>UpdateState();
        private void UpdateState()
        {
            var active=false;
            if(source!=null)foreach(var id in RuleIds)
                if(source.HasRule(id)&&source.RuntimeState.Get(RuleRuntimeScope.Tower,id,sourceTower).ExpiresAt>Time.time)active=true;
            if(!active){if(arc!=null)arc.enabled=false;return;}
            if(arc==null)
            {
                var go=new GameObject("TemporaryBuffPedestalArc",typeof(RectTransform),typeof(Image));go.transform.SetParent(transform,false);
                arc=go.GetComponent<Image>();arc.sprite=AugmentUnifiedArt.Load("vfx_tower_buff_pedestal_arc");
                arc.raycastTarget=false;arc.preserveAspect=true;arc.rectTransform.anchorMin=arc.rectTransform.anchorMax=new Vector2(.5f,0);
                arc.rectTransform.anchoredPosition=new Vector2(0,12);arc.rectTransform.sizeDelta=new Vector2(76,11);
            }
            arc.enabled=true;
        }
        private void OnDisable()
        {
            source=null;sourceTower=0;
            if(arc!=null)arc.enabled=false;
        }
    }
}
