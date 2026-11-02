using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class CurrencyCoinScatterDirectiveTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private GameObject owner;
        private ObjectPoolManager manager;
        private Texture2D texture;
        private Sprite sprite;
        private float fakeTime;
        private bool originalReducedMotion;

        [SetUp]
        public void SetUp()
        {
            originalReducedMotion = SaveManager.LoadReducedMotion();
            SaveManager.SaveReducedMotion(false);
            owner = new GameObject("CurrencyCoinScatterTest");
            manager = owner.AddComponent<ObjectPoolManager>();
            var root = new GameObject("CurrencyVfxRoot", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(owner.transform, false);
            Invoke("SetUiRootForTest", root);
            manager.SetCurrencyVfxRoot(root);
            manager.SetCurrencyHudAnchors(new Vector2(320f, 180f), new Vector2(-320f, 180f));

            texture = new Texture2D(2, 2);
            texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            texture.Apply();
            sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
            manager.SetCurrencyDropIcons(sprite, sprite);

            fakeTime = 0f;
            Invoke("SetUnscaledTimeProviderForTest", (Func<float>)(() => fakeTime));
        }

        [TearDown]
        public void TearDown()
        {
            SaveManager.SaveReducedMotion(originalReducedMotion);
            if (owner != null) UnityEngine.Object.DestroyImmediate(owner);
            if (sprite != null) UnityEngine.Object.DestroyImmediate(sprite);
            if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
        }

        [TestCase(1, 3)]
        [TestCase(20, 3)]
        [TestCase(21, 4)]
        [TestCase(40, 4)]
        [TestCase(60, 5)]
        [TestCase(80, 6)]
        [TestCase(500, 6)]
        public void GoldCoinCount_UsesRequiredAmountTiers(int amount, int expected)
        {
            var method = typeof(ObjectPoolManager).GetMethod("GoldCoinCount", PrivateStatic);
            Assert.That(method, Is.Not.Null);
            Assert.That((int)method.Invoke(null, new object[] { new System.Numerics.BigInteger(amount) }), Is.EqualTo(expected));
        }

        [Test]
        public void Reward80_CreatesSixCoinsAndOneAmountText()
        {
            PlayAndFlush(80);
            Assert.That(CountKind("GoldIcon"), Is.EqualTo(6));
            Assert.That(CountKind("GoldText"), Is.EqualTo(1));
            Assert.That(GoldText(), Is.EqualTo("+80"));
        }

        [Test]
        public void CoalescedSettlements_UseCombinedAmountAndSingleBurst()
        {
            manager.PlayCurrencyDrop(Vector2.zero, 30, false);
            fakeTime = 0.08f;
            manager.PlayCurrencyDrop(new Vector2(1f, 2f), 50, false);
            Flush();

            Assert.That(CountKind("GoldIcon"), Is.EqualTo(6));
            Assert.That(CountKind("GoldText"), Is.EqualTo(1));
            Assert.That(GoldText(), Is.EqualTo("+80"));
        }

        [Test]
        public void FiveSettlements_NeverExceedTwentyFourActiveCurrencyItems()
        {
            for (var i = 0; i < 5; i++)
            {
                manager.PlayCurrencyDrop(new Vector2(i, i), 80, false);
                fakeTime += 0.17f;
                Invoke("TickCombatVfxForTest", 0f);
                Assert.That(ActiveCurrencyCount(), Is.LessThanOrEqualTo(24));
            }
        }

        [Test]
        public void ReducedMotion_UsesOnlyOneStaticAmountText()
        {
            SaveManager.SaveReducedMotion(true);
            PlayAndFlush(80);

            Assert.That(CountKind("GoldIcon"), Is.Zero);
            Assert.That(CountKind("GoldText"), Is.EqualTo(1));
            Assert.That(GoldText(), Is.EqualTo("+80"));
            var textItem = FindItem("GoldText");
            Assert.That(GetField<bool>(textItem, "Move"), Is.False);
            Assert.That(GetField<float>(textItem, "Duration"), Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void TwoLegCoinPath_IsContinuousAtHopBoundary()
        {
            PlayAndFlush(80);
            var coin = FindFirstUndelayedCoin();
            Assert.That(coin, Is.Not.Null);

            SetField(coin, "Elapsed", 0.279f);
            Invoke("TickCombatVfxForTest", 0f);
            var before = GetField<RectTransform>(coin, "RectTransform").anchoredPosition;

            SetField(coin, "Elapsed", 0.28f);
            Invoke("TickCombatVfxForTest", 0f);
            var atBreak = GetField<RectTransform>(coin, "RectTransform").anchoredPosition;

            Assert.That(Vector2.Distance(before, atBreak), Is.LessThan(2f));
            Assert.That(Vector2.Distance(atBreak, GetField<Vector2>(coin, "LegBreak")), Is.LessThan(0.001f));
        }

        private void PlayAndFlush(int amount)
        {
            manager.PlayCurrencyDrop(Vector2.zero, amount, false);
            Flush();
        }

        private void Flush()
        {
            fakeTime += 0.17f;
            Invoke("TickCombatVfxForTest", 0f);
        }

        private object Invoke(string methodName, params object[] args)
        {
            var method = typeof(ObjectPoolManager).GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            return method.Invoke(manager, args);
        }

        private IList ActiveItems()
        {
            return (IList)typeof(ObjectPoolManager).GetField("activeCombatVfx", PrivateInstance).GetValue(manager);
        }

        private int ActiveCurrencyCount()
        {
            var count = 0;
            foreach (var item in ActiveItems())
            {
                if (GetField<object>(item, "CurrencyKind").ToString() != "None") count++;
            }
            return count;
        }

        private int CountKind(string kind)
        {
            var count = 0;
            foreach (var item in ActiveItems())
            {
                if (GetField<object>(item, "CurrencyKind").ToString() == kind) count++;
            }
            return count;
        }

        private object FindItem(string kind)
        {
            foreach (var item in ActiveItems())
            {
                if (GetField<object>(item, "CurrencyKind").ToString() == kind) return item;
            }
            return null;
        }

        private object FindFirstUndelayedCoin()
        {
            foreach (var item in ActiveItems())
            {
                if (GetField<object>(item, "CurrencyKind").ToString() == "GoldIcon"
                    && Mathf.Approximately(GetField<float>(item, "Delay"), 0f))
                {
                    return item;
                }
            }
            return null;
        }

        private string GoldText()
        {
            var item = FindItem("GoldText");
            return item == null ? string.Empty : GetField<TextMeshProUGUI>(item, "Text").text;
        }

        private static T GetField<T>(object target, string name)
        {
            return (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .GetValue(target);
        }

        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .SetValue(target, value);
        }
    }
}
