using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ShipConsole : MonoBehaviour
{
    [Header("Referencia a la Nave")]
    [Tooltip("Arrastra aquí el objeto de la nave que tiene el script ShipEngine")]
    public ShipEngine motorNave;

    [Header("Efectos de Sonido (SFX)")]
    public AudioClip soundError;  // Sonido cuando faltan orbes
    public AudioClip soundLaunch; // Sonido al preparar los motores con éxito
    [Range(0f, 1f)]
    public float volumenAudio = 0.7f; // Control de volumen del panel

    private bool jugadorCerca = false;
    public bool PlayerIsNear => jugadorCerca && PlayerInventory2.Instance != null
        && GetComponent<Collider>().bounds.Intersects(PlayerInventory2.Instance.GetComponent<Collider>().bounds);
    private AudioSource audioSource;

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;

        // Configuramos el AudioSource en el propio objeto
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }

    void Update()
    {
        // CharacterController teleportation may skip OnTriggerExit.
        if (jugadorCerca && !PlayerIsNear)
        {
            jugadorCerca = false;
            UIManager.Instance?.OcultarInteraccion(this);
        }
        if (Time.timeScale <= 0f || (UIManager.Instance != null &&
            (UIManager.Instance.IsInventoryOpen || UIManager.Instance.GameplayInputBlocked))) return;
        if (jugadorCerca && !CollectibleItem2.HasFocusedPickup)
            UIManager.Instance?.MostrarInteraccion("[E] Usar consola de la nave", this);
        if (CollectibleItem2.HasFocusedPickup) return;
        if (jugadorCerca && Input.GetKeyDown(KeyCode.E))
        {
            InteractuarConConsola();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            jugadorCerca = true;
            UIManager.Instance.MostrarInteraccion("[E] Usar consola de la nave", this);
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

    private void InteractuarConConsola()
    {
        if (motorNave == null)
        {
            UIManager.Instance.MostrarNotificacion("La consola no tiene conectada la nave en el Inspector.");
            ReproducirSFX(soundError);
            return;
        }

        // CASO 1: Faltan orbes en la nave
        if (motorNave.orbesDepositados < motorNave.orbesNecesarios)
        {
            int faltantes = motorNave.orbesNecesarios - motorNave.orbesDepositados;
            UIManager.Instance.MostrarNotificacion($"SISTEMA: Energía insuficiente. Faltan {faltantes} orbes para poder despegar.");
            
            // Reproduce el audio de error
            ReproducirSFX(soundError);
        }
        // CASO 2: Los orbes están completos pero no se había preparado la nave
        else if (!motorNave.navePreparada)
        {
            motorNave.navePreparada = true;
            UIManager.Instance.MostrarNotificacion("SISTEMA: Motores listos y nave preparada. Ve a la nave para despegar.");
            
            // Reproduce el audio de secuencia de despegue / éxito
            ReproducirSFX(soundLaunch);
        }
        // CASO 3: La nave ya estaba lista previamente
        else
        {
            UIManager.Instance.MostrarNotificacion("SISTEMA: La nave ya está preparada. Sube a la nave.");
            
            // Opcional: Sonido de afirmación si interactúan cuando ya está lista
            ReproducirSFX(soundLaunch);
        }
    }

    private void ReproducirSFX(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip, volumenAudio);
        }
    }
}
