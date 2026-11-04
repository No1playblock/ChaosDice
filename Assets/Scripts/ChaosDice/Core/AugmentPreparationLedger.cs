using System;
using System.Globalization;
using System.Numerics;

namespace ChaosDice
{
    /// <summary>Domain state only. No UI authoring, loading, or implicit prep resets.</summary>
    public sealed class AugmentPreparationLedger
    {
        private static readonly AugmentReworkParameters Defaults = AugmentReworkTuning.Create();
        public AugmentReworkParameters Tuning { get; }
        public AugmentPreparationLedger(AugmentReworkParameters tuning = null) { Tuning = tuning ?? AugmentReworkTuning.Create(); }
        private static BigInteger Credit(BigInteger value, ExactRational rate) => ((ExactRational)BigInteger.Max(0,value)*rate).Floor();
        public BigInteger SaleRefund(BigInteger investment, bool merchant) => Credit(investment,merchant?Tuning.SaleRate:Tuning.NormalSaleRate);
        public BigInteger OnesCredit(BigInteger stake, int ones) => Credit(BigInteger.Max(0,stake)*Math.Max(0,ones),Tuning.OnesRate);
        public BigInteger ClearAssetCredit(BigInteger investment) => Credit(investment,Tuning.AssetRate);
        public bool QualifiesShield(BigInteger gold, BigInteger investment) => gold >= ((ExactRational)BigInteger.Max(0,investment)*Tuning.ShieldFraction).Ceiling();
        public string RunId { get; private set; } = Guid.NewGuid().ToString("N");
        public BigInteger Wave { get; private set; }
        public BigInteger B0 { get; private set; }
        public BigInteger Gold { get; private set; }
        public BigInteger Investment { get; private set; }
        public BigInteger Spending { get; private set; }
        public BigInteger GambleDelta { get; private set; }
        public BigInteger MaximumBeforeBet { get; private set; }
        public ExactRational MaximumLossRatio { get; private set; }
        public ExactRational ActiveSpender { get; private set; }
        public ExactRational ActiveAlchemy { get; private set; }
        public bool InPreparation { get; private set; }
        public bool InCombat { get; private set; }
        public bool Coupon { get; private set; }
        public bool RefundReserved { get; private set; }
        public int MatchingReservation { get; private set; }
        public bool BrinkActive { get; private set; }
        public BigInteger BrinkThreshold { get; private set; }
        public UpgradeTransaction Pending { get; private set; }
        public UpgradeTransaction LastCompleted { get; private set; }
        public BigInteger LastCreditedRefund { get; private set; }
        public bool CouponInPayment => Pending != null && !Pending.Committed && Pending.Coupon;
        public bool RefundInPayment => Pending != null && !Pending.Committed && Pending.Refund;
        public bool DraftOpen { get; set; }
        public bool MixedPaymentPending { get; private set; }
        private bool deferredCoupon;
        public bool HasPending => Pending != null;
        private BigInteger combatSpending, combatGold;
        private bool clearSettlementStarted;
        private bool observesCouponInterval;
        private bool intervalHasCompletedUpgrade;
        private bool cleared;
        private long nextTransaction;
        private long lastSettlement;
        private BigInteger lossNumerator, lossDenominator = 1;

        public static ExactRational Ratio(BigInteger n, BigInteger d) => d > 0 ? new ExactRational(n, d) : 0;
        public static BigInteger PercentFloor(BigInteger value, int percent) => BigInteger.Max(0, value) * percent / 100;
        public static BigInteger Sale(BigInteger netInvestment, bool merchant) => Credit(netInvestment,merchant?Defaults.SaleRate:Defaults.NormalSaleRate);
        public static BigInteger OnesReward(BigInteger stake, int ones) => Credit(BigInteger.Max(0,stake)*Math.Max(0,ones),Defaults.OnesRate);
        public static BigInteger ClearAssetReward(BigInteger investment) => Credit(investment,Defaults.AssetRate);
        public ExactRational RichBonus => Ratio(Gold,Gold+Investment)*Tuning.RichMax;

        // Called once after all previous clear credits, before the draft and any prep action.
        public bool BeginPreparation(BigInteger wave, BigInteger gold, BigInteger investment, bool ownsCoupon)
        {
            if (wave <= 0) throw new ArgumentOutOfRangeException(nameof(wave));
            if (Wave == wave) return false; // Reopen/resume cannot lower B0 or erase losses.
            if (HasPending || MixedPaymentPending) throw new InvalidOperationException("An unresolved upgrade blocks the next preparation.");
            Wave = wave; B0 = BigInteger.Max(0, gold); Gold = B0;
            Investment = BigInteger.Max(0, investment); Spending = GambleDelta = 0;
            MaximumBeforeBet = B0; MaximumLossRatio = 0; lossNumerator = 0; lossDenominator = 1;
            InPreparation = true; InCombat = false; cleared = false; clearSettlementStarted = false; deferredCoupon = false;
            observesCouponInterval = ownsCoupon; intervalHasCompletedUpgrade = false;
            ActiveSpender = ActiveAlchemy = 0; BrinkActive = false; BrinkThreshold = 0;
            return true;
        }

        public void UpdateGold(BigInteger gold)
        {
            Gold = BigInteger.Max(0, gold);
            if (InCombat && BrinkActive && Gold >= BrinkThreshold) BrinkActive = false;
        }
        public void UpdateInvestment(BigInteger investment) => Investment = BigInteger.Max(0, investment);
        public void RecordPurchase(BigInteger actualPaid) { if (InPreparation) Spending += BigInteger.Max(0, actualPaid); }
        public void RecordSale(BigInteger actualReceived) { if (InPreparation) Spending -= BigInteger.Max(0, actualReceived); }

        public void RecordFinalGamble(long settlementId, BigInteger beforeStake, BigInteger afterAllCredits)
        {
            if (!InPreparation || settlementId <= lastSettlement) return;
            lastSettlement = settlementId;
            beforeStake = BigInteger.Max(0, beforeStake);
            MaximumBeforeBet = BigInteger.Max(MaximumBeforeBet, beforeStake);
            var delta = afterAllCredits - beforeStake;
            GambleDelta += delta;
            var loss = BigInteger.Max(0, -delta);
            var denominator = BigInteger.Max(B0, beforeStake);
            if (denominator > 0 && loss * lossDenominator > lossNumerator * denominator)
            {
                lossNumerator = loss; lossDenominator = denominator;
                MaximumLossRatio = new ExactRational(loss, denominator);
            }
        }

        public void BeginCombat(BigInteger gold, BigInteger investment, BigInteger minimumPaidQuote, bool ownsBrink)
        {
            if (!InPreparation || HasPending) throw new InvalidOperationException("Combat requires a resolved preparation.");
            UpdateGold(gold); UpdateInvestment(investment);
            combatSpending = BigInteger.Max(0, Spending); combatGold = Gold;
            ActiveSpender = Ratio(combatSpending,combatSpending+combatGold)*Tuning.SpenderMax;
            ActiveAlchemy = MaximumLossRatio * Tuning.AlchemyMax;
            BrinkThreshold = BigInteger.Max(1, minimumPaidQuote);
            var denominator = BigInteger.Max(B0, MaximumBeforeBet);
            BrinkActive = ownsBrink && denominator > 0 && BigInteger.Max(0,-GambleDelta) >= ((ExactRational)denominator*Tuning.BrinkLossFraction).Ceiling() && Gold < BrinkThreshold;
            InPreparation = false; InCombat = true;
        }

        public void EndCombat() { InCombat = false; BrinkActive = false; ActiveSpender = ActiveAlchemy = 0; }
        public bool TryBeginClear(BigInteger wave)
        {
            if (!InCombat || wave != Wave || clearSettlementStarted) return false;
            clearSettlementStarted = true; return true;
        }
        public void CompleteClear(bool ownsCoupon)
        {
            if (cleared || !InCombat) return;
            if (MixedPaymentPending)
            {
                deferredCoupon = ownsCoupon && observesCouponInterval && !intervalHasCompletedUpgrade && !HasPending;
                return;
            }
            cleared = true;
            if (ownsCoupon && observesCouponInterval && !intervalHasCompletedUpgrade && !HasPending) Coupon = true;
        }
        public void BeginMixedPayment()
        {
            if (HasPending || MixedPaymentPending) throw new InvalidOperationException("Another payment is unresolved.");
            MixedPaymentPending = true;
        }
        public void CompleteMixedChoice(bool upgraded, bool branchGift, int towerId, BigInteger actualPaid)
        {
            if (!MixedPaymentPending) throw new InvalidOperationException("No prepaid mixed draft to complete.");
            MixedPaymentPending = false;
            if (upgraded) intervalHasCompletedUpgrade = true; // Activity is separate from discount/reservation scope.
            if (deferredCoupon)
            {
                if (!upgraded) Coupon = true;
                deferredCoupon = false; cleared = true;
            }
            if (branchGift)
            {
                Pending = new UpgradeTransaction { Id = ++nextTransaction, TowerId = towerId, Branch = true,
                    Paid = actualPaid.ToString(CultureInfo.InvariantCulture), BaseCost = actualPaid.ToString(CultureInfo.InvariantCulture),
                    Committed = true, Gift = true, Source = UpgradePaymentSource.PaidMixedDraft };
                LastCompleted = Pending.Clone(); LastCreditedRefund = 0;
            }
        }
        public void ReserveStraight() => RefundReserved = true;
        public void ReserveMatching(int matching)
        {
            if (matching >= 3) MatchingReservation = Math.Max(MatchingReservation, Math.Min(5, matching));
        }
        public ExactRational MatchingBonus(int matching) => matching >= 5 ? AugmentReworkTuning.MatchFiveGainBonus : matching == 4 ? Tuning.MatchFour : matching == 3 ? Tuning.MatchThree : 0;
        public float AmplifyGain(float gain, bool paidNormal)
        {
            if (!paidNormal || MatchingReservation < 3 || gain <= 1f) return gain;
            // Float only at the final gameplay multiplier boundary; money never passes through float.
            return 1f + (gain - 1f) * (1f + MatchingBonus(MatchingReservation).ToSingle());
        }

        public UpgradeQuote Quote(BigInteger baseCost, bool belowMaximum, bool ownsGrowth, bool ownsCoupon)
        {
            var growth = belowMaximum && ownsGrowth;
            var coupon = ownsCoupon && Coupon;
            var exact = (ExactRational)BigInteger.Max(0, baseCost);
            if (growth) exact *= (ExactRational)1 + Tuning.GrowthDiscount * -1;
            if (coupon) exact *= (ExactRational)1 + Tuning.CouponDiscount * -1;
            return new UpgradeQuote(baseCost, BigInteger.Max(1, exact.Ceiling()), growth, coupon);
        }
        public UpgradeTransaction BeginPaidUpgrade(UpgradeQuote quote, int towerId, bool branch)
        {
            if (Pending != null) throw new InvalidOperationException("Only one paid upgrade may be unresolved.");
            DraftOpen = false;
            Pending = new UpgradeTransaction { Id = ++nextTransaction, TowerId = towerId,
                Paid = quote.Payable.ToString(CultureInfo.InvariantCulture), Coupon = quote.Coupon,
                BaseCost = quote.BaseCost.ToString(CultureInfo.InvariantCulture), Growth = quote.Growth,
                Source = UpgradePaymentSource.DirectPaidUpgrade,
                Refund = RefundReserved, Matching = branch ? 0 : MatchingReservation, Branch = branch,
                WasPreparation = InPreparation };
            if (quote.Coupon) Coupon = false;
            if (RefundReserved) RefundReserved = false;
            return Pending;
        }
        public BigInteger RequestedRefund => Pending != null && Pending.Refund ? Credit(Pending.Amount,Tuning.UpgradeRefund) : 0;
        public void CompletePaidUpgrade(BigInteger actualRefund, bool gift)
        {
            if (Pending == null || Pending.Committed) throw new InvalidOperationException("Upgrade has no uncommitted payment.");
            if (actualRefund < 0 || actualRefund > RequestedRefund) throw new ArgumentOutOfRangeException(nameof(actualRefund));
            if (Pending.WasPreparation && InPreparation) Spending += Pending.Amount - actualRefund;
            intervalHasCompletedUpgrade = true;
            if (!Pending.Branch && Pending.Matching > 0) MatchingReservation = 0;
            Pending.Committed = true; Pending.Gift = gift;
            LastCompleted = Pending.Clone(); LastCreditedRefund = actualRefund;
            if (!gift) Pending = null;
        }
        public bool FinishGift(int towerId)
        {
            if (Pending == null || !Pending.Committed || !Pending.Gift || Pending.TowerId != towerId) return false;
            Pending = null; return true;
        }
        // Caller credits the original payment first, then passes the actual credited delta.
        public bool AbortPaidUpgrade(BigInteger actualPaymentRefund)
        {
            if (Pending == null || Pending.Committed || actualPaymentRefund != Pending.Amount) return false;
            if (Pending.Coupon) Coupon = true;
            if (Pending.Refund) RefundReserved = true;
            Pending = null; return true;
        }

        [Serializable] public sealed class SaveData
        {
            public int Version = 2;
            public string TuningFingerprint;
            public string Wave, B0, Gold, Investment, Spending, GambleDelta, MaximumBeforeBet, LossN, LossD, CombatSpending, CombatGold;
            public bool InPreparation, InCombat, Coupon, RefundReserved, ObservesCoupon, HasUpgrade, Cleared, BrinkActive;
            public int MatchingReservation;
            public string BrinkThreshold;
            public long NextTransaction, LastSettlement;
            // JsonUtility serializes null inline classes as default-valued objects.
            // Version 2 makes absence explicit without treating a damaged transaction as absent.
            public bool HasPendingTransaction, HasLastCompletedTransaction;
            public UpgradeTransaction Pending;
            public UpgradeTransaction LastCompleted;
            public string LastCreditedRefund;
            public bool DraftOpen, ClearSettlementStarted;
            public bool MixedPaymentPending, DeferredCoupon;
            public string RunId;
        }
        public SaveData Capture() => new SaveData { TuningFingerprint = AugmentReworkTuning.Fingerprint, RunId = RunId, MixedPaymentPending = MixedPaymentPending, DeferredCoupon = deferredCoupon,
            Wave = Wave.ToString(), B0 = B0.ToString(), Gold = Gold.ToString(),
            Investment = Investment.ToString(), Spending = Spending.ToString(), GambleDelta = GambleDelta.ToString(),
            MaximumBeforeBet = MaximumBeforeBet.ToString(), LossN = lossNumerator.ToString(), LossD = lossDenominator.ToString(),
            InPreparation = InPreparation, InCombat = InCombat, Coupon = Coupon, RefundReserved = RefundReserved,
            ObservesCoupon = observesCouponInterval, HasUpgrade = intervalHasCompletedUpgrade, Cleared = cleared,
            MatchingReservation = MatchingReservation, BrinkActive = BrinkActive, BrinkThreshold = BrinkThreshold.ToString(),
            NextTransaction = nextTransaction, LastSettlement = lastSettlement,
            HasPendingTransaction = Pending != null, HasLastCompletedTransaction = LastCompleted != null, Pending = Pending?.Clone(),
            LastCompleted = LastCompleted?.Clone(), LastCreditedRefund = LastCreditedRefund.ToString(CultureInfo.InvariantCulture),
            DraftOpen = DraftOpen, ClearSettlementStarted = clearSettlementStarted, CombatSpending = combatSpending.ToString(), CombatGold = combatGold.ToString() };
        public static AugmentPreparationLedger Restore(SaveData data)
        {
            // V1 has no unambiguous presence contract. The caller preserves unsupported saves.
            if (data == null || data.Version != 2 || data.TuningFingerprint != AugmentReworkTuning.Fingerprint) throw new FormatException("Unsupported augment ledger version.");
            BigInteger Parse(string s) => BigInteger.Parse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            var state = new AugmentPreparationLedger { RunId = data.RunId, MixedPaymentPending = data.MixedPaymentPending, deferredCoupon = data.DeferredCoupon,
                Wave = Parse(data.Wave), B0 = Parse(data.B0), Gold = Parse(data.Gold),
                Investment = Parse(data.Investment), Spending = Parse(data.Spending), GambleDelta = Parse(data.GambleDelta),
                MaximumBeforeBet = Parse(data.MaximumBeforeBet), lossNumerator = Parse(data.LossN), lossDenominator = Parse(data.LossD),
                InPreparation = data.InPreparation, InCombat = data.InCombat, Coupon = data.Coupon, RefundReserved = data.RefundReserved,
                observesCouponInterval = data.ObservesCoupon, intervalHasCompletedUpgrade = data.HasUpgrade, cleared = data.Cleared,
                MatchingReservation = data.MatchingReservation, BrinkActive = data.BrinkActive, BrinkThreshold = Parse(data.BrinkThreshold),
                nextTransaction = data.NextTransaction, lastSettlement = data.LastSettlement,
                Pending = RestoreTransaction(data.Pending, data.HasPendingTransaction),
                LastCompleted = RestoreTransaction(data.LastCompleted, data.HasLastCompletedTransaction), LastCreditedRefund = Parse(data.LastCreditedRefund),
                DraftOpen = data.DraftOpen, clearSettlementStarted = data.ClearSettlementStarted,
                combatSpending = Parse(data.CombatSpending), combatGold = Parse(data.CombatGold) };
            if (!Guid.TryParse(state.RunId, out _) || state.Wave < 0 || state.B0 < 0 || state.Gold < 0 || state.Gold > long.MaxValue || state.Investment < 0 || state.lossNumerator < 0 || state.lossDenominator <= 0 ||
                state.LastCreditedRefund < 0 || (state.LastCompleted == null && state.LastCreditedRefund != 0) ||
                (state.LastCompleted != null && (!state.LastCompleted.Committed || state.LastCreditedRefund > Credit(state.LastCompleted.Amount,state.Tuning.UpgradeRefund))) ||
                (state.InPreparation && state.InCombat) || state.MatchingReservation < 0 || state.MatchingReservation > 5 ||
                (state.Pending != null && (state.Pending.Id <= 0 || state.Pending.Amount <= 0 || state.Pending.Id > state.nextTransaction ||
                    (state.Pending.Committed && !state.Pending.Gift) ||
                    (state.Pending.Source != UpgradePaymentSource.DirectPaidUpgrade && state.Pending.Source != UpgradePaymentSource.PaidMixedDraft) ||
                    (state.Pending.Gift && (!state.Pending.Committed || !state.Pending.Branch)))))
                throw new FormatException("Invalid augment ledger state; preserve original save.");
            state.MaximumLossRatio = new ExactRational(state.lossNumerator, state.lossDenominator);
            if (state.InCombat)
            {
                state.ActiveSpender = Ratio(state.combatSpending,state.combatSpending+state.combatGold)*state.Tuning.SpenderMax;
                state.ActiveAlchemy = state.MaximumLossRatio * state.Tuning.AlchemyMax;
            }
            return state;
        }

        private static UpgradeTransaction RestoreTransaction(UpgradeTransaction transaction, bool present)
        {
            if (present)
            {
                if (transaction == null) throw new FormatException("Missing augment transaction; preserve original save.");
                return transaction.Clone(); // Existing validation still rejects invalid present transactions.
            }
            if (transaction != null && (transaction.Id != 0 || transaction.Source != UpgradePaymentSource.None ||
                transaction.TowerId != 0 || transaction.Matching != 0 || !string.IsNullOrEmpty(transaction.Paid) ||
                !string.IsNullOrEmpty(transaction.BaseCost) || transaction.Growth || transaction.Coupon || transaction.Refund ||
                transaction.Branch || transaction.WasPreparation || transaction.Committed || transaction.Gift))
                throw new FormatException("Unexpected augment transaction; preserve original save.");
            return null;
        }
    }

    public readonly struct UpgradeQuote
    {
        public readonly BigInteger BaseCost, Payable;
        public readonly bool Growth, Coupon;
        public UpgradeQuote(BigInteger baseCost, BigInteger payable, bool growth, bool coupon)
        { BaseCost = baseCost; Payable = payable; Growth = growth; Coupon = coupon; }
    }
    [Serializable] public sealed class UpgradeTransaction
    {
        public long Id;
        public UpgradePaymentSource Source;
        public int TowerId, Matching;
        public string Paid;
        public string BaseCost;
        public bool Growth, Coupon, Refund, Branch, WasPreparation, Committed, Gift;
        public BigInteger Amount => BigInteger.Parse(Paid, CultureInfo.InvariantCulture);
        public UpgradeTransaction Clone() => (UpgradeTransaction)MemberwiseClone();
    }
}
