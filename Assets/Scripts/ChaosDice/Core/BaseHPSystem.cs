using System;
using UnityEngine;

namespace ChaosDice
{
    public sealed class BaseHPSystem : MonoBehaviour
    {
        [SerializeField] private int maxHp = 100;
        [SerializeField] private int startingHp = 80;

        private int runtimeMaxHp;

        public static event Action Changed;
        public static event Action Destroyed;

        public int MaxHp => runtimeMaxHp > 0 ? runtimeMaxHp : maxHp;
        public int Hp { get; private set; }

        public void ResetRun()
        {
            runtimeMaxHp = maxHp;
            Hp = Mathf.Clamp(startingHp, 1, MaxHp);
            Changed?.Invoke();
        }

        public void ApplyMaxHpMultiplier(float multiplier)
        {
            var previousMax = MaxHp;
            runtimeMaxHp = Mathf.Max(1, Mathf.RoundToInt(maxHp * Mathf.Max(0.1f, multiplier)));
            if (runtimeMaxHp > previousMax)
            {
                Hp += runtimeMaxHp - previousMax;
            }

            Hp = Mathf.Clamp(Hp, 0, runtimeMaxHp);
            Changed?.Invoke();
        }

        public void Damage(int amount)
        {
            if (Hp <= 0)
            {
                return;
            }

            Hp = Mathf.Max(0, Hp - Mathf.Max(1, amount));
            Changed?.Invoke();
            if (Hp == 0)
            {
                Destroyed?.Invoke();
                GameCueBus.Emit(CueKind.BaseDestroyed, transform.position);
            }
        }

        public void Repair(int amount)
        {
            Hp = Mathf.Min(MaxHp, Hp + Mathf.Max(0, amount));
            Changed?.Invoke();
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
            Destroyed = null;
        }
    }

}
