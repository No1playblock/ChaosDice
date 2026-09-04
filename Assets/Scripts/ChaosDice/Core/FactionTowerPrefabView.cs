using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed class FactionTowerPrefabView : MonoBehaviour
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
