using System;

namespace ChaosDice
{
    /// <summary>HP fraction compared by exact cross-products; no float quotient enters rule conditions.</summary>
    public readonly struct ExactHpRatio : IComparable<ExactHpRatio>
    {
        private readonly BigDyadic numerator;
        private readonly BigDyadic denominator;
        private BigDyadic Denominator => denominator > 0 ? denominator : (BigDyadic)1;
        public ExactHpRatio(BigDyadic current, BigDyadic maximum)
        {
            if (maximum <= 0) throw new ArgumentOutOfRangeException(nameof(maximum));
            numerator = current; denominator = maximum;
        }
        public static implicit operator ExactHpRatio(float value) => new ExactHpRatio(value, 1);
        public int CompareTo(ExactHpRatio other)
            => (numerator * other.Denominator).CompareTo(other.numerator * Denominator);
        public static bool operator <=(ExactHpRatio a, ExactHpRatio b) => a.CompareTo(b) <= 0;
        public static bool operator >=(ExactHpRatio a, ExactHpRatio b) => a.CompareTo(b) >= 0;
        public static bool operator <(ExactHpRatio a, ExactHpRatio b) => a.CompareTo(b) < 0;
        public static bool operator >(ExactHpRatio a, ExactHpRatio b) => a.CompareTo(b) > 0;
        public float ToSingle() => numerator.RatioToSingle(Denominator);
    }
}
