using UnityEngine;

/// <summary>
/// Cambia niebla, ambient y luces según la dimensión (cálida vs fría).
/// </summary>
public class DimensionPaletteController : MonoBehaviour
{
    [Header("Mundo real (cálido)")]
    [SerializeField] private Color warmFog = new Color(0.12f, 0.07f, 0.04f);
    [SerializeField] private Color warmAmbient = new Color(0.16f, 0.1f, 0.07f);
    [SerializeField] private float warmFogDensity = 0.07f;

    [Header("Dimensión paralela (fría)")]
    [SerializeField] private Color coldFog = new Color(0.02f, 0.05f, 0.1f);
    [SerializeField] private Color coldAmbient = new Color(0.04f, 0.07f, 0.14f);
    [SerializeField] private float coldFogDensity = 0.095f;

    private Light[] warmLights = System.Array.Empty<Light>();
    private Light[] coldLights = System.Array.Empty<Light>();
    private float[] warmBaseIntensities = System.Array.Empty<float>();
    private float[] coldBaseIntensities = System.Array.Empty<float>();
    private bool lastParallel;

    private void Start()
    {
        if (warmLights.Length == 0 || coldLights.Length == 0)
        {
            AutoCollectLights();
        }

        Apply(false);
        lastParallel = false;
    }

    private void AutoCollectLights()
    {
        var warm = new System.Collections.Generic.List<Light>();
        var cold = new System.Collections.Generic.List<Light>();

        foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light == null || light.type == LightType.Directional)
            {
                continue;
            }

            string n = light.gameObject.name;
            if (n.StartsWith("WarmLamp") || n.Contains("PortalFlickerLamp_A"))
            {
                warm.Add(light);
            }
            else if (n.StartsWith("ColdLamp") || n.Contains("PortalFlickerLamp_B"))
            {
                cold.Add(light);
            }
        }

        SetLights(
            warmLights.Length > 0 ? warmLights : warm.ToArray(),
            coldLights.Length > 0 ? coldLights : cold.ToArray());
    }

    private void Update()
    {
        HorrorAtmosphereController atmosphere = HorrorAtmosphereController.Instance;
        bool parallel = atmosphere != null && atmosphere.InParallelDimension;
        if (parallel == lastParallel)
        {
            return;
        }

        Apply(parallel);
        lastParallel = parallel;
    }

    public void SetLights(Light[] warm, Light[] cold)
    {
        warmLights = warm ?? System.Array.Empty<Light>();
        coldLights = cold ?? System.Array.Empty<Light>();

        warmBaseIntensities = new float[warmLights.Length];
        for (int i = 0; i < warmLights.Length; i++)
        {
            warmBaseIntensities[i] = warmLights[i] != null ? warmLights[i].intensity : 0f;
        }

        coldBaseIntensities = new float[coldLights.Length];
        for (int i = 0; i < coldLights.Length; i++)
        {
            coldBaseIntensities[i] = coldLights[i] != null ? coldLights[i].intensity : 0f;
        }

        Apply(lastParallel);
    }

    private void Apply(bool parallel)
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = parallel ? coldFog : warmFog;
        RenderSettings.fogDensity = parallel ? coldFogDensity : warmFogDensity;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = parallel ? coldAmbient : warmAmbient;

        for (int i = 0; i < warmLights.Length; i++)
        {
            Light light = warmLights[i];
            if (light == null) continue;
            light.color = new Color(1f, 0.72f, 0.42f);
            light.intensity = warmBaseIntensities[i] * (parallel ? 0.45f : 1f);
        }

        for (int i = 0; i < coldLights.Length; i++)
        {
            Light light = coldLights[i];
            if (light == null) continue;
            light.color = new Color(0.45f, 0.7f, 1f);
            light.intensity = coldBaseIntensities[i] * (parallel ? 1.15f : 0.65f);
        }
    }
}
