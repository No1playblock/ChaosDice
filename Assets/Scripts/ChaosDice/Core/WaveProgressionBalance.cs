using BigInteger = System.Numerics.BigInteger;
using System;
using UnityEngine;

namespace ChaosDice
{
    // Prefabs retain archetype identity; this table controls the staged campaign curve.
    internal static class WaveProgressionBalance
    {
        [Serializable] internal sealed class Stage
        {
            public float HpMultiplier, SpeedMultiplier, BudgetMultiplier, IntervalMultiplier;
            public int LeakMultiplier;
        }
        [Serializable] private sealed class Profile
        {
            public Stage[] Waves;
            public int IntroWaves;
            public int HpCap;
            public float TailHpMultiplierGrowth, TailBudgetMultiplierGrowth;
        }
        private static Profile cached;
        internal static int StageCount { get { ForWave(1); return cached.Waves.Length; } }
        internal static float TailBudgetGrowth { get { ForWave(1); return cached.TailBudgetMultiplierGrowth; } }
        internal static int HpCap { get { ForWave(1); return cached.HpCap; } }

        internal static bool IsIntroWave(BigInteger waveNumber)
        {
            ForWave(waveNumber);
            return BigInteger.Max(1, waveNumber) <= cached.IntroWaves;
        }

        internal static Stage ForWave(BigInteger waveNumber)
        {
            if (cached == null)
            {
                var asset = Resources.Load<TextAsset>("Balance/wave_progression");
                if (asset == null) throw new InvalidOperationException("Missing Balance/wave_progression.json");
                var profile = JsonUtility.FromJson<Profile>(asset.text);
                if (profile == null || profile.Waves == null || profile.Waves.Length < 3
                    || profile.HpCap < 1 || profile.IntroWaves < 0 || profile.IntroWaves > profile.Waves.Length
                    || profile.TailHpMultiplierGrowth < 1f || profile.TailBudgetMultiplierGrowth < 1f)
                    throw new InvalidOperationException("Invalid wave progression profile.");
                foreach (var stage in profile.Waves)
                    if (stage == null || stage.HpMultiplier <= 0f || stage.SpeedMultiplier <= 0f
                        || stage.BudgetMultiplier <= 0f || stage.IntervalMultiplier < 1f || stage.LeakMultiplier < 1)
                        throw new InvalidOperationException("Invalid wave progression stage.");
                cached = profile;
            }
            var index = BigInteger.Max(1, waveNumber) - 1;
            if (index < cached.Waves.Length) return cached.Waves[(int)index];
            var last = cached.Waves[cached.Waves.Length - 1];
            var extra = index - cached.Waves.Length + 1;
            return new Stage
            {
                HpMultiplier = last.HpMultiplier * Mathf.Pow(cached.TailHpMultiplierGrowth, (float)extra),
                BudgetMultiplier = last.BudgetMultiplier * Mathf.Pow(cached.TailBudgetMultiplierGrowth, (float)extra),
                SpeedMultiplier = last.SpeedMultiplier, IntervalMultiplier = last.IntervalMultiplier,
                LeakMultiplier = last.LeakMultiplier
            };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetCache() => cached = null;
    }
}
