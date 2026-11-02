using System.Globalization;
using System.Numerics;

namespace ChaosDice.UI
{
    public static class HudAmountText
    {
        // Display only. The ledger and animated settlement interpolation retain full integers.
        public static string Format(BigInteger value)
        {
            if (BigInteger.Abs(value) < 10000) return value.ToString("N0");
            var digits = BigInteger.Abs(value).ToString(CultureInfo.InvariantCulture);
            var fraction = digits.Substring(1, 2).TrimEnd('0');
            return (value.Sign < 0 ? "-" : "") + digits[0]
                + (fraction.Length > 0 ? "." + fraction : "") + "e" + (digits.Length - 1);
        }
    }
}
