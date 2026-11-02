// Generated from approved primary and extra tuning CSVs. Do not edit.
namespace ChaosDice
{
    public static class AugmentReworkTuning
    {
        public const string Fingerprint = "79676b983daedeed6105a34e067b6b0a0541fac2f22e3094e613639f56d289cc";
        public static readonly ExactRational MatchFiveGainBonus = new ExactRational(4, 5);
        public static AugmentReworkParameters Create() => new AugmentReworkParameters
        {
            SaleRate = new ExactRational(7, 10),
            GrowthDiscount = new ExactRational(1, 5),
            OnesRate = new ExactRational(1, 50),
            MatchThree = new ExactRational(3, 10),
            MatchFour = new ExactRational(1, 2),
            UpgradeRefund = new ExactRational(3, 10),
            CouponDiscount = new ExactRational(3, 10),
            AssetRate = new ExactRational(1, 50),
            ShieldFraction = new ExactRational(1, 4),
            SpenderMax = new ExactRational(1, 2),
            RichMax = new ExactRational(2, 5),
            AlchemyMax = new ExactRational(3, 5),
            BrinkKill = new ExactRational(3, 1),
            BrinkLossFraction = new ExactRational(1, 2),
        };
    }
}
