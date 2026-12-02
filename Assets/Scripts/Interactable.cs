using UnityEngine;

/// <summary>
/// Interacción por proximidad + tecla E. Base para puzzles del Nivel 2.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Interactable : MonoBehaviour
{
    [SerializeField] private string prompt = "[E] Interactuar";
    [SerializeField] private bool oneShot;

    private bool playerNear;
    private bool used;

    public bool PlayerNear => playerNear;
    public bool Used => used;

    protected virtual void Reset()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    protected virtual void Update()
    {
        if (!playerNear || used)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (OnInteract())
            {
                if (oneShot)
                {
                    used = true;
                }

                InventoryPrompt.Hide();
            }
        }
    }

    protected virtual void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || used)
        {
            return;
        }

        playerNear = true;
        InventoryPrompt.Show(GetPrompt());
    }

    protected virtual void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        playerNear = false;
        InventoryPrompt.Hide();
    }

    protected virtual string GetPrompt()
    {
        return prompt;
    }

    /// <returns>true si la interacción tuvo éxito.</returns>
    protected virtual bool OnInteract()
    {
        return true;
    }

    protected void SetPrompt(string text)
    {
        prompt = text;
        if (playerNear && !used)
        {
            InventoryPrompt.Show(prompt);
        }
    }

    protected void MarkUsed()
    {
        used = true;
        playerNear = false;
        InventoryPrompt.Hide();
    }
}
