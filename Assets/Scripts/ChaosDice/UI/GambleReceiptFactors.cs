using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChaosDice
{
    // Only the measured height/scroll offset and temporary footer offsets are data-owned.
    // Authored width, top, fonts, colors and the card intro/exit remain scene-owned.
    public sealed class GambleReceiptFactors : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IBeginDragHandler, IEndDragHandler, IScrollHandler
    {
        [SerializeField] private GambleSettlementView view;
        [SerializeField] private TMP_Text factors;
        [SerializeField] private ScrollRect list;
        [SerializeField] private RectTransform inputArea;
        [SerializeField] private RectTransform rowContent;
        [SerializeField] private GambleIncomeRow rowTemplate;
        private readonly List<GambleIncomeRow> incomeRows = new List<GambleIncomeRow>();
        private float baseHeight, baseNetHeight, readingUntil;
        private readonly List<RectTransform> footer=new List<RectTransform>();
        private readonly List<Vector2> footerPositions=new List<Vector2>();
        private bool captured, pointerDown;
        private long lastId;
        public int FactorCount {get;private set;}
        public bool IsOverflowing => list!=null && list.vertical;
        public bool KeepReading => isActiveAndEnabled && (pointerDown || Time.unscaledTime<readingUntil);

        public void Show(GambleResult result)
        {
            if(result==null || view==null || factors==null || list==null || rowContent==null || rowTemplate==null)
            {Debug.LogError("[GambleReceiptFactors] Confirmed model and authored references are required.",this);return;}
            if(!IsReconciled(result))
            {Debug.LogError("[GambleReceiptFactors] Confirmed income baseline and rows must reconcile before display.",this);return;}
            if(lastId==result.SettlementId && lastId>0)return;
            RestoreLayout();
            CaptureBaseline();lastId=result.SettlementId;
            FactorCount=1; var incomeCount=0; var contentHeight=0f;
            contentHeight+=AddLine(incomeCount++,contentHeight,"도박 기본 보상",result.IncomeBaseline,true,false);
            if(result.AugmentFactors!=null)foreach(var row in result.AugmentFactors)
            {
                if(row.Kind!=AugmentSettlementKind.Explanation)
                {
                    FactorCount++;
                    contentHeight+=AddLine(incomeCount++,contentHeight,row.Label,row.Amount,true,true);
                }
            }
            for(var i=incomeCount;i<incomeRows.Count;i++)incomeRows[i].gameObject.SetActive(false);
            factors.text=string.Empty;
            factors.rectTransform.anchoredPosition=new Vector2(factors.rectTransform.anchoredPosition.x,-contentHeight);
            factors.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,0);
            var netHeight=Mathf.Max(baseNetHeight,Mathf.Ceil(view.Net.GetPreferredValues(
                view.FormatNet(result.ConfirmedNetProfit),view.Net.rectTransform.rect.width,float.PositiveInfinity).y));
            var netExtra=netHeight-baseNetHeight;
            view.Net.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,netHeight);
            var canvas=view.GetComponentInParent<Canvas>().rootCanvas;
            var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var top=RectTransformUtility.WorldToScreenPoint(camera,view.Card.TransformPoint(new Vector3(0,view.Card.rect.yMax,0))).y;
            var cardBottom=RectTransformUtility.WorldToScreenPoint(camera,view.Card.TransformPoint(new Vector3(0,view.Card.rect.yMin,0))).y;
            var scale=Mathf.Max(.001f,Mathf.Abs(top-cardBottom)/view.Card.rect.height);
            var bottom=Screen.safeArea.yMin;
            if(inputArea!=null)
            {
                var corners=new Vector3[4];inputArea.GetWorldCorners(corners);
                bottom=Mathf.Max(bottom,RectTransformUtility.WorldToScreenPoint(camera,corners[1]).y);
            }
            var available=Mathf.Max(0,(top-bottom)/scale-16-baseHeight-netExtra);
            var shown=Mathf.Min(contentHeight,available);
            var extra=shown+netExtra;
            view.Card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,baseHeight+extra);
            for(var i=0;i<footer.Count;i++)if(footer[i]!=null)
            {
                var anchor=(footer[i].anchorMin.y+footer[i].anchorMax.y)*.5f;
                var netOffset=netExtra*(1-anchor-(footer[i]==view.Net.rectTransform ? .5f : 0));
                footer[i].anchoredPosition=footerPositions[i]+new Vector2(0,-shown*anchor+netOffset);
            }
            ((RectTransform)list.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,shown);
            rowContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,contentHeight);
            list.vertical=contentHeight>shown+.5f;list.horizontal=false;list.StopMovement();list.verticalNormalizedPosition=1;
            readingUntil=Time.unscaledTime+Mathf.Clamp(2f+FactorCount*.5f,2f,8f);
        }
        internal static bool IsReconciled(GambleResult result)
        {
            if(result==null||!result.IncomeTraceReconciled)return false;
            var sum=result.IncomeBaseline;
            if(result.AugmentFactors!=null)foreach(var row in result.AugmentFactors)
                if(row.Kind!=AugmentSettlementKind.Explanation)sum+=row.Amount;
            return sum==result.ConfirmedReturnAmount
                &&result.ConfirmedReturnAmount-result.Stake==result.ConfirmedNetProfit;
        }
        private float AddLine(int index,float top,string caption,System.Numerics.BigInteger value,bool signed,bool contribution)
        {
            if(index==incomeRows.Count)
            {
                var instance=Instantiate(rowTemplate,rowContent,false);
                instance.name="IncomeRow_"+index;incomeRows.Add(instance);
            }
            var item=incomeRows[index];item.gameObject.SetActive(true);
            var rect=(RectTransform)item.transform;
            rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,-top);
            return item.BindLine(caption,value,signed,contribution,view.NeutralColor,
                view.ProfitColor,view.LossColor,view.DetailFontMax);
        }
        private void CaptureBaseline()
        {
            if(captured)return;
            baseHeight=view.Card.rect.height;
            baseNetHeight=view.Net.rectTransform.rect.height;
            foreach(Transform child in view.Art)
                if(child!=list.transform && child.name!="ConfirmedHand")
                {var rect=child as RectTransform;if(rect!=null){footer.Add(rect);footerPositions.Add(rect.anchoredPosition);}}
            captured=true;
        }
        public void RestoreLayout()
        {
            if(captured&&view!=null&&view.Card!=null)
            {
                view.Card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,baseHeight);
                view.Net.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,baseNetHeight);
                for(var i=0;i<footer.Count;i++)if(footer[i]!=null)footer[i].anchoredPosition=footerPositions[i];
            }
            captured=false;footer.Clear();footerPositions.Clear();lastId=0;pointerDown=false;readingUntil=0;
            foreach(var row in incomeRows)if(row!=null)row.gameObject.SetActive(false);
            if(list!=null){list.StopMovement();list.vertical=false;}
        }
        public void OnPointerDown(PointerEventData e){pointerDown=true;readingUntil=Time.unscaledTime+6;}
        public void OnPointerUp(PointerEventData e){pointerDown=false;readingUntil=Time.unscaledTime+6;}
        public void OnBeginDrag(PointerEventData e)=>OnPointerDown(e);
        public void OnEndDrag(PointerEventData e)=>OnPointerUp(e);
        public void OnScroll(PointerEventData e){readingUntil=Time.unscaledTime+6;}
        private void OnDisable()=>RestoreLayout();
    }
}
