using UnityEngine;

/// <summary>
/// Prompt simple de interacción / recogida.
/// </summary>
public static class InventoryPrompt
{
    private static string message;
    private static float hideAt;

    public static void Show(string text, float duration = 2.2f)
    {
        message = text;
        hideAt = Time.unscaledTime + duration;
    }

    public static void Hide()
    {
        message = null;
        hideAt = 0f;
    }

    public static void Draw()
    {
        if (string.IsNullOrEmpty(message) || Time.unscaledTime > hideAt ||
            (UIManager.Instance != null && (UIManager.Instance.IsInventoryOpen || UIManager.Instance.GameplayInputBlocked)))
        {
            return;
        }

        float width = Mathf.Min(520f, Screen.width - 40f);
        Rect rect = new Rect((Screen.width - width) * 0.5f, Screen.height - 84f, width, 42f);

        Color previous = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.Box(rect, GUIContent.none);
        GUI.color = Color.white;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 16,
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = new Color(0.95f, 0.9f, 0.75f);
        GUI.Label(rect, message, style);
        GUI.color = previous;
    }
}
