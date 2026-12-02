using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Presents the existing ship mission without changing inventory or progression.
/// Installed only in the playable main scene, never its additive cinematic copy.
/// </summary>
public sealed class MainMissionPresentation : MonoBehaviour
{
    private ShipEngine engine;
    private UIManager lastUI;
    private string lastTitle;
    private string lastDetail;
    private float nextRefresh;
    private Transform consoleStatus;
    private MeshRenderer[] energyIndicators;
    private TextMeshPro energyLabel;
    private Material emptyMaterial;
    private Material chargedMaterial;
    private int displayedEnergy = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterScenePresentation()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneLoaded += SceneLoaded;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInitialScene()
    {
        Scene scene=SceneManager.GetActiveScene();if(scene.name==SceneNames.LevelMain)SceneLoaded(scene,LoadSceneMode.Single);
    }

    private static void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single || scene.name != SceneNames.LevelMain) return;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.GetComponentInChildren<MainMissionPresentation>(true) != null) return;

        GameObject presentation = new GameObject("Presentacion_Mision");
        SceneManager.MoveGameObjectToScene(presentation, scene);
        presentation.AddComponent<MainMissionPresentation>();
    }

    private void Start()
    {
        engine = FindAnyObjectByType<ShipEngine>();
        if (engine == null)
        {
            enabled = false;
            return;
        }

        ShipConsole console = FindAnyObjectByType<ShipConsole>();
        if (console != null) CreateEnergyStatus(console);
        RefreshObjective();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefresh || engine == null) return;
        nextRefresh = Time.unscaledTime + .2f;
        RefreshObjective();
    }

    private void LateUpdate()
    {
        Camera camera = Camera.main;
        if (consoleStatus != null && camera != null)
            consoleStatus.rotation = Quaternion.Euler(0f, camera.transform.eulerAngles.y, 0f);
    }

    private void RefreshObjective()
    {
        int required = Mathf.Max(1, engine.orbesNecesarios);
        int deposited = Mathf.Clamp(engine.orbesDepositados, 0, required);
        int carried = 0;
        PlayerInventory2 inventory = PlayerInventory2.Instance;
        if (inventory != null) inventory.mochila.TryGetValue("orbe", out carried);

        string title;
        string detail;
        if (engine.navePreparada)
        {
            title = "VUELVE A CASA";
            detail = "Motores preparados. Acércate a la nave y pulsa E para despegar.";
        }
        else if (deposited >= required)
        {
            title = "ENERGÍA COMPLETA";
            detail = "Usa la consola de la nave con E para preparar los motores.";
        }
        else if (deposited + carried >= required)
        {
            title = $"REACTIVAR LA NAVE · {deposited}/{required}";
            detail = $"Vuelve a la nave. Equipa con Q y deposita cada orbe con E. Mochila: {carried}.";
        }
        else
        {
            title = $"REACTIVAR LA NAVE · {deposited}/{required}";
            detail = $"Busca orbes cruzando portales. Mochila: {carried}. Equipa con Q y deposita en la nave con E.";
        }

        UIManager ui = UIManager.Instance;
        if (ui != null && (ui != lastUI || title != lastTitle || detail != lastDetail))
        {
            ui.SetObjective(title, detail);
            lastUI = ui;
            lastTitle = title;
            lastDetail = detail;
        }

        if (deposited != displayedEnergy && energyIndicators != null)
        {
            displayedEnergy = deposited;
            for (int i = 0; i < energyIndicators.Length; i++)
                energyIndicators[i].sharedMaterial = i < deposited ? chargedMaterial : emptyMaterial;
            energyLabel.text = $"ENERGÍA  {deposited}/{required}";
            energyLabel.color = deposited >= required ? new Color(.45f, 1f, .75f) : new Color(.75f, .92f, 1f);
        }
    }

    private void CreateEnergyStatus(ShipConsole console)
    {
        int count = Mathf.Clamp(engine.orbesNecesarios, 1, 8);
        consoleStatus = new GameObject("Estado_Energia_Nave").transform;
        consoleStatus.SetParent(transform, false);
        Collider consoleCollider = console.GetComponent<Collider>();
        Vector3 location = consoleCollider != null
            ? new Vector3(consoleCollider.bounds.center.x, consoleCollider.bounds.max.y + .35f, consoleCollider.bounds.center.z)
            : console.transform.position + Vector3.up * 1.8f;
        consoleStatus.position = location;
        emptyMaterial = new Material(Shader.Find("Standard"));
        emptyMaterial.color = new Color(.14f, .21f, .24f);
        chargedMaterial = new Material(Shader.Find("Standard"));
        chargedMaterial.color = new Color(.2f, .95f, .75f);
        chargedMaterial.EnableKeyword("_EMISSION");
        chargedMaterial.SetColor("_EmissionColor", new Color(.12f, .8f, .55f));

        energyIndicators = new MeshRenderer[count];
        for (int i = 0; i < count; i++)
        {
            GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            indicator.name = $"Carga_{i + 1}";
            indicator.transform.SetParent(consoleStatus, false);
            indicator.transform.localPosition = new Vector3((i - (count - 1) * .5f) * .23f, 0f, 0f);
            indicator.transform.localScale = Vector3.one * .13f;
            Collider collider = indicator.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            energyIndicators[i] = indicator.GetComponent<MeshRenderer>();
            energyIndicators[i].shadowCastingMode = ShadowCastingMode.Off;
            energyIndicators[i].sharedMaterial = emptyMaterial;
        }

        energyLabel = new GameObject("Lectura_Energia").AddComponent<TextMeshPro>();
        energyLabel.transform.SetParent(consoleStatus, false);
        energyLabel.transform.localPosition = new Vector3(0f, .26f, 0f);
        energyLabel.rectTransform.sizeDelta = new Vector2(2.5f, .4f);
        energyLabel.font = TMP_Settings.defaultFontAsset;
        energyLabel.fontSize = 2f;
        energyLabel.alignment = TextAlignmentOptions.Center;
        energyLabel.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    private void OnDestroy()
    {
        if (emptyMaterial != null) Destroy(emptyMaterial);
        if (chargedMaterial != null) Destroy(chargedMaterial);
    }
}
