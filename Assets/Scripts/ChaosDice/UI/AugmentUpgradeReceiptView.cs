using TMPro;
using UnityEngine;

namespace ChaosDice
{
    public sealed class AugmentUpgradeReceiptView : MonoBehaviour
    {
        [SerializeField] private RuleDraftSystem rules;
        [SerializeField] private TowerUpgradeSystem upgrades;
        [SerializeField] private TMP_Text receipt;
        [SerializeField] private UnityEngine.UI.Image paper;
        private object lastCompleted;
        private float until;
        private void Update(){if(Time.unscaledTime>=until){if(receipt!=null)receipt.text="";if(paper!=null)paper.enabled=false;}}
        private void OnEnable() { TowerUpgradeSystem.Changed += Refresh; RuleDraftSystem.Changed += Refresh; Refresh(); }
        private void OnDisable() { TowerUpgradeSystem.Changed -= Refresh; RuleDraftSystem.Changed -= Refresh; }
        private void Refresh()
        {
            if (rules == null || receipt == null) { Debug.LogError("Upgrade receipt model and label must be assigned.", this); return; }
            var transaction = rules.Preparation.LastCompleted;
            if (transaction == null) { receipt.text = string.Empty;lastCompleted=null;if(paper!=null)paper.enabled=false; return; }
            if(ReferenceEquals(lastCompleted,transaction))return;
            lastCompleted=transaction;until=Time.unscaledTime+6;if(paper!=null)paper.enabled=true;
            receipt.text = "마지막 강화 · 기본 " + transaction.BaseCost + " · 실제 지불 " + transaction.Paid
                + (transaction.Growth ? " · 동반성장 -" + AugmentRateText.Percent(rules.Preparation.Tuning.GrowthDiscount) : "") + (transaction.Coupon ? " · 폭탄세일 -" + AugmentRateText.Percent(rules.Preparation.Tuning.CouponDiscount) : "")
                + " · 실제 환급 " + rules.Preparation.LastCreditedRefund
                + " · 순투자 증가 " + (transaction.Amount - rules.Preparation.LastCreditedRefund)
                +(upgrades!=null&&upgrades.LastLossSuppressed ? "\n되감기 · 손실 억제" : "")
                +(upgrades!=null&&upgrades.LastAppliedGain>upgrades.LastBaseGain&&upgrades.LastBaseGain>0
                    ? "\n잭팟주사위 · 이득 "+((upgrades.LastBaseGain-1)*100).ToString("0.#")+"% → "+((upgrades.LastAppliedGain-1)*100).ToString("0.#")+"%" : "");
        }
    }
}
