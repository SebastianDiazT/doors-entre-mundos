using UnityEngine;

/// <summary>
/// Puerta física a la sala central. Bloqueada hasta reunir los 4 fragmentos.
/// </summary>
[RequireComponent(typeof(Collider))]
public class CentralChamberGate : Interactable
{
    [SerializeField] private GameObject blockingCollider;
    [SerializeField] private Transform doorVisual;
    [SerializeField] private Vector3 openLocalOffset = new Vector3(0f, 0f, 2.2f);
    [SerializeField] private float openSpeed = 2.2f;

    private bool unlocked;
    private bool opening;
    private Vector3 closedLocalPos;
    private Vector3 openLocalPos;

    protected override void Reset()
    {
        base.Reset();
        SetPrompt("[E] Puerta de la sala central");
    }

    private void Awake()
    {
        if (doorVisual == null)
        {
            doorVisual = transform;
        }

        closedLocalPos = doorVisual.localPosition;
        openLocalPos = closedLocalPos + openLocalOffset;

        if (blockingCollider == null)
        {
            blockingCollider = gameObject;
        }
    }

    private void LateUpdate()
    {
        if (!opening || doorVisual == null)
        {
            return;
        }

        doorVisual.localPosition = Vector3.MoveTowards(
            doorVisual.localPosition,
            openLocalPos,
            openSpeed * Time.deltaTime);

        if (Vector3.Distance(doorVisual.localPosition, openLocalPos) < 0.01f)
        {
            opening = false;
            if (blockingCollider != null)
            {
                Collider col = blockingCollider.GetComponent<Collider>();
                if (col != null && !col.isTrigger)
                {
                    col.enabled = false;
                }
            }
        }
    }

    public void Unlock()
    {
        unlocked = true;
        SetPrompt("[E] Entrar a la sala central");
    }

    protected override string GetPrompt()
    {
        if (unlocked)
        {
            return "[E] Entrar a la sala central";
        }

        return "[E] Puerta bloqueada";
    }

    protected override bool OnInteract()
    {
        VossNoteProgress progress = VossNoteProgress.Instance;
        if (progress != null && !progress.TryUseCentralDoor())
        {
            return false;
        }

        if (!unlocked && (progress == null || !progress.ChamberUnlocked))
        {
            return false;
        }

        opening = true;
        MarkUsed();
        InventoryPrompt.Show("La sala central se abre");
        return true;
    }
}
