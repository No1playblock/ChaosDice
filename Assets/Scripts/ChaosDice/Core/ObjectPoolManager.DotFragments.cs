using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ObjectPoolManager
    {
        // Reuse only the detached right-hand triangle in the painted splash texture.
        // UVs are bottom-left based; no new texture, sprite, material or central badge is created.
        private static readonly Rect DotFragmentUv = new Rect(370f/512f,217f/512f,96f/512f,80f/512f);
        private static readonly Vector2[] DotFragmentStarts = {new Vector2(-4f,2f),new Vector2(4f,2f),new Vector2(0f,-3f)};
        private static readonly Vector2[] DotFragmentEnds = {new Vector2(-21f,12f),new Vector2(21f,9f),new Vector2(3f,-20f)};
        private static readonly float[] DotFragmentSizes = {18f,15f,12f};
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
            tint.a*=1f-t*t;
            for(var i=0;i<item.Fragments.Length;i++)
            {
                var fragment=item.Fragments[i];
                var rect=fragment.rectTransform;
                rect.anchoredPosition=Vector2.Lerp(DotFragmentStarts[i],DotFragmentEnds[i],travel);
                rect.localScale=Vector3.one*(reducedMotion?1f:Mathf.Lerp(1f,.55f,t));
                rect.localRotation=Quaternion.Euler(0f,0f,DotFragmentAngles[i]+(reducedMotion?0f:(i==1?35f:-30f)*t));
                fragment.color=tint;
            }
        }
    }
}
