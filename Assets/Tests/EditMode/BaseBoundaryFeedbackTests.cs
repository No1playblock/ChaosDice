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

        private static GameObject MakeBoundary()
        {
            var root = new GameObject("Boundary", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            for (var i = 0; i < 22; i++)
            {
                var image = new GameObject("AnyDash" + i, typeof(RectTransform), typeof(UnityEngine.UI.Image))
                    .GetComponent<UnityEngine.UI.Image>();
                image.transform.SetParent(root.transform, false);
                image.color = new Color(0.25f + i * 0.01f, 0.8f, 0.35f, 0.7f);
            }
            var label = new GameObject("AnyLabel", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(root.transform, false);
            label.color = new Color(1f, 0.96f, 0.68f, 0.95f);
            return root;
        }

        private static UnityEngine.UI.Graphic[] Targets(GameObject root)
        {
            return System.Array.FindAll(root.GetComponentsInChildren<UnityEngine.UI.Graphic>(true),
                g => g.gameObject != root);
        }

        private static CombatScreenVfx CreateVfx(System.Func<GameObject> accessor)
        {
            return new CombatScreenVfx(() => null, () => null, () => null, () => null,
                () => null, _ => null, _ => { }, baseBoundaryPanelAccessor: accessor);
        }

        private static void AssertColors(UnityEngine.UI.Graphic[] targets, Color[] colors)
        {
            for (var i = 0; i < targets.Length; i++)
                Assert.That(Vector4.Distance(targets[i].color, colors[i]), Is.LessThan(0.0001f), targets[i].name);
        }

        [Test]
        public void LeakCue_RestoresAllCachedColorsAndLeavesParentAlone()
        {
            var root = MakeBoundary();
            try
            {
                var targets = Targets(root);
                var colors = System.Array.ConvertAll(targets, g => g.color);
                var vfx = CreateVfx(() => root);
                var signal = new GameCueSignal(CueKind.LeakDamage, Vector2.zero, 0.01f, 1);
                vfx.ForwardScreenVfxCue(in signal);
                Assert.That(targets.Length, Is.EqualTo(23));
                AssertColors(targets, System.Array.ConvertAll(targets, _ => (Color)ChaosDiceUiPalette.Red));
                Assert.That(root.GetComponent<UnityEngine.UI.Image>().color, Is.EqualTo(Color.white));
                vfx.AdvanceBaseBoundaryFlash(CombatScreenVfx.BOUNDARY_FLASH_DURATION);
                AssertColors(targets, colors);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void FiveConsecutiveLeaks_DoNotAccumulateTint()
        {
            var root = MakeBoundary();
            try
            {
                var targets = Targets(root);
                var colors = System.Array.ConvertAll(targets, g => g.color);
                var vfx = CreateVfx(() => root);
                for (var i = 0; i < 5; i++)
                {
                    vfx.StartBaseBoundaryFlash(1);
                    vfx.AdvanceBaseBoundaryFlash(0.07f);
                }
                vfx.AdvanceBaseBoundaryFlash(CombatScreenVfx.BOUNDARY_FLASH_DURATION);
                AssertColors(targets, colors);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Retrigger_RestartsFromRedWithFullDuration()
        {
            var root = MakeBoundary();
            try
            {
                var targets = Targets(root);
                var colors = System.Array.ConvertAll(targets, g => g.color);
                var vfx = CreateVfx(() => root);
                vfx.StartBaseBoundaryFlash(1);
                vfx.AdvanceBaseBoundaryFlash(0.18f);
                vfx.StartBaseBoundaryFlash(1);
                AssertColors(targets, System.Array.ConvertAll(targets, _ => (Color)ChaosDiceUiPalette.Red));
                vfx.AdvanceBaseBoundaryFlash(0.11f);
                AssertColors(targets, System.Array.ConvertAll(colors, c => Color.Lerp(ChaosDiceUiPalette.Red, c, 0.5f)));
                vfx.AdvanceBaseBoundaryFlash(0.11f);
                AssertColors(targets, colors);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void Duration_UsesReadableFloorAndScaledTime(int speed)
        {
            var root = MakeBoundary();
            try
            {
                var duration = ObjectPoolManager.ReadableDuration(
                    CombatScreenVfx.BOUNDARY_FLASH_DURATION, ObjectPoolManager.MIN_READABLE_FLASH, speed);
                Assert.That(CombatScreenVfx.GetBoundaryFlashDuration(speed), Is.EqualTo(duration));
                Assert.That(duration / speed, Is.GreaterThanOrEqualTo(ObjectPoolManager.MIN_READABLE_FLASH));
                var targets = Targets(root);
                var colors = System.Array.ConvertAll(targets, g => g.color);
                var vfx = CreateVfx(() => root);
                vfx.StartBaseBoundaryFlash(speed);
                vfx.AdvanceBaseBoundaryFlash(duration * 0.5f);
                AssertColors(targets, System.Array.ConvertAll(colors, c => Color.Lerp(ChaosDiceUiPalette.Red, c, 0.5f)));
                vfx.AdvanceBaseBoundaryFlash(duration * 0.5f);
                AssertColors(targets, colors);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ReducedMotion_StillFlashesOnLeak()
        {
            var before = SaveManager.LoadReducedMotion();
            var root = MakeBoundary();
            try
            {
                SaveManager.SaveReducedMotion(true);
                var vfx = CreateVfx(() => root);
                var signal = new GameCueSignal(CueKind.LeakDamage, Vector2.zero, 0.01f, 1);
                vfx.ForwardScreenVfxCue(in signal);
                var targets = Targets(root);
                AssertColors(targets, System.Array.ConvertAll(targets, _ => (Color)ChaosDiceUiPalette.Red));
                vfx.StopBaseBoundaryFlash();
            }
            finally { SaveManager.SaveReducedMotion(before); Object.DestroyImmediate(root); }
        }

        [Test]
        public void Replacement_RestoresOldTargetAndCachesNewColors()
        {
            var first = MakeBoundary();
            var second = MakeBoundary();
            GameObject current = first;
            try
            {
                var a = Targets(first);
                var aColors = System.Array.ConvertAll(a, g => g.color);
                var b = Targets(second);
                foreach (var graphic in b) graphic.color = Color.cyan;
                var vfx = CreateVfx(() => current);
                vfx.StartBaseBoundaryFlash(1);
                current = second;
                vfx.StartBaseBoundaryFlash(1);
                AssertColors(a, aColors);
                vfx.AdvanceBaseBoundaryFlash(1f);
                AssertColors(b, System.Array.ConvertAll(b, _ => Color.cyan));
            }
            finally { Object.DestroyImmediate(first); Object.DestroyImmediate(second); }
        }

        [Test]
        public void MissingOrEmptyBoundary_IsSafeAndCanAppearLater()
        {
            GameObject current = null;
            var vfx = CreateVfx(() => current);
            Assert.DoesNotThrow(() => vfx.StartBaseBoundaryFlash(1));
            current = new GameObject("Empty");
            Assert.DoesNotThrow(() => vfx.StartBaseBoundaryFlash(1));
            Object.DestroyImmediate(current);
            current = MakeBoundary();
            try
            {
                vfx.StartBaseBoundaryFlash(1);
                Object.DestroyImmediate(current);
                Assert.DoesNotThrow(() => vfx.AdvanceBaseBoundaryFlash(0.1f));
                Assert.DoesNotThrow(() => vfx.StopBaseBoundaryFlash());
            }
            finally { if (current != null) Object.DestroyImmediate(current); }
        }

        [Test]
        public void Cancel_RestoresColorsImmediately()
        {
            var root = MakeBoundary();
            try
            {
                var targets = Targets(root);
                var colors = System.Array.ConvertAll(targets, g => g.color);
                var vfx = CreateVfx(() => root);
                vfx.StartBaseBoundaryFlash(1);
                vfx.AdvanceBaseBoundaryFlash(0.08f);
                vfx.StopBaseBoundaryFlash();
                AssertColors(targets, colors);
                vfx.AdvanceBaseBoundaryFlash(1f);
                AssertColors(targets, colors);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
