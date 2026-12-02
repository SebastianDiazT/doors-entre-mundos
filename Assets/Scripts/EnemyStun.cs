using UnityEngine;
using UnityEngine.AI;

/// <summary>Interrupts enemy actions, freezes navigation and shows a cartoon dizzy spin.</summary>
[DisallowMultipleComponent]
public sealed class EnemyStun : MonoBehaviour
{
    private float until;
    private float startedAt;
    private bool active;
    private Quaternion restRotation;
    private NavMeshAgent agent;
    private bool wasStopped, updatedRotation;
    private bool frozeAgent;
    private Transform stars;
    private Material starMaterial;
    private Mesh starMesh;
    public bool IsStunned => active;

    public static MonoBehaviour FindEnemy(Collider collider)
    {
        PatrollingEnemyAI patrol = collider.GetComponentInParent<PatrollingEnemyAI>();
        if (patrol != null) return patrol;
        TribalSpearThrowerAI tribal = collider.GetComponentInParent<TribalSpearThrowerAI>();
        if (tribal != null) return tribal;
        BackroomsMonsterAI monster = collider.GetComponentInParent<BackroomsMonsterAI>();
        if (monster != null) return monster;
        return collider.GetComponentInParent<StaticHorrorEnemy>();
    }

    public void Apply(float seconds)
    {
        if (!isActiveAndEnabled) return;
        until = Mathf.Max(until, Time.time + Mathf.Max(0.1f, seconds));
        if (active) return;
        // Cancel attack/scan coroutines before freezing: none may wake during the stun.
        GetComponent<PatrollingEnemyAI>()?.InterruptForStun();
        GetComponent<TribalSpearThrowerAI>()?.InterruptForStun();
        restRotation = transform.rotation;
        startedAt = Time.time;
        agent = GetComponent<NavMeshAgent>();
        frozeAgent = agent != null && agent.enabled && agent.isOnNavMesh;
        if (frozeAgent)
        {
            wasStopped = agent.isStopped;
            updatedRotation = agent.updateRotation;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.updateRotation = false;
        }
        active = true;
        CreateStars();
        stars.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (!active) return;
        if (Time.time >= until) { Recover(); return; }
        transform.rotation = restRotation * Quaternion.Euler(0f, (Time.time - startedAt) * 150f, 0f);
        if (stars != null)
        {
            stars.rotation = Quaternion.Euler(0f, Time.time * 220f, 0f);
            for (int i = 0; i < stars.childCount; i++)
            {
                Transform star = stars.GetChild(i);
                star.localRotation = Quaternion.Euler(15f, Time.time * 160f, 10f * Mathf.Sin(Time.time * 5f + i));
            }
        }
    }

    private void Recover()
    {
        if (!active) return;
        active = false;
        transform.rotation = restRotation;
        if (frozeAgent && agent != null)
        {
            agent.updateRotation = updatedRotation;
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = wasStopped;
        }
        frozeAgent = false;
        if (stars != null) stars.gameObject.SetActive(false);
    }

    private void CreateStars()
    {
        if (stars != null) return;
        float top = transform.position.y + 1.8f;
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled || renderer is LineRenderer || renderer is ParticleSystemRenderer) continue;
            top = Mathf.Max(top, renderer.bounds.max.y + 0.25f);
        }
        stars = new GameObject("Estrellas de aturdimiento").transform;
        stars.SetParent(transform, false);
        stars.position = new Vector3(transform.position.x, top, transform.position.z);
        // Cancel inherited model scale; the stars keep a readable world size.
        Vector3 scale = transform.lossyScale;
        stars.localScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(scale.x)),
            1f / Mathf.Max(0.001f, Mathf.Abs(scale.y)), 1f / Mathf.Max(0.001f, Mathf.Abs(scale.z)));
        starMaterial = new Material(Shader.Find("Sprites/Default")) { color = new Color(1f, 0.85f, 0.12f) };
        starMesh = new Mesh { name = "Dizzy star" };
        Vector3[] vertices = new Vector3[11];
        int[] triangles = new int[60];
        for (int i = 0; i < 10; i++)
        {
            float angle = (90f + i * 36f) * Mathf.Deg2Rad;
            float radius = i % 2 == 0 ? 0.17f : 0.075f;
            vertices[i + 1] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            int next = (i + 1) % 10 + 1;
            int offset = i * 6;
            triangles[offset] = 0; triangles[offset + 1] = i + 1; triangles[offset + 2] = next;
            triangles[offset + 3] = 0; triangles[offset + 4] = next; triangles[offset + 5] = i + 1;
        }
        starMesh.vertices = vertices;
        starMesh.triangles = triangles;
        starMesh.RecalculateNormals();
        starMesh.RecalculateBounds();
        for (int i = 0; i < 3; i++)
        {
            GameObject star = new GameObject("Estrella");
            star.transform.SetParent(stars, false);
            float angle = i * Mathf.PI * 2f / 3f;
            star.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.48f, Mathf.Sin(i * 2f) * 0.07f, Mathf.Sin(angle) * 0.48f);
            star.AddComponent<MeshFilter>().sharedMesh = starMesh;
            star.AddComponent<MeshRenderer>().sharedMaterial = starMaterial;
        }
    }

    private void OnDisable() => Recover();
    private void OnDestroy()
    {
        Recover();
        if (stars != null) Destroy(stars.gameObject);
        if (starMaterial != null) Destroy(starMaterial);
        if (starMesh != null) Destroy(starMesh);
    }
}
