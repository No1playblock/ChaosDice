using System.Text;
using TMPro;
using UnityEngine;

namespace ChaosDice
{
    /// <summary>Inspector-wired UGUI child only. Never creates/repositions objects or drives coin presentation.</summary>
    public sealed class AugmentSettlementFactorView : MonoBehaviour
    {
        [SerializeField] private TMP_Text factors;
        // Optional existing highlight children on final dice slots; runtime visibility is data-owned.
        [SerializeField] private GameObject[] finalOnesHighlights;
        private GambleResult last;
        private void OnEnable()
        {
            AugmentSettlementFactors.Confirmed += Show;
            AugmentSettlementFactors.Cleared += Clear;
            if (AugmentSettlementFactors.LastConfirmed != null) Show(AugmentSettlementFactors.LastConfirmed);
            else Clear();
        }
        private void OnDisable()
        {
            AugmentSettlementFactors.Confirmed -= Show;
            AugmentSettlementFactors.Cleared -= Clear;
        }
        private void Clear()
        {
            last = null;
            if (factors != null) factors.text = string.Empty;
            if (finalOnesHighlights != null) foreach (var highlight in finalOnesHighlights)
                if (highlight != null) highlight.SetActive(false);
        }
        private void Show(GambleResult result)
        {
            if (result == null) { Debug.LogError("Confirmed settlement data is missing.", this); return; }
            if (ReferenceEquals(last, result)) return;
            if (factors == null) { Debug.LogError("Augment settlement factor label must be assigned.", this); return; }
            last = result;
            var hasOnes = false;
            if (result.AugmentFactors != null) foreach (var factor in result.AugmentFactors) if (factor.RuleId == 31) hasOnes = true;
            if (finalOnesHighlights != null) for (var i = 0; i < finalOnesHighlights.Length; i++)
                if (finalOnesHighlights[i] != null) finalOnesHighlights[i].SetActive(hasOnes && result.DiceInSlotOrder != null &&
                    i < result.DiceInSlotOrder.Length && result.DiceInSlotOrder[i] == 1);
            var text = new StringBuilder();
            if (result.AugmentFactors != null) foreach (var factor in result.AugmentFactors) text.AppendLine(factor.Text);
            // Calculation contributions can exceed capacity; label actual aggregate credit separately.
            if (text.Length > 0) text.Append("실제 총입금 ").Append(result.ConfirmedReturnAmount);
            factors.text = text.ToString();
        }
    }
}
