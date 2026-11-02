using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ChaosDice
{
    public partial class ObjectPoolManager
    {
        // Reuse a few small local lights when several ordinary hits land together.
        private const int ImpactContactLightCapacity = 4;
        private const float ImpactContactLightIntensity = 0.28f;
        private readonly Light2D[] impactContactLights = new Light2D[ImpactContactLightCapacity];
        private readonly float[] impactContactLightRemaining = new float[ImpactContactLightCapacity];
        private readonly float[] impactContactLightDuration = new float[ImpactContactLightCapacity];
        private int nextImpactContactLight;

        private void ShowImpactContactLight(Vector2 position, float lifetime)
        {
            EnsureCombatVfxRoot();
            var index = nextImpactContactLight;
            nextImpactContactLight = (index + 1) % ImpactContactLightCapacity;
            var light = impactContactLights[index];
            if (light == null)
            {
                var lightObject = new GameObject("ImpactContactLight" + index);
                lightObject.transform.SetParent(combatVfxRoot, false);
                light = lightObject.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Point;
                light.pointLightInnerRadius = 0.05f;
                light.pointLightOuterRadius = 0.65f;
                light.color = new Color(1f, 0.72f, 0.38f);
                impactContactLights[index] = light;
            }

            light.transform.position = new Vector3(position.x, position.y, 0f);
            light.intensity = ImpactContactLightIntensity;
            light.enabled = true;
            impactContactLightDuration[index] = Mathf.Max(0.01f, lifetime);
            impactContactLightRemaining[index] = impactContactLightDuration[index];
        }

        private void UpdateImpactContactLights(float deltaTime)
        {
            for (var i = 0; i < ImpactContactLightCapacity; i++)
            {
                var light = impactContactLights[i];
                if (light == null || !light.enabled) continue;
                impactContactLightRemaining[i] -= Mathf.Max(0f, deltaTime);
                if (impactContactLightRemaining[i] <= 0f)
                {
                    light.enabled = false;
                    continue;
                }

                light.intensity = ImpactContactLightIntensity
                    * impactContactLightRemaining[i] / impactContactLightDuration[i];
            }
        }

        private void ClearImpactContactLights()
        {
            for (var i = 0; i < ImpactContactLightCapacity; i++)
            {
                impactContactLightRemaining[i] = 0f;
                if (impactContactLights[i] != null) impactContactLights[i].enabled = false;
            }
        }

    }
}
