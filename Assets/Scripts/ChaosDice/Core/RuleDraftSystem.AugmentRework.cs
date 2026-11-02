using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice
{
    public sealed partial class RuleDraftSystem
    {
        private int currentBaseHp, currentBaseMaxHp;
        private bool cliffPassiveActive;
        public bool CliffPassiveActive => cliffPassiveActive;
        public void UpdateBaseHp(int hp, int maximum)
        {
            if (maximum <= 0) { UnityEngine.Debug.LogError("Rule modifiers require a valid base HP model."); return; }
            if (currentBaseHp == hp && currentBaseMaxHp == maximum) return;
            currentBaseHp = hp; currentBaseMaxHp = maximum;
            RecalculateModifiers();
        }
        public AugmentPreparationLedger Preparation => RuntimeState.Preparation;
        public void BeginPreparation(BigInteger wave, BigInteger gold, BigInteger investment)
        {
            if (Preparation.BeginPreparation(wave, gold, investment, HasRule(55)))
            {
                RecalculateModifiers();
                Changed?.Invoke();
            }
        }
        public void UpdateBoardInvestment(BigInteger investment)
        {
            Preparation.UpdateInvestment(investment);
            RecalculateModifiers();
        }
        public void SynchronizeBoardEconomy(BigInteger gold, BigInteger investment)
        {
            RuntimeState.UpdateGold(gold);
            Preparation.UpdateGold(gold);
            Preparation.UpdateInvestment(investment);
            RecalculateModifiers();
        }
        public UpgradeQuote QuoteUpgrade(BoardSystem board, TowerInstance target, BigInteger baseCost)
        {
            var maximum = target != null ? target.Tier : 0;
            if (board != null) foreach (var tower in board.Towers) maximum = System.Math.Max(maximum, tower.Tier);
            return Preparation.Quote(baseCost, target != null && target.Tier < maximum, HasRule(26), HasRule(55));
        }
        public BigInteger MinimumPaidUpgradeQuote(BoardSystem board, BigInteger emptyBoardRollCost)
        {
            if (board == null || board.Count == 0) return BigInteger.Max(1, emptyBoardRollCost);
            BigInteger minimum = 0;
            foreach (var tower in board.Towers)
            {
                var quote = QuoteUpgrade(board, tower, UpgradeTuning.UpgradeCost(tower.Tier + 1)).Payable;
                if (minimum == 0 || quote < minimum) minimum = quote;
            }
            return BigInteger.Max(1, minimum);
        }
    }
}
