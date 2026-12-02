using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Panel superior que muestra el objetivo/tutorial del nivel.
/// Permite mensajes con icono y altura dinámica del panel.
/// </summary>
public class LevelObjectiveHint : MonoBehaviour
{
    public static LevelObjectiveHint Instance { get; private set; }

    [SerializeField, TextArea] private string fallbackMessage =
        "Abre la puerta (E), cruza el portal y llega a la salida.";

    [SerializeField, Min(0.5f)] private float defaultDuration = 8f;

    [Header("Estilo")]
    [SerializeField] private Color panelColor = new Color(0f, 0f, 0f, 0.72f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color hintColor = new Color(0.85f, 0.78f, 0.55f, 0.9f);
    [SerializeField] private int fontSize = 18;
    [SerializeField, Min(48f)] private float iconSize = 72f;
    [SerializeField, Min(8f)] private float iconPadding = 14f;

    private readonly Queue<string> steps = new Queue<string>();
    private string currentMessage;
    private Texture2D currentIcon;
    private float hideAt;
    private bool hasQueuedSteps;

    public bool HasQueuedSteps => hasQueuedSteps || steps.Count > 0;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(this);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        // El tutorial puede haber establecido ya un mensaje en OnEnable.
        // Solo usamos fallbackMessage si todavía no hay nada que mostrar.
        if (string.IsNullOrEmpty(currentMessage) && !string.IsNullOrEmpty(fallbackMessage))
        {
            currentMessage = fallbackMessage;
            hideAt = Time.unscaledTime + defaultDuration;
        }
    }

    public void ShowMessage(string message, float duration = -1f)
    {
        ShowMessage(message, null, duration);
    }

    public void ShowMessage(string message, Texture2D icon, float duration = -1f)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        currentMessage = message;
        currentIcon = icon;
        hideAt = Time.unscaledTime + (duration > 0f ? duration : defaultDuration);
    }

    public void EnqueueStep(string message, Texture2D icon = null)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        steps.Enqueue(message);
        hasQueuedSteps = true;

        if (string.IsNullOrEmpty(currentMessage) || Time.unscaledTime > hideAt)
        {
            AdvanceStep();
        }
    }

    public void EnqueueSteps(IEnumerable<string> messages)
    {
        if (messages == null)
        {
            return;
        }

        foreach (string m in messages)
        {
            if (!string.IsNullOrWhiteSpace(m))
            {
                steps.Enqueue(m);
                hasQueuedSteps = true;
            }
        }

        if (string.IsNullOrEmpty(currentMessage) || Time.unscaledTime > hideAt)
        {
            AdvanceStep();
        }
    }

    public void AdvanceStep()
    {
        if (steps.Count == 0)
        {
            currentMessage = null;
            currentIcon = null;
            hideAt = 0f;
            hasQueuedSteps = false;
            return;
        }

        currentMessage = steps.Dequeue();
        currentIcon = null;
        hideAt = Time.unscaledTime + defaultDuration;
        hasQueuedSteps = steps.Count > 0;
    }

    public void AdvanceStep(string message, Texture2D icon)
    {
        currentMessage = message;
        currentIcon = icon;
        hideAt = Time.unscaledTime + defaultDuration;
    }

    public void ClearSteps()
    {
        steps.Clear();
        currentMessage = null;
        currentIcon = null;
        hideAt = 0f;
        hasQueuedSteps = false;
    }

    private void OnGUI()
    {
        if (Time.unscaledTime > hideAt || string.IsNullOrEmpty(currentMessage) ||
            (UIManager.Instance != null && (UIManager.Instance.IsInventoryOpen || UIManager.Instance.GameplayInputBlocked)))
        {
            return;
        }

        float scale = Mathf.Clamp(Screen.height / 900f, 0.75f, 1.2f);
        float padding = Mathf.Clamp(iconPadding, 12f, 20f) * scale;
        bool hasIcon = currentIcon != null;
        float iconW = hasIcon ? Mathf.Clamp(iconSize, 48f, 72f) * 0.72f * scale : 0f;
        // Vitals occupy the upper left. Instructions stay in a separate upper-right lane.
        float width = Mathf.Min(650f * scale, Screen.width * 0.56f);
        float textWidth = width - padding * 2f - (hasIcon ? iconW + padding : 0f);
        float textHeight = MeasureHeight(currentMessage, textWidth);
        float height = Mathf.Max(iconW, textHeight + 23f * scale) + padding * 2f;
        Rect safe = Screen.safeArea;
        Rect rect = new Rect(safe.xMax - width - 24f * scale,
            Screen.height - safe.yMax + 24f * scale, width, height);

        Color previous = GUI.color;
        GUI.color = panelColor;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = new Color(0.2f, 0.82f, 0.88f);
        GUI.DrawTexture(new Rect(rect.x, rect.y, 3f * scale, rect.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (hasIcon)
        {
            float iconX = rect.x + padding;
            float iconY = rect.y + (rect.height - iconW) * 0.5f;
            Rect iconRect = new Rect(iconX, iconY, iconW, iconW);
            GUI.DrawTexture(iconRect, currentIcon, ScaleMode.ScaleToFit);
        }

        Rect textRect;
        if (hasIcon)
        {
            textRect = new Rect(
                rect.x + padding + iconW + padding,
                rect.y + padding + 23f * scale,
                textWidth,
                textHeight);
        }
        else
        {
            textRect = new Rect(
                rect.x + padding,
                rect.y + padding + 23f * scale,
                textWidth,
                textHeight);
        }

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = Mathf.RoundToInt(fontSize * scale),
            wordWrap = true
        };
        style.normal.textColor = textColor;
        GUIStyle heading = new GUIStyle(style) { fontSize = Mathf.RoundToInt(11f * scale), fontStyle = FontStyle.Bold };
        heading.normal.textColor = new Color(0.3f, 0.86f, 0.93f);
        GUI.Label(new Rect(textRect.x, rect.y + padding, textWidth, 20f * scale), "ENTRENAMIENTO  /  EXPLORACIÓN", heading);
        GUI.Label(textRect, currentMessage, style);

        if (steps.Count > 0)
        {
            GUIStyle hintStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleRight,
                fontSize = Mathf.RoundToInt(11f * scale),
                fontStyle = FontStyle.Bold
            };
            hintStyle.normal.textColor = hintColor;
            Rect hintRect = new Rect(
                rect.x + rect.width - 170f,
                rect.y + rect.height - 18f,
                160f, 16f);
            GUI.Label(hintRect, $"siguiente: {steps.Count}", hintStyle);
        }

        GUI.color = previous;
    }

    private float MeasureHeight(string text, float width)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(fontSize * Mathf.Clamp(Screen.height / 900f, 0.75f, 1.2f)),
            wordWrap = true
        };
        return style.CalcHeight(new GUIContent(text), width);
    }
}
