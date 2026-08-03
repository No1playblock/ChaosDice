using UnityEngine;

namespace ChaosDice
{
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
}
