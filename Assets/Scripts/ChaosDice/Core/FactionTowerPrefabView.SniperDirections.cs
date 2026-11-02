using UnityEngine;

namespace ChaosDice
{
    public enum SniperAimPose { Forward, UpperLeft, UpperRight }

    public sealed partial class FactionTowerPrefabView
    {
        [Header("Sniper aim geometry")]
        [Range(0f, 89f)] public float SniperDiagonalThresholdDegrees = 22.5f;
        public float SniperUpperLeftBarrelAngle = 42f;
        public float SniperUpperRightBarrelAngle = -33f;
        public Vector2 SniperUpperLeftMuzzleUv = new Vector2(35f / 700f, 936f / 1200f);
        public Vector2 SniperUpperRightMuzzleUv = new Vector2(552f / 700f, 936f / 1200f);

        private SniperAimPose sniperPose;
        public SniperAimPose CurrentSniperPose => sniperPose;

        private SniperAimPose SelectSniperPose(Vector2 target)
        {
            if (target.y <= 0f) return SniperAimPose.Forward;
            var fromUp = Mathf.Atan2(-target.x, target.y) * Mathf.Rad2Deg;
            if (fromUp >= SniperDiagonalThresholdDegrees)
                return SniperAimPose.UpperLeft;
            if (fromUp <= -SniperDiagonalThresholdDegrees)
                return SniperAimPose.UpperRight;
            return SniperAimPose.Forward;
        }

        private void GetSniperLocalGeometry(SniperAimPose pose, out Vector2 muzzle, out float barrelAngle)
        {
            barrelAngle = pose == SniperAimPose.UpperLeft ? SniperUpperLeftBarrelAngle
                : pose == SniperAimPose.UpperRight ? SniperUpperRightBarrelAngle : 0f;
            if (pose == SniperAimPose.Forward)
            {
                muzzle = CatImage.transform.InverseTransformPoint(MuzzleAnchor.position);
                return;
            }

            // Directional shot geometry is retained for projectile placement; the animator always uses SniperAttack.
            var rect = CatImage.rectTransform;
            var size = rect.rect.size;
            if (CatImage.preserveAspect)
            {
                var scale = Mathf.Min(size.x / 700f, size.y / 1200f);
                size = new Vector2(700f, 1200f) * scale;
            }
            var uv = pose == SniperAimPose.UpperLeft ? SniperUpperLeftMuzzleUv : SniperUpperRightMuzzleUv;
            muzzle = Vector2.Scale(uv - rect.pivot, size);
        }

        public bool TryGetSniperShotGeometry(out Vector3 origin, out Vector3 direction)
        {
            origin = direction = default;
            if (Faction != TowerFaction.Sniper || CatImage == null || MuzzleAnchor == null) return false;
            GetSniperLocalGeometry(sniperPose, out var muzzle, out var angle);
            origin = CatImage.transform.TransformPoint(muzzle);
            direction = CatImage.transform.TransformVector(Quaternion.Euler(0f, 0f, angle) * Vector3.up);
            return true;
        }

        private void ResetSniperDirectionalPose()
        {
            sniperPose = SniperAimPose.Forward;
        }
    }
}