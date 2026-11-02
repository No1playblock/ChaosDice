using System.Collections.Generic;
using UnityEngine;
namespace ChaosDice
{
    internal static class AugmentUnifiedArt
    {
        private static readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        internal static Sprite Load(string key)
        {
            if(!sprites.TryGetValue(key,out var sprite))
            {sprite=Resources.Load<Sprite>("VFX/AugmentUnified/"+key);sprites[key]=sprite;}
            return sprite;
        }
    }
}
