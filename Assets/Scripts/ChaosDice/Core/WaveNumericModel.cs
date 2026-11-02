using System.Numerics;

namespace ChaosDice
{
    internal static class WaveNumericModel
    {
        internal const string Version = "unity-f32-finite+rational-tail-v2";
        internal static ExactRational Budget(BigInteger wave)
        {
            wave = BigInteger.Max(1, wave);
            var result = (ExactRational)6 * ExactRational.Pow(ChaosDiceDefaults.BudgetGrowth, wave - 1);
            int length = WaveProgressionBalance.StageCount;
            if (wave <= length)
                result *= ExactRational.FromSingle(WaveProgressionBalance.ForWave(wave).BudgetMultiplier);
            else
                result *= ExactRational.FromSingle(WaveProgressionBalance.ForWave(length).BudgetMultiplier)
                    * ExactRational.Pow(WaveProgressionBalance.TailBudgetGrowth, wave - length);
            if (ChaosDiceDefaults.IsSpikeWave(wave)) result *= ExactRational.FromSingle(ChaosDiceDefaults.SpikeMultiplier);
            return result;
        }
    }
}
