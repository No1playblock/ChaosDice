using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class CurrencyDropVfxTests
    {
        private const string BellKey = "ChaosDice.Save.SilverBell";

        private GameObject host;
        private ObjectPoolManager pool;
        private MetaProgressionManager meta;
        private Texture2D iconTexture;
        private Sprite iconSprite;
        private float now;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(BellKey);
            host = new GameObject("CurrencyDropVfxTestHost");
            pool = host.AddComponent<ObjectPoolManager>();
            meta = host.AddComponent<MetaProgressionManager>();

            var uiRootObject = new GameObject("CurrencyVfxRoot", typeof(RectTransform));
            uiRootObject.transform.SetParent(host.transform, false);
            pool.SetUiRootForTest(uiRootObject.GetComponent<RectTransform>());

            iconTexture = new Texture2D(2, 2);
            iconTexture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            iconTexture.Apply();
            iconSprite = Sprite.Create(iconTexture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
            pool.SetCurrencyDropIcons(iconSprite, iconSprite);
            pool.SetCurrencyHudAnchors(new Vector2(420f, 780f), new Vector2(510f, 780f));
            pool.SetUnscaledTimeProviderForTest(() => now);
        }

        [TearDown]
        public void TearDown()
        {
            if (iconSprite != null)
            {
                Object.DestroyImmediate(iconSprite);
            }

            if (iconTexture != null)
            {
                Object.DestroyImmediate(iconTexture);
            }

            if (host != null)
            {
                Object.DestroyImmediate(host);
            }

            PlayerPrefs.DeleteKey(BellKey);
        }

        [Test]
        public void OnEnemyKilled_WhenBellRollHits_ReturnsTrueAndGrantsOne()
        {
            meta.SetRandomProviderForTest(() => 0f);

            var dropped = meta.OnEnemyKilled(7);

            Assert.That(dropped, Is.True);
            Assert.That(meta.SilverBell, Is.EqualTo(1));
        }

        [Test]
        public void OnEnemyKilled_WhenBellRollMisses_ReturnsFalseAndGrantsNothing()
        {
            meta.SetRandomProviderForTest(() => 1f);

            var dropped = meta.OnEnemyKilled(7);

            Assert.That(dropped, Is.False);
            Assert.That(meta.SilverBell, Is.EqualTo(0));
        }

        [Test]
        public void GoldDropsInsideWindow_CoalesceIntoOneDisplayWithSummedAmount()
        {
            for (var amount = 1; amount <= 5; amount++)
            {
                pool.PlayCurrencyDrop(new Vector2(amount, 1f), amount, false);
            }

            Assert.That(pool.CountCurrencyVfxForTest(CurrencyVfxKind.GoldText), Is.EqualTo(0));
            now = ObjectPoolManager.CURRENCY_COALESCE_WINDOW;
            pool.TickCombatVfxForTest(0f);

            Assert.That(pool.CountCurrencyVfxForTest(CurrencyVfxKind.GoldIcon), Is.EqualTo(1));
            Assert.That(pool.CountCurrencyVfxForTest(CurrencyVfxKind.GoldText), Is.EqualTo(1));
            Assert.That(pool.GoldAmountTextForTest(), Is.EqualTo("+15"));
        }

        [Test]
        public void BellDropsInsideWindow_RemainIndividual()
        {
            for (var i = 0; i < 3; i++)
            {
                pool.PlayCurrencyDrop(new Vector2(i, 1f), 0, true);
            }

            Assert.That(pool.CountCurrencyVfxForTest(CurrencyVfxKind.BellIcon), Is.EqualTo(3));
        }

        [Test]
        public void ZeroGoldWithoutBell_CreatesNoCurrencyVfx()
        {
            pool.PlayCurrencyDrop(Vector2.zero, 0, false);

            Assert.That(pool.ActiveCurrencyVfxCountForTest(), Is.EqualTo(0));
        }

        [Test]
        public void CurrencyVfxBeyondLimit_ReclaimsOldestItems()
        {
            for (var i = 0; i < ObjectPoolManager.CURRENCY_DROP_MAX_ACTIVE + 5; i++)
            {
                pool.PlayCurrencyDrop(new Vector2(i, 1f), 0, true);
            }

            Assert.That(pool.ActiveCurrencyVfxCountForTest(), Is.EqualTo(ObjectPoolManager.CURRENCY_DROP_MAX_ACTIVE));
        }

        [Test]
        public void QuadraticBezierAtOne_EndsAtInjectedHudAnchorAndCloseRangeKeepsMinimumArc()
        {
            var goldAnchor = new Vector2(420f, 780f);
            var bellAnchor = new Vector2(510f, 780f);
            pool.SetCurrencyHudAnchors(goldAnchor, bellAnchor);

            var goldEnd = pool.EvaluateCurrencyPathForTest(false, new Vector2(10f, 20f), new Vector2(30f, 190f), 1f);
            var bellEnd = pool.EvaluateCurrencyPathForTest(true, new Vector2(10f, 20f), new Vector2(30f, 210f), 1f);
            var closeStart = new Vector2(100f, 100f);
            var closeEnd = new Vector2(120f, 100f);
            var closeControl = ObjectPoolManager.CurrencyControlPoint(
                closeStart,
                closeEnd,
                ObjectPoolManager.CURRENCY_ARC_HEIGHT);


            Assert.That(goldEnd, Is.EqualTo(goldAnchor));
            Assert.That(bellEnd, Is.EqualTo(bellAnchor));
            Assert.That(closeControl.x, Is.EqualTo(closeStart.x));
            Assert.That(closeControl.y - closeStart.y, Is.GreaterThanOrEqualTo(ObjectPoolManager.CURRENCY_MIN_FLIGHT));
        }
    }
}
