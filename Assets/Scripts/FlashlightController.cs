using UnityEngine;

public class FlashlightController : MonoBehaviour
{
    [Header("Configuración de Linterna")]
    [Tooltip("Arrastra aquí el objeto Linterna_Luz que creaste dentro de la cámara")]
    public Light focoLinterna;
    public KeyCode teclaEncendido = KeyCode.F;
    public bool empiezaEncendida = false;

    [Header("Audio (Opcional)")]
    private AudioSource audioSourceLinterna;
    public AudioClip sonidoClic;

    void Start()
    {
        audioSourceLinterna = gameObject.AddComponent<AudioSource>();
        audioSourceLinterna.playOnAwake = false;
        audioSourceLinterna.spatialBlend = 0f; // Sonido 2D
        if (audioSourceLinterna == null)
        {
            audioSourceLinterna = gameObject.AddComponent<AudioSource>();
        }
        
        // Configuramos el estado inicial de la luz
        if (focoLinterna != null)
        {
            focoLinterna.enabled = empiezaEncendida;
        }
        else
        {
            Debug.LogWarning("Falta asignar la Linterna_Luz en el FlashlightController.");
        }
    }

    void Update()
    {
        // Solo podemos encender/apagar si el juego no está en pausa (inventario cerrado)
        if (Time.timeScale > 0f && Input.GetKeyDown(teclaEncendido))
        {
            ToggleLinterna();
        }
    }

    private void ToggleLinterna()
    {
        if (focoLinterna != null)
        {
            // Invertimos el estado (si está apagada se enciende, y viceversa)
            focoLinterna.enabled = !focoLinterna.enabled;

            // Si le pusimos un sonido de "Clic", lo reproduce
            if (audioSourceLinterna != null && sonidoClic != null)
            {
                audioSourceLinterna.PlayOneShot(sonidoClic);
            }
        }
    }
}