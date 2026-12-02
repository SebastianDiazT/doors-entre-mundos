using UnityEngine;

/// <summary>
/// Partículas y distorsión del material del portal según proximidad del jugador.
/// </summary>
[DisallowMultipleComponent]
public class PortalProximityVfx : MonoBehaviour
{
    [SerializeField] private Material portalMaterial;
    [SerializeField] private Color particleColor = new Color(0.55f, 0.8f, 1f, 0.7f);
    [SerializeField] private float influenceRadius = 7f;
    [SerializeField] private bool particlesEnabled = true;
    public bool ParticlesEnabled => particlesEnabled;
    public void SetParticlesEnabled(bool value)
    {
        particlesEnabled=value;
        foreach(var system in GetComponentsInChildren<ParticleSystem>(true))
        {
            if(!value){system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);system.gameObject.SetActive(false);}
            else system.gameObject.SetActive(true);
        }
        if(value)EnsureParticles();
    }

    private static readonly int ProximityId = Shader.PropertyToID("_Proximity");
    private ParticleSystem particles;
    private ParticleSystem.EmissionModule emission;
    private ParticleSystem.MainModule main;
    private Transform player;

    public void Configure(Material material, Color color)
    {
        portalMaterial = material;
        particleColor = color;
        EnsureParticles();
        ApplyColor();
    }

    private void Awake()
    {
        EnsureParticles();
    }

    private void Update()
    {
        float proximity = ComputeProximity();

        if (portalMaterial != null && portalMaterial.HasProperty(ProximityId))
        {
            portalMaterial.SetFloat(ProximityId, proximity);
        }

        if (particles != null && particlesEnabled)
        {
            emission.rateOverTime = Mathf.Lerp(3f, 34f, proximity);
            main.startSpeed = Mathf.Lerp(0.12f, 0.85f, proximity);
        }
    }

    private float ComputeProximity()
    {
        if (player == null)
        {
            try
            {
                GameObject tagged = GameObject.FindGameObjectWithTag("Player");
                if (tagged != null)
                {
                    player = tagged.transform;
                }
            }
            catch (UnityException)
            {
            }
        }

        if (player == null)
        {
            return 0f;
        }

        float distance = Vector3.Distance(player.position, transform.position);
        float proximity = 1f - Mathf.Clamp01(distance / influenceRadius);
        return proximity * proximity;
    }

    private void EnsureParticles()
    {
        if(!particlesEnabled)return;
        if (particles != null)
        {
            return;
        }

        GameObject go = new GameObject("PortalParticles");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 1.1f, 0.05f);

        particles = go.AddComponent<ParticleSystem>();
        main = particles.main;
        main.loop = true;
        main.startLifetime = 1.8f;
        main.startSize = 0.045f;
        main.startSpeed = 0.25f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 80;
        main.gravityModifier = -0.05f;
        ApplyColor();

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(0.9f, 1.8f, 0.05f);

        emission = particles.emission;
        emission.rateOverTime = 5f;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        Shader particleShader = Shader.Find("Particles/Standard Unlit");
        if (particleShader == null)
        {
            particleShader = Shader.Find("Legacy Shaders/Particles/Additive");
        }

        if (particleShader != null)
        {
            renderer.material = new Material(particleShader);
            if (renderer.material.HasProperty("_Color"))
            {
                renderer.material.SetColor("_Color", particleColor);
            }
        }
    }

    private void ApplyColor()
    {
        if (particles == null)
        {
            return;
        }

        main = particles.main;
        main.startColor = particleColor;
    }
}
