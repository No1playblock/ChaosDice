using System.Collections;
using System.Reflection;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class TowerFieldVfxRuntimeProbe : MonoBehaviour
    {
        private IEnumerator Start()
        {
            var owner = new GameObject("TowerFieldVfxRuntimeProbeOwner");
            var combat = owner.AddComponent<TowerCombat>();
            var pool = owner.AddComponent<ObjectPoolManager>();
            pool.SetAreaDotFieldSource(combat);

            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var list = (IList)typeof(TowerCombat).GetField("activeAreaDotFields", flags).GetValue(combat);
            var fieldType = typeof(TowerCombat).GetNestedType("AreaDotField", BindingFlags.NonPublic);
            list.Add(CreateField(fieldType, new Vector2(0.5f, 2f), 1.25f));
            list.Add(CreateField(fieldType, new Vector2(0.5f, 2f), 0.75f));
            yield return null;

            var root = owner.transform.Find("TowerFieldVfxRoot");
            var initial = CountActiveParticles(root);
            var renderContractValid = initial == 2 && ValidateParticles(root);

            list.RemoveAt(0);
            yield return new WaitForSeconds(0.2f);
            var afterOneRemoval = CountActiveParticles(root);

            list.Clear();
            yield return new WaitForSeconds(0.2f);
            var afterClear = CountActiveParticles(root);

            if (renderContractValid && afterOneRemoval == 1 && afterClear == 0)
            {
                Debug.Log("[TowerFieldVfxRuntimeProbe] PASS initial=2 afterOneRemoval=1 afterClear=0 sortingOrder=15 alphaBaseline=0.55");
            }
            else
            {
                Debug.LogError($"[TowerFieldVfxRuntimeProbe] FAIL initial={initial} afterOneRemoval={afterOneRemoval} afterClear={afterClear}");
            }

            Destroy(owner);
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

        private static int CountActiveParticles(Transform root)
        {
            if (root == null)
            {
                return 0;
            }

            var count = 0;
            var systems = root.GetComponentsInChildren<ParticleSystem>(true);
            for (var i = 0; i < systems.Length; i++)
            {
                if (systems[i].gameObject.activeSelf)
                {
                    count++;
                }
            }
            return count;
        }

        private static bool ValidateParticles(Transform root)
        {
            var systems = root.GetComponentsInChildren<ParticleSystem>(true);
            for (var i = 0; i < systems.Length; i++)
            {
                if (!systems[i].gameObject.activeSelf)
                {
                    continue;
                }

                var renderer = systems[i].GetComponent<ParticleSystemRenderer>();
                var buffer = new ParticleSystem.Particle[1];
                if (renderer == null || renderer.sortingOrder != 15 || systems[i].GetParticles(buffer) != 1)
                {
                    return false;
                }

                var alpha = buffer[0].startColor.a / 255f;
                if (alpha < 0.49f || alpha > 0.61f)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
