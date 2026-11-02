using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class ChoiceArtRevealReplayTests
    {
        private GameObject root;
        private ChoiceArtRevealFeedback reveal;
        private RectTransform[] cards;
        private RectTransform[] art;
        private CanvasGroup[] fades;
        private bool reducedMotion;

        [SetUp]
        public void SetUp()
        {
            reducedMotion = SaveManager.LoadReducedMotion();
            SaveManager.SaveReducedMotion(false);
            root = new GameObject("ReplayTests", typeof(RectTransform));
            root.SetActive(false);
            cards = new RectTransform[3];
            art = new RectTransform[3];
            fades = new CanvasGroup[3];
            for (var i = 0; i < 3; i++)
            {
                cards[i] = new GameObject("Card" + i, typeof(RectTransform)).GetComponent<RectTransform>();
                cards[i].SetParent(root.transform, false);
                cards[i].anchoredPosition = new Vector2(i * 200f, 21f);
                cards[i].localScale = new Vector3(1.1f, 0.9f, 1f);
                art[i] = new GameObject("Art", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                art[i].SetParent(cards[i], false);
                art[i].localScale = Vector3.one * 0.8f;
                fades[i] = art[i].GetComponent<CanvasGroup>();
                fades[i].alpha = 0.7f;
            }
            reveal = root.AddComponent<ChoiceArtRevealFeedback>();
            Set("art", art);
            Set("fades", fades);
            root.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            SaveManager.SaveReducedMotion(reducedMotion);
        }

        [Test]
        public void Replay_AnimatesOnlyReplacedCard_AndRestoresAuthoredValues()
        {
            reveal.ReplayCard(cards[1]);
            Assert.That(reveal.IsRevealingFor(cards[1]), Is.True);
            Assert.That(reveal.IsRevealingFor(cards[0]), Is.False);
            Assert.That(fades[1].alpha, Is.Zero);
            Assert.That(fades[0].alpha, Is.EqualTo(0.7f));
            Assert.That(cards[0].anchoredPosition, Is.EqualTo(new Vector2(0f, 21f)));
            Advance(0.1f);
            Assert.That(cards[1].anchoredPosition.y, Is.LessThan(21f));
            Advance(1f);
            Assert.That(reveal.IsRevealing, Is.False);
            AssertRestored(1);
        }

        [Test]
        public void Replay_DifferentCardsHaveIndependentTimelines()
        {
            reveal.ReplayCard(cards[0]);
            Advance(0.15f);
            var priorAlpha = fades[0].alpha;
            reveal.ReplayCard(cards[1]);
            Assert.That(fades[0].alpha, Is.EqualTo(priorAlpha));
            Advance(0.25f);
            Assert.That(reveal.IsRevealingFor(cards[0]), Is.False);
            Assert.That(reveal.IsRevealingFor(cards[1]), Is.True);
            Assert.That(fades[2].alpha, Is.EqualTo(0.7f));
        }

        [Test]
        public void Replay_SameCardRestartDoesNotAccumulateScaleOrOffset()
        {
            reveal.ReplayCard(cards[2]);
            Advance(0.1f);
            reveal.ReplayCard(cards[2]);
            Advance(1f);
            AssertRestored(2);
        }

        [Test]
        public void DisableMidReveal_RestoresAllTransientState()
        {
            reveal.ReplayCard(cards[0]);
            reveal.ReplayCard(cards[2]);
            Advance(0.1f);
            root.SetActive(false);
            typeof(ChoiceArtRevealFeedback).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(reveal, null);
            Assert.That(reveal.IsRevealing, Is.False);
            for (var i = 0; i < 3; i++) AssertRestored(i);
        }

        [Test]
        public void ReducedMotion_ReusesFadeWithoutScaleOrMovement()
        {
            SaveManager.SaveReducedMotion(true);
            reveal.ReplayCard(cards[1]);
            Assert.That(fades[1].alpha, Is.Zero);
            Assert.That(cards[1].anchoredPosition, Is.EqualTo(new Vector2(200f, 21f)));
            Assert.That(art[1].localScale, Is.EqualTo(Vector3.one * 0.8f));
            Advance(1f);
            AssertRestored(1);
        }

        private void AssertRestored(int index)
        {
            Assert.That(cards[index].anchoredPosition, Is.EqualTo(new Vector2(index * 200f, 21f)));
            Assert.That(cards[index].localScale, Is.EqualTo(new Vector3(1.1f, 0.9f, 1f)));
            Assert.That(art[index].localScale, Is.EqualTo(Vector3.one * 0.8f));
            Assert.That(fades[index].alpha, Is.EqualTo(0.7f));
        }

        private void Advance(float delta) => typeof(ChoiceArtRevealFeedback)
            .GetMethod("Advance", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(reveal, new object[] { delta });

        private void Set(string name, object value) => typeof(ChoiceArtRevealFeedback)
            .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(reveal, value);
    }
}
