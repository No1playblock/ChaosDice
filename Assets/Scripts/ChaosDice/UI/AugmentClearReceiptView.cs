using TMPro;
using UnityEngine;
namespace ChaosDice
{
    public sealed class AugmentClearReceiptView:MonoBehaviour
    {
        [SerializeField] private TMP_Text receipt;
        [SerializeField] private UnityEngine.UI.Image paper;
        private float until;
        private void OnEnable(){AugmentClearOutcome.Confirmed+=Show;if(paper!=null)paper.enabled=false;}
        private void OnDisable(){AugmentClearOutcome.Confirmed-=Show;if(receipt!=null)receipt.text="";if(paper!=null)paper.enabled=false;}
        private void Show(AugmentClearOutcome result)
        {
            if(receipt==null){Debug.LogError("Clear receipt label is required.",this);return;}
            receipt.text="클리어 · 기본 "+result.BaseReward+" → 실제 "+result.ClearPaid
                +(result.HasFlawless?"\n무결의증표 적용 · 누출 피해 "+result.LeakDamage:"")
                +(result.HasAsset?"\n투자배당 +"+result.ExtraPaid:result.ExtraPaid>0?"\n증강 추가 +"+result.ExtraPaid:"")
                +(result.HasCompound?" · 복리 이자 +"+result.InterestPaid:result.InterestPaid>0?" · 이자 +"+result.InterestPaid:"")
                +"\n총입금 +"+result.Total;until=Time.unscaledTime+5;
            if(paper!=null)paper.enabled=true;
        }
        private void Update(){if(receipt!=null&&Time.unscaledTime>=until){receipt.text="";if(paper!=null)paper.enabled=false;}}
    }
}
