using TMPro;
using UnityEngine;

namespace ChaosDice.UI
{
    // Rendered glyph origin is data-owned. Authored RectTransform, margin and font stay untouched.
    // Align font ink metrics rather than its variable first-digit side bearing.
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(TMP_Text))]
    public sealed class HudValueInkAlignment : MonoBehaviour
    {
        private TMP_Text label;
        public float LastGlyphOffset { get; private set; }
        private void OnEnable()
        {
            label = GetComponent<TMP_Text>();
            label.OnPreRenderText += Align;
            label.havePropertiesChanged = true;
        }
        private void OnDisable()
        {
            if (label == null) return;
            label.OnPreRenderText -= Align;
            label.havePropertiesChanged = true;
        }
        private void Align(TMP_TextInfo info)
        {
            var first = -1;
            for (var i = 0; i < info.characterCount; i++) if (info.characterInfo[i].isVisible) { first = i; break; }
            if (first < 0) return;
            var ch = info.characterInfo[first];
            var ink = ch.origin + ch.textElement.glyph.metrics.horizontalBearingX * ch.scale;
            LastGlyphOffset = label.rectTransform.rect.xMin + label.margin.x - ink;
            for (var i = 0; i < info.characterCount; i++)
            {
                ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                var vertices = info.meshInfo[ch.materialReferenceIndex].vertices;
                for (var j = 0; j < 4; j++) vertices[ch.vertexIndex + j].x += LastGlyphOffset;
            }
        }
    }
}
