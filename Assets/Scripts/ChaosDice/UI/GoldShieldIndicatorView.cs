using UnityEngine;

namespace ChaosDice
{
    public sealed class GoldShieldIndicatorView : MonoBehaviour
    {
        [SerializeField] private RuleDraftSystem rules;
        [SerializeField] private UnityEngine.UI.Image icon;
        private Vector3 authoredScale;
        private float collapseAge = -1;
        private void OnEnable()
        {
            if(icon!=null) authoredScale=icon.transform.localScale;
            RuleCombatVisuals.Applied+=OnApplied;
        }
        private void OnDisable()
        {
            RuleCombatVisuals.Applied-=OnApplied;
            collapseAge=-1;
            if(icon!=null){icon.enabled=false;icon.transform.localScale=authoredScale;}
        }
        private void OnApplied(RuleCombatVisualSignal signal)
        {
            if(signal.RuleId==58)collapseAge=0;
        }
        private void Update()
        {
            if(icon==null||rules==null)return;
            if(collapseAge>=0)
            {
                collapseAge+=Time.deltaTime;
                var u=Mathf.Clamp01(collapseAge/.18f);
                icon.enabled=u<1;
                icon.transform.localScale=authoredScale*(1-u*u);
                if(u>=1){collapseAge=-1;icon.transform.localScale=authoredScale;}
                return;
            }
            icon.enabled=rules.GoldShieldAvailable;
        }
    }
}
