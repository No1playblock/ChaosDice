using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ObjectPoolManager
    {
        // Reuse only the detached right-hand triangle in the painted splash texture.
        // UVs are bottom-left based; source art and its original purple palette stay intact.
        private static readonly Rect DotFragmentUv = new Rect(370f/512f,217f/512f,96f/512f,80f/512f);
        private static readonly Vector2[] DotFragmentStarts = {new Vector2(-4f,2f),new Vector2(4f,2f),new Vector2(0f,-3f)};
        private static readonly Vector2[] DotFragmentEnds = {new Vector2(-52f,28f),new Vector2(52f,24f),new Vector2(5f,-48f)};
        private static readonly float[] DotFragmentSizes = {33.6f,28f,22.4f};
        private static readonly float[] DotFragmentAngles = {145f,-15f,-95f};
        private Texture2D dotFragmentTexture;

        private void PrepareDotFragments(ReadableEffect item)
        {
            if(item.Fragments==null)
            {
                item.Fragments=new RawImage[3];
                for(var i=0;i<item.Fragments.Length;i++)
                {
                    var go=new GameObject("DotFragment"+i,typeof(RectTransform),typeof(RawImage));
                    go.transform.SetParent(item.Graphic.transform,false);
                    var fragment=go.GetComponent<RawImage>();
                    fragment.texture=dotFragmentTexture;
                    fragment.uvRect=DotFragmentUv;
                    fragment.raycastTarget=false;
                    var rect=fragment.rectTransform;
                    rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
                    rect.sizeDelta=new Vector2(DotFragmentSizes[i],DotFragmentSizes[i]*80f/96f);
                    item.Fragments[i]=fragment;
                }
            }
            UpdateDotFragments(item,0f);
        }

        private static void UpdateDotFragments(ReadableEffect item,float t)
        {
            var reducedMotion=SaveManager.LoadReducedMotion();
            var travel=reducedMotion?0f:1f-(1f-t)*(1f-t);
            var tint=item.Tint;
            // Hold a fully opaque reading window before shrinking and fading.
            var hold=Mathf.Min(.05f,item.Duration*.4f);
            var fade=Mathf.Clamp01((t*item.Duration-hold)/Mathf.Max(.01f,item.Duration-hold));
            tint.a*=1f-fade*fade;
            for(var i=0;i<item.Fragments.Length;i++)
            {
                var fragment=item.Fragments[i];
                var rect=fragment.rectTransform;
                rect.anchoredPosition=Vector2.Lerp(DotFragmentStarts[i],DotFragmentEnds[i],travel);
                rect.localScale=Vector3.one*(reducedMotion?1f:Mathf.Lerp(1f,.55f,fade));
                rect.localRotation=Quaternion.Euler(0f,0f,DotFragmentAngles[i]+(reducedMotion?0f:(i==1?35f:-30f)*t));
                fragment.color=tint;
            }
        }
    }
}
