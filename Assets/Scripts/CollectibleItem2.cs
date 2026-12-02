using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CollectibleItem2 : MonoBehaviour
{
    [Header("Identidad del Objeto")]
    public string itemId = "id";
    public string displayName = "name";
    [TextArea] public string description = "descripción del objeto, opcional.";

    [Header("Recogida")]
    [SerializeField] private bool requirePressE = true;
    [SerializeField, Min(0.5f)] private float pickupDistance = 2.4f;
    [SerializeField, Range(10f, 90f)] private float pickupViewAngle = 75f;
    [Tooltip("Opcional: contenedor dedicado que desaparece con este objeto. Nunca se elimina el padre automáticamente.")]
    [SerializeField] private GameObject pickupRoot;
    public AudioClip collectSound;
    [SerializeField, Range(0f, 1f)] private float volumenAudio = 1f;

    [Header("Animación")]
    public float bobSpeed = 2f;
    public float bobHeight = 0.1f;
    public float spinSpeed = 50f;

    private static readonly List<CollectibleItem2> availableItems = new List<CollectibleItem2>();
    private static CollectibleItem2 focusedItem;
    private static int interactionFrame = -1;
    private static int pickupInputFrame = -1;
    private Vector3 basePosition;
    private Collider itemCollider;
    private bool collected;

    // Optional moving-pickup challenge. Returning false handles the attempt without collecting.
    public System.Func<PlayerInventory2, bool> CollectionAttempt { get; set; }
    public bool ExternalMotionControlled { get; set; }
    public bool ExternalInteractionControlled { get; set; }
    public bool ProximityCollectionAllowed { get; set; } = true;
    public bool IsCollected => collected;

    public void ResumeIdleMotion()
    {
        basePosition = transform.position;
        ExternalMotionControlled = false;
    }

    public static bool HasFocusedPickup => focusedItem != null || pickupInputFrame == Time.frameCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry()
    {
        availableItems.Clear();
        focusedItem = null;
        interactionFrame = -1;
        pickupInputFrame = -1;
    }

    private void Awake()
    {
        itemCollider = GetComponent<Collider>();
        itemCollider.isTrigger = true;
    }

    private void OnEnable()
    {
        basePosition = transform.position;
        if (!availableItems.Contains(this)) availableItems.Add(this);
    }

    private void OnDisable()
    {
        availableItems.Remove(this);
        if (focusedItem == this) ClearPlayerInteraction();
    }

    private void Update()
    {
        if (collected) return;
        if (!ExternalMotionControlled)
            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        UpdatePlayerInteraction();
    }

    // One selection and one input evaluation per frame, even when several pickups overlap.
    private static void UpdatePlayerInteraction()
    {
        if (interactionFrame == Time.frameCount) return;
        interactionFrame = Time.frameCount;

        PlayerInventory2 inventory = PlayerInventory2.Instance;
        if (inventory == null || !inventory.GameplayInputAllowed)
        {
            ClearPlayerInteraction();
            return;
        }

        Camera camera = inventory.GetComponentInChildren<Camera>();
        if (camera == null) camera = Camera.main;
        if (camera == null)
        {
            ClearPlayerInteraction();
            return;
        }

        CollectibleItem2 nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (CollectibleItem2 item in availableItems)
        {
            if (item == null || item.collected || !item.isActiveAndEnabled || item.ExternalInteractionControlled) continue;
            Vector3 target = item.itemCollider != null ? item.itemCollider.bounds.center : item.transform.position;
            Vector3 offset = target - camera.transform.position;
            float distance = offset.magnitude;
            if (distance > item.pickupDistance || distance >= nearestDistance) continue;
            if (Vector3.Angle(camera.transform.forward, offset) > item.pickupViewAngle) continue;
            if (!item.HasClearReach(camera.transform.position, target, inventory.transform)) continue;
            nearest = item;
            nearestDistance = distance;
        }

        if (focusedItem != nearest)
        {
            ClearPlayerInteraction();
            focusedItem = nearest;
        }

        if (focusedItem == null) return;
        UIManager.Instance?.MostrarInteraccion(
            focusedItem.requirePressE ? $"[E] Recoger {focusedItem.displayName}" : $"Recoger {focusedItem.displayName}",
            focusedItem);

        if (!focusedItem.requirePressE || Input.GetKeyDown(KeyCode.E)) focusedItem.TryCollect();
    }

    private bool HasClearReach(Vector3 origin, Vector3 target, Transform player)
    {
        Vector3 direction = target - origin;
        RaycastHit[] hits = Physics.RaycastAll(origin, direction.normalized, direction.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform = hit.collider.transform;
            if (hitTransform.IsChildOf(player) || hitTransform.IsChildOf(transform)) continue;
            if (pickupRoot != null && hitTransform.IsChildOf(pickupRoot.transform)) continue;
            return false;
        }
        return true;
    }

    public static void ClearPlayerInteraction()
    {
        if (focusedItem != null) UIManager.Instance?.OcultarInteraccion(focusedItem);
        focusedItem = null;
    }

    /// <summary>Automatic challenges reuse the normal inventory award after validating physical reach.</summary>
    public bool TryCollectByProximity(PlayerInventory2 inventory,float distance)
    {
        if(collected||!ProximityCollectionAllowed||!isActiveAndEnabled||inventory==null||inventory!=PlayerInventory2.Instance||!inventory.GameplayInputAllowed)return false;
        Vector3 origin=inventory.transform.position+Vector3.up*.9f;
        Vector3 target=itemCollider!=null?itemCollider.bounds.center:transform.position;
        if((target-origin).sqrMagnitude>distance*distance||!HasClearReach(origin,target,inventory.transform))return false;
        TryCollect();return collected;
    }

    private void TryCollect()
    {
        PlayerInventory2 inventory = PlayerInventory2.Instance;
        if (inventory == null || !inventory.GameplayInputAllowed) return;
        pickupInputFrame = Time.frameCount;
        if (CollectionAttempt != null && !CollectionAttempt(inventory))
        {
            ClearPlayerInteraction();
            return;
        }
        if (!inventory.TryAdd(itemId)) return;
        collected = true;

        if (collectSound != null) AudioSource.PlayClipAtPoint(collectSound, transform.position, volumenAudio);
        bool hasDescription = !string.IsNullOrWhiteSpace(description)
            && description.Trim() != "descripción del objeto, opcional.";
        string text = !hasDescription
            ? $"Has guardado: {displayName} en la mochila."
            : $"Has guardado: {displayName}. {description}";
        ClearPlayerInteraction();
        UIManager.Instance?.MostrarNotificacion(text);
        FindAnyObjectByType<Level01Tutorial>()?.NotifyItemCollected(itemId, displayName, description);

        // A pickup may be directly below the entire level hierarchy. Delete only its explicit owner.
        GameObject objectToRemove = pickupRoot != null && transform.IsChildOf(pickupRoot.transform)
            ? pickupRoot : gameObject;
        objectToRemove.SetActive(false);
        Destroy(objectToRemove);
    }
}
