using System;
using UnityEngine;

namespace ChaosDice
{
    public sealed class ScoreSystem : MonoBehaviour
    {
        public static event Action Changed;

        public System.Numerics.BigInteger HighScore => SaveManager.LoadHighScore();
        private NonNegativeCount wavesSurvived;
        private NonNegativeCount kills;
        public System.Numerics.BigInteger WavesSurvived => wavesSurvived.Value;
        public System.Numerics.BigInteger Kills => kills.Value;
        private NonNegativeCount damageDealt;
        public System.Numerics.BigInteger DamageDealt => damageDealt.Value;
        public bool IsNewHighScore { get; private set; }
        public float RunElapsedSeconds => runActive
            ? (float)((paused ? pausedAt : Time.realtimeSinceStartupAsDouble) - runStartedAt - pausedSeconds)
            : frozenElapsedSeconds;

        private double runStartedAt;
        private double pausedAt;
        private double pausedSeconds;
        private float frozenElapsedSeconds;
        private bool runActive;
        private bool paused;

        public void ResetRun()
        {
            wavesSurvived = default;
            kills = default;
            damageDealt = default;
            IsNewHighScore = false;
            runStartedAt = Time.realtimeSinceStartupAsDouble;
            pausedSeconds = 0;
            frozenElapsedSeconds = 0;
            runActive = true;
            paused = false;
            Changed?.Invoke();
        }

        public void PauseRun()
        {
            if (!runActive || paused) return;
            pausedAt = Time.realtimeSinceStartupAsDouble;
            paused = true;
        }

        public void ResumeRun()
        {
            if (!runActive || !paused) return;
            pausedSeconds += Time.realtimeSinceStartupAsDouble - pausedAt;
            paused = false;
        }

        public void FinalizeRun(System.Numerics.BigInteger previousHighScore)
        {
            if (!runActive) return;
            frozenElapsedSeconds = Mathf.Max(0f, RunElapsedSeconds);
            runActive = false;
            paused = false;
            IsNewHighScore = WavesSurvived > previousHighScore;
            Changed?.Invoke();
        }

        public void RegisterWaveClear(System.Numerics.BigInteger waveNumber)
        {
            wavesSurvived = new NonNegativeCount(System.Numerics.BigInteger.Max(wavesSurvived.Value, waveNumber));
            Changed?.Invoke();
        }

        public void RegisterKill()
        {
            kills = kills.Increment();
            Changed?.Invoke();
        }

        public void RegisterDamage(BigDyadic amount)
        {
            var rounded = BigDyadic.Max(0, amount).RoundToEven();
            damageDealt = new NonNegativeCount(DamageScorePolicy.Accumulate(damageDealt.Value, rounded));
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
