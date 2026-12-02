using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class LoadingManager : MonoBehaviour
{
    [Header("Pantalla de carga")]
    [SerializeField] private GameObject panelCarga;
    [SerializeField] private Slider barraProgreso;
    [SerializeField] private TextMeshProUGUI textoProgreso;

    [Header("Escena a cargar")]
    [SerializeField] private string nombreEscena = SceneNames.Lobby;

    public void IniciarJuego()
    {
        StartCoroutine(CargarEscena(nombreEscena));
    }

    public void CargarEscenaPorNombre(string escena)
    {
        StartCoroutine(CargarEscena(escena));
    }

    private IEnumerator CargarEscena(string escena)
    {
        if (string.IsNullOrWhiteSpace(escena))
        {
            Debug.LogError("LoadingManager: nombre de escena vacío.", this);
            yield break;
        }

        if (!Application.CanStreamedLevelBeLoaded(escena))
        {
            Debug.LogError(
                $"LoadingManager: la escena '{escena}' no está en Build Settings.",
                this);
            yield break;
        }

        if (panelCarga != null)
        {
            panelCarga.SetActive(true);
        }

        AsyncOperation carga = SceneManager.LoadSceneAsync(escena);
        carga.allowSceneActivation = false;

        float progresoFalso = 0f;

        while (!carga.isDone)
        {
            float progresoReal = Mathf.Clamp01(carga.progress / 0.9f);
            progresoFalso = Mathf.MoveTowards(progresoFalso, progresoReal, Time.deltaTime * 0.5f);

            if (barraProgreso != null)
            {
                barraProgreso.value = progresoFalso;
            }

            if (textoProgreso != null)
            {
                textoProgreso.text = Mathf.RoundToInt(progresoFalso * 100f) + "%";
            }

            if (progresoFalso >= 0.99f)
            {
                carga.allowSceneActivation = true;
            }

            yield return null;
        }
    }
}
