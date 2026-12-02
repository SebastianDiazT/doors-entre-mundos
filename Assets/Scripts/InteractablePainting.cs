using System;
using UnityEngine;

/// <summary>
/// Cuadro al revés: al interactuar se endereza y revela la llave.
/// </summary>
public class InteractablePainting : Interactable
{
    public event Action OnFlipped;

    [SerializeField] private Transform visual;
    [SerializeField] private Vector3 flippedEuler = new Vector3(0f, 0f, 180f);

    private bool flipped;

    protected override void Reset()
    {
        base.Reset();
        SetPrompt("[E] Examinar cuadro");
    }

    private void Awake()
    {
        if (visual == null)
        {
            visual = transform;
        }

        visual.localEulerAngles = flippedEuler;
    }

    protected override bool OnInteract()
    {
        if (flipped)
        {
            return false;
        }

        flipped = true;
        visual.localEulerAngles = Vector3.zero;
        MarkUsed();
        OnFlipped?.Invoke();
        return true;
    }
}
