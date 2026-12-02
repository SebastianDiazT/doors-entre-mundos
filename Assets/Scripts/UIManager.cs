using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Controla el HUD principal y construye una mochila de casillas inspirada
/// en los inventarios clásicos de juegos de bloques.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [Header("HUD - Barras")]
    public Image barraVidaRelleno;
    public Image barraEstaminaRelleno;

    [Header("HUD - Textos")]
    public TextMeshProUGUI textoObjetoEquipado;
    public TextMeshProUGUI textoInteraccion;
    public TextMeshProUGUI textoMensajesSistema;

    [Header("Menú de Inventario")]
    public GameObject panelInventario;

    [Header("HUD - Reloj")]
    public TextMeshProUGUI textoReloj;

    [Header("Estilo de la mochila")]
    [SerializeField, Min(1)] private int columnas = 6;
    [SerializeField, Min(1)] private int filas = 3;
    [SerializeField] private Color colorFondo = new Color(0.035f, 0.045f, 0.055f, 0.94f);
    [SerializeField] private Color colorMarco = new Color(0.16f, 0.18f, 0.19f, 1f);
    [SerializeField] private Color colorCasilla = new Color(0.075f, 0.085f, 0.09f, 1f);
    [SerializeField] private Color colorAcento = new Color(0.20f, 0.82f, 0.88f, 1f);

    private bool inventarioAbierto;
    public bool IsInventoryOpen => inventarioAbierto;
    public bool GameplayInputBlocked { get; private set; }
    private bool interfazConstruida;
    private RectTransform contenedorCasillas;
    private TextMeshProUGUI textoResumen;
    private TextMeshProUGUI textoNombreEquipado;
    private TextMeshProUGUI textoDescripcionEquipado;
    private TextMeshProUGUI textoIconoEquipado;
    private TextMeshProUGUI textoAyudaUso;
    private Image fondoIconoEquipado;
    private Image imagenIconoEquipado;
    private TextMeshProUGUI textoVida;
    private TextMeshProUGUI textoEstamina;
    private Image destelloDanio;
    private Coroutine rutinaDestelloDanio;
    private Coroutine rutinaNotificacion;
    private UnityEngine.Object interactionOwner;
    private RectTransform hudRoot;
    private RectTransform inventoryFrame;
    private RectTransform objectivePanel;
    private TextMeshProUGUI objectiveTitle;
    private TextMeshProUGUI objectiveDetail;
    private string pendingObjectiveTitle;
    private string pendingObjectiveDetail;
    private Canvas hudCanvas;
    private static Sprite meterSprite;
    private readonly Dictionary<string, Image> fondosDeCasilla = new Dictionary<string, Image>();
    private static readonly Dictionary<string, Sprite> iconosCargados = new Dictionary<string, Sprite>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Every playable scene needs UI input, including the standalone tutorial.
        if (EventSystem.current == null && FindAnyObjectByType<EventSystem>() == null)
        {
            new GameObject("GameplayEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }

    private void Start()
    {
        ConfigurarHUDPrincipal();

        if (panelInventario != null)
        {
            ConstruirInterfazInventario();
            panelInventario.SetActive(false);
        }
        else
        {
            Debug.LogWarning("UIManager: falta asignar Panel Inventario.", this);
        }

        ActualizarHUDVida(1f);
        ActualizarHUDEstamina(1f);
        ActualizarObjetoEquipado("Nada");

        if (textoInteraccion != null)
        {
            textoInteraccion.gameObject.SetActive(false);
        }

        if (textoMensajesSistema != null)
        {
            textoMensajesSistema.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (GameplayInputBlocked)
        {
            return;
        }

        bool quiereAlternar = Input.GetKeyDown(KeyCode.Q);
        bool quiereCerrar = inventarioAbierto && Input.GetKeyDown(KeyCode.Escape);

        if (quiereAlternar || quiereCerrar)
        {
            ToggleInventario();
        }
    }

    private void LateUpdate()
    {
        if (hudRoot == null) return;
        hudRoot.gameObject.SetActive(!inventarioAbierto && !GameplayInputBlocked);
        Rect safe = Screen.safeArea;
        hudRoot.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        hudRoot.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        if (inventoryFrame != null)
        {
            Rect available = ((RectTransform)inventoryFrame.parent).rect;
            float scale = Mathf.Min(1f, (available.width - 48f) / 1120f, (available.height - 48f) / 760f);
            inventoryFrame.localScale = Vector3.one * Mathf.Max(0.2f, scale);
        }
        if (textoReloj != null)
            textoReloj.gameObject.SetActive(DayNightCycle.Instance != null);
    }

    private void OnDestroy()
    {
        if (Instance != this)
        {
            return;
        }

        if (inventarioAbierto)
        {
            Time.timeScale = 1f;
        }

        Instance = null;
    }

    public void ToggleInventario()
    {
        if (GameplayInputBlocked)
        {
            return;
        }

        if (panelInventario == null)
        {
            return;
        }

        if (!interfazConstruida)
        {
            ConstruirInterfazInventario();
        }

        inventarioAbierto = !inventarioAbierto;
        panelInventario.SetActive(inventarioAbierto);

        if (inventarioAbierto)
        {
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            DibujarListaObjetos();
            Button firstItem = contenedorCasillas.GetComponentInChildren<Button>();
            if (EventSystem.current != null && firstItem != null)
                EventSystem.current.SetSelectedGameObject(firstItem.gameObject);
            OcultarInteraccion();
            InventoryPrompt.Hide();
        }
        else
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void SetGameplayInputBlocked(bool blocked)
    {
        GameplayInputBlocked = blocked;
        if (blocked) OcultarInteraccion();

        if (blocked && inventarioAbierto)
        {
            inventarioAbierto = false;
            if (panelInventario != null)
            {
                panelInventario.SetActive(false);
            }
        }
    }

    private void ConstruirInterfazInventario()
    {
        if (panelInventario == null)
        {
            return;
        }

        interfazConstruida = true;

        RectTransform raiz = panelInventario.GetComponent<RectTransform>();
        if (raiz == null)
        {
            raiz = panelInventario.AddComponent<RectTransform>();
        }

        raiz.anchorMin = Vector2.zero;
        raiz.anchorMax = Vector2.one;
        raiz.offsetMin = Vector2.zero;
        raiz.offsetMax = Vector2.zero;

        Image velo = panelInventario.GetComponent<Image>();
        if (velo == null)
        {
            velo = panelInventario.AddComponent<Image>();
        }

        velo.color = colorFondo;
        velo.raycastTarget = true;

        for (int i = raiz.childCount - 1; i >= 0; i--)
        {
            Destroy(raiz.GetChild(i).gameObject);
        }

        RectTransform marco = CrearImagen(
            "Marco_Mochila",
            raiz,
            new Vector2(1120f, 760f),
            Vector2.zero,
            colorMarco);
        inventoryFrame = marco;
        AgregarBorde(marco.gameObject, new Color(0.025f, 0.03f, 0.035f, 1f), new Vector2(7f, -7f));

        CrearImagen(
            "Borde_Interior",
            marco,
            new Vector2(1094f, 734f),
            Vector2.zero,
            new Color(0.075f, 0.085f, 0.09f, 1f));

        RectTransform cabecera = CrearImagen(
            "Cabecera",
            marco,
            new Vector2(1068f, 80f),
            new Vector2(0f, 327f),
            new Color(0.095f, 0.11f, 0.12f, 1f));
        AgregarBorde(cabecera.gameObject, new Color(0.02f, 0.025f, 0.03f, 1f), new Vector2(3f, -3f));

        CrearTexto(
            "Titulo",
            cabecera,
            "MOCHILA",
            32f,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(640f, 60f),
            new Vector2(-190f, 3f),
            Color.white,
            FontStyles.Bold);

        CrearTexto(
            "Atajo",
            cabecera,
            "[Q] o [ESC]  CERRAR",
            17f,
            TextAlignmentOptions.MidlineRight,
            new Vector2(330f, 60f),
            new Vector2(347f, 3f),
            new Color(0.68f, 0.74f, 0.76f, 1f),
            FontStyles.Bold);

        RectTransform zonaInventario = CrearImagen(
            "Zona_Inventario",
            marco,
            new Vector2(740f, 550f),
            new Vector2(-165f, -20f),
            new Color(0.105f, 0.115f, 0.12f, 1f));
        AgregarBorde(zonaInventario.gameObject, new Color(0.025f, 0.03f, 0.035f, 1f), new Vector2(4f, -4f));

        CrearTexto(
            "Etiqueta_Inventario",
            zonaInventario,
            "INVENTARIO",
            18f,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(420f, 42f),
            new Vector2(-130f, 244f),
            new Color(0.78f, 0.82f, 0.83f, 1f),
            FontStyles.Bold);

        textoResumen = CrearTexto(
            "Resumen",
            zonaInventario,
            "0 OBJETOS",
            15f,
            TextAlignmentOptions.MidlineRight,
            new Vector2(230f, 42f),
            new Vector2(220f, 244f),
            new Color(0.48f, 0.74f, 0.76f, 1f),
            FontStyles.Bold);

        contenedorCasillas = CrearRect(
            "Cuadricula_Casillas",
            zonaInventario,
            new Vector2(650f, 326f),
            new Vector2(0f, 30f));

        GridLayoutGroup cuadricula = contenedorCasillas.gameObject.AddComponent<GridLayoutGroup>();
        cuadricula.padding = new RectOffset(0, 0, 0, 0);
        cuadricula.cellSize = new Vector2(100f, 100f);
        cuadricula.spacing = new Vector2(10f, 10f);
        cuadricula.startCorner = GridLayoutGroup.Corner.UpperLeft;
        cuadricula.startAxis = GridLayoutGroup.Axis.Horizontal;
        cuadricula.childAlignment = TextAnchor.UpperLeft;
        cuadricula.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        cuadricula.constraintCount = columnas;

        CrearTexto(
            "Ayuda_Inventario",
            zonaInventario,
            "HAZ CLIC EN UN OBJETO PARA LLEVARLO EN LA MANO",
            14f,
            TextAlignmentOptions.Center,
            new Vector2(650f, 42f),
            new Vector2(0f, -244f),
            new Color(0.62f, 0.67f, 0.68f, 1f),
            FontStyles.Bold);

        RectTransform zonaEquipado = CrearImagen(
            "Zona_Equipado",
            marco,
            new Vector2(300f, 550f),
            new Vector2(375f, -20f),
            new Color(0.085f, 0.095f, 0.10f, 1f));
        AgregarBorde(zonaEquipado.gameObject, new Color(0.025f, 0.03f, 0.035f, 1f), new Vector2(4f, -4f));

        CrearTexto(
            "Etiqueta_Equipado",
            zonaEquipado,
            "EN LA MANO",
            18f,
            TextAlignmentOptions.Center,
            new Vector2(250f, 42f),
            new Vector2(0f, 244f),
            new Color(0.78f, 0.82f, 0.83f, 1f),
            FontStyles.Bold);

        RectTransform marcoIcono = CrearImagen(
            "Marco_Icono_Equipado",
            zonaEquipado,
            new Vector2(180f, 180f),
            new Vector2(0f, 128f),
            new Color(0.025f, 0.03f, 0.035f, 1f));

        RectTransform icono = CrearImagen(
            "Icono_Equipado",
            marcoIcono,
            new Vector2(158f, 158f),
            Vector2.zero,
            colorCasilla);
        fondoIconoEquipado = icono.GetComponent<Image>();

        RectTransform imagenEquipado = CrearImagen(
            "Imagen_Objeto_Equipado",
            icono,
            new Vector2(146f, 146f),
            Vector2.zero,
            Color.white);
        imagenIconoEquipado = imagenEquipado.GetComponent<Image>();
        imagenIconoEquipado.preserveAspect = true;
        imagenIconoEquipado.raycastTarget = false;

        textoIconoEquipado = CrearTexto(
            "Sigla_Equipado",
            icono,
            "—",
            42f,
            TextAlignmentOptions.Center,
            new Vector2(146f, 146f),
            Vector2.zero,
            Color.white,
            FontStyles.Bold);

        textoNombreEquipado = CrearTexto(
            "Nombre_Equipado",
            zonaEquipado,
            "MANO VACÍA",
            21f,
            TextAlignmentOptions.Center,
            new Vector2(260f, 58f),
            new Vector2(0f, 18f),
            Color.white,
            FontStyles.Bold);

        textoDescripcionEquipado = CrearTexto(
            "Descripcion_Equipado",
            zonaEquipado,
            "Selecciona una casilla para equipar un objeto.",
            15f,
            TextAlignmentOptions.Top,
            new Vector2(250f, 126f),
            new Vector2(0f, -80f),
            new Color(0.65f, 0.70f, 0.71f, 1f),
            FontStyles.Normal);
        textoDescripcionEquipado.textWrappingMode = TextWrappingModes.Normal;

        RectTransform aviso = CrearImagen(
            "Aviso_Uso",
            zonaEquipado,
            new Vector2(252f, 62f),
            new Vector2(0f, -224f),
            new Color(0.055f, 0.065f, 0.07f, 1f));

        textoAyudaUso = CrearTexto(
            "Texto_Aviso_Uso",
            aviso,
            "SELECCIONA UN OBJETO",
            13f,
            TextAlignmentOptions.Center,
            new Vector2(240f, 50f),
            Vector2.zero,
            new Color(0.48f, 0.74f, 0.76f, 1f),
            FontStyles.Bold);

        CrearDecoracionPixel(marco, new Vector2(-540f, 360f));
        CrearDecoracionPixel(marco, new Vector2(540f, 360f));
        CrearDecoracionPixel(marco, new Vector2(-540f, -360f));
        CrearDecoracionPixel(marco, new Vector2(540f, -360f));
    }

    private void DibujarListaObjetos()
    {
        if (contenedorCasillas == null)
        {
            return;
        }

        for (int i = contenedorCasillas.childCount - 1; i >= 0; i--)
        {
            GameObject oldSlot = contenedorCasillas.GetChild(i).gameObject;
            oldSlot.SetActive(false);
            Destroy(oldSlot);
        }

        fondosDeCasilla.Clear();

        PlayerInventory2 inventario = PlayerInventory2.Instance;
        List<KeyValuePair<string, int>> objetos = inventario != null
            ? new List<KeyValuePair<string, int>>(inventario.mochila)
            : new List<KeyValuePair<string, int>>();

        objetos.Sort((a, b) => string.Compare(a.Key, b.Key, System.StringComparison.Ordinal));

        int cantidadTotal = 0;
        for (int i = 0; i < objetos.Count; i++)
        {
            cantidadTotal += objetos[i].Value;
        }

        if (textoResumen != null)
        {
            textoResumen.text = cantidadTotal == 1
                ? "1 OBJETO"
                : $"{cantidadTotal} OBJETOS";
        }

        int casillasMinimas = columnas * filas;
        int cantidadCasillas = Mathf.Max(casillasMinimas, objetos.Count);

        for (int i = 0; i < cantidadCasillas; i++)
        {
            if (i < objetos.Count)
            {
                CrearCasilla(objetos[i].Key, objetos[i].Value);
            }
            else
            {
                CrearCasillaVacia();
            }
        }

        ActualizarPanelEquipado();
        MarcarObjetoEquipado();
    }

    private void CrearCasilla(string itemId, int cantidad)
    {
        RectTransform casilla = CrearImagen(
            $"Casilla_{itemId}",
            contenedorCasillas,
            new Vector2(100f, 100f),
            Vector2.zero,
            colorCasilla);
        Image fondoCasilla = casilla.GetComponent<Image>();
        fondosDeCasilla[itemId] = fondoCasilla;

        Button boton = casilla.gameObject.AddComponent<Button>();
        boton.targetGraphic = fondoCasilla;
        boton.transition = Selectable.Transition.ColorTint;

        ColorBlock colores = boton.colors;
        colores.normalColor = Color.white;
        colores.highlightedColor = new Color(1.22f, 1.22f, 1.22f, 1f);
        colores.pressedColor = new Color(0.75f, 0.82f, 0.84f, 1f);
        colores.selectedColor = Color.white;
        colores.fadeDuration = 0.05f;
        boton.colors = colores;

        RectTransform placaIcono = CrearImagen(
            "Fondo_Icono",
            casilla,
            new Vector2(76f, 76f),
            new Vector2(0f, 8f),
            new Color(0.035f, 0.042f, 0.046f, 1f));
        AgregarBorde(placaIcono.gameObject, new Color(0f, 0f, 0f, 0.65f), new Vector2(3f, -3f));

        Sprite spriteObjeto = IconoItem(itemId);
        if (spriteObjeto != null)
        {
            RectTransform imagenObjeto = CrearImagen(
                "Imagen_Objeto",
                placaIcono,
                new Vector2(72f, 72f),
                Vector2.zero,
                Color.white);
            Image imagen = imagenObjeto.GetComponent<Image>();
            imagen.sprite = spriteObjeto;
            imagen.preserveAspect = true;
            imagen.raycastTarget = false;
        }
        else
        {
            CrearTexto(
                "Sigla",
                placaIcono,
                SiglaItem(itemId),
                23f,
                TextAlignmentOptions.Center,
                new Vector2(70f, 70f),
                Vector2.zero,
                Color.white,
                FontStyles.Bold);
        }

        CrearTexto(
            "Cantidad",
            casilla,
            cantidad > 1 ? cantidad.ToString() : string.Empty,
            20f,
            TextAlignmentOptions.BottomRight,
            new Vector2(88f, 30f),
            new Vector2(-5f, -33f),
            Color.white,
            FontStyles.Bold);

        CrearTexto(
            "Nombre",
            casilla,
            NombreCorto(itemId),
            11f,
            TextAlignmentOptions.Bottom,
            new Vector2(90f, 20f),
            new Vector2(0f, -39f),
            new Color(0.80f, 0.84f, 0.85f, 1f),
            FontStyles.Bold);

        string idCapturado = itemId;
        boton.onClick.AddListener(() => SeleccionarObjeto(idCapturado));
    }

    private void CrearCasillaVacia()
    {
        RectTransform casilla = CrearImagen(
            "Casilla_Vacia",
            contenedorCasillas,
            new Vector2(100f, 100f),
            Vector2.zero,
            new Color(colorCasilla.r, colorCasilla.g, colorCasilla.b, 0.72f));

        RectTransform hueco = CrearImagen(
            "Hueco",
            casilla,
            new Vector2(76f, 76f),
            Vector2.zero,
            new Color(0.045f, 0.052f, 0.056f, 1f));
        AgregarBorde(hueco.gameObject, new Color(0.13f, 0.14f, 0.145f, 0.65f), new Vector2(2f, -2f));
    }

    private void SeleccionarObjeto(string itemId)
    {
        PlayerInventory2 inventario = PlayerInventory2.Instance;
        if (inventario == null)
        {
            return;
        }

        inventario.EquiparObjeto(itemId);
        ActualizarPanelEquipado();
        MarcarObjetoEquipado();
    }

    private void MarcarObjetoEquipado()
    {
        string equipado = PlayerInventory2.Instance != null
            ? PlayerInventory2.Instance.objetoEquipado
            : string.Empty;

        foreach (KeyValuePair<string, Image> par in fondosDeCasilla)
        {
            if (par.Value == null)
            {
                continue;
            }

            par.Value.color = par.Key == equipado
                ? colorAcento
                : colorCasilla;
        }
    }

    private void ActualizarPanelEquipado()
    {
        if (textoNombreEquipado == null)
        {
            return;
        }

        string equipado = PlayerInventory2.Instance != null
            ? PlayerInventory2.Instance.objetoEquipado
            : string.Empty;

        if (textoAyudaUso != null)
            textoAyudaUso.text = equipado == "soda" || equipado == "pizza" ? "CIERRA Q · CLIC IZQ. USAR"
                : equipado == "orbe" ? "[E] DEPOSITAR EN LA NAVE"
                : string.IsNullOrEmpty(equipado) ? "SELECCIONA UN OBJETO" : "[Q] VOLVER AL JUEGO";

        if (string.IsNullOrEmpty(equipado))
        {
            textoNombreEquipado.text = "MANO VACÍA";
            textoIconoEquipado.text = "—";
            textoDescripcionEquipado.text = "Selecciona una casilla para equipar un objeto.";
            fondoIconoEquipado.color = colorCasilla;
            imagenIconoEquipado.sprite = null;
            imagenIconoEquipado.enabled = false;
            return;
        }

        Sprite spriteEquipado = IconoItem(equipado);
        textoNombreEquipado.text = NombreBonito(equipado).ToUpper();
        textoIconoEquipado.text = spriteEquipado == null ? SiglaItem(equipado) : string.Empty;
        textoDescripcionEquipado.text = DescripcionItem(equipado);
        fondoIconoEquipado.color = new Color(0.035f, 0.042f, 0.046f, 1f);
        imagenIconoEquipado.sprite = spriteEquipado;
        imagenIconoEquipado.enabled = spriteEquipado != null;
    }

    public void ActualizarRelojUI(string horaTexto)
    {
        if (textoReloj != null)
        {
            textoReloj.text = horaTexto;
        }
    }

    public void ActualizarHUDVida(float porcentaje)
    {
        porcentaje = Mathf.Clamp01(porcentaje);
        if (barraVidaRelleno != null)
        {
            barraVidaRelleno.fillAmount = porcentaje;
            barraVidaRelleno.color = Color.Lerp(new Color(0.88f, 0.08f, 0.10f), new Color(0.12f, 0.92f, 0.35f), porcentaje);
        }

        if (textoVida != null)
        {
            textoVida.text = $"VIDA  {Mathf.RoundToInt(porcentaje * 100f)}%";
        }
    }

    public void ActualizarHUDEstamina(float porcentaje)
    {
        porcentaje = Mathf.Clamp01(porcentaje);
        if (barraEstaminaRelleno != null)
        {
            barraEstaminaRelleno.fillAmount = porcentaje;
            barraEstaminaRelleno.color = Color.Lerp(new Color(0.08f, 0.40f, 0.88f), new Color(0.18f, 0.88f, 1f), porcentaje);
        }

        if (textoEstamina != null)
        {
            textoEstamina.text = $"RESISTENCIA  {Mathf.RoundToInt(porcentaje * 100f)}%";
        }
    }

    /// <summary>Destello rojo breve que comunica cada golpe recibido.</summary>
    public void MostrarImpactoDanio(float intensidad = 1f)
    {
        CrearDestelloDanioSiHaceFalta();
        if (destelloDanio == null)
        {
            return;
        }

        if (rutinaDestelloDanio != null)
        {
            StopCoroutine(rutinaDestelloDanio);
        }

        rutinaDestelloDanio = StartCoroutine(RutinaDestelloDanio(Mathf.Clamp01(intensidad)));
    }

    private IEnumerator RutinaDestelloDanio(float intensidad)
    {
        const float entrada = 0.07f;
        const float salida = 0.35f;
        float alphaMax = Mathf.Lerp(0.18f, 0.56f, intensidad);
        destelloDanio.gameObject.SetActive(true);

        for (float t = 0f; t < entrada; t += Time.unscaledDeltaTime)
        {
            EstablecerAlphaDestello(Mathf.Lerp(0f, alphaMax, t / entrada));
            yield return null;
        }

        for (float t = 0f; t < salida; t += Time.unscaledDeltaTime)
        {
            EstablecerAlphaDestello(Mathf.Lerp(alphaMax, 0f, t / salida));
            yield return null;
        }

        EstablecerAlphaDestello(0f);
        destelloDanio.gameObject.SetActive(false);
        rutinaDestelloDanio = null;
    }

    private void ConfigurarHUDPrincipal()
    {
        hudCanvas = GetComponentInParent<Canvas>();
        if (hudCanvas == null) return;
        hudCanvas = hudCanvas.rootCanvas;
        CanvasScaler scaler = hudCanvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        if (barraVidaRelleno != null) barraVidaRelleno.transform.parent.gameObject.SetActive(false);
        if (barraEstaminaRelleno != null) barraEstaminaRelleno.transform.parent.gameObject.SetActive(false);
        foreach (TextMeshProUGUI old in new[] { textoObjetoEquipado, textoInteraccion, textoMensajesSistema, textoReloj })
            if (old != null) old.gameObject.SetActive(false);

        hudRoot = CrearRect("HUD_Adaptable", hudCanvas.transform, Vector2.zero, Vector2.zero);
        hudRoot.anchorMin = Vector2.zero;
        hudRoot.anchorMax = Vector2.one;
        hudRoot.offsetMin = hudRoot.offsetMax = Vector2.zero;

        RectTransform vitals = CrearTarjetaHUD("Estado", new Vector2(264f, 116f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f));
        CrearTexto("Etiqueta", vitals, "ESTADO DEL EXPLORADOR", 12f, TextAlignmentOptions.MidlineLeft,
            new Vector2(228f, 20f), new Vector2(0f, 40f), new Color(0.58f, 0.77f, 0.82f), FontStyles.Bold);
        barraVidaRelleno = CrearMedidorHUD(vitals, "VIDA", 14f, new Color(0.24f, 0.87f, 0.66f), out textoVida);
        barraEstaminaRelleno = CrearMedidorHUD(vitals, "RESISTENCIA", -29f, colorAcento, out textoEstamina);

        RectTransform clock = CrearRect("Reloj", hudRoot, new Vector2(264f, 28f), Vector2.zero);
        AnclarHUD(clock, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -146f));
        textoReloj = CrearTexto("Hora", clock, "", 16f, TextAlignmentOptions.MidlineLeft,
            new Vector2(264f, 28f), Vector2.zero, new Color(0.85f, 0.9f, 0.94f), FontStyles.Normal);

        RectTransform hand = CrearTarjetaHUD("Equipo", new Vector2(320f, 44f),
            Vector2.zero, Vector2.zero, new Vector2(24f, 24f));
        textoObjetoEquipado = CrearTexto("Objeto", hand, "MANO VACÍA  ·  Q MOCHILA", 16f,
            TextAlignmentOptions.MidlineLeft, new Vector2(286f, 34f), Vector2.zero, Color.white, FontStyles.Normal);

        RectTransform prompt = CrearTarjetaHUD("Interaccion", new Vector2(660f, 54f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 88f));
        textoInteraccion = CrearTexto("Mensaje", prompt, "", 21f, TextAlignmentOptions.Center,
            new Vector2(624f, 46f), Vector2.zero, Color.white, FontStyles.Bold);
        textoInteraccion.textWrappingMode = TextWrappingModes.Normal;
        // The card follows its text visibility, so an empty dark rectangle is never left behind.
        prompt.gameObject.AddComponent<HudMessageCard>().message = textoInteraccion;

        RectTransform notice = CrearTarjetaHUD("Notificacion", new Vector2(660f, 64f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 154f));
        textoMensajesSistema = CrearTexto("Mensaje", notice, "", 18f, TextAlignmentOptions.Center,
            new Vector2(624f, 56f), Vector2.zero, new Color(0.72f, 0.95f, 1f), FontStyles.Normal);
        textoMensajesSistema.textWrappingMode = TextWrappingModes.Normal;
        notice.gameObject.AddComponent<HudMessageCard>().message = textoMensajesSistema;

        objectivePanel = CrearTarjetaHUD("Mision", new Vector2(430f, 128f),
            Vector2.one, Vector2.one, new Vector2(-24f, -24f));
        objectiveTitle = CrearTexto("Titulo", objectivePanel, "", 14f, TextAlignmentOptions.MidlineLeft,
            new Vector2(390f, 28f), new Vector2(0f, 43f), colorAcento, FontStyles.Bold);
        objectiveDetail = CrearTexto("Detalle", objectivePanel, "", 20f, TextAlignmentOptions.TopLeft,
            new Vector2(390f, 76f), new Vector2(0f, -13f), Color.white, FontStyles.Normal);
        objectiveDetail.textWrappingMode = TextWrappingModes.Normal;
        objectiveDetail.enableAutoSizing = true;
        objectiveDetail.fontSizeMin = 16f;
        objectiveDetail.fontSizeMax = 20f;
        SetObjective(pendingObjectiveTitle, pendingObjectiveDetail);
    }

    public void SetObjective(string title, string detail)
    {
        pendingObjectiveTitle = title;
        pendingObjectiveDetail = detail;
        if (objectivePanel == null) return;
        objectivePanel.gameObject.SetActive(!string.IsNullOrWhiteSpace(title));
        objectiveTitle.text = title ?? string.Empty;
        objectiveDetail.text = detail ?? string.Empty;
    }

    private RectTransform CrearTarjetaHUD(string name, Vector2 size, Vector2 anchor, Vector2 pivot, Vector2 position)
    {
        RectTransform card = CrearImagen(name, hudRoot, size, Vector2.zero, new Color(0.025f, 0.045f, 0.065f, 0.91f));
        card.GetComponent<Image>().raycastTarget = false;
        AnclarHUD(card, anchor, pivot, position);
        AgregarBorde(card.gameObject, new Color(0.2f, 0.55f, 0.63f, 0.5f), new Vector2(1f, -1f));
        return card;
    }

    private static void AnclarHUD(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
    }

    private Image CrearMedidorHUD(RectTransform parent, string label, float y, Color color, out TextMeshProUGUI text)
    {
        text = CrearTexto(label + "_Texto", parent, label + "  100%", 17f,
            TextAlignmentOptions.MidlineLeft, new Vector2(228f, 24f), new Vector2(0f, y), Color.white, FontStyles.Bold);
        RectTransform track = CrearImagen(label + "_Fondo", parent, new Vector2(228f, 9f),
            new Vector2(0f, y - 17f), new Color(0.12f, 0.19f, 0.23f));
        track.GetComponent<Image>().raycastTarget = false;
        Image fill = CrearImagen(label + "_Relleno", track, new Vector2(228f, 9f), Vector2.zero, color).GetComponent<Image>();
        if (meterSprite == null)
            meterSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), Vector2.one * 0.5f);
        fill.sprite = meterSprite;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.raycastTarget = false;
        return fill;
    }

    private void ConfigurarBarra(Image relleno, string etiqueta, Color color, out TextMeshProUGUI texto)
    {
        texto = null;
        if (relleno == null)
        {
            return;
        }

        relleno.raycastTarget = false;
        relleno.color = color;
        Outline borde = relleno.GetComponent<Outline>();
        if (borde == null) borde = relleno.gameObject.AddComponent<Outline>();
        borde.effectColor = new Color(0f, 0f, 0f, 0.85f);
        borde.effectDistance = new Vector2(3f, -3f);

        Transform existing = relleno.transform.Find("TextoHUD");
        if (existing != null)
        {
            texto = existing.GetComponent<TextMeshProUGUI>();
            return;
        }

        RectTransform rect = CrearRect("TextoHUD", relleno.transform, new Vector2(390f, 42f), Vector2.zero);
        texto = rect.gameObject.AddComponent<TextMeshProUGUI>();
        texto.font = TMP_Settings.defaultFontAsset;
        texto.text = etiqueta + "  100%";
        texto.fontSize = 23f;
        texto.fontStyle = FontStyles.Bold;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = Color.white;
        texto.raycastTarget = false;
        Outline textoBorde = texto.gameObject.AddComponent<Outline>();
        textoBorde.effectColor = new Color(0f, 0f, 0f, 0.9f);
        textoBorde.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private void CrearDestelloDanioSiHaceFalta()
    {
        if (destelloDanio != null)
        {
            return;
        }

        RectTransform rect = CrearRect("Destello_Danio", transform, Vector2.zero, Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        destelloDanio = rect.gameObject.AddComponent<Image>();
        destelloDanio.color = new Color(0.95f, 0.02f, 0.02f, 0f);
        destelloDanio.raycastTarget = false;
        destelloDanio.gameObject.SetActive(false);
    }

    private void EstablecerAlphaDestello(float alpha)
    {
        Color color = destelloDanio.color;
        color.a = alpha;
        destelloDanio.color = color;
    }

    public void ActualizarObjetoEquipado(string nombreObjeto)
    {
        if (textoObjetoEquipado != null)
        {
            textoObjetoEquipado.text = nombreObjeto == "Nada" ? "MANO VACÍA  ·  Q MOCHILA" : nombreObjeto.ToUpper() + "  ·  Q MOCHILA";
            textoObjetoEquipado.enableAutoSizing = true;
            textoObjetoEquipado.fontSizeMin = 12f;
            textoObjetoEquipado.fontSizeMax = 16f;
        }

        if (inventarioAbierto)
        {
            ActualizarPanelEquipado();
            MarcarObjetoEquipado();
        }
    }

    public void MostrarInteraccion(string mensaje, UnityEngine.Object owner = null)
    {
        if (inventarioAbierto || GameplayInputBlocked) return;
        interactionOwner = owner;
        if (textoInteraccion != null)
        {
            textoInteraccion.text = mensaje;
            textoInteraccion.gameObject.SetActive(true);
        }
    }

    public void OcultarInteraccion(UnityEngine.Object owner = null)
    {
        if (owner != null && interactionOwner != owner) return;
        interactionOwner = null;
        if (textoInteraccion != null)
        {
            textoInteraccion.gameObject.SetActive(false);
        }
    }

    public void MostrarNotificacion(string mensaje, float duracion = 3f)
    {
        if (textoMensajesSistema != null)
        {
            if (rutinaNotificacion != null) StopCoroutine(rutinaNotificacion);
            rutinaNotificacion = StartCoroutine(RutinaMostrarNotificacion(mensaje, duracion));
        }
    }

    private IEnumerator RutinaMostrarNotificacion(string mensaje, float duracion)
    {
        textoMensajesSistema.text = mensaje;
        textoMensajesSistema.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(duracion);
        textoMensajesSistema.gameObject.SetActive(false);
    }

    private static RectTransform CrearRect(
        string nombre,
        Transform padre,
        Vector2 tamano,
        Vector2 posicion)
    {
        GameObject objeto = new GameObject(nombre, typeof(RectTransform));
        objeto.layer = padre.gameObject.layer;

        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = tamano;
        rect.anchoredPosition = posicion;
        rect.localScale = Vector3.one;
        return rect;
    }

    private static RectTransform CrearImagen(
        string nombre,
        Transform padre,
        Vector2 tamano,
        Vector2 posicion,
        Color color)
    {
        RectTransform rect = CrearRect(nombre, padre, tamano, posicion);
        Image imagen = rect.gameObject.AddComponent<Image>();
        imagen.color = color;
        return rect;
    }

    private static TextMeshProUGUI CrearTexto(
        string nombre,
        Transform padre,
        string contenido,
        float tamanoFuente,
        TextAlignmentOptions alineacion,
        Vector2 tamano,
        Vector2 posicion,
        Color color,
        FontStyles estilo)
    {
        RectTransform rect = CrearRect(nombre, padre, tamano, posicion);
        TextMeshProUGUI texto = rect.gameObject.AddComponent<TextMeshProUGUI>();
        texto.text = contenido;
        texto.fontSize = tamanoFuente;
        texto.alignment = alineacion;
        texto.color = color;
        texto.fontStyle = estilo;
        texto.raycastTarget = false;
        texto.textWrappingMode = TextWrappingModes.NoWrap;

        if (TMP_Settings.defaultFontAsset != null)
        {
            texto.font = TMP_Settings.defaultFontAsset;
        }

        return texto;
    }

    private static void AgregarBorde(GameObject objeto, Color color, Vector2 distancia)
    {
        Outline borde = objeto.AddComponent<Outline>();
        borde.effectColor = color;
        borde.effectDistance = distancia;
        borde.useGraphicAlpha = true;
    }

    private void CrearDecoracionPixel(Transform padre, Vector2 posicion)
    {
        CrearImagen(
            "Remache",
            padre,
            new Vector2(12f, 12f),
            posicion,
            new Color(colorAcento.r, colorAcento.g, colorAcento.b, 0.75f));
    }

    private static string NombreBonito(string itemId)
    {
        return itemId switch
        {
            "orbe" => "Orbe de energía",
            "pizza" => "Pizza",
            "soda" => "Soda energizante",
            "llave" => "Llave antigua",
            "llave_carmesi" => "Llave carmesí",
            "llave_cobalto" => "Llave cobalto",
            "llave_ambar" => "Llave ámbar",
            "roca" => "Roca",
            _ => itemId.Replace("_", " ")
        };
    }

    private static string NombreCorto(string itemId)
    {
        string nombre = NombreBonito(itemId).ToUpper();
        return nombre.Length <= 10 ? nombre : nombre.Substring(0, 9) + ".";
    }

    private static string SiglaItem(string itemId)
    {
        return itemId switch
        {
            "orbe" => "OR",
            "pizza" => "PZ",
            "soda" => "SD",
            "llave" => "LL",
            "llave_carmesi" => "LC",
            "llave_cobalto" => "LA",
            "llave_ambar" => "LM",
            "roca" => "RC",
            _ => itemId.Length >= 2 ? itemId.Substring(0, 2).ToUpper() : itemId.ToUpper()
        };
    }

    private static string DescripcionItem(string itemId)
    {
        return itemId switch
        {
            "orbe" => "Llévalo hasta el motor de la nave y presiona E para depositarlo.",
            "pizza" => "Recupera vida. Cierra la mochila y usa clic izquierdo.",
            "soda" => "Mejora temporalmente tu velocidad. Usa clic izquierdo.",
            "llave" => "Una llave antigua. Puede abrir mecanismos o puertas cerradas.",
            "llave_carmesi" => "Una llave carmesí. Abre la primera puerta de la cámara sellada de Backrooms.",
            "llave_cobalto" => "Una llave cobalto. Abre la segunda puerta de la cámara sellada de Backrooms.",
            "llave_ambar" => "Una llave ámbar. Abre la tercera puerta de la cámara sellada de Backrooms.",
            "roca" => "Equípala y mantén clic izquierdo para cargar el lanzamiento. Suelta para arrojarla y aturdir enemigos. Se consume al lanzar.",
            _ => "Objeto equipado. Cierra la mochila para continuar."
        };
    }

    private static Color ColorItem(string itemId)
    {
        return itemId switch
        {
            "orbe" => new Color(0.08f, 0.68f, 0.92f, 1f),
            "pizza" => new Color(0.88f, 0.38f, 0.10f, 1f),
            "soda" => new Color(0.08f, 0.62f, 0.48f, 1f),
            "llave" => new Color(0.88f, 0.66f, 0.18f, 1f),
            "llave_carmesi" => new Color(.72f,.07f,.055f,1f),
            "llave_cobalto" => new Color(.055f,.24f,.8f,1f),
            "llave_ambar" => new Color(.9f,.53f,.055f,1f),
            "roca" => new Color(0.42f, 0.45f, 0.48f, 1f),
            _ => new Color(0.46f, 0.32f, 0.70f, 1f)
        };
    }

    private static Sprite IconoItem(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
        {
            return null;
        }

        if (iconosCargados.TryGetValue(itemId, out Sprite icono))
        {
            return icono;
        }

        string ruta = itemId switch
        {
            "orbe" => "InventoryIcons/icon_orbe",
            "pizza" => "InventoryIcons/icon_pizza",
            "soda" => "InventoryIcons/icon_soda",
            "llave" => "InventoryIcons/icon_llave",
            "llave_carmesi" => "InventoryIcons/icon_llave",
            "llave_cobalto" => "InventoryIcons/icon_llave",
            "llave_ambar" => "InventoryIcons/icon_llave",
            "roca" => "InventoryIcons/icon_roca",
            _ => string.Empty
        };

        icono = string.IsNullOrEmpty(ruta) ? null : Resources.Load<Sprite>(ruta);
        iconosCargados[itemId] = icono;
        return icono;
    }
}
