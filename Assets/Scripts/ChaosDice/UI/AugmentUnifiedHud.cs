using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace ChaosDice
{
    public sealed class AugmentUnifiedHud : MonoBehaviour
    {
        [SerializeField] private RuleDraftSystem rules;
        [SerializeField] private Image shield, core;
        [SerializeField] private TMP_Text cliff;
        private float corePulse;
        private Color coreRest;
        private void OnEnable(){if(core!=null)coreRest=core.color;RuleCombatVisuals.Applied+=Applied;}
        private void OnDisable(){RuleCombatVisuals.Applied-=Applied;if(core!=null)core.color=coreRest;}
        private void Applied(RuleCombatVisualSignal signal){if(signal.RuleId==72)corePulse=.35f;}
        private void LateUpdate()
        {
            if(rules==null)return;
            if(shield!=null)shield.enabled=rules.HasRule(58)&&rules.GoldShieldAvailable;
            if(core!=null){core.enabled=rules.HasRule(72);corePulse=Mathf.Max(0,corePulse-Time.deltaTime);
                core.color=new Color(coreRest.r,coreRest.g,coreRest.b,coreRest.a*(corePulse>0?.5f+corePulse/.7f:1));}
            if(cliff!=null)cliff.text=rules.HasRule(63)&&rules.CliffPassiveActive?"벼랑끝 적용":"";
        }
    }
}
