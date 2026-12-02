using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

[System.Serializable]
public class VisualObjeto
{
    public string id;
    public GameObject prefabModelo;
}

public class PlayerInventory2 : MonoBehaviour
{
    public static PlayerInventory2 Instance { get; private set; }
    public static event System.Action Changed;

    [Header("Contenido de la Mochila")]
    public Dictionary<string, int> mochila = new Dictionary<string, int>();

    [Header("Mano Activa")]
    public string objetoEquipado = "";

    [Header("Modelos en Mano (Visuales)")]
    public Transform puntoMano;
    public List<VisualObjeto> modelosVisuales;
    [SerializeField] private Vector3 posicionPrimeraPersona = new Vector3(0.24f, -0.21f, 0.52f);
    [SerializeField, Min(0.05f)] private float duracionEquipar = 0.22f;
    [SerializeField, Min(0.1f)] private float duracionConsumir = 0.48f;

    private GameObject objetoFisicoEnMano;
    private Transform presentationAnchor;
    private PlayerStats stats;
    private UIManager uiManager;
    private Coroutine presentationRoutine;
    private bool usingItem;
    private bool waitForMouseRelease;

    public bool GameplayInputAllowed
    {
        get
        {
            UIManager ui = UIManager.Instance;
            return Time.timeScale > 0f && (stats == null || !stats.IsDead)
                && (ui == null || (!ui.GameplayInputBlocked && !ui.IsInventoryOpen));
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        stats = GetComponent<PlayerStats>();
        if (GetComponent<RockThrowController>() == null) gameObject.AddComponent<RockThrowController>();
    }

    private void Start()
    {
        uiManager = UIManager.Instance;
        Camera playerCamera = GetComponentInChildren<Camera>();
        Transform parent = playerCamera != null ? playerCamera.transform : puntoMano;
        if (parent != null)
        {
            presentationAnchor = new GameObject("Objeto_PrimeraPersona").transform;
            presentationAnchor.SetParent(parent, false);
            presentationAnchor.localPosition = playerCamera != null ? posicionPrimeraPersona : Vector3.zero;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (!GameplayInputAllowed)
        {
            waitForMouseRelease = true;
            return;
        }
        if (waitForMouseRelease)
        {
            if (!Input.GetMouseButton(0)) waitForMouseRelease = false;
            return;
        }
        if (Input.GetMouseButtonDown(0) && !usingItem
            && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
        {
            IntentarUsarObjeto();
        }
    }

    public bool TryAdd(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId)) return false;
        mochila.TryGetValue(itemId, out int amount);
        mochila[itemId] = amount + 1;
        Changed?.Invoke();
        return true;
    }

    public bool Has(string itemId)
    {
        return string.IsNullOrWhiteSpace(itemId)
            || (mochila.TryGetValue(itemId, out int amount) && amount > 0);
    }

    public void EquiparObjeto(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId) || !Has(itemId) || usingItem
            || (stats != null && stats.IsDead)
            || (UIManager.Instance != null && UIManager.Instance.GameplayInputBlocked)) return;
        objetoEquipado = itemId;
        waitForMouseRelease = true;
        RefreshEquippedLabel();
        MostrarModeloEnMano(itemId);
    }

    private void MostrarModeloEnMano(string itemId)
    {
        StopPresentation();
        if (objetoFisicoEnMano != null) Destroy(objetoFisicoEnMano);
        objetoFisicoEnMano = null;
        if (presentationAnchor == null || modelosVisuales == null) return;

        presentationAnchor.localPosition = posicionPrimeraPersona;
        presentationAnchor.localRotation = Quaternion.identity;
        foreach (VisualObjeto visual in modelosVisuales)
        {
            if (visual == null || visual.id != itemId || visual.prefabModelo == null) continue;
            objetoFisicoEnMano = Instantiate(visual.prefabModelo, presentationAnchor);
            Transform model = objetoFisicoEnMano.transform;
            model.localPosition = Vector3.zero;
            model.localRotation = itemId == "pizza" ? Quaternion.Euler(20f, -20f, -10f) : Quaternion.Euler(0f, -15f, -8f);
            PrepareHandVisual(objetoFisicoEnMano);
            FitHandVisual(model, itemId);
            presentationRoutine = StartCoroutine(AnimateEquip());
            break;
        }
    }

    private static void PrepareHandVisual(GameObject model)
    {
        foreach (CollectibleItem2 pickup in model.GetComponentsInChildren<CollectibleItem2>(true)) pickup.enabled = false;
        foreach (Collider collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (Rigidbody body in model.GetComponentsInChildren<Rigidbody>(true))
        {
            if (!body.isKinematic) body.linearVelocity = Vector3.zero;
            body.isKinematic = true;
            body.detectCollisions = false;
        }
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        foreach (Light light in model.GetComponentsInChildren<Light>(true))
        {
            light.range = Mathf.Min(light.range, 0.8f);
            light.intensity = Mathf.Min(light.intensity, 0.35f);
        }
    }

    private static void FitHandVisual(Transform model, string itemId)
    {
        float size = itemId switch
        {
            "soda" => 0.16f,
            "pizza" => 0.23f,
            "orbe" => 0.16f,
            "llave" => 0.17f,
            _ => 0.14f
        };
        if (!TryGetLocalBounds(model, out Bounds bounds)) return;
        float largestAxis = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (largestAxis < 0.0001f) return;
        float scale = size / largestAxis;
        model.localScale *= scale;
        model.localPosition -= bounds.center * scale;
    }

    private static bool TryGetLocalBounds(Transform model, out Bounds bounds)
    {
        bounds = new Bounds();
        bool found = false;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is ParticleSystemRenderer || !renderer.enabled) continue;
            Bounds local = renderer.localBounds;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 point = local.center + Vector3.Scale(local.extents, new Vector3(
                    (corner & 1) == 0 ? -1f : 1f,
                    (corner & 2) == 0 ? -1f : 1f,
                    (corner & 4) == 0 ? -1f : 1f));
                point = model.parent.InverseTransformPoint(renderer.transform.TransformPoint(point));
                if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                else bounds.Encapsulate(point);
            }
        }
        return found;
    }

    private IEnumerator AnimateEquip()
    {
        Vector3 start = posicionPrimeraPersona + new Vector3(0.03f, -0.24f, -0.04f);
        for (float t = 0f; t < duracionEquipar; t += Time.deltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, t / duracionEquipar);
            presentationAnchor.localPosition = Vector3.Lerp(start, posicionPrimeraPersona, progress);
            presentationAnchor.localRotation = Quaternion.Euler(Mathf.Lerp(25f, 0f, progress), 0f, 0f);
            yield return null;
        }
        ResetPresentationPose();
        presentationRoutine = null;
    }

    private void IntentarUsarObjeto()
    {
        if (!GameplayInputAllowed || stats == null || string.IsNullOrEmpty(objetoEquipado)
            || !Has(objetoEquipado) || (objetoEquipado != "pizza" && objetoEquipado != "soda")) return;
        StopPresentation();
        presentationRoutine = StartCoroutine(ConsumeAnimation(objetoEquipado));
    }

    // The projectile copies only meshes and materials, never pickup scripts or colliders.
    public GameObject EquippedVisual => objetoFisicoEnMano;

    private IEnumerator ConsumeAnimation(string itemId)
    {
        usingItem = true;
        bool applied = false;
        for (float t = 0f; t < duracionConsumir; t += Time.deltaTime)
        {
            if (stats.IsDead)
            {
                ResetPresentationPose();
                if (string.IsNullOrEmpty(objetoEquipado) && objetoFisicoEnMano != null)
                {
                    Destroy(objetoFisicoEnMano);
                    objetoFisicoEnMano = null;
                }
                usingItem = false;
                presentationRoutine = null;
                yield break;
            }
            float progress = t / duracionConsumir;
            float motion = Mathf.Sin(progress * Mathf.PI);
            if (presentationAnchor != null)
            {
                presentationAnchor.localPosition = posicionPrimeraPersona + new Vector3(-0.11f, 0.11f, -0.13f) * motion;
                presentationAnchor.localRotation = Quaternion.Euler(itemId == "soda" ? -55f * motion : -20f * motion, 0f, 12f * motion);
                if (applied && string.IsNullOrEmpty(objetoEquipado))
                {
                    float putAway = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, progress));
                    presentationAnchor.localPosition += Vector3.down * (0.3f * putAway);
                }
            }
            if (!applied && progress >= 0.45f)
            {
                applied = true;
                ApplyConsumable(itemId);
            }
            yield return null;
        }
        if (!applied) ApplyConsumable(itemId);
        ResetPresentationPose();
        usingItem = false;
        presentationRoutine = null;
        if (string.IsNullOrEmpty(objetoEquipado) && objetoFisicoEnMano != null)
        {
            Destroy(objetoFisicoEnMano);
            objetoFisicoEnMano = null;
        }
    }

    private void ApplyConsumable(string itemId)
    {
        if (!Has(itemId)) return;
        if (itemId == "pizza") stats.ConsumirPizza();
        else stats.ConsumirSoda(10f, 1.5f);
        RemoveOne(itemId, true);
    }

    public bool TryConsume(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId) || !Has(itemId)) return false;
        RemoveOne(itemId, false);
        return true;
    }

    // Kept synchronous for ShipEngine: one deposit removes exactly one orb.
    public void ConsumirObjetoEquipado()
    {
        if (!string.IsNullOrEmpty(objetoEquipado)) TryConsume(objetoEquipado);
    }

    private void RemoveOne(string itemId, bool keepVisualForAnimation)
    {
        mochila[itemId]--;
        if (mochila[itemId] <= 0)
        {
            mochila.Remove(itemId);
            if (objetoEquipado == itemId)
            {
                objetoEquipado = "";
                if (!keepVisualForAnimation && objetoFisicoEnMano != null)
                {
                    StopPresentation();
                    Destroy(objetoFisicoEnMano);
                    objetoFisicoEnMano = null;
                }
            }
        }
        RefreshEquippedLabel();
        Changed?.Invoke();
    }

    private void RefreshEquippedLabel()
    {
        if (uiManager == null) uiManager = UIManager.Instance;
        uiManager?.ActualizarObjetoEquipado(string.IsNullOrEmpty(objetoEquipado) ? "Nada" : objetoEquipado.ToUpper());
    }

    private void StopPresentation()
    {
        if (presentationRoutine != null) StopCoroutine(presentationRoutine);
        presentationRoutine = null;
        usingItem = false;
        ResetPresentationPose();
    }

    private void ResetPresentationPose()
    {
        if (presentationAnchor == null) return;
        presentationAnchor.localPosition = posicionPrimeraPersona;
        presentationAnchor.localRotation = Quaternion.identity;
    }
}
