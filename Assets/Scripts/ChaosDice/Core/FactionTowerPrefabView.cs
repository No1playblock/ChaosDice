using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class FactionTowerPrefabView : MonoBehaviour
    {
        public TowerFaction Faction;
        public Image BaseImage;
        public Image CatImage;
        public RectTransform MuzzleAnchor;
        public Animator CatAnimator;
        public TowerAttackNotifyRelay AttackNotifyRelay;
        public TextMeshProUGUI TierLabel;
        public Sprite IdleSprite;
        public RuntimeAnimatorController AnimatorController;
        public float FireFlashRotation;
        public Color VfxColor = Color.white;

        [SerializeField] private Vector2 preparationPosition;

        /// <summary>Restores the authored front-facing preparation layout after combat.</summary>
        public void RestorePreparationPose()
        {
            ResetSniperAim();
            if (CatImage != null)
            {
                CatImage.rectTransform.anchoredPosition = preparationPosition;
            }
        }

        // Runtime aiming selects shot geometry without rotating CatImage.
        public bool AimSniperAt(Vector3 targetPosition)
        {
            if (Faction != TowerFaction.Sniper) return false;
            if (CatImage == null || MuzzleAnchor == null || CatImage.transform.parent == null)
            {
                Debug.LogError("Sniper aiming requires CatImage and MuzzleAnchor.", this);
                return false;
            }

            var cat = CatImage.transform;
            var target = (Vector2)(cat.parent.InverseTransformPoint(targetPosition) - cat.localPosition);
            sniperPose = SelectSniperPose(target);
            return true;
        }

        public void ResetSniperAim()
        {
            ResetSniperDirectionalPose();
        }

        private void OnDisable()
        {
            ResetSniperAim();
        }

        public PooledView BindRuntime()
        {
            var pooled = GetComponent<PooledView>() ?? gameObject.AddComponent<PooledView>();
            pooled.Kind = PooledViewKind.Tower;
            pooled.RectTransform = GetComponent<RectTransform>();
            pooled.UiImage = GetComponent<Image>();
            pooled.UiBaseImage = BaseImage;
            pooled.UiVisualImage = CatImage;
            pooled.UiVisualRectTransform = CatImage != null ? CatImage.rectTransform : null;
            pooled.MuzzleAnchor = MuzzleAnchor;
            pooled.VisualRoot = CatImage != null ? CatImage.transform : transform;
            pooled.Animator = CatAnimator;
            pooled.AttackNotifyRelay = AttackNotifyRelay;
            pooled.UiLabel = TierLabel;
            pooled.TowerFaction = Faction;
            pooled.TowerIdleSprite = IdleSprite;
            pooled.TowerAnimatorController = AnimatorController;
            pooled.FireFlashRotation = FireFlashRotation;
            pooled.VfxColor = VfxColor;
            return pooled;
        }
    }
}
