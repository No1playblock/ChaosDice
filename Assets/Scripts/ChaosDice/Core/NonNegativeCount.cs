using System;
using System.Globalization;
using System.Numerics;

namespace ChaosDice
{
    /// <summary>Nonnegative arbitrary-precision counter; storage and wire DTOs use canonical decimal.</summary>
    public readonly struct NonNegativeCount : IEquatable<NonNegativeCount>, IComparable<NonNegativeCount>
    {
        public BigInteger Value { get; }
        public NonNegativeCount(BigInteger value)
        { if (value.Sign < 0) throw new ArgumentOutOfRangeException(nameof(value)); Value = value; }
        public NonNegativeCount Increment() => new NonNegativeCount(Value + BigInteger.One);
        public NonNegativeCount Add(NonNegativeCount other) => new NonNegativeCount(Value + other.Value);
        public static NonNegativeCount Parse(string value)
        {
            if (string.IsNullOrEmpty(value) || (value.Length > 1 && value[0] == '0')) throw new FormatException("Noncanonical counter.");
            foreach (char digit in value) if (digit < '0' || digit > '9') throw new FormatException("Invalid counter.");
            return new NonNegativeCount(BigInteger.Parse(value, CultureInfo.InvariantCulture));
        }
        public int CompareTo(NonNegativeCount other) => Value.CompareTo(other.Value);
        public bool Equals(NonNegativeCount other) => Value == other.Value;
        public override bool Equals(object other) => other is NonNegativeCount count && Equals(count);
        public override int GetHashCode() => Value.GetHashCode();
        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
    }
}
