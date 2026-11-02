using System;
using System.Numerics;

namespace ChaosDice
{
    /// <summary>Finite rational arithmetic for the extended numeric model, including division.</summary>
    public readonly struct ExactRational
    {
        private readonly BigInteger numerator;
        private readonly BigInteger denominator;
        private BigInteger Denominator => denominator.IsZero ? BigInteger.One : denominator;
        public ExactRational(BigInteger numerator, BigInteger denominator)
        {
            if (denominator <= 0) throw new ArgumentOutOfRangeException(nameof(denominator));
            var gcd = BigInteger.GreatestCommonDivisor(BigInteger.Abs(numerator), denominator);
            this.numerator = numerator / gcd;
            this.denominator = denominator / gcd;
        }
        public static implicit operator ExactRational(int n) => new ExactRational(n, 1);
        public static implicit operator ExactRational(long n) => new ExactRational(n, 1);
        public static implicit operator ExactRational(BigInteger n) => new ExactRational(n, 1);
        public static ExactRational FromSingle(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
            int bits = BitConverter.ToInt32(BitConverter.GetBytes(value), 0);
            int power = (bits >> 23) & 255;
            BigInteger coefficient = power == 0 ? bits & 0x7fffff : (bits & 0x7fffff) | 0x800000;
            if (bits < 0) coefficient = -coefficient;
            power = power == 0 ? -149 : power - 150;
            return power >= 0 ? new ExactRational(coefficient << power, 1) : new ExactRational(coefficient, BigInteger.One << -power);
        }
        public static ExactRational operator +(ExactRational a, ExactRational b) => new ExactRational(a.numerator * b.Denominator + b.numerator * a.Denominator, a.Denominator * b.Denominator);
        public static ExactRational operator *(ExactRational a, ExactRational b) => new ExactRational(a.numerator * b.numerator, a.Denominator * b.Denominator);
        public static ExactRational operator /(ExactRational a, ExactRational b)
        {
            if (b.numerator.IsZero) throw new DivideByZeroException();
            return new ExactRational(a.numerator * b.Denominator * b.numerator.Sign, a.Denominator * BigInteger.Abs(b.numerator));
        }
        public static ExactRational Pow(float value, BigInteger exponent)
        {
            if (exponent < 0) throw new ArgumentOutOfRangeException(nameof(exponent));
            var factor = FromSingle(value);
            ExactRational result = 1;
            // No wave-number cap. Materializing the resulting integer still requires memory
            // proportional to its bit width; this is not a constant-CPU server algorithm.
            while (exponent > 0)
            {
                if (!exponent.IsEven) result *= factor;
                exponent >>= 1;
                if (exponent > 0) factor *= factor;
            }
            return result;
        }
        public BigInteger Floor()
        {
            var q = BigInteger.DivRem(numerator, Denominator, out var r);
            return r.Sign < 0 ? q - 1 : q;
        }
        public BigInteger Ceiling()
        {
            var q = BigInteger.DivRem(numerator, Denominator, out var r);
            return r.Sign > 0 ? q + 1 : q;
        }
        public BigInteger RoundToEven()
        {
            var q = BigInteger.DivRem(numerator, Denominator, out var r);
            int comparison = (BigInteger.Abs(r) * 2).CompareTo(Denominator);
            return comparison > 0 || (comparison == 0 && !q.IsEven) ? q + numerator.Sign : q;
        }
        public float ToSingle() => ((BigDyadic)numerator).RatioToSingle(Denominator);
    }
}
