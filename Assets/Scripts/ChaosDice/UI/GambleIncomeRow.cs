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
        [SerializeField] private float signGutterWidth;
        [SerializeField, Min(1)] private float numberFontMin = 10;
        [SerializeField, Min(1)] private float numberFontMax = 40;
        private bool amountLayoutCaptured;
        private float amountColumn, amountWidth;
        public float Bind(AugmentSettlementFactor factor, Color profit, Color loss)
            => BindLine(factor.Label, factor.Amount, true, true, label.color, profit, loss, label.fontSizeMax);

        public float BindLine(string caption, System.Numerics.BigInteger value, bool signed, bool contribution,
            Color neutral, Color profit, Color loss, float maximum)
        {
            // Fit this data value using the template's authored bounds, including older scenes
            // whose template predates the optional auto-size authoring command. Do not re-author it.
            var max = Mathf.Min(label.fontSizeMax, maximum);
            var min = Mathf.Min(Mathf.Max(22f, label.fontSizeMin), max);
            var natural = label.GetPreferredValues("<size=" + max.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ">" + caption + "</size>", float.PositiveInfinity, float.PositiveInfinity).x;
            var fitted = Mathf.Clamp(max * (label.rectTransform.rect.width - .1f) / Mathf.Max(.001f, natural), min, max);
            fitted = Mathf.Floor(fitted * 1000f) / 1000f;
            label.text = "<nobr><size=" + fitted.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)
                + ">" + caption + "</size></nobr>";
            if(!amountLayoutCaptured)
            {
                amountColumn=amount.rectTransform.anchoredPosition.x;
                amountWidth=amount.rectTransform.rect.width;amountLayoutCaptured=true;
            }
            var gutter=signGutterWidth > 0 ? signGutterWidth : MeasureSignGutter(amount);
            var numberSize=Mathf.Min(numberFontMax,maximum,amount.fontSizeMax);
            var stacked=NeedsFullWidth(amount,value,amountWidth-gutter,numberSize);
            var width=stacked?((RectTransform)transform).rect.width-label.rectTransform.anchoredPosition.x:amountWidth;
            amount.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
            amount.text=stacked?FormatFullWidthMoney(amount,value,signed,gutter,width,numberSize)
                :FormatMoney(amount,"",value,signed,0,gutter,numberFontMin,numberSize);
            amount.color = !contribution || value.IsZero ? neutral : value.Sign < 0 ? loss : profit;
            var labelHeight=Mathf.Max(minimumHeight,label.GetPreferredValues(label.text,label.rectTransform.rect.width,float.PositiveInfinity).y);
            var amountHeight=Mathf.Ceil(amount.GetPreferredValues(amount.text,width,float.PositiveInfinity).y);
            var height=stacked?labelHeight+4+amountHeight:Mathf.Max(labelHeight,amountHeight);
            label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,stacked?labelHeight:height);
            amount.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,stacked?amountHeight:height);
            label.rectTransform.anchoredPosition=new Vector2(label.rectTransform.anchoredPosition.x,-(stacked?labelHeight:height)*.5f);
            amount.rectTransform.anchoredPosition=new Vector2(stacked?label.rectTransform.anchoredPosition.x:amountColumn,
                stacked?-labelHeight-4-amountHeight*.5f:-height*.5f);
            divider.anchoredPosition = new Vector2(divider.anchoredPosition.x, -height + dividerOffset);
            var pitch = Mathf.Ceil(height + rowSpacing);
            ((RectTransform)transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, pitch);
            return pitch;
        }

        internal static bool NeedsFullWidth(TMP_Text text,System.Numerics.BigInteger value,float width,float size)
        {
            var digits=System.Numerics.BigInteger.Abs(value).ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
            return text.GetPreferredValues("<size="+size.ToString(System.Globalization.CultureInfo.InvariantCulture)+">"+digits+"</size>",
                float.PositiveInfinity,float.PositiveInfinity).x>width-.25f;
        }

        // Preserve the exact N0 sequence, breaking only after a thousands separator.
        // Explicit lines use the full receipt width at the authored role size, never horizontal compression.
        internal static string FormatFullWidthMoney(TMP_Text text,System.Numerics.BigInteger value,bool signed,
            float gutter,float width,float size)
        {
            var culture=System.Globalization.CultureInfo.InvariantCulture;
            var sign=value.Sign<0?"-":signed&&value.Sign>0?"+":"";
            var parts=System.Numerics.BigInteger.Abs(value).ToString("N0",culture).Split(',');
            var result=new System.Text.StringBuilder("<nobr><size="+size.ToString(culture)+"><pos=0>"+sign);
            var line="";var pos="<pos="+gutter.ToString("0.###",culture)+">";
            result.Append(pos);
            for(var i=0;i<parts.Length;i++)
            {
                var part=parts[i]+(i<parts.Length-1?",":"");
                if(line.Length>0&&text.GetPreferredValues("<size="+size.ToString(culture)+">"+line+part+"</size>",
                    float.PositiveInfinity,float.PositiveInfinity).x>width-gutter-.25f)
                {result.Append('\n').Append(pos);line="";}
                result.Append(part);line+=part;
            }
            return result.Append("</size></nobr>").ToString();
        }

        // Positions come from the authored columns; only the displayed value is runtime data.
        internal static string FormatMoney(TMP_Text text, string title, System.Numerics.BigInteger value,
            bool signed, float signColumn, float digitColumn, float minimum, float maximum)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            var sign = value.Sign < 0 ? "-" : signed && value.Sign > 0 ? "+" : "";
            var digits = System.Numerics.BigInteger.Abs(value).ToString("N0");
            var max = Mathf.Min(maximum, text.fontSizeMax);
            var min = Mathf.Min(minimum, max);
            var width = Mathf.Max(.001f, text.rectTransform.rect.width - digitColumn - .25f);
            var natural = text.GetPreferredValues("<size=" + max.ToString(culture) + ">" + digits
                + "</size>", float.PositiveInfinity, float.PositiveInfinity).x;
            var size = Mathf.Floor(Mathf.Clamp(max * width / Mathf.Max(.001f, natural), min, max) * 1000f) / 1000f;
            // BigInteger producer rows have no finite digit limit. Preserve every digit by
            // compressing only their horizontal glyph scale once the font reaches its floor.
            var scale = Mathf.Min(1, width / Mathf.Max(.001f, natural * size / max));
            // TMP's legacy wrapping check uses the current glyph's unscaled advance.
            // Reserve one em when compressed, keeping those templates on one line too.
            if (scale < 1) scale = Mathf.Max(.001f, width - size) / Mathf.Max(.001f, natural * size / max);
            return title + "<nobr><pos=" + signColumn.ToString("0.###", culture) + "><size="
                + size.ToString("0.###", culture) + ">" + sign
                + "<pos=" + digitColumn.ToString("0.###", culture) + "><scale="
                + scale.ToString("0.########", culture) + ">" + digits + "</scale></size></nobr>";
        }

        internal static float MeasureSignGutter(TMP_Text text)
            => Mathf.Ceil(Mathf.Max(text.GetPreferredValues("+").x, text.GetPreferredValues("-").x)) + 4;
    }
}
