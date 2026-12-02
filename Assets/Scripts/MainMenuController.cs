using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Coordina todos los paneles del menú principal y sus ajustes persistentes.
/// Los eventos de los botones se asignan desde la escena para mantener visible
/// el flujo en el Inspector de Unity.
/// </summary>
[DisallowMultipleComponent]
public class MainMenuController : MonoBehaviour
{
    [Header("Navegación")]
    [SerializeField] private GameObject panelMenuPrincipal;
    [SerializeField] private GameObject panelPersonalizar;
    [SerializeField] private GameObject panelConfiguracion;
    [SerializeField] private GameObject panelCreditos;
    [SerializeField] private GameObject panelSalir;
    [SerializeField] private GameObject panelCarga;
    [SerializeField] private GameObject elementoVersion;

    [Header("Cámara")]
    [SerializeField] private CameraTransition cameraTransition;

    [Header("Personalización")]
    [SerializeField] private CharacterAppearance personajePreview;
    [SerializeField] private Image[] muestrasColor;

    [Header("Configuración")]
    [SerializeField] private Slider sliderVolumen;
    [SerializeField] private Slider sliderSensibilidad;
    [SerializeField] private TextMeshProUGUI textoVolumen;
    [SerializeField] private TextMeshProUGUI textoSensibilidad;
    [SerializeField] private TextMeshProUGUI textoPantallaCompleta;

    private void Awake()
    {
        // Gameplay and the launch sequence lock the cursor. Reset scene-wide
        // state when returning here so the menu remains usable after a victory.
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameSettings.Apply();
        SincronizarControles();
        SincronizarColor();
        MostrarSolo(panelMenuPrincipal);

        if (panelCarga != null)
        {
            panelCarga.SetActive(false);
        }
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
        {
            return;
        }

        if (panelMenuPrincipal != null && panelMenuPrincipal.activeSelf)
        {
            AbrirSalir();
        }
        else
        {
            VolverAlMenu();
        }
    }

    public void AbrirPersonalizar()
    {
        SincronizarColor();
        MostrarSolo(panelPersonalizar);

        if (cameraTransition != null)
        {
            cameraTransition.IrAPersonalizar();
        }
    }

    public void AbrirConfiguracion()
    {
        SincronizarControles();
        MostrarSolo(panelConfiguracion);
    }

    public void AbrirCreditos()
    {
        MostrarSolo(panelCreditos);
    }

    public void AbrirSalir()
    {
        MostrarSolo(panelSalir);
    }

    public void VolverAlMenu()
    {
        GameSettings.Save();
        MostrarSolo(panelMenuPrincipal);

        if (cameraTransition != null)
        {
            cameraTransition.IrAMenu();
        }
    }

    public void EstablecerVolumen(float value)
    {
        GameSettings.MasterVolume = value;
        ActualizarTextos();
    }

    public void EstablecerSensibilidad(float value)
    {
        GameSettings.MouseSensitivity = value;
        ActualizarTextos();
    }

    public void AlternarPantallaCompleta()
    {
        GameSettings.Fullscreen = !GameSettings.Fullscreen;
        ActualizarTextos();
    }

    public void SeleccionarColor(int indice)
    {
        CharacterAppearance.SelectColor(indice);

        if (personajePreview != null)
        {
            personajePreview.ApplySelectedColor();
        }

        SincronizarColor();
    }

    public void SalirDelJuego()
    {
        GameSettings.Save();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void MostrarSolo(GameObject panelVisible)
    {
        SetPanelActive(panelMenuPrincipal, panelVisible == panelMenuPrincipal);
        SetPanelActive(panelPersonalizar, panelVisible == panelPersonalizar);
        SetPanelActive(panelConfiguracion, panelVisible == panelConfiguracion);
        SetPanelActive(panelCreditos, panelVisible == panelCreditos);
        SetPanelActive(panelSalir, panelVisible == panelSalir);
        SetPanelActive(elementoVersion, panelVisible == panelMenuPrincipal);
    }

    private void SincronizarControles()
    {
        if (sliderVolumen != null)
        {
            sliderVolumen.SetValueWithoutNotify(GameSettings.MasterVolume);
        }

        if (sliderSensibilidad != null)
        {
            sliderSensibilidad.SetValueWithoutNotify(GameSettings.MouseSensitivity);
        }

        ActualizarTextos();
    }

    private void ActualizarTextos()
    {
        if (textoVolumen != null)
        {
            textoVolumen.text = $"VOLUMEN: {Mathf.RoundToInt(GameSettings.MasterVolume * 100f)}%";
        }

        if (textoSensibilidad != null)
        {
            textoSensibilidad.text = $"SENSIBILIDAD: {Mathf.RoundToInt(GameSettings.MouseSensitivity)}";
        }

        if (textoPantallaCompleta != null)
        {
            textoPantallaCompleta.text = GameSettings.Fullscreen
                ? "PANTALLA COMPLETA: SÍ"
                : "PANTALLA COMPLETA: NO";
        }
    }

    private void SincronizarColor()
    {
        if (muestrasColor == null)
        {
            return;
        }

        int seleccionado = CharacterAppearance.SelectedColorIndex;

        for (int i = 0; i < muestrasColor.Length; i++)
        {
            Image muestra = muestrasColor[i];

            if (muestra == null)
            {
                continue;
            }

            muestra.color = CharacterAppearance.GetColor(i);
            muestra.transform.localScale = i == seleccionado
                ? Vector3.one * 1.15f
                : Vector3.one;

            Outline contorno = muestra.GetComponent<Outline>();

            if (contorno != null)
            {
                contorno.enabled = i == seleccionado;
            }
        }
    }

    private static void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null)
        {
            panel.SetActive(active);
        }
    }

    private void OnDestroy()
    {
        GameSettings.Save();
    }
}
