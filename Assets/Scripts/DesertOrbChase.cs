using System.Collections;
using UnityEngine;

/// <summary>The desert orb escapes once, then follows the same constant-speed circuit.</summary>
[DisallowMultipleComponent]
public sealed class DesertOrbChase : MonoBehaviour
{
    [SerializeField] private Transform orbRoot;
    [SerializeField] private Transform[] waypoints = new Transform[0];
    [SerializeField, Min(1f)] private float speed = 16f;
    [SerializeField, Min(0.1f)] private float cameraApproachSeconds = 0.45f;
    [SerializeField, Min(0.1f)] private float anticipationSeconds = 0.65f;
    [SerializeField, Min(0.1f)] private float escapeSeconds = 1.1f;
    [SerializeField, Min(0.1f)] private float cameraReturnSeconds = 0.45f;

    private enum Phase { Waiting, Introduction, Running, Caught }
    private Phase phase;
    private CollectibleItem2 pickup;
    private System.Func<PlayerInventory2, bool> previousAttempt;
    private Vector3[] route;
    private int nextWaypoint;
    private float circuitLength;
    private Coroutine introduction;
    private TrailRenderer trail;
    private Material trailMaterial;
    private PlayerInventory2 player;
    private PlayerStats stats;
    private PlayerMovement movement;
    private MouseLook mouseLook;
    private Camera playerCamera;
    private UIManager ui;
    private Vector3 savedCameraPosition, savedOrbPosition, savedPickupPosition;
    private Quaternion savedCameraRotation;
    private float savedFov, savedTimeScale;
    private bool savedMovement, savedMouseLook, savedInputBlocked, ownsCamera;
    private GUIStyle captionStyle;

    public bool IsRunning => phase == Phase.Running;
    public bool IsIntroducing => phase == Phase.Introduction;
    public float Speed => speed;
    public int WaypointCount => waypoints.Length;

    private void Start()
    {
        pickup = orbRoot != null ? orbRoot.GetComponentInChildren<CollectibleItem2>() : null;
        if (pickup == null || waypoints.Length < 2)
        {
            Debug.LogError("DesertOrbChase necesita el orbe y al menos dos waypoints.", this);
            enabled = false;
            return;
        }
        route = new Vector3[waypoints.Length];
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) { enabled = false; return; }
            route[i] = waypoints[i].position;
        }
        for (int i = 0; i < route.Length; i++)
            circuitLength += Vector3.Distance(route[i], route[(i + 1) % route.Length]);
        if (circuitLength < 0.1f) { enabled = false; return; }
        previousAttempt = pickup.CollectionAttempt;
        pickup.CollectionAttempt = HandleAttempt;
        trail = pickup.gameObject.AddComponent<TrailRenderer>();
        trailMaterial = new Material(Shader.Find("Sprites/Default"));
        trail.sharedMaterial = trailMaterial;
        trail.startColor = new Color(0.25f, 0.95f, 1f, 0.65f);
        trail.endColor = new Color(0.25f, 0.8f, 1f, 0f);
        trail.startWidth = 0.15f;
        trail.endWidth = 0.01f;
        trail.time = 0.22f;
        trail.minVertexDistance = 0.08f;
        trail.emitting = false;
    }

    private bool HandleAttempt(PlayerInventory2 inventory)
    {
        if (previousAttempt != null && !previousAttempt(inventory)) return false;
        if (!isActiveAndEnabled) return true;
        if (phase == Phase.Running) return true;
        if (phase != Phase.Waiting) return false;
        Camera camera = inventory.GetComponentInChildren<Camera>();
        if (camera == null) return true; // Missing camera must not make the mission unwinnable.
        introduction = StartCoroutine(Introduce(inventory, camera));
        return false;
    }

    private IEnumerator Introduce(PlayerInventory2 inventory, Camera camera)
    {
        phase = Phase.Introduction;
        player = inventory;
        stats = player.GetComponent<PlayerStats>();
        movement = player.GetComponent<PlayerMovement>();
        mouseLook = player.GetComponentInChildren<MouseLook>();
        playerCamera = camera;
        ui = UIManager.Instance;
        savedCameraPosition = camera.transform.localPosition;
        savedCameraRotation = camera.transform.localRotation;
        savedFov = camera.fieldOfView;
        savedOrbPosition = orbRoot.position;
        savedPickupPosition = pickup.transform.localPosition;
        savedTimeScale = Time.timeScale;
        savedInputBlocked = ui != null && ui.GameplayInputBlocked;
        savedMovement = movement != null && movement.enabled;
        savedMouseLook = mouseLook != null && mouseLook.enabled;
        ownsCamera = true;
        if (movement != null) movement.enabled = false;
        if (mouseLook != null) mouseLook.enabled = false;
        ui?.SetGameplayInputBlocked(true);
        CollectibleItem2.ClearPlayerInteraction();
        pickup.ExternalMotionControlled = true;
        // Freeze enemies for this short reveal; the orb and camera use unscaled time.
        Time.timeScale = 0f;

        Vector3 cameraStart = camera.transform.position;
        Quaternion rotationStart = camera.transform.rotation;
        Vector3 focus = pickup.transform.position;
        Vector3 approach = Vector3.ProjectOnPlane(focus - cameraStart, Vector3.up).normalized;
        if (approach.sqrMagnitude < 0.01f) approach = Vector3.forward;
        Vector3 closePosition = focus - approach * 3.5f + Vector3.up * 1.1f;
        if (Physics.Linecast(focus, closePosition, out RaycastHit obstruction,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            closePosition = obstruction.point + obstruction.normal * 0.3f;

        for (float t = 0f; t < cameraApproachSeconds; t += Time.unscaledDeltaTime)
        {
            if (!CanContinueIntroduction()) { AbortIntroduction(); yield break; }
            float f = Mathf.SmoothStep(0f, 1f, t / cameraApproachSeconds);
            camera.transform.position = Vector3.Lerp(cameraStart, closePosition, f);
            camera.transform.rotation = Quaternion.Slerp(rotationStart, Quaternion.LookRotation(focus - closePosition), f);
            camera.fieldOfView = Mathf.Lerp(savedFov, 50f, f);
            yield return null;
        }
        camera.transform.position = closePosition;
        for (float t = 0f; t < anticipationSeconds; t += Time.unscaledDeltaTime)
        {
            if (!CanContinueIntroduction()) { AbortIntroduction(); yield break; }
            float f = t / anticipationSeconds;
            orbRoot.position = savedOrbPosition + Vector3.up * (0.45f * f)
                + new Vector3(Mathf.Sin(t * 34f), 0f, Mathf.Cos(t * 29f)) * (0.07f * f);
            camera.transform.LookAt(pickup.transform.position);
            yield return null;
        }
        trail.emitting = true;
        Vector3 escapeStart = orbRoot.position;
        Vector3 controlA = escapeStart + Vector3.up * 3f;
        Vector3 controlB = route[0] + Vector3.up * 7f;
        for (float t = 0f; t < escapeSeconds; t += Time.unscaledDeltaTime)
        {
            if (!CanContinueIntroduction()) { AbortIntroduction(); yield break; }
            float f = Mathf.SmoothStep(0f, 1f, t / escapeSeconds);
            float r = 1f - f;
            orbRoot.position = r*r*r*escapeStart + 3f*r*r*f*controlA + 3f*r*f*f*controlB + f*f*f*route[0];
            camera.transform.LookAt(pickup.transform.position);
            yield return null;
        }
        orbRoot.position = route[0];
        Vector3 returnStart = camera.transform.localPosition;
        Quaternion returnRotation = camera.transform.localRotation;
        for (float t = 0f; t < cameraReturnSeconds; t += Time.unscaledDeltaTime)
        {
            if (!CanContinueIntroduction()) { AbortIntroduction(); yield break; }
            float f = Mathf.SmoothStep(0f, 1f, t / cameraReturnSeconds);
            camera.transform.localPosition = Vector3.Lerp(returnStart, savedCameraPosition, f);
            camera.transform.localRotation = Quaternion.Slerp(returnRotation, savedCameraRotation, f);
            camera.fieldOfView = Mathf.Lerp(50f, savedFov, f);
            yield return null;
        }
        RestorePlayer();
        phase = Phase.Running;
        nextWaypoint = 1;
        introduction = null;
        ui?.MostrarNotificacion("¡El orbe escapó! Repite siempre la misma ruta. Anticípate y pulsa E cuando pase cerca.");
    }

    private bool CanContinueIntroduction() => playerCamera != null && orbRoot != null && pickup != null
        && (stats == null || !stats.IsDead);

    private void Update()
    {
        if (phase != Phase.Running) return;
        if (pickup == null || pickup.IsCollected || !pickup.gameObject.activeInHierarchy)
        {
            phase = Phase.Caught;
            if (trail != null) trail.emitting = false;
            return;
        }
        Advance(Time.deltaTime);
    }

    private void Advance(float deltaTime)
    {
        float remaining = speed * Mathf.Max(0f, deltaTime);
        if (remaining > circuitLength) remaining %= circuitLength;
        // Carry unused distance across corners: never slow down or wait at a waypoint.
        for (int hops = 0; remaining > 0f && hops <= route.Length; hops++)
        {
            Vector3 target = route[nextWaypoint];
            float distance = Vector3.Distance(orbRoot.position, target);
            if (distance > remaining)
            {
                orbRoot.position = Vector3.MoveTowards(orbRoot.position, target, remaining);
                return;
            }
            orbRoot.position = target;
            remaining -= distance;
            nextWaypoint = (nextWaypoint + 1) % route.Length;
        }
    }

    private void RestorePlayer()
    {
        if (!ownsCamera) return;
        ownsCamera = false;
        bool alive = stats == null || !stats.IsDead;
        if (playerCamera != null)
        {
            playerCamera.transform.localPosition = savedCameraPosition;
            playerCamera.transform.localRotation = savedCameraRotation;
            playerCamera.fieldOfView = savedFov;
        }
        if (movement != null) movement.enabled = savedMovement;
        if (mouseLook != null && alive) mouseLook.enabled = savedMouseLook;
        if (alive)
        {
            ui?.SetGameplayInputBlocked(savedInputBlocked);
            Time.timeScale = savedTimeScale;
        }
    }

    private void AbortIntroduction()
    {
        if (orbRoot != null) orbRoot.position = savedOrbPosition;
        if (pickup != null)
        {
            pickup.transform.localPosition = savedPickupPosition;
            pickup.ResumeIdleMotion();
        }
        if (trail != null) { trail.emitting = false; trail.Clear(); }
        RestorePlayer();
        phase = Phase.Waiting;
        introduction = null;
    }

    private void OnDisable()
    {
        if (introduction != null) StopCoroutine(introduction);
        if (phase == Phase.Introduction) AbortIntroduction();
    }

    private void OnDestroy()
    {
        RestorePlayer();
        if (pickup != null && pickup.CollectionAttempt == HandleAttempt)
        {
            pickup.CollectionAttempt = previousAttempt;
            pickup.ResumeIdleMotion();
        }
        if (trail != null) Destroy(trail);
        if (trailMaterial != null) Destroy(trailMaterial);
    }

    private void OnGUI()
    {
        if (phase != Phase.Introduction) return;
        if (captionStyle == null) captionStyle = new GUIStyle(GUI.skin.label)
            { alignment = TextAnchor.MiddleCenter, fontSize = 21, fontStyle = FontStyle.Bold, wordWrap = true };
        captionStyle.normal.textColor = Color.white;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, 55f), Texture2D.blackTexture);
        GUI.DrawTexture(new Rect(0f, Screen.height - 75f, Screen.width, 75f), Texture2D.blackTexture);
        GUI.Label(new Rect(20f, Screen.height - 70f, Screen.width - 40f, 60f),
            "Algo no va bien... ¡el orbe se está moviendo!", captionStyle);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        for (int i = 0; i < waypoints.Length; i++)
        {
            Transform a = waypoints[i], b = waypoints[(i + 1) % waypoints.Length];
            if (a == null || b == null) continue;
            Gizmos.DrawWireSphere(a.position, 0.35f);
            Gizmos.DrawLine(a.position, b.position);
        }
    }
}
