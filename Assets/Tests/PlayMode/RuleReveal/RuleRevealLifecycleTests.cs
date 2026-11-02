using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public class RuleRevealLifecycleTests
    {
        [UnityTest]
        public IEnumerator InitialReveal_ThenSingleCardReplay_DisableRestoresWithoutReopeningPanel()
        {
            var reduced = SaveManager.LoadReducedMotion();
            SaveManager.SaveReducedMotion(false);
            var root = new GameObject("RuleRevealLifecycle", typeof(RectTransform));
            root.SetActive(false);
            try
            {
                var cards = new RectTransform[3];
                var art = new RectTransform[3];
                var fades = new CanvasGroup[3];
                for (var i = 0; i < 3; i++)
                {
                    cards[i] = new GameObject("Card" + i, typeof(RectTransform)).GetComponent<RectTransform>();
                    cards[i].SetParent(root.transform, false);
                    cards[i].anchoredPosition = new Vector2(i * 150f, 5f);
                    art[i] = new GameObject("Art", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                    art[i].SetParent(cards[i], false);
                    fades[i] = art[i].GetComponent<CanvasGroup>();
                }
                var reveal = root.AddComponent<ChoiceArtRevealFeedback>();
                typeof(ChoiceArtRevealFeedback).GetField("art", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(reveal, art);
                typeof(ChoiceArtRevealFeedback).GetField("fades", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(reveal, fades);
                root.SetActive(true);
                Assert.That(fades[0].alpha, Is.Zero, "Initial reveal should still start for all cards.");
                Assert.That(fades[2].alpha, Is.Zero);
                yield return new WaitForSecondsRealtime(0.55f);
                Assert.That(fades[0].alpha, Is.EqualTo(1f));
                reveal.ReplayCard(cards[1]);
                Assert.That(fades[1].alpha, Is.Zero);
                Assert.That(fades[0].alpha, Is.EqualTo(1f));
                Assert.That(fades[2].alpha, Is.EqualTo(1f));
                yield return null;
                root.SetActive(false);
                for (var i = 0; i < 3; i++)
                {
                    Assert.That(fades[i].alpha, Is.EqualTo(1f));
                    Assert.That(art[i].localScale, Is.EqualTo(Vector3.one));
                    Assert.That(cards[i].anchoredPosition, Is.EqualTo(new Vector2(i * 150f, 5f)));
                }
            }
            finally
            {
                Object.Destroy(root);
                SaveManager.SaveReducedMotion(reduced);
            }
        }
    }
}
