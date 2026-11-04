namespace ChaosDice
{
    internal sealed partial class TowerUpgradeScreen
    {
        private static string FormatComparedCardGain(UpgradeOption option,bool alleyCrit)
        {
            var baseline=UpgradeTuning.CardGainRatio(option.GainAxis,option.Kind==UpgradeCardKind.Tradeoff);
            var current=alleyCrit?FormatAlleyCardGain(option):"+"+UnityEngine.Mathf.RoundToInt((option.GainAmount-1)*100)+"%";
            if(UnityEngine.Mathf.Approximately(baseline,option.GainAmount))return current;
            var original=new UpgradeOption{GainAxis=option.GainAxis,GainAmount=baseline,Kind=option.Kind};
            var prior=alleyCrit?FormatAlleyCardGain(original):"+"+UnityEngine.Mathf.RoundToInt((baseline-1)*100)+"%";
            // Separate lines within one paragraph; preserve the scene's paragraph spacing.
            return "기본 "+prior+"\u2028적용 "+current;
        }
        private static string FormatAlleyCardGain(UpgradeOption option)
        {
            var baseline = UpgradeTuning.CardGainRatio(option.GainAxis, option.Kind == UpgradeCardKind.Tradeoff);
            var factor = baseline > 1f ? (option.GainAmount - 1f) / (baseline - 1f) : 1f;
            return "+" + (UpgradeTuning.AlleyCritChanceGain * factor * 100f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%p";
        }
        private void RefreshAugmentUpgradePresentation(TowerInstance tower, TowerUpgradeSystem upgrades)
        {
            if (upgrades.IsGift)
            {
                if (towerUpgradeChoicePaidCaption != null) towerUpgradeChoicePaidCaption.text = "갈림길의 선물 · 무료 일반 강화 1장 · 다시 뽑기 불가";
                if (towerUpgradeChoiceHeaderStatus != null) towerUpgradeChoiceHeaderStatus.text = "단계·비용·예약 유지";
                return;
            }
            if (tower == null || upgrades.Phase != UpgradePhase.Quoting) return;
            if (manager.Rules == null) { UnityEngine.Debug.LogError("Upgrade rules model is missing."); return; }
            var tuning = manager.Rules.Preparation.Tuning;
            var quote = upgrades.GetQuote(tower);
            if (towerUpgradeStatus != null)
                towerUpgradeStatus.text = "기본 " + quote.BaseCost + " → 실제 지불 " + quote.Payable
                    + (quote.Growth ? " · 동반성장 -" + AugmentRateText.Percent(tuning.GrowthDiscount) : "") + (quote.Coupon ? " · 쿠폰 -" + AugmentRateText.Percent(tuning.CouponDiscount) : "")
                    + (manager.Rules != null && manager.Rules.Preparation.RefundReserved ? " · 완료 후 실제 지불액 " + AugmentRateText.Percent(tuning.UpgradeRefund) + " 환급" : "");
        }
    }
}
