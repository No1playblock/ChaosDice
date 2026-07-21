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

    [CreateAssetMenu(menuName = "Chaos Dice/Audio/SFX Throttle Table", fileName = "SfxThrottleTable")]
    public sealed class SfxThrottleTable : ScriptableObject
    {
        [SerializeField] private SfxThrottleEntry[] entries =
        {
            new SfxThrottleEntry(ThrottleGroup.TowerFire_Gil, 0.08f),
            new SfxThrottleEntry(ThrottleGroup.TowerFire_Sniper, 0.12f),
            new SfxThrottleEntry(ThrottleGroup.TowerFire_Heukmyo, 0.15f),
            new SfxThrottleEntry(ThrottleGroup.SniperPierce, 0.04f),
            new SfxThrottleEntry(ThrottleGroup.EnemyDeath, 0.06f),
            new SfxThrottleEntry(ThrottleGroup.GoldBurst, 0.10f),
            new SfxThrottleEntry(ThrottleGroup.RuleTel, 0.12f),
            new SfxThrottleEntry(ThrottleGroup.UI, 0.03f)
        };

        public float GetCooldown(ThrottleGroup group)
        {
            if (group == ThrottleGroup.None)
            {
                return 0f;
            }

            for (var i = 0; i < entries.Length; i++)
            {
                if (entries[i].Group == group)
                {
                    return Mathf.Max(0f, entries[i].Cooldown);
                }
            }

            return 0f;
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

    [CreateAssetMenu(menuName = "Chaos Dice/Audio/Cue Catalog", fileName = "AudioCueCatalog")]
    public sealed class AudioCueCatalog : ScriptableObject
    {
        [SerializeField] private AudioCueEntry[] entries = Array.Empty<AudioCueEntry>();

        public bool TryGet(CueKind kind, int variant, out AudioCueEntry entry)
        {
            var wildcardIndex = -1;
            for (var i = 0; i < entries.Length; i++)
            {
                if (entries[i].Kind != kind)
                {
                    continue;
                }

                if (entries[i].Variant == variant)
                {
                    entry = entries[i];
                    return true;
                }

                if (entries[i].Variant < 0 && wildcardIndex < 0)
                {
                    wildcardIndex = i;
                }
            }

            if (wildcardIndex >= 0)
            {
                entry = entries[wildcardIndex];
                return true;
            }

            entry = default;
            return false;
        }
    }
}
