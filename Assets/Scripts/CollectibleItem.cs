using UnityEngine;

/// <summary>
/// Objeto del mundo que se recoge con E y va a la mochila.
/// </summary>
[RequireComponent(typeof(Collider))]
public class CollectibleItem : MonoBehaviour
{
    [Header("Identidad")]
    [SerializeField] private string itemId = "portal_core";
    [SerializeField] private string displayName = "Núcleo del portal";
    [SerializeField, TextArea] private string description = "Núcleo de energía dimensional. Permite activar portales.";

    [Header("Recogida")]
    [SerializeField] private bool requirePressE = true;
    [SerializeField] private bool collectionEnabled = true;
    [SerializeField] private float bobSpeed = 1.6f;
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float spinSpeed = 55f;

    private bool playerNear;
    private Vector3 basePosition;
    private bool collected;

    public string ItemId => itemId;
    public string DisplayName => displayName;
    public bool CollectionEnabled => collectionEnabled;

    public void Configure(string id, string name)
    {
        itemId = id;
        displayName = name;
    }

    public void SetCollectionEnabled(bool enabled)
    {
        collectionEnabled = enabled;
        if (!enabled)
        {
            playerNear = false;
        }
    }

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void Awake()
    {
        basePosition = transform.position;
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Update()
    {
        if (collected || !collectionEnabled)
        {
            return;
        }

        transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        if (!playerNear || !requirePressE)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            TryCollect();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || collected || !collectionEnabled)
        {
            return;
        }

        playerNear = true;
        InventoryPrompt.Show($"[E] Recoger {displayName}");

        if (!requirePressE)
        {
            TryCollect();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        playerNear = false;
        InventoryPrompt.Hide();
    }

    private void TryCollect()
    {
        if (!collectionEnabled || collected)
        {
            return;
        }

        PlayerInventory inventory = PlayerInventory.Instance;
        if (inventory == null)
        {
            inventory = FindAnyObjectByType<PlayerInventory>();
        }

        if (inventory == null)
        {
            Debug.LogWarning("No hay PlayerInventory en el jugador.", this);
            return;
        }

        if (!inventory.TryAdd(itemId))
        {
            InventoryPrompt.Show("Mochila llena");
            return;
        }

        collected = true;
        if (!string.IsNullOrEmpty(description))
        {
            InventoryPrompt.Show($"Has recogido: {displayName}. {description}", 4f);
        }
        else
        {
            InventoryPrompt.Show($"Guardado: {displayName}", 2.2f);
        }
        Destroy(gameObject);
    }

    private void OnEnable()
    {
        basePosition = transform.position;
    }
}
