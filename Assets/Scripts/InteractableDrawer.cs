using System;
using UnityEngine;

/// <summary>
/// Cajón cerrado que requiere la llave del dormitorio.
/// </summary>
public class InteractableDrawer : Interactable
{
    public event Action OnOpened;

    [SerializeField] private string requiredKeyId = VossNoteIds.BedroomKey;
    [SerializeField] private bool consumeKey = true;
    [SerializeField] private Transform drawerVisual;
    [SerializeField] private Vector3 openOffset = new Vector3(0f, 0f, 0.35f);

    private bool opened;

    protected override void Reset()
    {
        base.Reset();
        SetPrompt("[E] Abrir cajón");
    }

    protected override bool OnInteract()
    {
        if (opened)
        {
            return false;
        }

        PlayerInventory inventory = PlayerInventory.Instance;
        if (inventory == null || !inventory.Has(requiredKeyId))
        {
            InventoryPrompt.Show("El cajón está cerrado con llave");
            return false;
        }

        if (consumeKey)
        {
            inventory.TryConsume(requiredKeyId);
        }

        opened = true;
        if (drawerVisual != null)
        {
            drawerVisual.localPosition += openOffset;
        }

        MarkUsed();
        OnOpened?.Invoke();
        return true;
    }
}
