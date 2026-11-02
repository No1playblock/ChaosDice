namespace ChaosDice
{
    public sealed partial class UpgradeState
    {
        public float FeedbackAugmentSGain, FeedbackAugmentMGain, FeedbackAugmentRGain;
        public float AlleyCritAugmentExtra;
        public int GiftDCuts, GiftSCuts, GiftMCuts, GiftRCuts, GiftMPicks;
        public UpgradeState Copy() => (UpgradeState)MemberwiseClone();
        public void ApplyCardGain(UpgradeOption option, TowerFaction faction)
        {
            AddGain(option.GainAxis, option.GainAmount);
            var baseline = UpgradeTuning.CardGainRatio(option.GainAxis, option.Kind == UpgradeCardKind.Tradeoff);
            var extra = UnityEngine.Mathf.Max(0f, option.GainAmount - baseline);
            RecordAugmentGain(option.GainAxis, extra);
            // Alley M uses a flat +10 percentage points rather than MMult.
            if (faction == TowerFaction.Alley && option.GainAxis == AxisKind.M && baseline > 1f)
                AlleyCritAugmentExtra += UpgradeTuning.AlleyCritChanceGain * extra / (baseline - 1f);
        }
        public void RecordAugmentGain(AxisKind axis, float extra)
        {
            switch (axis)
            {
                case AxisKind.D: FeedbackAugmentDGain += extra; break;
                case AxisKind.S: FeedbackAugmentSGain += extra; break;
                case AxisKind.M: FeedbackAugmentMGain += extra; break;
                case AxisKind.R: FeedbackAugmentRGain += extra; break;
            }
        }
        public void RecordGift(UpgradeOption option, bool appliedCut)
        {
            RecordAugmentGain(option.GainAxis, UnityEngine.Mathf.Max(0f, option.GainAmount - 1f));
            if (option.GainAxis == AxisKind.M) GiftMPicks++;
            if (!appliedCut) return;
            switch (option.LossAxis)
            {
                case AxisKind.D: GiftDCuts++; break;
                case AxisKind.S: GiftSCuts++; break;
                case AxisKind.M: GiftMCuts++; break;
                case AxisKind.R: GiftRCuts++; break;
            }
        }
    }
}
