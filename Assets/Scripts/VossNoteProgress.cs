using System.Collections;
using UnityEngine;

/// <summary>
/// Progreso de los 4 fragmentos: mensajes, nota incompleta, fusión y desbloqueo central.
/// </summary>
[DisallowMultipleComponent]
public class VossNoteProgress : MonoBehaviour
{
    public static VossNoteProgress Instance { get; private set; }

    [Header("Referencias")]
    [SerializeField] private CentralChamberGate centralGate;
    [SerializeField] private GameObject finalPortalRoot;
    [SerializeField] private VossNoteReader noteReader;

    [Header("Estado")]
    [SerializeField] private bool chamberUnlocked;
    [SerializeField] private bool noteAssembled;
    [SerializeField] private bool finalPortalActive;

    public bool ChamberUnlocked => chamberUnlocked;
    public bool NoteAssembled => noteAssembled;
    public bool FinalPortalActive => finalPortalActive;
    public int FragmentCount => CountFragments();

    public void Configure(CentralChamberGate gate, GameObject finalPortal, VossNoteReader reader)
    {
        if (gate != null)
        {
            centralGate = gate;
        }

        if (finalPortal != null)
        {
            finalPortalRoot = finalPortal;
            finalPortalRoot.SetActive(false);
        }

        if (reader != null)
        {
            noteReader = reader;
        }
    }

    private void Awake()
    {
        Instance = this;

        if (centralGate == null)
        {
            centralGate = FindAnyObjectByType<CentralChamberGate>();
        }

        if (noteReader == null)
        {
            noteReader = FindAnyObjectByType<VossNoteReader>();
        }

        if (finalPortalRoot != null)
        {
            finalPortalRoot.SetActive(false);
        }
    }

    private void OnEnable()
    {
        StartCoroutine(BindInventoryWhenReady());
    }

    private void OnDisable()
    {
        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.Changed -= OnInventoryChanged;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private IEnumerator BindInventoryWhenReady()
    {
        while (PlayerInventory.Instance == null)
        {
            yield return null;
        }

        PlayerInventory.Instance.Changed += OnInventoryChanged;
        OnInventoryChanged();
    }

    private void OnInventoryChanged()
    {
        PlayerInventory inventory = PlayerInventory.Instance;
        if (inventory == null || noteAssembled)
        {
            return;
        }

        int count = CountFragments(inventory);

        if (count >= 2 && count < 4 && !inventory.Has(VossNoteIds.IncompleteNote))
        {
            inventory.TryAdd(VossNoteIds.IncompleteNote);
            InventoryPrompt.Show("La nota incompleta aparece... ilegible");
        }

        if (count >= 4)
        {
            StartCoroutine(AssembleNoteRoutine(inventory));
        }
    }

    private IEnumerator AssembleNoteRoutine(PlayerInventory inventory)
    {
        if (noteAssembled)
        {
            yield break;
        }

        noteAssembled = true;
        InventoryPrompt.Show("Los fragmentos se unen solos...");
        yield return new WaitForSeconds(1.1f);

        for (int i = 0; i < VossNoteIds.Fragments.Length; i++)
        {
            inventory.TryConsume(VossNoteIds.Fragments[i]);
        }

        inventory.TryConsume(VossNoteIds.IncompleteNote);
        inventory.TryAdd(VossNoteIds.CompleteNote);

        UnlockChamber();
        InventoryPrompt.Show("Un mecanismo se abre en la sala central");
    }

    public void UnlockChamber()
    {
        chamberUnlocked = true;
        if (centralGate != null)
        {
            centralGate.Unlock();
        }
    }

    public bool TryUseCentralDoor()
    {
        if (chamberUnlocked)
        {
            return true;
        }

        int count = CountFragments();
        if (count <= 0)
        {
            InventoryPrompt.Show("La puerta no responde");
        }
        else if (count < 4)
        {
            InventoryPrompt.Show("Falta algo más...");
        }

        return false;
    }

    public void ActivateFinalPortal()
    {
        if (finalPortalActive)
        {
            return;
        }

        finalPortalActive = true;
        if (finalPortalRoot != null)
        {
            finalPortalRoot.SetActive(true);
        }

        InventoryPrompt.Show("El portal final se activa");
    }

    public static int CountFragments(PlayerInventory inventory = null)
    {
        inventory ??= PlayerInventory.Instance;
        if (inventory == null)
        {
            return 0;
        }

        int count = 0;
        for (int i = 0; i < VossNoteIds.Fragments.Length; i++)
        {
            if (inventory.Has(VossNoteIds.Fragments[i]))
            {
                count++;
            }
        }

        return count;
    }
}
