using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tutorial guiado del Nivel 01. Muestra mensajes contextuales con icono
/// mientras enseña: moverse, mirar, recoger objetos, abrir puertas, cruzar
/// portales y alcanzar la salida. Usa PlayerInventory2 / CollectibleItem2.
/// Cada paso se mantiene en pantalla al menos su minDuration antes de avanzar.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-50)]
public class Level01Tutorial : MonoBehaviour
{
    private enum StepKind
    {
        Move,
        Look,
        Pickup,
        InventoryKey,
        OpenDoor,
        CrossPortal,
        KeyedDoor,
        ReachExit,
        Completed
    }

    [System.Serializable]
    private class StepConfig
    {
        public string message;
        public Texture2D icon;
        [Min(0f)] public float minDuration = 10f;
    }

    private static readonly Dictionary<string, string> Descriptions = new Dictionary<string, string>
    {
        { "portal_core", "Núcleo de energía dimensional. Permite activar portales." },
        { "rusty_key", "Una llave oxidada. Sirve para abrir puertas selladas." },
        { "bedroom_key", "Llave del dormitorio." },
        { "voss_bedroom_key", "Llave del dormitorio." },
        { "orbe", "Orbe de energía. Llévalo hasta el motor de la nave." },
        { "llave", "Una llave antigua. Puede abrir mecanismos o puertas cerradas." },
        { "pizza", "Recupera vida. Cierra la mochila y usa clic izquierdo." },
        { "soda", "Mejora temporalmente tu velocidad. Usa clic izquierdo." },
        { "roca", "Equípala, mantén clic izquierdo para apuntar y cargar fuerza, y suelta para lanzarla. Aturde enemigos y se consume al lanzar." },
    };

    [Header("Referencias")]
    [SerializeField] private LevelObjectiveHint hint;

    [Header("Iconos por paso (opcional)")]
    [SerializeField] private Texture2D iconWasd;
    [SerializeField] private Texture2D iconMouse;
    [SerializeField] private Texture2D iconKeyE;
    [SerializeField] private Texture2D iconKeyQ;
    [SerializeField] private Texture2D iconKeyF;
    [SerializeField] private Texture2D iconOrb;
    [SerializeField] private Texture2D iconDoor;
    [SerializeField] private Texture2D iconPortal;
    [SerializeField] private Texture2D iconKeyedDoor;
    [SerializeField] private Texture2D iconExit;

    [Header("Tiempos")]
    [SerializeField, Min(0.1f)] private float inputThreshold = 0.1f;

    private StepKind currentStep = StepKind.Move;
    private float stepStartTime;
    private bool stepCompleted;

    private void Awake()
    {
        if (hint == null)
        {
            hint = GetComponent<LevelObjectiveHint>();
        }
        if (hint == null)
        {
            hint = FindAnyObjectByType<LevelObjectiveHint>();
        }
    }

    private void OnEnable()
    {
        PlayerInventory2.Changed += OnInventoryChanged;
        PortalTeleport.PlayerTeleported += OnPlayerTeleported;
    }

    private void Start()
    {
        ShowCurrentStep();
    }

    private void OnDisable()
    {
        PlayerInventory2.Changed -= OnInventoryChanged;
        PortalTeleport.PlayerTeleported -= OnPlayerTeleported;
    }

    private void ShowCurrentStep()
    {
        if (hint == null)
        {
            return;
        }

        StepConfig cfg = GetConfig(currentStep);
        if (cfg == null)
        {
            return;
        }

        hint.ShowMessage(cfg.message, cfg.icon, cfg.minDuration);
        stepStartTime = Time.unscaledTime;
        stepCompleted = false;
    }

    private StepConfig GetConfig(StepKind kind)
    {
        switch (kind)
        {
            case StepKind.Move:
                return new StepConfig
                {
                    message = "Bienvenido. Muévete por la sala con W (adelante), A (izquierda), " +
                              "S (atrás) y D (derecha). Shift corre, Ctrl se agacha, Space salta.",
                    icon = iconWasd,
                    minDuration = 5f
                };
            case StepKind.Look:
                return new StepConfig
                {
                    message = "Ahora mira alrededor moviendo el ratón. " +
                              "Apunta al núcleo flotante que brilla en la sala.",
                    icon = iconMouse,
                    minDuration = 5f
                };
            case StepKind.Pickup:
                return new StepConfig
                {
                    message = "Acércate al núcleo flotante y pulsa E para recogerlo. " +
                              "Tu mochila lo guardará.",
                    icon = iconOrb,
                    minDuration = 5f
                };
            case StepKind.InventoryKey:
                return new StepConfig
                {
                    message = "Has recogido el núcleo. Pulsa Q para abrir la mochila y ver lo que llevas.",
                    icon = iconKeyQ,
                    minDuration = 5f
                };
            case StepKind.OpenDoor:
                return new StepConfig
                {
                    message = "Acércate a la puerta del portal y pulsa E para abrirla. " +
                              "Esta puerta no necesita llave: solo ábrela.",
                    icon = iconDoor,
                    minDuration = 5f
                };
            case StepKind.CrossPortal:
                return new StepConfig
                {
                    message = "Camina hacia el portal abierto para teletransportarte a la otra habitación.",
                    icon = iconPortal,
                    minDuration = 5f
                };
            case StepKind.KeyedDoor:
                return new StepConfig
                {
                    message = "Algunas puertas con sello necesitan un objeto de tu mochila (llave). " +
                              "El propio juego te indicará si falta algo al acercarte y pulsar E. " +
                              "También puedes pulsar F para encender tu linterna en zonas oscuras.",
                    icon = iconKeyedDoor,
                    minDuration = 5f
                };
            case StepKind.ReachExit:
                return new StepConfig
                {
                    message = "Casi acabas. Cruza la salida iluminada de color azul, marcada con SALIDA, para comenzar la aventura.",
                    icon = iconExit,
                    minDuration = 5f
                };
            case StepKind.Completed:
                return new StepConfig
                {
                    message = "¡Tutorial completado! Tu nave está a punto de iniciar la aventura.",
                    icon = iconExit,
                    minDuration = 3f
                };
        }
        return null;
    }

    private void Update()
    {
        if (currentStep == StepKind.Completed)
        {
            return;
        }

        // Mientras el paso actual no haya sido avanzado, refrescamos el mensaje
        // cada frame para evitar que el panel se quede vacío.
        KeepCurrentStepVisible();

        if (!MinDurationElapsed())
        {
            return;
        }

        if (stepCompleted)
        {
            return;
        }

        switch (currentStep)
        {
            case StepKind.Move:
                if (DetectMovement())
                {
                    AdvanceTo(StepKind.Look);
                }
                break;

            case StepKind.Look:
                if (DetectMouseMotion())
                {
                    AdvanceTo(StepKind.Pickup);
                }
                break;

            case StepKind.InventoryKey:
                // Remember the completed action even if the backpack was opened
                // before this instruction's minimum reading time elapsed.
                if ((UIManager.Instance != null && UIManager.Instance.IsInventoryOpen)
                    || Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Escape))
                {
                    AdvanceTo(StepKind.OpenDoor);
                }
                break;

            case StepKind.KeyedDoor:
                AdvanceTo(StepKind.ReachExit);
                break;
        }
    }

    private void KeepCurrentStepVisible()
    {
        if (hint == null)
        {
            return;
        }

        StepConfig cfg = GetConfig(currentStep);
        if (cfg == null)
        {
            return;
        }

        // Re-mandamos el mensaje al hint con una duración holgada para que
        // el panel no desaparezca mientras el jugador está aprendiendo el paso.
        // El avance real lo gestiona MinDurationElapsed + condiciones.
        float refreshDuration = Mathf.Max(cfg.minDuration + 5f, 30f);
        hint.ShowMessage(cfg.message, cfg.icon, refreshDuration);
    }

    private bool MinDurationElapsed()
    {
        StepConfig cfg = GetConfig(currentStep);
        float duration = cfg != null ? cfg.minDuration : 0f;
        return Time.unscaledTime - stepStartTime >= duration;
    }

    private void AdvanceTo(StepKind next)
    {
        stepCompleted = true;
        currentStep = next;
        ShowCurrentStep();
    }

    private bool DetectMovement()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        return Mathf.Abs(h) > inputThreshold || Mathf.Abs(v) > inputThreshold;
    }

    private bool DetectMouseMotion()
    {
        float mx = Input.GetAxisRaw("Mouse X");
        float my = Input.GetAxisRaw("Mouse Y");
        return Mathf.Abs(mx) > inputThreshold || Mathf.Abs(my) > inputThreshold;
    }

    public void NotifyItemCollected(string itemId, string displayName, string description)
    {
        if (currentStep == StepKind.Pickup && IsPickupTarget(itemId))
        {
            AdvanceTo(StepKind.InventoryKey);
        }
    }

    private void OnInventoryChanged()
    {
        PlayerInventory2 inv = PlayerInventory2.Instance;
        if (inv == null)
        {
            return;
        }

        foreach (KeyValuePair<string, int> par in inv.mochila)
        {
            string id = par.Key;
            string texto = Descriptions.TryGetValue(id, out string d)
                ? $"Has guardado: {PrettyId(id)}. {d}"
                : $"Guardado: {PrettyId(id)}";
            InventoryPrompt.Show(texto, 4f);

            if (currentStep == StepKind.Pickup && IsPickupTarget(id))
            {
                AdvanceTo(StepKind.InventoryKey);
            }
        }
    }

    private static bool IsPickupTarget(string itemId)
    {
        return itemId == "portal_core" || itemId == "orbe";
    }

    private void OnPlayerTeleported()
    {
        if (currentStep == StepKind.OpenDoor)
        {
            AdvanceTo(StepKind.CrossPortal);
        }
        else if (currentStep == StepKind.CrossPortal)
        {
            AdvanceTo(StepKind.KeyedDoor);
        }
    }

    public void NotifyDoorOpened()
    {
        if (currentStep == StepKind.OpenDoor)
        {
            AdvanceTo(StepKind.CrossPortal);
        }
    }

    public void NotifyDoorRequiresItem(string itemId)
    {
        if (currentStep == StepKind.CrossPortal || currentStep == StepKind.KeyedDoor)
        {
            string label = PrettyId(itemId);
            if (hint != null)
            {
                hint.ShowMessage(
                    $"Esta puerta necesita {label} en tu mochila. " +
                    "Explora la habitación hasta encontrarlo.",
                    iconKeyedDoor,
                    10f);
            }
        }
    }

    public void NotifyReachedExit()
    {
        currentStep = StepKind.Completed;
        if (hint != null)
        {
            hint.ShowMessage("¡Nivel completado!", iconExit, 3f);
        }
    }

    public static string DescribeItem(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
        {
            return string.Empty;
        }

        return Descriptions.TryGetValue(itemId, out string d) ? d : string.Empty;
    }

    private static string PrettyId(string itemId)
    {
        switch (itemId)
        {
            case "portal_core": return "Núcleo del portal";
            case "rusty_key": return "Llave oxidada";
            case "bedroom_key":
            case "voss_bedroom_key": return "Llave del dormitorio";
            case "orbe": return "Orbe de energía";
            case "llave": return "Llave antigua";
            case "pizza": return "Pizza";
            case "soda": return "Soda energizante";
            case "roca": return "Roca";
            default: return itemId;
        }
    }
}
