using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    // Scene-owned references and authored values. No layout or skin application at runtime.
    public sealed class GambleSettlementView : MonoBehaviour
    {
        public const int CoinPoolLimit = 60;
        [SerializeField] private GambleReceiptFactors receiptFactors;
        public GambleReceiptFactors ReceiptFactors => receiptFactors;
        [UnityEngine.Serialization.FormerlySerializedAs("Card")]
        [SerializeField] private RectTransform card;
        public RectTransform Card => card;
        [UnityEngine.Serialization.FormerlySerializedAs("Art")]
        [SerializeField] private RectTransform art;
        public RectTransform Art => art;
        [UnityEngine.Serialization.FormerlySerializedAs("Group")]
        [SerializeField] private CanvasGroup group;
        public CanvasGroup Group => group;
        [UnityEngine.Serialization.FormerlySerializedAs("Amount")]
        [SerializeField] private TMP_Text amount;
        public TMP_Text Amount => amount;
        [UnityEngine.Serialization.FormerlySerializedAs("Net")]
        [SerializeField] private TMP_Text net;
        public TMP_Text Net => net;
        [Header("Receipt money columns (authored UI units)")]
        [SerializeField] private float moneySignColumn;
        [SerializeField] private float moneyDigitsColumn;
        [SerializeField, Min(1)] private float numberFontMin = 10;
        [SerializeField, Min(1)] private float numberFontMax = 40;
        [Header("Receipt clarity (authored text roles)")]
        [SerializeField, Min(1)] private float detailFontMax = 30;
        [SerializeField, Min(1)] private float receivedFontMax = 36;
        [SerializeField, Min(1)] private float netFontMax = 44;
        public float DetailFontMax => detailFontMax;
        public Color NeutralColor => amount.color;
        // The receipt records the result in words; the old pile is no longer an item label.
        public bool ShowReceiptCoins => false;

        public string FormatReceived(System.Numerics.BigInteger value)
            => FormatTotal("받은 골드",value,false,amount,receivedFontMax,30,NeutralColor);
        public string FormatNet(System.Numerics.BigInteger value)
            => FormatTotal("이번 손익",value,true,net,netFontMax,34,
                value.IsZero ? NeutralColor : value.Sign < 0 ? lossColor : profitColor);
        private string FormatTotal(string title, System.Numerics.BigInteger value, bool signed,
            TMP_Text target, float maximum, float titleSize, Color valueColor)
        {
            ResolveMoneyColumns(out var sign,out var digits);
            var text=GambleIncomeRow.FormatMoney(target,"",value,signed,sign,digits,numberFontMin,maximum);
            var stacked=target==net&&GambleIncomeRow.NeedsFullWidth(target,value,target.rectTransform.rect.width-digits,
                Mathf.Min(titleSize,maximum,target.fontSizeMax));
            if(stacked)
                text="\n"+GambleIncomeRow.FormatFullWidthMoney(target,value,signed,
                    digits-sign,target.rectTransform.rect.width,
                    Mathf.Min(maximum,target.fontSizeMax));
            return "<color=#"+ColorUtility.ToHtmlStringRGB(NeutralColor)+"><size="
                +titleSize.ToString(System.Globalization.CultureInfo.InvariantCulture)+">"+title+"</size></color>"
                +"<color=#"+ColorUtility.ToHtmlStringRGB(valueColor)+">"+text+"</color>";
        }
        private void ResolveMoneyColumns(out float sign, out float digits)
        {
            sign = moneyDigitsColumn > 0 ? moneySignColumn
                : amount.GetPreferredValues("정산액    0").x - amount.GetPreferredValues("0").x;
            digits = moneyDigitsColumn > 0 ? moneyDigitsColumn : sign + GambleIncomeRow.MeasureSignGutter(amount);
        }
        public string FormatMoney(string title, System.Numerics.BigInteger value, bool signed)
        {
            // Legacy scenes retain their authored label/number split. This is read-only text
            // measurement, not a layout retrofit or an Inspector value write.
            ResolveMoneyColumns(out var sign,out var digits);
            var target = title == "순손익" ? net : amount;
            return GambleIncomeRow.FormatMoney(target, title, value, signed, sign, digits, numberFontMin, numberFontMax);
        }
        [UnityEngine.Serialization.FormerlySerializedAs("Close")]
        [SerializeField] private UnityEngine.UI.Button close;
        public UnityEngine.UI.Button Close => close;
        [UnityEngine.Serialization.FormerlySerializedAs("SourceCoin")]
        [SerializeField] private UnityEngine.UI.Image sourceCoin;
        public UnityEngine.UI.Image SourceCoin => sourceCoin;
        [UnityEngine.Serialization.FormerlySerializedAs("Pile")]
        [SerializeField] private RectTransform pile;
        public RectTransform Pile => pile;
        [UnityEngine.Serialization.FormerlySerializedAs("PileCoins")]
        [SerializeField] private UnityEngine.UI.Image[] pileCoins = new UnityEngine.UI.Image[CoinPoolLimit];
        public UnityEngine.UI.Image[] PileCoins => pileCoins;
        [UnityEngine.Serialization.FormerlySerializedAs("FlyingCoins")]
        [SerializeField] private UnityEngine.UI.Image[] flyingCoins = new UnityEngine.UI.Image[CoinPoolLimit];
        public UnityEngine.UI.Image[] FlyingCoins => flyingCoins;
        [UnityEngine.Serialization.FormerlySerializedAs("HudIcon")]
        [SerializeField] private RectTransform hudIcon;
        public RectTransform HudIcon => hudIcon;
        [UnityEngine.Serialization.FormerlySerializedAs("HudGold")]
        [SerializeField] private TMP_Text hudGold;
        public TMP_Text HudGold => hudGold;
        [Header("Gold feedback")]
        [SerializeField] private Color profitColor = new Color32(36, 107, 58, 255);
        public Color ProfitColor => profitColor;
        [SerializeField] private Color lossColor = new Color32(168, 50, 38, 255);
        public Color LossColor => lossColor;
        [SerializeField, Range(1f, 1.15f)] private float hudProfitBounceScale = 1.07f;
        public float HudProfitBounceScale => hudProfitBounceScale;
        [SerializeField, Range(.08f, .3f)] private float hudFeedbackDuration = .15f;
        public float HudFeedbackDuration => hudFeedbackDuration;
        [Header("Settlement coin count")]
        [SerializeField, Min(1)] private int goldPerVisualCoin = 10;
        public int GoldPerVisualCoin => Mathf.Max(1, goldPerVisualCoin);
        [SerializeField, Range(1, CoinPoolLimit)] private int maxVisualCoins = CoinPoolLimit;
        public int MaxVisualCoins => Mathf.Clamp(maxVisualCoins, 1, CoinPoolLimit);
        [Header("Profit receipt pop and landing")]
        [SerializeField, Range(.32f, .5f)] private float profitPopStart = .36f;
        public float ProfitPopStart => Mathf.Clamp(profitPopStart, .32f, .5f);
        [SerializeField, Range(30, 160)] private float profitPopHeight = 100;
        public float ProfitPopHeight => Mathf.Clamp(profitPopHeight, 30, 160);
        [SerializeField, Range(.4f, .65f)] private float profitFallDuration = .50f;
        public float ProfitFallDuration => Mathf.Clamp(profitFallDuration, .4f, .65f);
        [SerializeField, Range(0, 30)] private float profitBounceHeight = 16;
        public float ProfitBounceHeight => Mathf.Clamp(profitBounceHeight, 0, 30);
        [SerializeField, Range(.04f, .18f)] private float profitLandingPause = .08f;
        public float ProfitLandingPause => Mathf.Clamp(profitLandingPause, .04f, .18f);
        [Header("Local loss spill (reference UI units)")]
        [SerializeField, Range(100, 160)] private float lossSpillDrop = 130;
        public float LossSpillDrop => Mathf.Clamp(lossSpillDrop, 100, 160);
        [SerializeField, Range(15, 45)] private float lossSpillSpread = 36;
        public float LossSpillSpread => Mathf.Clamp(lossSpillSpread, 15, 45);
        [SerializeField, Range(.35f, .55f)] private float lossSpillDuration = .46f;
        public float LossSpillDuration => Mathf.Clamp(lossSpillDuration, .35f, .55f);
        [SerializeField, Range(.1f, 2f)] private float lossLandingHold = .8f;
        public float LossLandingHold => Mathf.Clamp(lossLandingHold, .1f, 2f);
        [SerializeField, Range(.05f, .5f)] private float lossFadeDuration = .25f;
        public float LossFadeDuration => Mathf.Clamp(lossFadeDuration, .05f, .5f);
        public event Action Interrupted;

        public bool IsComplete
        {
            get
            {
                if (Card == null || Art == null || Group == null || Amount == null || Net == null
                    || FlyingCoins == null || FlyingCoins.Length == 0 || FlyingCoins.Length > CoinPoolLimit) return false;
                for (var i = 0; i < FlyingCoins.Length; i++) if (FlyingCoins[i] == null) return false;
                return true;
            }
        }

        public bool HasProfitCoinReferences(int count)
        {
            if (SourceCoin == null || SourceCoin.sprite == null || Pile == null || PileCoins == null || PileCoins.Length < count) return false;
            for (var i=0;i<count;i++) if(PileCoins[i]==null || PileCoins[i].sprite==null) return false;
            return true;
        }

        private void Awake()
        {
            if (!Application.isPlaying) return;
            if (Card != null) Card.gameObject.SetActive(false);
            if (FlyingCoins != null)
                foreach (var coin in FlyingCoins) if (coin != null) coin.enabled = false;
        }

        private void OnDisable()
        {
            if (Application.isPlaying) Interrupted?.Invoke();
        }
    }
}
