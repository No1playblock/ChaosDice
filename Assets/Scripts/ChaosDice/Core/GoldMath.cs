using System;
using System.Numerics;

namespace ChaosDice
{
    /// <summary>Approved balance cap. Rewards and costs themselves are not capped here.</summary>
    public static class GoldMath
    {
        public const long Maximum = long.MaxValue;
        public static float Ratio(BigInteger numerator, BigInteger denominator) => denominator.IsZero ? 0f : ((BigDyadic)numerator).RatioToSingle(denominator);

        // Preserve finite legacy float arithmetic while its rounded result was representable.
        // Larger money uses the exact binary value of the authored float multiplier.
        private static bool Legacy(BigInteger value, float factor, out float product)
        {
            product = 0;
            if (value < int.MinValue || value > int.MaxValue) return false;
            product = (float)(int)value * factor;
            return !float.IsNaN(product) && !float.IsInfinity(product) && (double)product > int.MinValue && (double)product < int.MaxValue;
        }
        public static BigInteger RoundProduct(BigInteger value, float factor) => Legacy(value, factor, out var p)
            ? ((BigDyadic)p).RoundToEven() : ((ExactRational)value * ExactRational.FromSingle(factor)).RoundToEven();
        public static BigInteger FloorProduct(BigInteger value, float factor) => Legacy(value, factor, out var p)
            ? ExactRational.FromSingle(p).Floor() : ((ExactRational)value * ExactRational.FromSingle(factor)).Floor();
        public static BigInteger CeilingProduct(BigInteger value, float factor) => Legacy(value, factor, out var p)
            ? ExactRational.FromSingle(p).Ceiling() : ((ExactRational)value * ExactRational.FromSingle(factor)).Ceiling();

        public static long Credit(long balance, BigInteger amount)
        {
            var total = BigInteger.Max(0, (BigInteger)balance + amount);
            return total >= Maximum ? Maximum : (long)total;
        }

        public static bool TryDebit(long balance, BigInteger cost, out long remaining)
        {
            remaining = balance;
            if (cost < 0 || cost > balance || cost > Maximum) return false;
            remaining = balance - (long)cost;
            return true;
        }
    }
}
