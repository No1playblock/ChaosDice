using System;
using System.Numerics;

namespace ChaosDice
{
    /// <summary>Exact finite binary quantity. Arithmetic never silently rounds HP back to float.</summary>
    public readonly struct BigDyadic : IComparable<BigDyadic>, IEquatable<BigDyadic>
    {
        private readonly BigInteger coefficient;
        private readonly int exponent;
        private BigDyadic(BigInteger value, int power)
        {
            if (value.IsZero) { coefficient = BigInteger.Zero; exponent = 0; return; }
            while (value.IsEven) { value >>= 1; power = checked(power + 1); }
            coefficient = value; exponent = power;
        }
        public static implicit operator BigDyadic(int value) => new BigDyadic(value, 0);
        public static implicit operator BigDyadic(long value) => new BigDyadic(value, 0);
        public static implicit operator BigDyadic(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value), "HP/damage must be finite.");
            int bits = BitConverter.ToInt32(BitConverter.GetBytes(value), 0);
            int power = (bits >> 23) & 255;
            int fraction = bits & 0x7fffff;
            BigInteger significand = power == 0 ? fraction : fraction | 0x800000;
            if (bits < 0) significand = -significand;
            return new BigDyadic(significand, power == 0 ? -149 : power - 150);
        }
        public static implicit operator BigDyadic(BigInteger value) => new BigDyadic(value, 0);
        public static BigDyadic operator +(BigDyadic a, BigDyadic b)
        {
            int power = Math.Min(a.exponent, b.exponent);
            return new BigDyadic((a.coefficient << checked(a.exponent - power)) + (b.coefficient << checked(b.exponent - power)), power);
        }
        public static BigDyadic operator -(BigDyadic a, BigDyadic b) => a + new BigDyadic(-b.coefficient, b.exponent);
        public static BigDyadic operator *(BigDyadic a, BigDyadic b) => new BigDyadic(a.coefficient * b.coefficient, checked(a.exponent + b.exponent));
        public int CompareTo(BigDyadic other)
        {
            int power = Math.Min(exponent, other.exponent);
            return (coefficient << checked(exponent - power)).CompareTo(other.coefficient << checked(other.exponent - power));
        }
        public static bool operator <(BigDyadic a, BigDyadic b) => a.CompareTo(b) < 0;
        public static bool operator >(BigDyadic a, BigDyadic b) => a.CompareTo(b) > 0;
        public static bool operator <=(BigDyadic a, BigDyadic b) => a.CompareTo(b) <= 0;
        public static bool operator >=(BigDyadic a, BigDyadic b) => a.CompareTo(b) >= 0;
        public static bool operator ==(BigDyadic a, BigDyadic b) => a.Equals(b);
        public static bool operator !=(BigDyadic a, BigDyadic b) => !a.Equals(b);
        public bool Equals(BigDyadic other) => coefficient == other.coefficient && exponent == other.exponent;
        public override bool Equals(object other) => other is BigDyadic value && Equals(value);
        public override int GetHashCode() => coefficient.GetHashCode() ^ exponent;
        public static BigDyadic Min(BigDyadic a, BigDyadic b) => a <= b ? a : b;
        public static BigDyadic Max(BigDyadic a, BigDyadic b) => a >= b ? a : b;
        /// <summary>Presentation only; never use this conversion for HP subtraction or kill tests.</summary>
        public float ToSingle() => (float)ToDouble();
        private double ToDouble()
        {
            Projection(out var mantissa, out var power);
            return mantissa * Math.Pow(2, power);
        }
        private void Projection(out double mantissa, out double power)
        {
            if (coefficient.IsZero) { mantissa = 0; power = 0; return; }
            var magnitude = BigInteger.Abs(coefficient);
            var bytes = magnitude.ToByteArray();
            int top = bytes.Length - 1;
            while (top > 0 && bytes[top] == 0) top--;
            int bits = top * 8;
            for (int value = bytes[top]; value != 0; value >>= 1) bits++;
            int shift = Math.Max(0, bits - 53);
            mantissa = coefficient.Sign * (double)(magnitude >> shift);
            power = (double)exponent + shift;
        }
        /// <summary>Presentation/rule ratio projection; damage and execute comparisons use exact products.</summary>
        public float RatioToSingle(BigDyadic denominator)
        {
            if (denominator.coefficient.IsZero) throw new DivideByZeroException();
            Projection(out var numerator, out var numeratorPower);
            denominator.Projection(out var divisor, out var divisorPower);
            return (float)((numerator / divisor) * Math.Pow(2, numeratorPower - divisorPower));
        }
        /// <summary>Same midpoint-to-even rule as the former per-hit score rounding, without int overflow.</summary>
        public BigInteger RoundToEven()
        {
            if (exponent >= 0) return coefficient << exponent;
            var divisor = BigInteger.One << checked(-exponent);
            var quotient = BigInteger.DivRem(coefficient, divisor, out var remainder);
            int compare = (BigInteger.Abs(remainder) * 2).CompareTo(divisor);
            if (compare > 0 || (compare == 0 && !quotient.IsEven)) quotient += coefficient.Sign;
            return quotient;
        }
        public override string ToString() => coefficient + "*2^" + exponent;
    }
}
