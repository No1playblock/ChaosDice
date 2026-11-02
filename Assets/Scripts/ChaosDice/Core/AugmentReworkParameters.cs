using System;
using System.Globalization;
using System.Numerics;

namespace ChaosDice
{
    /// <summary>Generated approved CSV values, materialized once per run. Money uses exact decimal ratios.</summary>
    public sealed class AugmentReworkParameters
    {
        public ExactRational NormalSaleRate = ExactAuthoredDecimal.FromSingle(UpgradeTuning.SellRefundRate);
        public ExactRational SaleRate, GrowthDiscount, OnesRate, MatchThree, MatchFour, UpgradeRefund,
            CouponDiscount, AssetRate, ShieldFraction, SpenderMax, RichMax, AlchemyMax, BrinkKill, BrinkLossFraction;
    }
    public static class ExactAuthoredDecimal
    {
        public static ExactRational FromSingle(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
            var text = value.ToString("R", CultureInfo.InvariantCulture);
            var exponentIndex = text.IndexOfAny(new[] {'e','E'});
            var exponent = exponentIndex >= 0 ? int.Parse(text.Substring(exponentIndex+1), CultureInfo.InvariantCulture) : 0;
            if (exponentIndex >= 0) text = text.Substring(0,exponentIndex);
            var dot = text.IndexOf('.');
            var decimals = dot >= 0 ? text.Length-dot-1 : 0;
            var numerator = BigInteger.Parse(text.Replace(".",string.Empty), CultureInfo.InvariantCulture);
            var power = decimals-exponent;
            return power >= 0 ? new ExactRational(numerator,BigInteger.Pow(10,power)) : new ExactRational(numerator*BigInteger.Pow(10,-power),1);
        }
    }
    public static class AugmentRateText
    {
        public static string Percent(ExactRational ratio) => (ratio.ToSingle()*100f).ToString("0.##",CultureInfo.InvariantCulture)+"%";
    }
}
