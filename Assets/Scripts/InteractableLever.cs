using System;
using UnityEngine;

/// <summary>
/// Palanca que abre la jaula del sótano.
/// </summary>
public class InteractableLever : Interactable
{
    public event Action OnPulled;

    [SerializeField] private Transform handle;
    [SerializeField] private Vector3 pulledEuler = new Vector3(0f, 0f, -55f);

    protected override void Reset()
    {
        base.Reset();
        SetPrompt("[E] Tirar de la palanca");
    }

    protected override bool OnInteract()
    {
        if (handle != null)
        {
            handle.localEulerAngles = pulledEuler;
        }

        MarkUsed();
        OnPulled?.Invoke();
        return true;
    }
}
