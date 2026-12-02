using UnityEngine;

/// <summary>
/// HUD de mochila + prompts. Se añade al jugador.
/// </summary>
[DisallowMultipleComponent]
public class InventoryHUD : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private bool showBackpackPanel = true;

    private void Awake()
    {
        if (inventory == null)
        {
            inventory = GetComponent<PlayerInventory>();
        }
    }

    private void OnGUI()
    {
        InventoryPrompt.Draw();

        if (!showBackpackPanel || inventory == null)
        {
            return;
        }

        Rect panel = new Rect(16f, 16f, 210f, 28f + inventory.Items.Count * 20f + 10f);
        Color previous = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.Box(panel, GUIContent.none);
        GUI.color = Color.white;

        GUIStyle title = new GUIStyle(GUI.skin.label)
        {
            fontStyle = FontStyle.Bold,
            fontSize = 14
        };
        title.normal.textColor = new Color(0.9f, 0.85f, 0.7f);
        GUI.Label(new Rect(26f, 22f, 190f, 22f), $"Mochila ({inventory.Items.Count}/{inventory.Capacity})", title);

        GUIStyle itemStyle = new GUIStyle(GUI.skin.label) { fontSize = 13 };
        itemStyle.normal.textColor = new Color(0.85f, 0.9f, 0.95f);

        for (int i = 0; i < inventory.Items.Count; i++)
        {
            GUI.Label(new Rect(28f, 46f + i * 20f, 180f, 20f), $"• {Pretty(inventory.Items[i])}", itemStyle);
        }

        GUI.color = previous;
    }

    private static string Pretty(string itemId)
    {
        return itemId switch
        {
            "portal_core" => "Núcleo del portal",
            "rusty_key" => "Llave oxidada",
            VossNoteIds.Fragment1 => "Fragmento 1 (dormitorio)",
            VossNoteIds.Fragment2 => "Fragmento 2 (laboratorio)",
            VossNoteIds.Fragment3 => "Fragmento 3 (biblioteca)",
            VossNoteIds.Fragment4 => "Fragmento 4 (sótano)",
            VossNoteIds.IncompleteNote => "Nota incompleta (ilegible)",
            VossNoteIds.CompleteNote => "Nota del Dr. Voss",
            VossNoteIds.BedroomKey => "Llave del dormitorio",
            _ => itemId
        };
    }
}
