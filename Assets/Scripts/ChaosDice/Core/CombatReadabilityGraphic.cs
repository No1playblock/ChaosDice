using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    /// <summary>Displays the painted replacement PNGs using the existing pooled effect lifecycle.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CombatReadabilityGraphic : Image
    {
        public enum Glyph { Dust, Splash, Field, Slow, Frozen, Stun, Dot, Push, DotTick }
        private const string ResourceRoot = "VFX/LegacyReplacement/";
        private static readonly string[] SpriteNames =
        {
            "vfx_spawn_dust_v2", "vfx_impact_splash_v2", "vfx_field_v2", "status_slow_v2",
            "status_frozen_v2", "status_stun_v2", "status_dot_v2", "status_push_v2", "vfx_dot_tick_pulse_v3"
        };
        private static readonly Sprite[] Sprites = new Sprite[SpriteNames.Length];
        private static readonly bool[] MissingReported = new bool[SpriteNames.Length];

        // The 512px field canvas has a 410px painted width; compensate only the canvas padding.
        public const float FieldCanvasToArtWidth = 512f / 410f;

        /// <summary>Assigns original PNG colors and aspect ratio; no procedural geometry fallback.</summary>
        public void SetGlyph(Glyph value)
        {
            var index = (int)value;
            if (index < 0 || index >= SpriteNames.Length) return;
            if (Sprites[index] == null)
            {
                Sprites[index] = Resources.Load<Sprite>(ResourceRoot + SpriteNames[index]);
                if (Sprites[index] == null && !MissingReported[index])
                {
                    Debug.LogError("[CombatReadability] Missing painted sprite: " + SpriteNames[index], this);
                    MissingReported[index] = true;
                }
            }
            sprite = Sprites[index];
            type = Type.Simple;
            preserveAspect = true;
            raycastTarget = false;
        }
    }
}
