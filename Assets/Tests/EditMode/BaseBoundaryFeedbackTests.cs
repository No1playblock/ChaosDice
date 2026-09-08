using ChaosDice.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class BaseBoundaryFeedbackTests
    {
        [Test]
        public void Outline_UsesTwoPixelInkCopiesAndPreservesFaceAndMaterial()
        {
            var root = new GameObject("BoundaryTest", typeof(RectTransform), typeof(Canvas));
            try
            {
                var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI))
                    .GetComponent<TextMeshProUGUI>();
                label.transform.SetParent(root.transform, false);
                label.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
                label.fontSize = 20f;
                label.text = "A";
                var cream = new Color(1f, 0.96f, 0.68f, 0.95f);
                label.color = cream;
                label.ForceMeshUpdate(true);
                var shared = label.fontSharedMaterial;
                var original = (Vector3[])label.textInfo.meshInfo[0].vertices.Clone();
                var count = label.textInfo.meshInfo[0].vertexCount;
                CombatScreenVfx.ApplyBaseBoundaryLabelOutline(root);
                label.ForceMeshUpdate(true);
                var info = label.textInfo.meshInfo[0];
                Assert.That(CombatScreenVfx.BOUNDARY_LABEL_OUTLINE, Is.EqualTo(2f));
                Assert.That(info.vertexCount, Is.EqualTo(count * 5));
                for (var copy = 0; copy < 4; copy++)
                {
                    var offset = new Vector3(copy % 2 == 0 ? -2f : 2f, copy < 2 ? -2f : 2f, 0f);
                    for (var i = 0; i < count; i++)
                    {
                        Assert.That(info.vertices[count * copy + i], Is.EqualTo(original[i] + offset));
                        Color32 ink = ChaosDiceUiPalette.Ink;
                        ink.a = ((Color32)cream).a;
                        Assert.That(info.colors32[count * copy + i], Is.EqualTo(ink));
                        Assert.That(info.vertices[count * 4 + i], Is.EqualTo(original[i]));
                        Assert.That(info.colors32[count * 4 + i], Is.EqualTo((Color32)cream));
                    }
                }
                Assert.That(label.color, Is.EqualTo(cream));
                Assert.That(label.fontSharedMaterial, Is.SameAs(shared));
                CombatScreenVfx.ApplyBaseBoundaryLabelOutline(root);
                label.ForceMeshUpdate(true);
                Assert.That(label.textInfo.meshInfo[0].vertexCount, Is.EqualTo(count * 5));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Outline_NullAndEmptyAreSafe()
        {
            Assert.DoesNotThrow(() => CombatScreenVfx.ApplyBaseBoundaryLabelOutline(null));
            var root = new GameObject("EmptyBoundary");
            try { Assert.DoesNotThrow(() => CombatScreenVfx.ApplyBaseBoundaryLabelOutline(root)); }
            finally { Object.DestroyImmediate(root); }
        }

    }
}
