using UnityEngine;

namespace ChaosDice
{
    public sealed partial class ObjectPoolManager
    {
        internal const float SNIPER_TARGET_UI_OFFSET_Y = 18f;

        internal static Vector2 SniperTargetWorldPoint(Vector2 enemyPosition)
        {
            return enemyPosition + new Vector2(0f, SNIPER_TARGET_UI_OFFSET_Y / PixelsPerWorldUnit);
        }

        internal Vector2 GetSniperShotOriginWorld(Vector2 fromWorld, Vector2 aimPosition, GameObject towerView)
        {
            if (activeUiRoot == null || towerView == null) return fromWorld;
            AimSniper(towerView, WorldToUiPosition(aimPosition) + new Vector2(0f, SNIPER_TARGET_UI_OFFSET_Y));
            var pooled = towerView.GetComponent<PooledView>();
            return UiToWorldPosition(GetSniperMuzzleUi(fromWorld, pooled));
        }

        private bool AimSniper(GameObject view, Vector2 targetUi)
        {
            if (view == null || activeUiRoot == null) return false;
            var prefab = view.GetComponent<FactionTowerPrefabView>();
            return prefab != null && prefab.AimSniperAt(activeUiRoot.TransformPoint(targetUi));
        }

        private void PrepareSniperProjectile(ref PendingProjectileVfx pending)
        {
            // Aim once per shot, including staggered extra shots. No target tracking during recoil.
            AimSniper(pending.SniperView, pending.SniperAimUi);
            var pooled = pending.SniperView != null ? pending.SniperView.GetComponent<PooledView>() : null;
            var startUi = pending.SniperFixedOrigin
                ? WorldToUiPosition(pending.Start)
                : GetSniperMuzzleUi(pending.SniperFromWorld, pooled);
            var endUi = pending.SniperContinuesToEdge
                ? ExtendProjectileToUiEdge(activeUiRoot.rect, startUi, pending.SniperTargetUi)
                : pending.SniperTargetUi;
            var impactDistance = Vector2.Distance(startUi, pending.SniperTargetUi);
            pending.Start = UiToWorldPosition(startUi);
            pending.End = UiToWorldPosition(endUi);
            pending.Duration = BULLET_FLIGHT_TIME;
            if (pending.SniperContinuesToEdge && impactDistance > 0.001f)
                pending.Duration *= Mathf.Max(1f, Vector2.Distance(startUi, endUi) / impactDistance);
            EmitFireFlash(pending.SniperFromWorld, pending.SniperView);
        }

        private Vector2 GetSniperMuzzleUi(Vector2 fromWorld, PooledView pooled)
        {
            var prefab = pooled != null ? pooled.GetComponent<FactionTowerPrefabView>() : null;
            if (activeUiRoot != null && prefab != null && prefab.TryGetSniperShotGeometry(out var origin, out _))
                return activeUiRoot.InverseTransformPoint(origin);
            return pooled != null && pooled.MuzzleAnchor != null && activeUiRoot != null
                ? (Vector2)activeUiRoot.InverseTransformPoint(pooled.MuzzleAnchor.position)
                : GetFireFlashUiPosition(fromWorld, pooled);
        }

        private float GetSniperFlashRotation(PooledView pooled)
        {
            var prefab = pooled.GetComponent<FactionTowerPrefabView>();
            if (prefab != null && prefab.TryGetSniperShotGeometry(out _, out var direction))
                return GetProjectileRotationDegrees(activeUiRoot.InverseTransformVector(direction));
            return pooled.FireFlashRotation;
        }
    }
}
