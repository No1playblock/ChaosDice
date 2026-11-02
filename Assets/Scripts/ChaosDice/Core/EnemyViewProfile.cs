using UnityEngine;

namespace ChaosDice
{
    /// <summary>
    /// Authored visual contract for one enemy archetype. Gameplay values remain in EnemyDefinition.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyViewProfile : MonoBehaviour
    {
        [SerializeField] private EnemyArchetype archetype;
        [SerializeField] private Sprite[] walkSprites;
        [SerializeField] private float visualHeight = 0.92f;
        [SerializeField] private float shadowFootInset;
        [SerializeField] private float healthBarWidth = 72f;

        public EnemyArchetype Archetype => archetype;
        public float VisualHeight => Mathf.Max(0.01f, visualHeight);
        public float ShadowFootInset => Mathf.Clamp01(shadowFootInset);
        public float HealthBarWidth => Mathf.Max(48f, healthBarWidth);
        public int WalkFrameCount => walkSprites != null ? walkSprites.Length : 0;

        public Sprite GetWalkSprite(int frameIndex)
        {
            if (walkSprites == null || walkSprites.Length == 0) return null;
            return walkSprites[Mathf.Clamp(frameIndex, 0, walkSprites.Length - 1)];
        }
    }
}
