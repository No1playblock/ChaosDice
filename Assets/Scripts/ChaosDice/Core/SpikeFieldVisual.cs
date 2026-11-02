using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed class SpikeFieldVisual : MonoBehaviour
    {
        private RectTransform rect;
        private readonly RectTransform[] segments = new RectTransform[6];
        public void Render(bool active, float halfWidth, float bottom, float top, AugmentCombatArt art)
        {
            gameObject.SetActive(active);
            if (!active) return;
            if (rect == null)
            {
                rect = GetComponent<RectTransform>();
                if (art == null || art.Thorns == null) { Debug.LogError("Missing augment thorn art", this); return; }
                for (var row = 0; row < 2; row++)
                for (var i = 0; i < 3; i++)
                {
                    var go = new GameObject("Spike", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(transform,false);
                    var spike = (RectTransform)go.transform;
                    spike.anchorMin=spike.anchorMax=new Vector2((i+0.5f)/3f,(row+0.5f)/2f);
                    segments[row*3+i]=spike;
                    var image=go.GetComponent<Image>(); image.sprite=art.Thorns; image.preserveAspect=true;
                    image.color=new Color(1,1,1,0.75f); image.raycastTarget=false;
                }
            }
            rect.anchorMin=rect.anchorMax=new Vector2(0.5f,0.5f);
            rect.anchoredPosition=ObjectPoolManager.WorldToUiPosition(new Vector2(0f,(bottom+top)*0.5f));
            var size=ObjectPoolManager.WorldToUiPosition(new Vector2(halfWidth*2f,top-bottom));
            rect.sizeDelta=new Vector2(Mathf.Abs(size.x),Mathf.Abs(size.y));
            for(var i=0;i<segments.Length;i++)
            {
                if(segments[i]==null)continue;
                var sprite=segments[i].GetComponent<Image>().sprite;
                var width=Mathf.Min(rect.sizeDelta.x/3f,16f*sprite.rect.width/sprite.rect.height);
                var height=Mathf.Min(rect.sizeDelta.y/2f,width*sprite.rect.height/sprite.rect.width);
                segments[i].sizeDelta=new Vector2(width,height);
            }
        }
    }
}
