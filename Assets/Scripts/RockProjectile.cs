using UnityEngine;

/// <summary>Ballistic flight with swept collision, shared with the aiming preview.</summary>
public sealed class RockProjectile : MonoBehaviour
{
    public const float Radius = 0.07f;
    public const float Step = 0.025f;
    private static readonly RaycastHit[] sweepHits = new RaycastHit[64];
    private Vector3 origin, velocity;
    private Transform owner;
    private float age, stunSeconds;

    public void Initialize(Vector3 start, Vector3 launchVelocity, Transform thrower, float duration)
    {
        origin = start;
        velocity = launchVelocity;
        owner = thrower;
        stunSeconds = duration;
        transform.position = start;
        Destroy(gameObject, 8f);
    }

    public static Vector3 Position(Vector3 start, Vector3 speed, float time)
        => start + speed * time + Physics.gravity * (0.5f * time * time);

    // Include enemy trigger hitboxes, but ignore interaction zones, pickups and the player.
    public static bool Cast(Vector3 from, Vector3 to, Transform thrower, out RaycastHit closest)
    {
        closest = default;
        Vector3 delta = to - from;
        if (delta.sqrMagnitude < 0.000001f) return false;
        float distance = float.PositiveInfinity;
        int count = Physics.SphereCastNonAlloc(from, Radius, delta.normalized, sweepHits,
            delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        // Usually allocation-free; retain all hits in unusually crowded areas.
        RaycastHit[] hits = count == sweepHits.Length
            ? Physics.SphereCastAll(from, Radius, delta.normalized, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) : sweepHits;
        if (hits != sweepHits) count = hits.Length;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (thrower != null && hit.collider.transform.IsChildOf(thrower)) continue;
            if (hit.collider.isTrigger && EnemyStun.FindEnemy(hit.collider) == null) continue;
            if (hit.distance >= distance) continue;
            distance = hit.distance;
            closest = hit;
        }
        return distance < float.PositiveInfinity;
    }

    private void FixedUpdate()
    {
        // Small, identical ballistic segments prevent fast rocks tunnelling through enemies.
        float end = age + Time.fixedDeltaTime;
        while (age < end)
        {
            float nextAge = Mathf.Min(end, age + Step);
            Vector3 next = Position(origin, velocity, nextAge);
            if (Cast(transform.position, next, owner, out RaycastHit hit))
            {
                MonoBehaviour enemy = EnemyStun.FindEnemy(hit.collider);
                if (enemy != null)
                {
                    EnemyStun stun = enemy.GetComponent<EnemyStun>();
                    if (stun == null) stun = enemy.gameObject.AddComponent<EnemyStun>();
                    stun.Apply(stunSeconds);
                }
                Destroy(gameObject);
                enabled = false;
                return;
            }
            age = nextAge;
            transform.position = next;
        }
        transform.Rotate(new Vector3(210f, 130f, 80f) * Time.fixedDeltaTime, Space.Self);
    }

    public static GameObject CopyVisual(GameObject source)
    {
        GameObject root = new GameObject("Roca lanzada");
        if (source != null)
        {
            root.transform.rotation = source.transform.rotation;
            foreach (MeshFilter filter in source.GetComponentsInChildren<MeshFilter>())
            {
                MeshRenderer original = filter.GetComponent<MeshRenderer>();
                if (filter.sharedMesh == null || original == null) continue;
                GameObject part = new GameObject("Rock mesh");
                part.transform.SetParent(root.transform, false);
                part.transform.position = filter.transform.position - source.transform.position;
                part.transform.rotation = filter.transform.rotation;
                part.transform.localScale = filter.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                part.AddComponent<MeshRenderer>().sharedMaterials = original.sharedMaterials;
            }
        }
        if (root.transform.childCount == 0)
        {
            GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(fallback.GetComponent<Collider>());
            fallback.transform.SetParent(root.transform, false);
            fallback.transform.localScale = new Vector3(0.14f, 0.11f, 0.12f);
        }
        return root;
    }
}
