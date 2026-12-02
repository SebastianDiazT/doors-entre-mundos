using UnityEngine;

/// <summary>
/// Libro de estantería. El correcto no tiene título en el lomo.
/// </summary>
public class LibraryBook : Interactable
{
    [SerializeField] private bool isCorrectBook;
    [SerializeField] private string spineTitle = "Diario";
    [SerializeField] private Rigidbody body;

    private LibraryBookPuzzle puzzle;
    private bool dropped;

    public bool IsCorrectBook => isCorrectBook;

    public void Configure(LibraryBookPuzzle owner)
    {
        puzzle = owner;
        CollectibleItem fragment = GetComponentInChildren<CollectibleItem>(true);
        if (fragment != null)
        {
            fragment.SetCollectionEnabled(false);
            fragment.gameObject.SetActive(false);
        }

        if (isCorrectBook)
        {
            SetPrompt("[E] Tomar libro sin título");
        }
        else
        {
            SetPrompt($"[E] Tomar: {spineTitle}");
        }
    }

    protected override void Reset()
    {
        base.Reset();
        SetPrompt("[E] Examinar libro");
    }

    protected override bool OnInteract()
    {
        if (puzzle == null)
        {
            puzzle = GetComponentInParent<LibraryBookPuzzle>();
        }

        puzzle?.NotifyBookTaken(this);
        MarkUsed();
        return true;
    }

    public void ForceDrop()
    {
        if (dropped)
        {
            return;
        }

        dropped = true;
        if (body == null)
        {
            body = gameObject.AddComponent<Rigidbody>();
        }

        body.isKinematic = false;
        body.AddForce(Random.insideUnitSphere * 1.5f + Vector3.down * 2f, ForceMode.Impulse);

        if (isCorrectBook)
        {
            CollectibleItem fragment = GetComponentInChildren<CollectibleItem>(true);
            if (fragment != null)
            {
                fragment.gameObject.SetActive(true);
                fragment.SetCollectionEnabled(true);
            }

            InventoryPrompt.Show("El libro sin título cae... pasos afuera");
        }
    }
}
