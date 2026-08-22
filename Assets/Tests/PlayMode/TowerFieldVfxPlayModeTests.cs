using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class TowerFieldVfxPlayModeTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        [UnityTest]
        public IEnumerator ActiveFields_AreMirroredInEntityLayerAndFadeWhenRemoved()
        {
            var owner = new GameObject("TowerFieldVfxPlayModeTest");
            var canvasGo = new GameObject("EntityLayer", typeof(RectTransform), typeof(Canvas));
            try
            {
                var uiRoot = canvasGo.GetComponent<RectTransform>();
                var background = new GameObject("GameplayBackground", typeof(RectTransform), typeof(Image));
                background.transform.SetParent(uiRoot, false);
                var fakeEntity = new GameObject("FakeEntity", typeof(RectTransform), typeof(Image));
                fakeEntity.transform.SetParent(uiRoot, false);

                var combat = owner.AddComponent<TowerCombat>();
                var pool = owner.AddComponent<ObjectPoolManager>();
                pool.SetUiRoot(uiRoot);
                pool.SetAreaDotFieldSource(combat);

                var list = (IList)typeof(TowerCombat)
                    .GetField("activeAreaDotFields", PrivateInstance)
                    .GetValue(combat);
                var fieldType = typeof(TowerCombat).GetNestedType("AreaDotField", BindingFlags.NonPublic);
                Assert.That(fieldType, Is.Not.Null);

                var first = CreateField(fieldType, new Vector2(0.5f, 2f), 1.25f);
                var second = CreateField(fieldType, new Vector2(0.5f, 2f), 0.75f);
                list.Add(first);
                list.Add(second);
                yield return null;

                var activeImages = ActiveFieldImages(uiRoot);
                Assert.That(activeImages, Has.Count.EqualTo(2));
                AssertFieldImage(activeImages[0], uiRoot, background.transform, fakeEntity.transform);
                AssertFieldImage(activeImages[1], uiRoot, background.transform, fakeEntity.transform);

                var sizes = new List<float> { activeImages[0].rectTransform.sizeDelta.x, activeImages[1].rectTransform.sizeDelta.x };
                sizes.Sort();
                Assert.That(sizes[0], Is.EqualTo(0.75f * 2f * ObjectPoolManager.PixelsPerWorldUnit).Within(0.5f));
                Assert.That(sizes[1], Is.EqualTo(1.25f * 2f * ObjectPoolManager.PixelsPerWorldUnit).Within(0.5f));

                list.Remove(first);
                yield return new WaitForSeconds(0.2f);
                Assert.That(ActiveFieldImages(uiRoot), Has.Count.EqualTo(1));

                list.Clear();
                yield return new WaitForSeconds(0.2f);
                Assert.That(ActiveFieldImages(uiRoot), Is.Empty);
            }
            finally
            {
                Object.Destroy(owner);
                Object.Destroy(canvasGo);
            }
        }

        private static object CreateField(System.Type fieldType, Vector2 position, float radius)
        {
            var field = System.Activator.CreateInstance(fieldType);
            fieldType.GetField("Position").SetValue(field, position);
            fieldType.GetField("Radius").SetValue(field, radius);
            fieldType.GetField("Duration").SetValue(field, 3f);
            fieldType.GetField("TickInterval").SetValue(field, 0.5f);
            fieldType.GetField("Elapsed").SetValue(field, 0f);
            fieldType.GetField("NextTickAt").SetValue(field, 0.5f);
            return field;
        }

        private static List<Image> ActiveFieldImages(RectTransform root)
        {
            var result = new List<Image>();
            var images = root.GetComponentsInChildren<Image>(true);
            for (var i = 0; i < images.Length; i++)
            {
                if (images[i].gameObject.name == "WitchFieldVfx" && images[i].gameObject.activeSelf)
                {
                    result.Add(images[i]);
                }
            }
            return result;
        }

        private static void AssertFieldImage(Image image, RectTransform uiRoot, Transform background, Transform entity)
        {
            Assert.That(image.transform.parent, Is.SameAs(uiRoot));
            Assert.That(background.GetSiblingIndex(), Is.LessThan(image.transform.GetSiblingIndex()));
            Assert.That(image.transform.GetSiblingIndex(), Is.LessThan(entity.GetSiblingIndex()));
            Assert.That(image.sprite, Is.Not.Null);
            Assert.That(image.raycastTarget, Is.False);
            Assert.That(image.preserveAspect, Is.True);
            Assert.That(image.type, Is.EqualTo(Image.Type.Simple));
            Assert.That(image.color.a, Is.InRange(0.49f, 0.61f));
        }
    }
}
