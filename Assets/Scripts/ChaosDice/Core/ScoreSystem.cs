using System;
using UnityEngine;

namespace ChaosDice
{
    public sealed class ScoreSystem : MonoBehaviour
    {
        public static event Action Changed;

        public int HighScore => SaveManager.LoadHighScore();
        public int WavesSurvived { get; private set; }
        public int Kills { get; private set; }
        public int DamageDealt { get; private set; }

        public void ResetRun()
        {
            WavesSurvived = 0;
            Kills = 0;
            DamageDealt = 0;
            Changed?.Invoke();
        }

        public void RegisterWaveClear(int waveNumber)
        {
            WavesSurvived = Mathf.Max(WavesSurvived, waveNumber);
            Changed?.Invoke();
        }

        public void RegisterKill()
        {
            Kills++;
            Changed?.Invoke();
        }

        public void RegisterDamage(float amount)
        {
            DamageDealt += Mathf.Max(0, Mathf.RoundToInt(amount));
            Changed?.Invoke();
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
        }
    }

    /// <summary>
    /// 메타 진행(#19) 상수. 권위 소스 = design/gdd/메타-진행-시스템.md (v6, 2026-07-23).
    /// 이 값들을 바꾸면 GDD F1/F2/F4/F5와 entities.yaml을 함께 갱신해야 한다.
    /// </summary>
}
