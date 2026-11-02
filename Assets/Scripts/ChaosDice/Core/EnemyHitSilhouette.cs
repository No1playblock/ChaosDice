using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    // The resource material is immutable and shared. Only the target's material reference changes.
    // No texture/material allocation occurs on hits, and sprite animation remains owned by the pool.
    [DisallowMultipleComponent]
    public sealed class EnemyHitSilhouette : MonoBehaviour
    {
        private static Material sharedMaterial;
        private Image target;
        private Material originalMaterial;
        private bool applied;
        public bool IsApplied => applied;

        public void SetFlashing(bool flashing)
        {
            if (!flashing) { Restore(); return; }
            if (applied) return;
            if (target == null) target = GetComponent<Image>();
            if (target == null) return;
            if (sharedMaterial == null) sharedMaterial = Resources.Load<Material>("Combat/EnemyHitSilhouette");
            if (sharedMaterial == null)
            {
                Debug.LogError("[EnemyHitSilhouette] Missing Combat/EnemyHitSilhouette material.", this);
                return;
            }
            originalMaterial = target.material;
            target.material = sharedMaterial;
            applied = true;
        }

        public void Restore()
        {
            if (!applied) return;
            if (target != null && target.material == sharedMaterial) target.material = originalMaterial;
            originalMaterial = null;
            applied = false;
        }

        private void OnDisable() => Restore();
        private void OnDestroy() => Restore();
    }
}
