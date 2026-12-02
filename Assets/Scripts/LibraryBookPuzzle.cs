using System.Collections;
using UnityEngine;

/// <summary>
/// Biblioteca: nota en mesa, libro sin título = fragmento 3.
/// Si el jugador tarda, caen libros y se oyen pasos.
/// </summary>
public class LibraryBookPuzzle : MonoBehaviour
{
    [SerializeField] private float patienceSeconds = 28f;
    [SerializeField] private LibraryBook[] books;
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private Collider roomTrigger;

    private bool playerInside;
    private float timeInside;
    private bool hauntingStarted;
    private bool solved;
    private int dropIndex;

    private void Awake()
    {
        if (books == null || books.Length == 0)
        {
            books = GetComponentsInChildren<LibraryBook>(true);
        }

        for (int i = 0; i < books.Length; i++)
        {
            if (books[i] != null)
            {
                books[i].Configure(this);
            }
        }

        if (roomTrigger == null)
        {
            roomTrigger = GetComponent<Collider>();
        }

        if (roomTrigger != null)
        {
            roomTrigger.isTrigger = true;
        }

        if (footstepSource == null)
        {
            footstepSource = gameObject.AddComponent<AudioSource>();
            footstepSource.playOnAwake = false;
            footstepSource.spatialBlend = 1f;
            footstepSource.clip = RuntimeAudioFactory.CreateNoiseBurst("library_steps", 0.55f, 0.3f);
        }
    }

    private void Update()
    {
        if (!playerInside || solved || hauntingStarted)
        {
            return;
        }

        timeInside += Time.deltaTime;
        if (timeInside >= patienceSeconds)
        {
            hauntingStarted = true;
            StartCoroutine(HauntingRoutine());
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = false;
        }
    }

    public void NotifyBookTaken(LibraryBook book)
    {
        if (book == null || !book.IsCorrectBook)
        {
            InventoryPrompt.Show("Solo polvo y páginas quemadas");
            return;
        }

        solved = true;
        CollectibleItem fragment = book.GetComponentInChildren<CollectibleItem>(true);
        if (fragment != null)
        {
            fragment.gameObject.SetActive(true);
            fragment.SetCollectionEnabled(true);
        }

        InventoryPrompt.Show("Fragmento 3: el volumen sin título");
    }

    private IEnumerator HauntingRoutine()
    {
        InventoryPrompt.Show("Los libros empiezan a caer...");
        while (!solved && dropIndex < books.Length)
        {
            LibraryBook book = books[dropIndex];
            dropIndex++;

            if (book != null)
            {
                book.ForceDrop();
            }

            yield return new WaitForSeconds(0.85f);
        }

        if (!solved)
        {
            if (footstepSource != null)
            {
                footstepSource.Play();
            }

            InventoryPrompt.Show("Pasos fuera de la puerta...");
        }
    }
}
