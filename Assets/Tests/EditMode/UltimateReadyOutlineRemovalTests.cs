using NUnit.Framework;
using ChaosDice.UI;

using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class UltimateReadyOutlineRemovalTests
    {
        [Test]
        public void RetrofitAndReadyRefresh_DoNotAddOutlineToUltimateRingBackground()
        {
            var runPanel = new GameObject("RunPanel", typeof(RectTransform));
            try
            {
                var buttons = CreateRect("Buttons", runPanel.transform);
                var ultimate = CreateRect("ULTIMATE", buttons.transform);
                var background = CreateImage("UltimateRingBackground", ultimate.transform);
                var fill = CreateImage("UltimateRingFill", ultimate.transform);
                var widget = new UltimateRingWidget(
                    () => runPanel,
                    fill,
                    background,
                    null,
                    null);

                widget.RetrofitUltimateRingVisuals();

                Assert.That(background.GetComponent<Outline>(), Is.Null);
                Assert.That(background.color, Is.EqualTo(ChaosDiceUiPalette.BgWallSlot));
                Assert.That(fill.color, Is.EqualTo(ChaosDiceUiPalette.UltGaugeFill));

                widget.RefreshUltimateRingVisuals(true);

                Assert.That(background.GetComponent<Outline>(), Is.Null);
                Assert.That(fill.color, Is.EqualTo(ChaosDiceUiPalette.UltReady));

                widget.RefreshUltimateRingVisuals(false);

                Assert.That(background.GetComponent<Outline>(), Is.Null);
                Assert.That(fill.color, Is.EqualTo(ChaosDiceUiPalette.UltGaugeFill));
                Assert.That(ultimate.transform.localScale, Is.EqualTo(Vector3.one));
            }
            finally
            {
                Object.DestroyImmediate(runPanel);
            }
        }

        private static GameObject CreateRect(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject;
        }

        private static Image CreateImage(string name, Transform parent)
        {
            var gameObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<Image>();
        }
    }
}
