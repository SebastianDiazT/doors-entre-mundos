using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class ShipEngine : MonoBehaviour
{
    [Header("Configuración de Energía")]
    public int orbesNecesarios = 6;
    public int orbesDepositados = 0;
    
    [HideInInspector]
    public bool navePreparada = false; // La consola cambiará esto a true

    [Header("Efectos de Sonido (SFX)")]
    [SerializeField] private AudioClip soundOrbInserted; // Audio al insertar un orbe
    [SerializeField, Range(0f, 1f)] private float volumenAudioOrbe = 0.8f;
    [SerializeField] private AudioClip audioGameCompleted; // Audio al salir la pantalla de FIN
    [SerializeField, Range(0f, 1f)] private float volumenGameCompleted = 1f;

    [Header("Viaje (Carga de Nivel)")]
    public string nombreSiguienteEscena = "Nivel_1";

    [Header("Secuencia de Despegue")]
    [SerializeField] private Animator animadorCohete;
    [SerializeField] private GameObject[] efectosDespegue;
    [SerializeField] private AudioSource audioDespegue;
    [SerializeField] private Camera camaraDespegue;
    [SerializeField, Min(0.1f)] private float duracionDespegue = 6f;
    [SerializeField, Min(0f)] private float duracionPantallaFinal = 3f;
    [SerializeField] private string triggerDespegue = "Launch";

    private bool jugadorCerca = false;
    private bool despegando;
    private bool mostrarFinal;
    private AudioSource audioSourceSFX;
    private ShipConsole shipConsole;

    private string InteractionPrompt => navePreparada ? "[E] Despegar"
        : orbesDepositados >= orbesNecesarios ? "Energía completa · usa la consola de la nave"
        : "[E] Depositar orbe equipado  ·  [Q] Mochila";

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;
        shipConsole = FindAnyObjectByType<ShipConsole>();

        // Configuramos AudioSource para efectos secundarios (ej: insertar orbe, pantalla final)
        audioSourceSFX = GetComponent<AudioSource>();
        if (audioSourceSFX == null)
        {
            audioSourceSFX = gameObject.AddComponent<AudioSource>();
        }

        if (efectosDespegue == null)
        {
            return;
        }

        foreach (GameObject efecto in efectosDespegue)
        {
            if (efecto != null)
            {
                efecto.SetActive(false);
            }
        }
    }

    void Update()
    {
        if (jugadorCerca && (PlayerInventory2.Instance == null ||
            !GetComponent<Collider>().bounds.Intersects(PlayerInventory2.Instance.GetComponent<Collider>().bounds)))
        {
            jugadorCerca = false;
            UIManager.Instance?.OcultarInteraccion(this);
        }
        if (Time.timeScale <= 0f || (UIManager.Instance != null &&
            (UIManager.Instance.IsInventoryOpen || UIManager.Instance.GameplayInputBlocked))) return;
        // The console overlaps the ship trigger. A single E must only prepare
        // the engines there; the player returns to the ship to launch.
        if (shipConsole != null && shipConsole.PlayerIsNear)
        {
            UIManager.Instance?.OcultarInteraccion(this);
            return;
        }
        if (jugadorCerca && !despegando && !CollectibleItem2.HasFocusedPickup)
            UIManager.Instance?.MostrarInteraccion(InteractionPrompt, this);
        if (CollectibleItem2.HasFocusedPickup) return;
        if (!despegando && jugadorCerca && Input.GetKeyDown(KeyCode.E))
        {
            if (navePreparada)
            {
                Despegar();
            }
            else
            {
                IntentarDepositarOrbe();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            jugadorCerca = true;
            UIManager.Instance.MostrarInteraccion(InteractionPrompt, this);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) 
        {
            jugadorCerca = false;
            UIManager.Instance.OcultarInteraccion(this);
        }
    }

    private void IntentarDepositarOrbe()
    {
        if (orbesDepositados >= orbesNecesarios)
        {
            UIManager.Instance.MostrarNotificacion("Energía completa. Usa la consola para preparar la nave.");
            return;
        }
        PlayerInventory2 inv = PlayerInventory2.Instance;

        // Comprobamos si el jugador tiene físicamente el orbe equipado en su mano
        if (inv != null && inv.objetoEquipado == "orbe")
        {
            orbesDepositados++;
            inv.ConsumirObjetoEquipado(); // Quitamos el orbe de la mano y la mochila
            
            // Reproducir sonido al insertar el orbe
            ReproducirSFX(soundOrbInserted, volumenAudioOrbe);

            UIManager.Instance.MostrarNotificacion($"Has insertado un orbe. Progreso: {orbesDepositados}/{orbesNecesarios}");

            if (orbesDepositados >= orbesNecesarios)
            {
                UIManager.Instance.MostrarNotificacion("Tanque de energía lleno. Ve a la consola para preparar la nave.");
            }
        }
        else
        {
            UIManager.Instance.MostrarNotificacion("No tienes un orbe en la mano. Abre tu mochila (Q) y equípalo primero.");
        }
    }

    private void Despegar()
    {
        IniciarDespegue();
    }

    public void IniciarDespegue()
    {
        if (!navePreparada || orbesDepositados<orbesNecesarios || despegando)
        {
            return;
        }

        StartCoroutine(SecuenciaDespegue());
    }

    private IEnumerator SecuenciaDespegue()
    {
        despegando = true;
        jugadorCerca = false;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.OcultarInteraccion();
            UIManager.Instance.MostrarNotificacion("¡Iniciando secuencia de despegue!");
        }

        Time.timeScale = 1f;
        ActivarCamaraDespegue();
        OcultarInterfazYAbordarJugador();
        WorldRegionEnvironment.Instance?.ShowLandingSiteOnly();

        Collider trigger = GetComponent<Collider>();
        if (trigger != null)
        {
            trigger.enabled = false;
        }

        if (efectosDespegue != null)
        {
            foreach (GameObject efecto in efectosDespegue)
            {
                if (efecto != null)
                {
                    efecto.SetActive(true);
                }
            }
        }

        if (audioDespegue != null)
        {
            audioDespegue.Play();
        }

        if (animadorCohete != null)
        {
            animadorCohete.SetTrigger(triggerDespegue);
        }
        else
        {
            Debug.LogWarning("ShipEngine: falta asignar el Animator del cohete.", this);
        }

        // Espera los segundos del viaje/despegue
        yield return new WaitForSeconds(duracionDespegue);

        // Muestra la pantalla negra final y reproduce la música/audio de FIN
        mostrarFinal = true;
        ReproducirSFX(audioGameCompleted, volumenGameCompleted);

        yield return new WaitForSecondsRealtime(duracionPantallaFinal);

        if (string.IsNullOrWhiteSpace(nombreSiguienteEscena))
        {
            yield break;
        }

        if (!Application.CanStreamedLevelBeLoaded(nombreSiguienteEscena))
        {
            Debug.LogError(
                $"ShipEngine: la escena '{nombreSiguienteEscena}' no está en Build Settings.",
                this);
            yield break;
        }

        SceneManager.LoadScene(nombreSiguienteEscena);
    }

    private void ActivarCamaraDespegue()
    {
        if (camaraDespegue == null)
        {
            Debug.LogWarning("ShipEngine: falta asignar la cámara de despegue.", this);
            return;
        }

        Camera[] cameras = FindObjectsByType<Camera>();

        foreach (Camera sceneCamera in cameras)
        {
            if (sceneCamera == null || sceneCamera == camaraDespegue)
            {
                continue;
            }

            sceneCamera.enabled = false;
            AudioListener listener = sceneCamera.GetComponent<AudioListener>();
            if (listener != null)
            {
                listener.enabled = false;
            }
        }

        camaraDespegue.gameObject.SetActive(true);
        camaraDespegue.enabled = true;

        AudioListener launchListener = camaraDespegue.GetComponent<AudioListener>();
        if (launchListener != null)
        {
            launchListener.enabled = true;
        }
    }

    private static void OcultarInterfazYAbordarJugador()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);

        foreach (Canvas canvas in canvases)
        {
            if (canvas != null)
            {
                canvas.enabled = false;
            }
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        GameObject player = null;
        try
        {
            player = GameObject.FindGameObjectWithTag("Player");
        }
        catch (UnityException)
        {
            // El proyecto puede no tener definido el tag Player.
        }

        if (player != null)
        {
            Destroy(player);
        }
    }

    private void ReproducirSFX(AudioClip clip, float volumen)
    {
        if (audioSourceSFX != null && clip != null)
        {
            audioSourceSFX.PlayOneShot(clip, volumen);
        }
    }

    private void OnGUI()
    {
        if (!mostrarFinal)
        {
            return;
        }

        Color previousColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.78f);
        GUI.DrawTexture(
            new Rect(0f, 0f, Screen.width, Screen.height),
            Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUIStyle title = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Screen.height / 9, 42, 96),
            fontStyle = FontStyle.Bold
        };
        title.normal.textColor = Color.white;

        GUIStyle subtitle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Screen.height / 28, 20, 40)
        };
        subtitle.normal.textColor = new Color(0.75f, 0.85f, 1f);

        GUI.Label(
            new Rect(0f, Screen.height * 0.32f, Screen.width, Screen.height * 0.2f),
            "FIN",
            title);
        GUI.Label(
            new Rect(0f, Screen.height * 0.52f, Screen.width, Screen.height * 0.1f),
            "Gracias por jugar",
            subtitle);

        GUI.color = previousColor;
    }
}
