using System;
using UnityEngine;

namespace ChaosDice
{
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
