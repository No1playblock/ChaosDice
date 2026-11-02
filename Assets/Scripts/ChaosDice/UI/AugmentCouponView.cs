using TMPro;
using UnityEngine;

namespace ChaosDice
{
    public sealed class AugmentCouponView : MonoBehaviour
    {
        [SerializeField] private RuleDraftSystem rules;
        [SerializeField] private TMP_Text status;
        // Assign the approved #55 PNG in the Inspector. Sprite and RectTransform are scene-owned.
        [SerializeField] private UnityEngine.UI.Image couponIcon;
        private void OnEnable()
        {
            RuleDraftSystem.Changed += Refresh;
            TowerUpgradeSystem.Changed += Refresh;
            EconomySystem.Changed += Refresh;
            Refresh();
        }
        private void OnDisable()
        {
            RuleDraftSystem.Changed -= Refresh;
            TowerUpgradeSystem.Changed -= Refresh;
            EconomySystem.Changed -= Refresh;
        }
        private void Refresh()
        {
            if (rules == null || status == null || couponIcon == null)
            { Debug.LogError("Coupon view requires model, status and approved icon references.", this); return; }
            var owned = rules.HasRule(55);
            var reserved = rules.Preparation.CouponInPayment;
            couponIcon.enabled = owned && (rules.Preparation.Coupon || reserved);
            status.text = !owned ? string.Empty : reserved ? "쿠폰 결제 예약 · 완료 시 소비" : rules.Preparation.Coupon ? "다음 유료 강화 " + AugmentRateText.Percent(rules.Preparation.Tuning.CouponDiscount) + " 할인 · 1장" : "쿠폰 0장";
        }
    }
}
