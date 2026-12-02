using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Collider))]
public class BedInteraction : MonoBehaviour
{
    [Header("Configuración de Curación")]
    public float cantidadCuracion = 100f; // Curamos "mucho" para topar con el límite
    public float limiteCuracion = 0.75f; // Límite estricto del 75% de vida máxima
    
    [Header("Configuración Visual")]
    public CanvasGroup fadeGroup; // Arrastra aquí el panel Fade_Descanso
    public float velocidadFade = 1.5f; // Qué tan rápido se pone en negro
    public float tiempoPantallaNegra = 3f; // Segundos leyendo el texto

    private bool jugadorCerca = false;
    private bool descansando = false;
    private PlayerStats statsJugador;

    [Header("Efectos de Sonido (SFX)")]
    public AudioClip sleep;
    [Range(0f, 1f)]
    public float volumenAudio = 0.5f; // Control de volumen (0 = Silencio, 1 = Máximo)
    public bool recortarAudioAlDespertar = true; // Si es true, apaga el audio suavemente al salir del negro

    private AudioSource audioSource;

    void Start()
    {
        // Aseguramos que el collider sea un Trigger
        GetComponent<Collider>().isTrigger = true;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        if (fadeGroup != null) 
        {
            fadeGroup.alpha = 0f;
        }
    }

    void Update()
    {
        // Detectar si el jugador está cerca, no está descansando ya, y pulsa la E
        if (jugadorCerca && !descansando && Input.GetKeyDown(KeyCode.E))
        {
            // Ocultamos el mensaje de la UI inmediatamente al presionar la tecla
            UIManager.Instance.OcultarInteraccion();
            StartCoroutine(RutinaDescanso());
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !descansando)
        {
            jugadorCerca = true;
            statsJugador = other.GetComponent<PlayerStats>();
            
            UIManager.Instance.MostrarInteraccion("[E] para descansar");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            jugadorCerca = false;
            statsJugador = null;
            UIManager.Instance.OcultarInteraccion();
        }
    }

    private IEnumerator RutinaDescanso()
    {
        descansando = true;

        // 1. Reproducir audio con volumen personalizado
        if (audioSource != null && sleep != null)
        {
            audioSource.clip = sleep;
            audioSource.volume = volumenAudio;
            audioSource.Play();
        }

        // Bloquear movimiento
        PlayerMovement movimiento = statsJugador != null ? statsJugador.GetComponent<PlayerMovement>() : null;
        if (movimiento != null) movimiento.enabled = false;

        // 2. FADE IN (Oscurecer la pantalla poco a poco)
        while (fadeGroup.alpha < 1f)
        {
            fadeGroup.alpha += Time.deltaTime * velocidadFade;
            yield return null;
        }
        fadeGroup.alpha = 1f;

        // 3. APLICAR CURACIÓN, ESTAMINA Y AVANZAR EL TIEMPO
        if (statsJugador != null)
        {
            statsJugador.Heal(cantidadCuracion, limiteCuracion);
            statsJugador.currentStamina = statsJugador.maxStamina;
            statsJugador.isExhausted = false;
            statsJugador.UpdateUI();

            if (DayNightCycle.Instance != null)
            {
                DayNightCycle.Instance.AdelantarHora(8f);
            }
            
            UIManager.Instance.MostrarNotificacion("Has descansado y tu salud ha sido restaurada (75%).");
        }

        // 4. Esperar con la pantalla negra
        yield return new WaitForSeconds(tiempoPantallaNegra);

        // 5. FADE OUT (Volver al juego) + Reducir el volumen del audio gradualmente si sigue sonando
        while (fadeGroup.alpha > 0f)
        {
            float delta = Time.deltaTime * velocidadFade;
            fadeGroup.alpha -= delta;

            // Si el audio aún suena, bajamos su volumen al mismo ritmo que la pantalla se aclara
            if (recortarAudioAlDespertar && audioSource != null && audioSource.isPlaying)
            {
                audioSource.volume = Mathf.MoveTowards(audioSource.volume, 0f, delta * volumenAudio);
            }

            yield return null;
        }
        fadeGroup.alpha = 0f;

        // Detenemos el audio por completo al despertar
        if (audioSource != null)
        {
            audioSource.Stop();
        }

        // 6. Devolver el control al jugador
        if (movimiento != null) movimiento.enabled = true;
        
        descansando = false;
    }
}