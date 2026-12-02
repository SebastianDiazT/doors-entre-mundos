using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Hide the decorative card when its message is hidden, without disabling the updater.</summary>
public class HudMessageCard : MonoBehaviour
{
    public TextMeshProUGUI message;
    private Graphic background;

    private void Awake() => background = GetComponent<Graphic>();

    private void LateUpdate()
    {
        bool visible = message != null && message.gameObject.activeSelf && !string.IsNullOrEmpty(message.text);
        if (background != null) background.enabled = visible;
    }
}
