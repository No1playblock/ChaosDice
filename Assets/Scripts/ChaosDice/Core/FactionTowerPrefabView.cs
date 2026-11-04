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
        public bool HasCosmeticLoops;
        public float FireFlashRotation;
        public Color VfxColor = Color.white;

        [SerializeField] private Vector2 preparationPosition;
        private static readonly int CosmeticSpeed = Animator.StringToHash("CosmeticSpeed");
        private bool cosmeticMotionKnown, cosmeticReduced;

        private void Update()
        {
            if (HasCosmeticLoops) ApplyCosmeticMotion(SaveManager.LoadReducedMotion());
        }

        internal void ApplyCosmeticMotion(bool reduced)
        {
            if (!HasCosmeticLoops || CatAnimator == null) return;
            if (cosmeticMotionKnown && cosmeticReduced == reduced) return;
            cosmeticMotionKnown = true; cosmeticReduced = reduced;
            CatAnimator.SetFloat(CosmeticSpeed, reduced ? 0f : 1f);
            if (!reduced || !CatAnimator.enabled) return;
            var state = CatAnimator.GetCurrentAnimatorStateInfo(0);
            if (!state.IsName("Idle") && !state.IsName("Ready")) return;
            CatAnimator.Play(state.shortNameHash, 0, 0f);
            CatAnimator.Update(0f);
        }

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
            cosmeticMotionKnown = false;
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
