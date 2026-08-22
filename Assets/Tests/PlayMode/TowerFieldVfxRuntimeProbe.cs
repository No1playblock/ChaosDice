using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class TowerFieldVfxRuntimeProbe : MonoBehaviour
    {
        private IEnumerator Start()
        {
            var owner = new GameObject("TowerFieldVfxRuntimeProbeOwner");
            var canvasGo = new GameObject("EntityLayer", typeof(RectTransform), typeof(Canvas));
            var uiRoot = canvasGo.GetComponent<RectTransform>();
            var background = new GameObject("GameplayBackground", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(uiRoot, false);
            var fakeEntity = new GameObject("FakeEntity", typeof(RectTransform), typeof(Image));
            fakeEntity.transform.SetParent(uiRoot, false);

            var combat = owner.AddComponent<TowerCombat>();
            var pool = owner.AddComponent<ObjectPoolManager>();
            pool.SetUiRoot(uiRoot);
            pool.SetAreaDotFieldSource(combat);

            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var list = (IList)typeof(TowerCombat).GetField("activeAreaDotFields", flags).GetValue(combat);
            var fieldType = typeof(TowerCombat).GetNestedType("AreaDotField", BindingFlags.NonPublic);
            list.Add(CreateField(fieldType, new Vector2(0.5f, 2f), 1.25f));
            list.Add(CreateField(fieldType, new Vector2(0.5f, 2f), 0.75f));
            yield return null;

            var initial = CountActiveFieldImages(uiRoot);
            var renderContractValid = initial == 2 && ValidateFieldImages(uiRoot, background.transform, fakeEntity.transform);

            list.RemoveAt(0);
            yield return new WaitForSeconds(0.2f);
            var afterOneRemoval = CountActiveFieldImages(uiRoot);

            list.Clear();
            yield return new WaitForSeconds(0.2f);
            var afterClear = CountActiveFieldImages(uiRoot);

            if (renderContractValid && afterOneRemoval == 1 && afterClear == 0)
            {
                Debug.Log("[TowerFieldVfxRuntimeProbe] PASS initial=2 afterOneRemoval=1 afterClear=0 parent=EntityLayer siblingBetween=background<field<entity alphaBaseline=0.55");
            }
            else
            {
                Debug.LogError($"[TowerFieldVfxRuntimeProbe] FAIL initial={initial} afterOneRemoval={afterOneRemoval} afterClear={afterClear}");
            }

            Destroy(owner);
            Destroy(canvasGo);
            Destroy(gameObject);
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

        private static int CountActiveFieldImages(RectTransform root)
        {
            var count = 0;
            var images = root.GetComponentsInChildren<Image>(true);
            for (var i = 0; i < images.Length; i++)
            {
                if (images[i].gameObject.name == "WitchFieldVfx" && images[i].gameObject.activeSelf)
                {
                    count++;
                }
            }
            return count;
        }

        private static bool ValidateFieldImages(RectTransform root, Transform background, Transform entity)
        {
            var sizes = new List<float>();
            var images = root.GetComponentsInChildren<Image>(true);
            for (var i = 0; i < images.Length; i++)
            {
                var image = images[i];
                if (image.gameObject.name != "WitchFieldVfx" || !image.gameObject.activeSelf)
                {
                    continue;
                }

                if (image.transform.parent != root
                    || background.GetSiblingIndex() >= image.transform.GetSiblingIndex()
                    || image.transform.GetSiblingIndex() >= entity.GetSiblingIndex()
                    || image.sprite == null
                    || image.raycastTarget
                    || !image.preserveAspect
                    || image.type != Image.Type.Simple
                    || image.color.a < 0.49f
                    || image.color.a > 0.61f)
                {
                    return false;
                }

                sizes.Add(image.rectTransform.sizeDelta.x);
            }

            sizes.Sort();
            return sizes.Count == 2
                && Mathf.Abs(sizes[0] - 0.75f * 2f * ObjectPoolManager.PixelsPerWorldUnit) <= 0.5f
                && Mathf.Abs(sizes[1] - 1.25f * 2f * ObjectPoolManager.PixelsPerWorldUnit) <= 0.5f;
        }
    }
}
