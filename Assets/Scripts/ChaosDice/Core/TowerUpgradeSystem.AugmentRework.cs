using System;
using BigInteger = System.Numerics.BigInteger;
using UnityEngine;

namespace ChaosDice
{
    public sealed partial class TowerUpgradeSystem
    {
        public string PendingRecoveryNotice => PendingRestoreBlocked
            ? "이전 진행 선택은 재개할 수 없습니다. 원문은 보존됩니다. 새 게임 시작 시 원문을 보관하고 새 런을 시작합니다. 계정 재화·해금·기록은 유지됩니다."
            : string.Empty;
        public bool TryPrepareExplicitNewRun()
        {
            if (!PendingRestoreBlocked) return true;
            if (!SaveManager.TryArchivePendingUpgradeForNewRun(out _)) return false;
            PendingRestoreBlocked = false;
            Changed?.Invoke();
            return true;
        }
        public UpgradeQuote GetQuote(TowerInstance tower)
        {
            var cost = UpgradeTuning.UpgradeCost(tower.Tier + 1);
            return rules != null ? rules.QuoteUpgrade(board, tower, cost) : new UpgradeQuote(cost, cost, false, false);
        }
        private bool SelectGift(UpgradeOption option)
        {
            var tower = board.GetTowerAtSlot(selectedSlot);
            if (tower == null || option == null || option.Kind == UpgradeCardKind.Branch || option.IsSummon ||
                rules == null || rules.Preparation.Pending == null || rules.Preparation.Pending.TowerId != tower.Id) return false;
            if (!rules.Preparation.Pending.Committed || !rules.Preparation.Pending.Gift) return false;
            // Clear the persisted reservation only after applying the exact saved option.
            tower.Upgrade.ApplyCardGain(option, tower.Faction);
            var suppressed = option.HasLoss && rules.TrySuppressUpgradeLoss(new UpgradeLossQuery(tower.Id, tower.Tier, option.LossAxis));
            if (option.HasLoss && !suppressed) tower.Upgrade.AddCut(option.LossAxis);
            tower.Upgrade.RecordGift(option, option.HasLoss && !suppressed);
            rules.Preparation.FinishGift(tower.Id);
            board.RefreshAfterAugmentGift(tower);
            Phase = UpgradePhase.Idle; selectedSlot = -1; paidCost = 0;
            ClearOptions(); ClearPending(); Changed?.Invoke();
            return true;
        }
        /// <summary>Failure recovery only. Paid cards remain non-cancellable through the normal UI.</summary>
        internal bool RecoverFailedPaidUpgrade()
        {
            var transaction = rules?.Preparation.Pending;
            if (transaction == null || transaction.Committed || economy == null) return false;
            if (transaction.Amount > (BigInteger)long.MaxValue - economy.Gold)
            {
                Debug.LogError("Full upgrade cancellation refund would exceed balance capacity; no credit performed.");
                return false;
            }
            var before = economy.Gold;
            economy.AddGold(transaction.Amount);
            if (!rules.Preparation.AbortPaidUpgrade((BigInteger)economy.Gold - before))
            {
                Debug.LogError("Upgrade cancellation refund was capped; transaction preserved for recovery.");
                return false;
            }
            board.EndUpgrade(selectedSlot, false, 0);
            Phase = UpgradePhase.Idle; selectedSlot = -1; paidCost = 0;
            ClearOptions(); ClearPending(); Changed?.Invoke(); return true;
        }
        private void RejectPending(string reason)
        {
            PendingRestoreBlocked = true;
            Changed?.Invoke();
            Debug.LogError("Pending upgrade restore blocked; original data and money preserved: " + reason);
        }
        private void TryRestoreReworkPending(PendingUpgradeData data)
        {
            try
            {
                if (data.ReworkVersion != 1 || data.Ledger == null || rules == null || economy == null)
                    throw new FormatException("Unsupported pending version or unavailable model.");
                var ledger = AugmentPreparationLedger.Restore(data.Ledger);
                var phase = (UpgradePhase)data.Phase;
                var cost = BigInteger.Parse(data.PaidCostDecimal, System.Globalization.CultureInfo.InvariantCulture);
                var restoredWave = BigInteger.Parse(data.DraftWaveDecimal, System.Globalization.CultureInfo.InvariantCulture);
                var restoredCount = BigInteger.Parse(data.DraftCountDecimal, System.Globalization.CultureInfo.InvariantCulture);
                // Runtime/canonical hydrated ledger is authoritative after kills or other actual income.
                // The older pending checkpoint may validate identity, but may never overwrite live cash/B0/losses.
                var live = rules.Preparation;
                if (live.RunId != ledger.RunId || live.Pending == null || ledger.Pending == null ||
                    live.Pending.Id != ledger.Pending.Id || live.Pending.Source != ledger.Pending.Source ||
                    live.Pending.Amount != ledger.Pending.Amount || live.Pending.Committed != ledger.Pending.Committed ||
                    live.Pending.Gift != ledger.Pending.Gift || live.Pending.Branch != ledger.Pending.Branch ||
                    live.Pending.TowerId != ledger.Pending.TowerId || live.Pending.Coupon != ledger.Pending.Coupon ||
                    live.Pending.Refund != ledger.Pending.Refund || live.Pending.Matching != ledger.Pending.Matching ||
                    live.Pending.WasPreparation != ledger.Pending.WasPreparation || live.Pending.BaseCost != ledger.Pending.BaseCost ||
                    live.Gold != economy.Gold || live.Investment != board.CurrentNetInvestment || restoredWave < 1 || restoredCount < 0)
                    throw new FormatException("Pending requires its authoritative hydrated run and unresolved original transaction.");
                ledger = live;
                if (phase != UpgradePhase.Presenting && phase != UpgradePhase.BranchSelecting && phase != UpgradePhase.GiftSelecting)
                    throw new FormatException("Mixed draft uses its original legacy pending path; direct rework version required.");
                var tower = board.GetTowerAtSlot(data.Slot);
                if ((tower == null || tower.Id != data.TowerId || tower.Tier != data.Tier))
                    throw new FormatException("Pending target identity/tier changed.");
                if (data.Options == null || data.Options.Length != options.Length)
                    throw new FormatException("Saved offers missing; reroll is forbidden.");
                var count = 0;
                foreach (var option in data.Options)
                {
                    if (option == null) continue;
                    count++;
                    if (float.IsNaN(option.GainAmount) || float.IsInfinity(option.GainAmount) || option.GainAmount < 0)
                        throw new FormatException("Invalid saved gain.");
                    if (phase == UpgradePhase.GiftSelecting && (option.Kind == UpgradeCardKind.Branch || option.IsSummon))
                        throw new FormatException("Gift must contain normal-only offers.");
                }
                if (count == 0 || (phase == UpgradePhase.GiftSelecting && count != 3)) throw new FormatException("Incomplete saved offers.");
                if (phase == UpgradePhase.GiftSelecting && (cost != 0 || ledger.Pending == null || !ledger.Pending.Gift || ledger.Pending.TowerId != tower.Id))
                    throw new FormatException("Gift parent transaction missing.");
                if (phase != UpgradePhase.GiftSelecting && cost <= 0) throw new FormatException("Missing payment.");
                if (phase != UpgradePhase.GiftSelecting &&
                    (ledger.Pending == null || ledger.Pending.Amount != cost || ledger.Pending.TowerId != tower.Id))
                    throw new FormatException("Payment does not belong to the pending target.");
                var transaction = ledger.Pending;
                if (phase == UpgradePhase.GiftSelecting)
                {
                    if (!transaction.Committed || !transaction.Gift || !transaction.Branch ||
                        (transaction.Source != UpgradePaymentSource.DirectPaidUpgrade && transaction.Source != UpgradePaymentSource.PaidMixedDraft))
                        throw new FormatException("Gift requires a committed paid branch parent.");
                }
                else if (transaction.Committed || transaction.Gift || transaction.Source != UpgradePaymentSource.DirectPaidUpgrade ||
                    transaction.Branch != (phase == UpgradePhase.BranchSelecting))
                    throw new FormatException("Phase, source and original paid transaction disagree.");
                var seen = new System.Collections.Generic.HashSet<int>();
                foreach (var option in data.Options)
                {
                    if (option == null) continue;
                    if (!seen.Add(option.Id)) throw new FormatException("Duplicate saved offers.");
                    if (phase == UpgradePhase.BranchSelecting)
                    {
                        if (option.Kind != UpgradeCardKind.Branch || System.Array.IndexOf(UpgradeTuning.GetBranchOfferIds(tower.Faction,tower.Tier+1,tower.Upgrade.Branch1),option.BranchId)<0)
                            throw new FormatException("Saved branch is not legal for this transaction.");
                    }
                    else if (option.IsSummon || option.Kind == UpgradeCardKind.Branch || option.Id < 0 || option.Id >= UpgradeTuning.PureCardCount + UpgradeTuning.TradeoffCardCount ||
                        option.Kind != (option.Id < UpgradeTuning.PureCardCount ? UpgradeCardKind.Pure : UpgradeCardKind.Tradeoff) ||
                        option.GainAxis != UpgradeTuning.CardGainAxis(option.Id) || option.LossAxis != UpgradeTuning.CardLossAxis(option.Id))
                        throw new FormatException("Saved normal card identity/axis is invalid.");
                    if (option.Kind != UpgradeCardKind.Branch)
                    {
                        var expected = UpgradeTuning.CardGainRatio(option.GainAxis,option.Kind == UpgradeCardKind.Tradeoff);
                        if (phase != UpgradePhase.GiftSelecting && transaction.Matching >= 3)
                            expected = 1f + (expected-1f)*(1f+ledger.MatchingBonus(transaction.Matching).ToSingle());
                        if (Mathf.Abs(expected-option.GainAmount)>0.00001f) throw new FormatException("Saved card gain disagrees with original reservation.");
                    }
                }
                // Validate first, then commit state. Gift does not lock via the paid upgrade board path.
                if (phase != UpgradePhase.GiftSelecting && board.UpgradingSlot != data.Slot && !board.TryBeginUpgrade(data.Slot))
                    throw new FormatException("Target already locked.");
                PendingRestoreBlocked = false;
                rules.RuntimeState.Preparation = ledger;
                selectedSlot = data.Slot; paidCost = cost;
                draftWave = restoredWave; draftCount = restoredCount; Phase = phase;
                CopyOptions(data.Options, options); Changed?.Invoke();
            }
            catch (Exception error) when (error is FormatException || error is OverflowException || error is ArgumentException)
            {
                RejectPending(error.Message);
            }
        }
    }
}
