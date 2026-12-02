using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Cinemática previa a Level_Main. Carga el paisaje del nivel de forma
/// aditiva, muestra una nave en aterrizaje forzoso y luego inicia el nivel
/// limpio para que sus objetos y progreso comiencen normalmente.
/// </summary>
public class LandingIntroController : MonoBehaviour
{
    [Header("Duración")]
    [SerializeField, Min(4f)] private float duracionAterrizaje = 11f;
    [SerializeField, Min(0f)] private float esperaFinal = 2f;

    private Camera cinematicCamera;
    private AudioListener cinematicListener;
    private Transform nave;
    private Vector3 destinoNave;
    private Quaternion rotacionNave;
    private CanvasGroup fundido;
    private Canvas canvasIntro;
    private TextMeshProUGUI titulo;
    private TextMeshProUGUI subtitulo;
    private bool saltando;
    private Coroutine rutinaSecuencia;
    private Coroutine rutinaNarrativa;
    private AsyncOperation cargaPaisaje;
    private Scene paisajeCinematica;
    private EmergencyLandingFx landingFx;
    private Vector3 visualCenter,landingBase;

    private void Start()
    {
        rutinaSecuencia = StartCoroutine(Secuencia());
    }

    private void Update()
    {
        if (!saltando && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape)))
        {
            StartCoroutine(Saltar());
        }
    }

    private IEnumerator Secuencia()
    {
        Time.timeScale = 1f;
        CrearCamaraEInterfaz();
        CambiarTexto("SEÑAL DE EMERGENCIA", "Nave de exploración: energía de propulsión crítica.");
        yield return CargarPaisaje();
        PrepararEscenaParaCinematica();

        if (nave == null)
        {
            nave = CrearNaveDeRespaldo();
        }

        destinoNave = nave.position;
        rotacionNave = nave.rotation;
        var animator=nave.GetComponent<Animator>();if(animator!=null)animator.enabled=false;
        bool found=false;Bounds shipBounds=default;
        foreach(var renderer in nave.GetComponentsInChildren<Renderer>())
        {
            if(renderer is ParticleSystemRenderer||renderer is LineRenderer||renderer is TrailRenderer)continue;
            if(!found){shipBounds=renderer.bounds;found=true;}else shipBounds.Encapsulate(renderer.bounds);
        }
        visualCenter=found?nave.InverseTransformPoint(shipBounds.center):Vector3.up*3.5f;
        landingBase=found?new Vector3(shipBounds.center.x,shipBounds.min.y,shipBounds.center.z):destinoNave;
        landingFx=gameObject.AddComponent<EmergencyLandingFx>();landingFx.Initialize(nave,landingBase);
        Vector3 inicioNave = destinoNave + new Vector3(-42f, 60f, -38f);
        nave.position = inicioNave;
        nave.rotation = Quaternion.Euler(18f, rotacionNave.eulerAngles.y - 18f, -8f);

        ActualizarCamara(0f);
        cinematicCamera.enabled = true;
        yield return Fundir(0f, .9f);

        rutinaNarrativa = StartCoroutine(TextosNarrativos());
        yield return AnimarAterrizaje(inicioNave);
        landingFx.Touchdown();
        CambiarTexto("ATERRIZAJE DE EMERGENCIA", "Motor apagado. El combustible de energía se ha agotado.");
        yield return new WaitForSecondsRealtime(1.8f);
        CambiarTexto("MISIÓN", "Encuentra seis orbes de energía. Uno por cada zona. Reactiva la nave y vuelve a casa.");
        yield return new WaitForSecondsRealtime(esperaFinal);
        yield return Fundir(1f, .8f);
        CargarNivelJugable();
    }

    private IEnumerator CargarPaisaje()
    {
        SceneManager.sceneLoaded += SilenciarAudioPaisaje;
        cargaPaisaje = SceneManager.LoadSceneAsync(SceneNames.LevelMain, LoadSceneMode.Additive);
        while (!cargaPaisaje.isDone)
        {
            yield return null;
        }
        paisajeCinematica = SceneManager.GetSceneByName(SceneNames.LevelMain);
        SceneManager.sceneLoaded -= SilenciarAudioPaisaje;
    }

    private void SilenciarAudioPaisaje(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneNames.LevelMain || mode != LoadSceneMode.Additive) return;
        foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsInactive.Include))
            if (listener != cinematicListener) listener.enabled = false;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= SilenciarAudioPaisaje;
    }

    private void PrepararEscenaParaCinematica()
    {
        WorldRegionEnvironment.Instance?.ShowLandingSiteOnly();
        // This landscape copy is discarded after the cinematic; only the landing site needs simulation/rendering.
        foreach(var root in paisajeCinematica.GetRootGameObjects())
            if(root.name=="RocksLevel"||root.name=="HospitalLevel"||root.name=="DesertLevel"||root.name=="CityLevel"||root.name=="Enemy")root.SetActive(false);
        foreach (Camera cameraEscena in FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            if (cameraEscena != cinematicCamera)
            {
                cameraEscena.enabled = false;
            }
        }

        foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsInactive.Include))
        {
            if (listener != cinematicListener) listener.enabled = false;
        }
        cinematicListener.enabled = true;

        // Gameplay boundary fields respond to the player's saved position even
        // when the player is inactive. Hide only the cinematic's disposable copy.
        foreach (ForceFieldBarrier barrier in FindObjectsByType<ForceFieldBarrier>(FindObjectsInactive.Include))
        {
            if (barrier.gameObject.scene != paisajeCinematica) continue;
            barrier.enabled = false;
            Renderer barrierRenderer = barrier.GetComponent<Renderer>();
            if (barrierRenderer != null) barrierRenderer.enabled = false;
        }

        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (canvas != canvasIntro)
            {
                canvas.enabled = false;
            }
        }

        GameObject jugador = null;
        try { jugador = GameObject.FindGameObjectWithTag("Player"); }
        catch (UnityException) { }
        if (jugador != null) jugador.SetActive(false);

        GameObject raizNave = GameObject.Find("RocketLaunchRoot");
        if (raizNave != null) nave = raizNave.transform;
    }

    private IEnumerator TextosNarrativos()
    {
        yield return new WaitForSecondsRealtime(2.2f);
        if (!saltando) CambiarTexto("SISTEMA DE NAVEGACIÓN", "Aterrizaje forzoso detectado. Buscando superficie habitable...");
        yield return new WaitForSecondsRealtime(3.1f);
        if (!saltando) CambiarTexto("PLANETA DESCONOCIDO", "Las lecturas muestran fuentes de energía compatibles en la zona.");
    }

    private IEnumerator AnimarAterrizaje(Vector3 inicio)
    {
        float t = 0f;
        while (t < duracionAterrizaje)
        {
            t += Time.unscaledDeltaTime;
            float progreso = Mathf.Clamp01(t / duracionAterrizaje);
            float curva = Mathf.SmoothStep(0f,1f,progreso);
            Vector3 controlA=destinoNave+new Vector3(-14f,30f,-14f),controlB=destinoNave+new Vector3(3f,5f,3f);
            float inverse=1f-curva;
            nave.position=inverse*inverse*inverse*inicio+3f*inverse*inverse*curva*controlA+3f*inverse*curva*curva*controlB+curva*curva*curva*destinoNave;
            float instability=Mathf.Sin(progreso*24f)*(1f-progreso)*7f;
            nave.rotation=rotacionNave*Quaternion.Euler((1f-progreso)*12f,instability*.35f,instability);
            landingFx.SetProgress(progreso);

            ActualizarCamara(progreso);
            yield return null;
        }
        nave.SetPositionAndRotation(destinoNave, rotacionNave);
    }

    private void ActualizarCamara(float progreso)
    {
        // Track the ship from nearby instead of looking across the complete
        // technical layout of the separated portal environments.
        Vector3 focus=nave.TransformPoint(visualCenter);
        Vector3 tracking=focus+new Vector3(-18f,6f,-23f);
        float settling=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.55f,1f,progreso));
        cinematicCamera.transform.position=Vector3.Lerp(tracking,landingBase+new Vector3(-14f,4.5f,-20f),settling);
        cinematicCamera.transform.position+=new Vector3(Mathf.Sin(Time.unscaledTime*17f),Mathf.Cos(Time.unscaledTime*21f),0f)*(.06f*(1f-progreso));
        cinematicCamera.fieldOfView=Mathf.Lerp(53f,49f,progreso);
        Vector3 mirada = focus + Vector3.up*.4f;
        cinematicCamera.transform.rotation = Quaternion.LookRotation(mirada - cinematicCamera.transform.position);
    }

    private IEnumerator Saltar()
    {
        saltando = true;
        if (rutinaSecuencia != null) StopCoroutine(rutinaSecuencia);
        if (rutinaNarrativa != null) StopCoroutine(rutinaNarrativa);
        yield return Fundir(1f, .25f);
        // An additive async load cannot be cancelled. Let it finish behind the
        // fade before requesting the clean playable copy of the main level.
        while (cargaPaisaje != null && !cargaPaisaje.isDone) yield return null;
        Time.timeScale = 1f;
        CargarNivelJugable();
    }

    private void CargarNivelJugable()
    {
        // Release audio ownership before the playable camera becomes active.
        if (cinematicListener != null) cinematicListener.enabled = false;
        SceneManager.LoadScene(SceneNames.LevelMain, LoadSceneMode.Single);
    }

    private void CrearCamaraEInterfaz()
    {
        GameObject cameraObject = new GameObject("Camara_Aterrizaje");
        cameraObject.SetActive(false);
        cameraObject.transform.SetParent(transform, false);
        cinematicCamera = cameraObject.AddComponent<Camera>();
        cinematicCamera.enabled = false;
        cinematicCamera.fieldOfView = 49f;
        cinematicCamera.nearClipPlane = .15f;
        cinematicCamera.farClipPlane = 120f;
        cinematicCamera.clearFlags = CameraClearFlags.SolidColor;
        cinematicCamera.backgroundColor = CinematicAtmosphere.HorizonColor;
        cameraObject.AddComponent<CinematicAtmosphere>();
        cinematicListener = cameraObject.AddComponent<AudioListener>();
        cinematicListener.enabled = true;
        cameraObject.SetActive(true);

        GameObject canvasObject = new GameObject("UI_Aterrizaje", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvasIntro = canvasObject.GetComponent<Canvas>();
        canvasIntro.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;

        CrearBanda("Banda_Superior", .9f, 1f);
        CrearBanda("Banda_Inferior", 0f, .21f);
        titulo = CrearTexto("Titulo", canvasIntro.transform, new Vector2(0f, 148f), 38f, FontStyles.Bold);
        subtitulo = CrearTexto("Subtitulo", canvasIntro.transform, new Vector2(0f, 96f), 22f, FontStyles.Normal);
        TextMeshProUGUI skip = CrearTexto("Saltar", canvasIntro.transform, new Vector2(0f, 36f), 16f, FontStyles.Normal);
        skip.text = "[ESPACIO / ENTER] SALTAR";
        skip.color = new Color(.8f, .86f, .95f, .8f);
        // Create the fade last so it also covers the text while loading/skipping.
        fundido = CrearPanel("Fundido", canvasIntro.transform, Color.black);
    }

    private void CrearBanda(string nombre, float minY, float maxY)
    {
        CanvasGroup banda = CrearPanel(nombre, canvasIntro.transform, Color.black);
        RectTransform rect = banda.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, minY);
        rect.anchorMax = new Vector2(1f, maxY);
    }

    private void CambiarTexto(string textoTitulo, string textoSubtitulo)
    {
        titulo.text = textoTitulo;
        subtitulo.text = textoSubtitulo;
    }

    private IEnumerator Fundir(float alphaDestino, float duracion)
    {
        float inicio = fundido.alpha;
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            fundido.alpha = Mathf.Lerp(inicio, alphaDestino, t / duracion);
            yield return null;
        }
        fundido.alpha = alphaDestino;
    }

    private static CanvasGroup CrearPanel(string nombre, Transform padre, Color color)
    {
        GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        objeto.transform.SetParent(padre, false);
        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Image image = objeto.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return objeto.GetComponent<CanvasGroup>();
    }

    private static TextMeshProUGUI CrearTexto(string nombre, Transform padre, Vector2 posicion, float tamanio, FontStyles estilo)
    {
        GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        objeto.transform.SetParent(padre, false);
        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(.08f, 0f);
        rect.anchorMax = new Vector2(.92f, 0f);
        rect.sizeDelta = new Vector2(0f, 70f);
        rect.anchoredPosition = posicion;
        TextMeshProUGUI texto = objeto.GetComponent<TextMeshProUGUI>();
        texto.font = TMP_Settings.defaultFontAsset;
        texto.fontSize = tamanio;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = tamanio * .8f;
        texto.fontSizeMax = tamanio;
        texto.fontStyle = estilo;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = Color.white;
        texto.raycastTarget = false;
        return texto;
    }

    private static Transform CrearNaveDeRespaldo()
    {
        GameObject raiz = new GameObject("Nave_Aterrizaje_Respaldo");
        GameObject cuerpo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        cuerpo.transform.SetParent(raiz.transform, false);
        cuerpo.transform.localScale = new Vector3(3f, 8f, 3f);
        cuerpo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Object.Destroy(cuerpo.GetComponent<Collider>());
        return raiz.transform;
    }
}
