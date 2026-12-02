using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Inventario del jugador (mochila). Los niveles colocan CollectibleItem; las puertas piden IDs.
/// </summary>
[DisallowMultipleComponent]
public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Instance { get; private set; }

    public event Action Changed;

    [SerializeField, Min(1)] private int capacity = 12;
    [SerializeField] private List<string> items = new List<string>();

    public int Capacity => capacity;
    public IReadOnlyList<string> Items => items;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool Has(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return true;
        }

        return items.Contains(itemId);
    }

    public bool CanAdd()
    {
        return items.Count < capacity;
    }

    public bool TryAdd(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId) || items.Contains(itemId) || !CanAdd())
        {
            return false;
        }

        items.Add(itemId);
        Changed?.Invoke();
        return true;
    }

    public bool TryConsume(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return true;
        }

        if (!items.Remove(itemId))
        {
            return false;
        }

        Changed?.Invoke();
        return true;
    }
}
