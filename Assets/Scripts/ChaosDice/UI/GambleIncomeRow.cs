using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed class GambleIncomeRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text amount;
        [SerializeField] private RectTransform divider;
        [SerializeField] private float minimumHeight;
        [SerializeField] private float rowSpacing;
        [SerializeField] private float dividerOffset;
        public float Bind(AugmentSettlementFactor factor, Color profit, Color loss)
        {
            label.text = factor.Label;
            amount.text = ChaosDiceUGUIHelpers.FormatSigned(factor.Amount);
            amount.color = factor.Amount.Sign < 0 ? loss : profit;
            var height = Mathf.Max(minimumHeight,
                label.GetPreferredValues(label.text, label.rectTransform.rect.width, float.PositiveInfinity).y,
                amount.GetPreferredValues(amount.text, amount.rectTransform.rect.width, float.PositiveInfinity).y);
            label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            amount.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            label.rectTransform.anchoredPosition = new Vector2(label.rectTransform.anchoredPosition.x, -height * .5f);
            amount.rectTransform.anchoredPosition = new Vector2(amount.rectTransform.anchoredPosition.x, -height * .5f);
            divider.anchoredPosition = new Vector2(divider.anchoredPosition.x, -height + dividerOffset);
            var pitch = Mathf.Ceil(height + rowSpacing);
            ((RectTransform)transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, pitch);
            return pitch;
        }
    }
}
