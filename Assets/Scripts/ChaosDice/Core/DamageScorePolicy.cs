using System.Numerics;

namespace ChaosDice
{
    /// <summary>Accumulated damage score only; never limits hit damage, live HP or kill tests.</summary>
    public static class DamageScorePolicy
    {
        public const long DAMAGE_MAX = long.MaxValue;

        public static BigInteger Accumulate(BigInteger current, BigInteger roundedDamage)
            => BigInteger.Min(DAMAGE_MAX, BigInteger.Max(0, current + BigInteger.Max(0, roundedDamage)));
    }
}
