using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pantalla de muerte creada bajo el MainCanvas. Al reaparecer no se recarga
/// la escena: se mantienen nave, inventario y objetos recogidos.
/// </summary>
public class DeathScreenController : MonoBehaviour
{
    private GameObject panel;
    private PlayerStats player;
    private UIManager ui;
    private Behaviour mouseLook;

    public static void ShowFor(PlayerStats stats)
    {
        UIManager manager = stats.uiManager != null ? stats.uiManager : FindAnyObjectByType<UIManager>();
        if (manager == null)
        {
            Debug.LogError("Falta UIManager/MainCanvas para mostrar la pantalla de muerte.");
            return;
        }

        DeathScreenController screen = manager.GetComponent<DeathScreenController>();
        if (screen == null) screen = manager.gameObject.AddComponent<DeathScreenController>();
        screen.Open(stats, manager);
    }

    private void Open(PlayerStats stats, UIManager manager)
    {
        player = stats;
        ui = manager;
        BuildIfNeeded();
        ui.SetGameplayInputBlocked(true);
        mouseLook = player.GetComponentInChildren<MouseLook>();
        if (mouseLook != null) mouseLook.enabled = false;
        panel.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void BuildIfNeeded()
    {
        if (panel != null) return;

        panel = UiObject("PantallaMuerte", transform).gameObject;
        Stretch(panel.GetComponent<RectTransform>());
        Image veil = panel.AddComponent<Image>();
        veil.color = new Color(0.02f, 0.005f, 0.008f, 0.9f);

        RectTransform card = UiObject("TarjetaMuerte", panel.transform);
        card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
        card.sizeDelta = new Vector2(600f, 340f);
        card.gameObject.AddComponent<Image>().color = new Color(.11f, .02f, .035f, .98f);

        Text(card, "HAS MUERTO", 46, new Vector2(0, 105), new Color(1, .3f, .3f));
        Text(card, "Reaparecerás junto a la tienda de campaña.\nTu inventario y el progreso de la nave se conservarán.", 22, new Vector2(0, 28), Color.white);
        Button(card, "REAPARECER", new Vector2(0, -72), Respawn);
        Button(card, "VOLVER AL MENÚ PRINCIPAL", new Vector2(0, -147), ReturnToMenu);
        panel.SetActive(false);
    }

    private void Respawn()
    {
        if (player == null) return;
        Transform point = RespawnPoint.Active != null ? RespawnPoint.Active.transform : FindTent();
        if (point == null)
        {
            Debug.LogWarning("Añade RespawnPoint junto a la tienda para elegir el lugar de reaparición.");
        }
        else
        {
            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            player.transform.SetPositionAndRotation(point.position + point.forward * 2f + Vector3.up * .15f, point.rotation);
            if (controller != null) controller.enabled = true;
        }
        player.Respawn();
        Close();
    }

    private static Transform FindTent()
    {
        foreach (Transform item in FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            string n = item.name.ToLowerInvariant();
            if (n.Contains("tent") || n.Contains("tienda") || n.Contains("camp")) return item;
        }
        return null;
    }

    private void ReturnToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneNames.PrincipalMenu);
    }

    private void Close()
    {
        panel.SetActive(false);
        ui.SetGameplayInputBlocked(false);
        if (mouseLook != null) mouseLook.enabled = true;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private static RectTransform UiObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Text(RectTransform parent, string value, float fontSize, Vector2 position, Color color)
    {
        RectTransform rect = UiObject("Texto", parent);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(540f, 80f);
        rect.anchoredPosition = position;
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
    }

    private static void Button(RectTransform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        RectTransform rect = UiObject(label, parent);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(400f, 54f);
        rect.anchoredPosition = position;
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(.52f, .08f, .12f, 1f);
        UnityEngine.UI.Button button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        Text(rect, label, 20, Vector2.zero, Color.white);
        rect.GetChild(0).GetComponent<TextMeshProUGUI>().raycastTarget = false;
    }
}
