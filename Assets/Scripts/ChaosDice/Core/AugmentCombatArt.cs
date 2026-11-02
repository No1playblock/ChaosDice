using UnityEngine;
namespace ChaosDice
{
    public sealed class AugmentCombatArt : ScriptableObject
    {
        [SerializeField] private Sprite execution, carry, thorns, thornHit, core, shield, impact;
        [SerializeField] private TMPro.TMP_FontAsset numericMarkerFont;
        public TMPro.TMP_FontAsset NumericMarkerFont => numericMarkerFont;
        public Sprite Execution => execution;
        public Sprite Carry => carry;
        public Sprite Thorns => thorns;
        public Sprite ThornHit => thornHit;
        public Sprite Core => core;
        public Sprite Shield => shield;
        public Sprite Impact => impact;
    }
}
