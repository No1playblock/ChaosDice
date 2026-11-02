using TMPro;
using UnityEngine;

namespace ChaosDice
{
    /// <summary>Wire an existing lobby notice label beside the existing new-game action.</summary>
    public sealed class PendingUpgradeRecoveryView : MonoBehaviour
    {
        [SerializeField] private TowerUpgradeSystem upgrades;
        [SerializeField] private TMP_Text notice;
        private void OnEnable() { TowerUpgradeSystem.Changed += Refresh; Refresh(); }
        private void OnDisable() => TowerUpgradeSystem.Changed -= Refresh;
        private void Refresh()
        {
            if (upgrades == null || notice == null) { Debug.LogError("Pending recovery requires model and notice references.",this); return; }
            notice.text = upgrades.PendingRecoveryNotice;
        }
    }
}
