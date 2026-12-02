using UnityEngine;

/// <summary>
/// Pedestal en la sala central: lee la nota completa y activa el portal final.
/// </summary>
[RequireComponent(typeof(Collider))]
public class VossNoteReader : Interactable
{
    [SerializeField] private bool showFullNoteOverlay = true;

    private bool reading;
    private float hideOverlayAt;

    protected override void Reset()
    {
        base.Reset();
        SetPrompt("[E] Leer la nota del Dr. Voss");
    }

    protected override void Update()
    {
        base.Update();

        if (reading && Input.GetKeyDown(KeyCode.Escape))
        {
            reading = false;
        }
    }

    private void OnGUI()
    {
        if (!showFullNoteOverlay || !reading)
        {
            return;
        }

        if (Time.unscaledTime > hideOverlayAt && hideOverlayAt > 0f)
        {
            // Mantener hasta Escape o nueva interacción.
        }

        float width = Mathf.Min(720f, Screen.width - 48f);
        float height = Mathf.Min(360f, Screen.height - 120f);
        Rect rect = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        Color previous = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.82f);
        GUI.Box(rect, GUIContent.none);
        GUI.color = Color.white;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            wordWrap = true,
            fontSize = 15,
            alignment = TextAnchor.UpperLeft
        };
        style.normal.textColor = new Color(0.92f, 0.88f, 0.75f);

        GUI.Label(new Rect(rect.x + 18f, rect.y + 16f, rect.width - 36f, rect.height - 50f),
            VossNoteIds.FullNoteText,
            style);

        GUIStyle hint = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.LowerRight,
            fontSize = 12
        };
        hint.normal.textColor = new Color(0.7f, 0.7f, 0.7f);
        GUI.Label(rect, "Esc para cerrar", hint);
        GUI.color = previous;
    }

    protected override bool OnInteract()
    {
        PlayerInventory inventory = PlayerInventory.Instance;
        if (inventory == null || !inventory.Has(VossNoteIds.CompleteNote))
        {
            InventoryPrompt.Show("La nota aún no está completa");
            return false;
        }

        reading = true;
        hideOverlayAt = 0f;
        InventoryPrompt.Show("Nota del Dr. Voss");

        if (VossNoteProgress.Instance != null)
        {
            VossNoteProgress.Instance.ActivateFinalPortal();
        }

        return true;
    }
}
