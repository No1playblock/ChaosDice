using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice
{
    // Display reservation only. Never holds, credits, or debits actual money.
    internal sealed class SettlementGoldDisplay
    {
        private object owner;
        private BigInteger before, expected, target, displayed;
        private bool reserved, resolving, animating;
        internal bool Active => reserved || animating;

        internal void Reserve(object source, BigInteger balance, BigInteger stake)
        {
            Clear();
            if (source == null || stake <= 0 || balance < stake) return;
            owner = source; before = displayed = balance; expected = balance - stake; reserved = true;
        }

        internal void BeginResolve(object source, BigInteger ledger)
        {
            Observe(source, ledger);
            resolving = reserved;
        }

        internal bool Confirm(object source, GambleResult result, BigInteger ledger)
        {
            if (!reserved || !resolving || owner != source || result == null
                || result.ConfirmedGoldBalance != ledger || before + result.ConfirmedNetProfit != ledger)
            { Clear(); return false; }
            target = ledger; expected = ledger; reserved = resolving = false; animating = true;
            return true;
        }

        internal void EndResolve() { resolving = false; if (reserved) Clear(); }

        internal void Observe(object source, BigInteger ledger)
        {
            if (Active && (owner != source || !resolving && ledger != expected)) Clear();
        }

        internal BigInteger Read(object source, BigInteger ledger) =>
            Active && owner == source && (resolving || ledger == expected) ? displayed : ledger;

        internal void Advance(int completed, int total)
        {
            if (!animating || total <= 0) return;
            completed = System.Math.Max(0, System.Math.Min(total, completed));
            displayed = BigInteger.Max(0, before + (target - before) * completed / total);
            if (completed == total) Clear();
        }

        internal void Clear() { owner = null; reserved = resolving = animating = false; }
    }
}
