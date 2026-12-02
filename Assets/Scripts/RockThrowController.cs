using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerInventory2))]
public sealed class RockThrowController : MonoBehaviour
{
    [Header("Lanzamiento de roca")]
    [SerializeField, Min(0.1f)] private float chargeSeconds = 1.5f;
    [SerializeField, Min(1f)] private float minimumSpeed = 6f;
    [SerializeField, Min(1f)] private float maximumSpeed = 26f;
    [SerializeField, Min(0.1f)] private float stunSeconds = 10f;
    private PlayerInventory2 inventory;
    private Camera view;
    private LineRenderer trajectory;
    private Material lineMaterial;
    private bool charging, waitForRelease;
    private float charge;
    public bool IsCharging => charging;
    public float Charge01 => Mathf.Clamp01(charge / Mathf.Max(0.1f, chargeSeconds));

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory2>();
        view = GetComponentInChildren<Camera>();
        GameObject line = new GameObject("Trayectoria de roca");
        line.transform.SetParent(transform, false);
        trajectory = line.AddComponent<LineRenderer>();
        lineMaterial = new Material(Shader.Find("Sprites/Default"));
        trajectory.sharedMaterial = lineMaterial;
        trajectory.useWorldSpace = true;
        trajectory.startWidth = 0.025f;
        trajectory.endWidth = 0.012f;
        trajectory.numCapVertices = 4;
        trajectory.enabled = false;
    }

    private void Update()
    {
        if (!inventory.GameplayInputAllowed || inventory.objetoEquipado != "roca"
            || !inventory.Has("roca") || view == null)
        {
            CancelCharge();
            waitForRelease = true;
            return;
        }
        if (waitForRelease)
        {
            if (!Input.GetMouseButton(0)) waitForRelease = false;
            return;
        }
        if (Input.GetMouseButtonDown(0)
            && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
        {
            charging = true;
            charge = 0f;
        }
        if (!charging) return;
        charge = Mathf.Min(charge + Time.deltaTime, chargeSeconds);
        if (Input.GetMouseButtonUp(0))
        {
            Launch();
            return;
        }
        DrawTrajectory();
    }

    private Vector3 LaunchOrigin()
    {
        Vector3 desired = view.transform.TransformPoint(new Vector3(0.18f, -0.15f, 0.35f));
        if (RockProjectile.Cast(view.transform.position, desired, transform, out RaycastHit hit))
            return view.transform.position + (desired - view.transform.position).normalized * Mathf.Max(0f, hit.distance - 0.01f);
        return desired;
    }

    private Vector3 LaunchVelocity() => view.transform.forward * Mathf.Lerp(minimumSpeed, maximumSpeed, Charge01);

    private void DrawTrajectory()
    {
        Vector3 origin = LaunchOrigin();
        Vector3 velocity = LaunchVelocity();
        Vector3 previous = origin;
        trajectory.enabled = true;
        trajectory.startColor = Color.Lerp(new Color(0.4f, 1f, 0.65f), new Color(1f, 0.65f, 0.12f), Charge01);
        trajectory.endColor = trajectory.startColor;
        const int samples = 161; // Four seconds, using the same collision radius as the rock.
        trajectory.positionCount = samples;
        trajectory.SetPosition(0, origin);
        for (int i = 1; i < samples; i++)
        {
            Vector3 point = RockProjectile.Position(origin, velocity, i * RockProjectile.Step);
            if (RockProjectile.Cast(previous, point, transform, out RaycastHit hit))
            {
                trajectory.SetPosition(i, previous + (point - previous).normalized * hit.distance);
                trajectory.positionCount = i + 1;
                break;
            }
            trajectory.SetPosition(i, point);
            previous = point;
        }
    }

    private void Launch()
    {
        Vector3 origin = LaunchOrigin();
        Vector3 velocity = LaunchVelocity();
        GameObject rock = RockProjectile.CopyVisual(inventory.EquippedVisual);
        if (!inventory.TryConsume("roca"))
        {
            Destroy(rock);
            CancelCharge();
            return;
        }
        rock.AddComponent<RockProjectile>().Initialize(origin, velocity, transform, stunSeconds);
        CancelCharge();
    }

    private void CancelCharge()
    {
        charging = false;
        charge = 0f;
        if (trajectory != null) trajectory.enabled = false;
    }

    private void OnDisable()
    {
        CancelCharge();
        waitForRelease = true;
    }

    private void OnDestroy()
    {
        if (trajectory != null) Destroy(trajectory.gameObject);
        if (lineMaterial != null) Destroy(lineMaterial);
    }

    private void OnGUI()
    {
        if (inventory == null || !inventory.GameplayInputAllowed || inventory.objetoEquipado != "roca") return;
        Rect rect = new Rect(Screen.width * 0.5f - 190f, Screen.height - 135f, 380f, 28f);
        GUI.Box(rect, charging ? $"Fuerza: {Charge01:P0} · Suelta para lanzar" : "Mantén clic izquierdo para lanzar la roca");
        if (charging) GUI.Box(new Rect(rect.x, rect.yMax + 3f, rect.width * Charge01, 7f), GUIContent.none);
    }
}
