using System.Collections;
using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    public static DayNightCycle Instance;

    [Header("Configuracion de tiempo")]
    public float duracionDiaEnSegundos = 720f;
    [Range(0, 24)] public float horaActual = 8f;

    [Header("Referencias de luz")]
    public Light luzSol;
    public Gradient colorSol;
    public Gradient colorLuzAmbiental;

    [Header("Audio ambiental")]
    public AudioSource audioSource;
    public AudioClip dia;
    public AudioClip noche;
    [SerializeField, Range(0f, 1f)] private float volumenAmbiental = .55f;
    [SerializeField, Min(.1f)] private float duracionTransicionAudio = 2f;

    [Header("Ajustes de luz")]
    public float intensidadSolMax = 1.2f;
    public float intensidadSolMin = .05f;

    private AudioSource segundoAudioSource;
    private AudioSource fuenteActiva;
    private Coroutine transicionAudio;
    private bool? reproduciendoDia;
    private int displayedMinute=-1;
    public bool InteriorAmbienceActive {get;private set;}
    public void SetInteriorAmbience(bool active)
    {
        InteriorAmbienceActive=active;
        if(audioSource!=null)audioSource.mute=active;
        if(segundoAudioSource!=null)segundoAudioSource.mute=active;
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
        PrepararAudioAmbiental();
    }

    private void Update()
    {
        horaActual += Time.deltaTime / duracionDiaEnSegundos * 24f;
        if (horaActual >= 24f) horaActual = 0f;

        float normalizado = horaActual / 24f;
        bool esDia = horaActual >= 6f && horaActual <= 18f;
        if (luzSol != null)
        {
            luzSol.transform.rotation = Quaternion.Euler(normalizado * 360f - 90f, 170f, 0f);
            luzSol.color = colorSol.Evaluate(normalizado);
            luzSol.intensity = esDia ? intensidadSolMax : intensidadSolMin;
        }
        RenderSettings.ambientLight = colorLuzAmbiental.Evaluate(normalizado);
        CambiarAmbiente(esDia);

        int minute=Mathf.FloorToInt(horaActual*60f);
        if(UIManager.Instance!=null&&minute!=displayedMinute){displayedMinute=minute;UIManager.Instance.ActualizarRelojUI(ObtenerHoraFormateada());}
    }

    public string ObtenerHoraFormateada()
    {
        int horas = Mathf.FloorToInt(horaActual);
        int minutos = Mathf.FloorToInt((horaActual - horas) * 60f);
        return string.Format("{0:00}:{1:00}", horas, minutos);
    }

    public void AdelantarHora(float horasASumar)
    {
        horaActual = Mathf.Repeat(horaActual + horasASumar, 24f);
    }

    private void PrepararAudioAmbiental()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        if (dia == null) dia = Resources.Load<AudioClip>("AudioClips/day_amb");
        if (noche == null) noche = Resources.Load<AudioClip>("AudioClips/night_amb");

        ConfigurarFuente(audioSource);
        segundoAudioSource = gameObject.AddComponent<AudioSource>();
        ConfigurarFuente(segundoAudioSource);
        fuenteActiva = audioSource;
    }

    private static void ConfigurarFuente(AudioSource fuente)
    {
        fuente.playOnAwake = false;
        fuente.loop = true;
        fuente.spatialBlend = 0f;
        fuente.volume = 0f;
    }

    private void CambiarAmbiente(bool esDia)
    {
        if (reproduciendoDia.HasValue && reproduciendoDia.Value == esDia) return;
        reproduciendoDia = esDia;
        AudioClip clip = esDia ? dia : noche;
        if (clip == null) return;
        if (transicionAudio != null) StopCoroutine(transicionAudio);
        transicionAudio = StartCoroutine(FundirAmbiente(clip));
    }

    private IEnumerator FundirAmbiente(AudioClip clip)
    {
        AudioSource nueva = fuenteActiva == audioSource ? segundoAudioSource : audioSource;
        nueva.Stop();
        nueva.clip = clip;
        nueva.volume = 0f;
        nueva.Play();
        float volumenAnterior = fuenteActiva != null && fuenteActiva.isPlaying ? fuenteActiva.volume : 0f;

        for (float t = 0f; t < duracionTransicionAudio; t += Time.unscaledDeltaTime)
        {
            float p = t / duracionTransicionAudio;
            nueva.volume = Mathf.Lerp(0f, volumenAmbiental, p);
            if (fuenteActiva != null) fuenteActiva.volume = Mathf.Lerp(volumenAnterior, 0f, p);
            yield return null;
        }

        nueva.volume = volumenAmbiental;
        if (fuenteActiva != null) fuenteActiva.Stop();
        fuenteActiva = nueva;
        transicionAudio = null;
    }
}
