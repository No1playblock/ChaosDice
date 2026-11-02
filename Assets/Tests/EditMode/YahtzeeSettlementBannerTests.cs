using ChaosDice.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class YahtzeeSettlementBannerTests
    {
        private GameObject root;
        private YahtzeeSettlementBanner banner;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("BannerTest", typeof(RectTransform));
            banner = YahtzeeSettlementBanner.CreateIfMissing(root.transform, null);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [TestCase(YahtzeeRank.Yahtzee, 10, 20, true)]
        [TestCase(YahtzeeRank.Yahtzee, 275, 1485, true)]
        [TestCase(YahtzeeRank.Yahtzee, 50, 10, false)]
        [TestCase(YahtzeeRank.Yahtzee, 50, 50, false)]
        [TestCase(YahtzeeRank.Straight, 50, 193, false)]
        public void Celebration_RequiresYahtzeeAndPositiveNet(YahtzeeRank rank, int stake, int payout, bool expected)
            => Assert.That(YahtzeeSettlementBanner.ShouldCelebrate(rank, stake, payout), Is.EqualTo(expected));

        [Test]
        public void ProfitIsLargestAndDetailsAreUnsigned()
        {
            banner.Show(275, 1485);
            var title = banner.transform.Find("Title").GetComponent<TextMeshProUGUI>();
            var amount = banner.transform.Find("NetProfit").GetComponent<TextMeshProUGUI>();
            var detail = banner.transform.Find("Detail").GetComponent<TextMeshProUGUI>();
            Assert.That(title.text, Is.EqualTo("야추!"));
            Assert.That(amount.text, Is.EqualTo("+1,210"));
            Assert.That(detail.text, Is.EqualTo("정산 1,485"));
            Assert.That(amount.fontSizeMax, Is.GreaterThan(title.fontSizeMax));
            Assert.That(amount.color, Is.EqualTo(ChaosDiceUiPalette.CreamLight));
        }

        [Test]
        public void BannerNeverBlocksInputAndCreationIsIdempotent()
        {
            Assert.That(banner.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
            foreach (var graphic in banner.GetComponentsInChildren<Graphic>(true))
                Assert.That(graphic.raycastTarget, Is.False);
            Assert.That(YahtzeeSettlementBanner.CreateIfMissing(root.transform, null), Is.SameAs(banner));
            Assert.That(root.transform.childCount, Is.EqualTo(1));
        }

        [Test]
        public void HideAndReentryRestorePopAndOpacity()
        {
            banner.Show(10, 20);
            banner.Present(5, 0.1f, 0.5f, false);
            Assert.That(banner.transform.Find("Title").localScale.x, Is.GreaterThan(1f));
            banner.Hide();
            Assert.That(banner.gameObject.activeSelf, Is.False);
            Assert.That(banner.transform.Find("Title").localScale, Is.EqualTo(Vector3.one));
            banner.Show(10, 30);
            Assert.That(banner.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
            banner.Show(50, 10);
            Assert.That(banner.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void ReducedMotionHasNoPopAndPopSettlesOnce()
        {
            banner.Show(10, 20);
            banner.Present(10, 0.1f, 1f, true);
            Assert.That(banner.transform.Find("Title").localScale, Is.EqualTo(Vector3.one));
            Assert.That(YahtzeeSettlementBanner.PopScale(0.2f, false), Is.EqualTo(1f));
            Assert.That(YahtzeeSettlementBanner.PopScale(2f, false), Is.EqualTo(1f));
        }
    }
}
