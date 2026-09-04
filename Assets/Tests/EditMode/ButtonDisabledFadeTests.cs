using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class ButtonDisabledFadeTests
    {
        private static readonly MethodInfo ApplyDisabledFade = typeof(ChaosDiceRuntimeUI).GetMethod(
            "ApplyDisabledFade",
            BindingFlags.Static | BindingFlags.NonPublic);

        [Test]
        public void DisabledButton_AddsCanvasGroupAndSetsHalfAlpha()
        {
            WithButton((button, childImage) =>
            {
                Apply(button, false);

                var group = button.GetComponent<CanvasGroup>();
                Assert.That(group, Is.Not.Null);
                Assert.That(group.alpha, Is.EqualTo(0.5f).Within(1e-4f));
                Assert.That(childImage, Is.Not.Null);
            });
        }

        [Test]
        public void ReenabledButton_RestoresFullAlpha()
        {
            WithButton((button, _) =>
            {
                Apply(button, false);
                Apply(button, true);

                Assert.That(button.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f).Within(1e-4f));
            });
        }

        [Test]
        public void RepeatedDisable_DoesNotAccumulateFade()
        {
            WithButton((button, _) =>
            {
                Apply(button, false);
                Apply(button, false);
                Apply(button, false);

                Assert.That(button.GetComponent<CanvasGroup>().alpha, Is.EqualTo(0.5f).Within(1e-4f));
            });
        }

        [Test]
        public void RepeatedToggle_AddsExactlyOneCanvasGroupAndLeavesInputFlagsAlone()
        {
            WithButton((button, _) =>
            {
                for (var cycle = 0; cycle < 5; cycle++)
                {
                    Apply(button, false);
                    Apply(button, true);
                }

                var groups = button.GetComponents<CanvasGroup>();
                Assert.That(groups, Has.Length.EqualTo(1));
                Assert.That(groups[0].alpha, Is.EqualTo(1f).Within(1e-4f));
                Assert.That(groups[0].interactable, Is.True);
                Assert.That(groups[0].blocksRaycasts, Is.True);
            });
        }

        private static void Apply(Button button, bool interactable)
        {
            Assert.That(ApplyDisabledFade, Is.Not.Null);
            ApplyDisabledFade.Invoke(null, new object[] { button, interactable });
        }

        private static void WithButton(System.Action<Button, Image> assertion)
        {
            var root = new GameObject("ButtonDisabledFadeTest", typeof(RectTransform), typeof(Image), typeof(Button));
            var child = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            child.transform.SetParent(root.transform, false);

            try
            {
                assertion(root.GetComponent<Button>(), child.GetComponent<Image>());
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
