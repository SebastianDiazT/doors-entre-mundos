using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Runtime visual for the prototype rock-world patrol enemy. Does not replace its physics body.</summary>
[DisallowMultipleComponent]
public sealed class StoneSentinelPresentation : MonoBehaviour
{
    private PatrollingEnemyAI owner;
    private NavMeshAgent agent;
    private Transform body, headVisual, leftArm, rightArm, leftFoot, rightFoot;
    private Material stone, darkStone, glow;
    private readonly List<Renderer> hiddenPrototypeRenderers = new List<Renderer>();
    private Renderer visionRenderer;
    private MaterialPropertyBlock visionProperties;
    private PatrollingEnemyAI.EstadoEnemigo previousState;
    private float phase;
    private float alertAt = -100f;
    private float attackAt = -100f;
    private bool initialized;

    public void Initialize(PatrollingEnemyAI ai)
    {
        if (initialized || ai.cabeza == null) return;
        owner = ai;
        agent = GetComponent<NavMeshAgent>();
        Transform capsule = transform.Find("EnemyCapsule");
        // A future authored enemy should keep its own model and Animator.
        if (capsule == null || GetComponentInChildren<SkinnedMeshRenderer>() != null) return;
        HidePrototype(capsule);
        HidePrototype(ai.cabeza);

        stone = CreateMaterial(new Color(0.29f, 0.34f, 0.37f), false);
        darkStone = CreateMaterial(new Color(0.10f, 0.15f, 0.17f), false);
        glow = CreateMaterial(new Color(0.24f, 0.86f, 0.9f), true);

        body = new GameObject("Stone sentinel body").transform;
        body.SetParent(transform, false);
        Block("Upper carapace", body, new Vector3(0f, 0.84f, 0f), new Vector3(0.65f, 0.50f, 0.43f), stone, new Vector3(0f, 0f, -4f));
        Block("Lower carapace", body, new Vector3(0f, 0.44f, -0.02f), new Vector3(0.49f, 0.31f, 0.35f), darkStone);
        Block("Chest plate", body, new Vector3(0f, 0.82f, 0.24f), new Vector3(0.36f, 0.30f, 0.06f), darkStone);
        Block("Vertical rune", body, new Vector3(0f, 0.82f, 0.28f), new Vector3(0.045f, 0.19f, 0.025f), glow);
        Block("Horizontal rune", body, new Vector3(0f, 0.85f, 0.28f), new Vector3(0.17f, 0.04f, 0.025f), glow);
        leftArm = Block("Left stone fist", body, new Vector3(-0.43f, 0.61f, 0.03f), new Vector3(0.24f, 0.38f, 0.31f), stone, new Vector3(0f, 0f, -12f));
        rightArm = Block("Right stone fist", body, new Vector3(0.43f, 0.61f, 0.03f), new Vector3(0.24f, 0.38f, 0.31f), stone, new Vector3(0f, 0f, 12f));
        Block("Left shoulder", body, new Vector3(-0.4f, 1.0f, 0f), new Vector3(0.25f, 0.22f, 0.35f), darkStone, new Vector3(0f, 0f, 20f));
        Block("Right shoulder", body, new Vector3(0.4f, 1.0f, 0f), new Vector3(0.25f, 0.22f, 0.35f), darkStone, new Vector3(0f, 0f, -20f));
        leftFoot = Block("Left foot", body, new Vector3(-0.19f, 0.16f, 0.06f), new Vector3(0.27f, 0.23f, 0.4f), darkStone);
        rightFoot = Block("Right foot", body, new Vector3(0.19f, 0.16f, 0.06f), new Vector3(0.27f, 0.23f, 0.4f), darkStone);

        headVisual = new GameObject("Stone sentinel head").transform;
        headVisual.SetParent(ai.cabeza, false);
        headVisual.localPosition = new Vector3(0f, 0f, -0.20f);
        Block("Mask", headVisual, Vector3.zero, new Vector3(0.53f, 0.36f, 0.38f), stone);
        Block("Visor recess", headVisual, new Vector3(0f, 0.015f, 0.20f), new Vector3(0.44f, 0.14f, 0.035f), darkStone);
        Block("Left eye", headVisual, new Vector3(-0.12f, 0.025f, 0.225f), new Vector3(0.13f, 0.052f, 0.035f), glow);
        Block("Right eye", headVisual, new Vector3(0.12f, 0.025f, 0.225f), new Vector3(0.13f, 0.052f, 0.035f), glow);
        Block("Brow", headVisual, new Vector3(0f, 0.12f, 0.20f), new Vector3(0.57f, 0.07f, 0.09f), darkStone);
        Block("Crest", headVisual, new Vector3(0f, 0.24f, -0.03f), new Vector3(0.12f, 0.20f, 0.25f), stone, new Vector3(12f, 0f, 0f));

        visionRenderer = GetComponent<MeshRenderer>();
        visionProperties = new MaterialPropertyBlock();
        previousState = owner.estadoActual;
        initialized = true;
    }

    public void ShowContactAttack()
    {
        attackAt = Time.time;
    }

    private void LateUpdate()
    {
        if (!initialized) return;
        bool pursuing = owner.estadoActual == PatrollingEnemyAI.EstadoEnemigo.Persiguiendo;
        bool investigating = owner.estadoActual == PatrollingEnemyAI.EstadoEnemigo.InvestigandoPortal;
        if (owner.estadoActual != previousState)
        {
            if (pursuing) alertAt = Time.time;
            previousState = owner.estadoActual;
        }

        float speed = agent != null && agent.enabled && agent.isOnNavMesh ? agent.velocity.magnitude : 0f;
        phase += speed * Time.deltaTime * 4f;
        float moving = Mathf.Clamp01(speed / Mathf.Max(0.1f, owner.velocidadPersecucion));
        float step = Mathf.Sin(phase) * moving;
        float alert = Mathf.Clamp01(1f - (Time.time - alertAt) / 0.45f);
        float attack = Mathf.Sin(Mathf.Clamp01((Time.time - attackAt) / 0.38f) * Mathf.PI);
        body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(phase)) * moving * 0.035f + alert * 0.06f, attack * 0.12f);
        body.localRotation = Quaternion.Euler(attack * 12f + (pursuing ? 4f : 0f), step * 3f, step * 3f);
        leftArm.localRotation = Quaternion.Euler(step * 18f - attack * 55f, 0f, -12f - alert * 13f);
        rightArm.localRotation = Quaternion.Euler(-step * 18f - attack * 55f, 0f, 12f + alert * 13f);
        leftFoot.localPosition = new Vector3(-0.19f, 0.16f + Mathf.Max(0f, step) * 0.08f, 0.06f + step * 0.1f);
        rightFoot.localPosition = new Vector3(0.19f, 0.16f + Mathf.Max(0f, -step) * 0.08f, 0.06f - step * 0.1f);

        Color stateColor = pursuing ? new Color(1f, 0.25f, 0.12f) : investigating ? new Color(1f, 0.68f, 0.2f) : new Color(0.24f, 0.86f, 0.9f);
        float pulse = 1f + alert * 1.2f + attack * 0.7f;
        glow.SetColor("_BaseColor", stateColor);
        glow.SetColor("_Color", stateColor);
        glow.SetColor("_EmissionColor", stateColor * pulse);
        if (visionRenderer != null)
        {
            // Keep the useful stealth teaching aid, with a softer tint over the ground.
            stateColor.a = pursuing ? 0.16f : 0.08f;
            visionRenderer.GetPropertyBlock(visionProperties);
            visionProperties.SetColor("_Color", stateColor);
            visionProperties.SetColor("_BaseColor", stateColor);
            visionRenderer.SetPropertyBlock(visionProperties);
        }
    }

    private void HidePrototype(Transform prototype)
    {
        foreach (Renderer renderer in prototype.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled) continue;
            hiddenPrototypeRenderers.Add(renderer);
            renderer.enabled = false;
        }
    }

    private Material CreateMaterial(Color color, bool emissive)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material material = new Material(shader) { name = emissive ? "Sentinel rune (runtime)" : "Sentinel stone (runtime)" };
        material.SetColor("_BaseColor", color);
        material.SetColor("_Color", color);
        material.SetFloat("_Smoothness", 0.12f);
        material.SetFloat("_Glossiness", 0.12f);
        if (emissive)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color);
        }
        return material;
    }

    private Transform Block(string name, Transform parent, Vector3 position, Vector3 scale, Material material, Vector3 rotation = default)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        Collider primitiveCollider = block.GetComponent<Collider>();
        primitiveCollider.enabled = false;
        Destroy(primitiveCollider);
        block.transform.SetParent(parent, false);
        block.transform.localPosition = position;
        block.transform.localScale = scale;
        block.transform.localRotation = Quaternion.Euler(rotation);
        block.GetComponent<Renderer>().sharedMaterial = material;
        return block.transform;
    }

    private void OnDestroy()
    {
        foreach (Renderer renderer in hiddenPrototypeRenderers)
            if (renderer != null) renderer.enabled = true;
        if (body != null) Destroy(body.gameObject);
        if (headVisual != null) Destroy(headVisual.gameObject);
        if (stone != null) Destroy(stone);
        if (darkStone != null) Destroy(darkStone);
        if (glow != null) Destroy(glow);
        if (visionRenderer != null) visionRenderer.SetPropertyBlock(null);
    }
}
