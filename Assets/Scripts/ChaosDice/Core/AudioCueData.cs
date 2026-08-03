using System;
using UnityEngine;

namespace ChaosDice
{
    public enum ThrottleGroup
    {
        None = 0,
        TowerFire_Gil,
        TowerFire_Sniper,
        TowerFire_Heukmyo,
        SniperPierce,
        EnemyDeath,
        GoldBurst,
        RuleTel,
        UI
    }

    [Serializable]
    public struct SfxThrottleEntry
    {
        public ThrottleGroup Group;
        [Min(0f)] public float Cooldown;

        public SfxThrottleEntry(ThrottleGroup group, float cooldown)
        {
            Group = group;
            Cooldown = cooldown;
        }
    }

    [Serializable]
    public struct AudioCueEntry
    {
        public CueKind Kind;
        [Tooltip("Exact Variant, or -1 to match every Variant for this Kind.")]
        public int Variant;
        public AudioClip Clip;
        public ThrottleGroup ThrottleGroup;
        [Range(1, 5)] public int Priority;
        [Range(0f, 1f)] public float Volume;
        [Range(0.1f, 3f)] public float PitchMin;
        [Range(0.1f, 3f)] public float PitchMax;
    }

}
