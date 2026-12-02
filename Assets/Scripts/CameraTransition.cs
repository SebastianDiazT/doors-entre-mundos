using System.Collections;
using UnityEngine;

public class CameraTransition : MonoBehaviour
{
    [Header("Posiciones de Cámara")]
    [SerializeField] private Transform posicionMenu;
    [SerializeField] private Transform posicionPersonalizar;
    
    [Header("Ajustes")]
    [SerializeField, Min(0.01f)] private float velocidad = 3f;

    private Coroutine transicionActual;

    // Se llama desde el botón "Personalizar"
    public void IrAPersonalizar()
    {
        if (transicionActual != null) StopCoroutine(transicionActual);
        transicionActual = StartCoroutine(MoverCamara(posicionPersonalizar));
    }

    // Se llama desde el botón "Volver"
    public void IrAMenu()
    {
        if (transicionActual != null) StopCoroutine(transicionActual);
        transicionActual = StartCoroutine(MoverCamara(posicionMenu));
    }

    private IEnumerator MoverCamara(Transform objetivo)
    {
        if (objetivo == null)
        {
            Debug.LogWarning("No se asignó una posición de destino para la cámara.", this);
            transicionActual = null;
            yield break;
        }

        while (Vector3.Distance(transform.position, objetivo.position) > 0.01f || 
               Quaternion.Angle(transform.rotation, objetivo.rotation) > 0.01f)
        {
            float interpolacion = 1f - Mathf.Exp(-velocidad * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, objetivo.position, interpolacion);
            transform.rotation = Quaternion.Slerp(transform.rotation, objetivo.rotation, interpolacion);
            
            yield return null;
        }

        transform.SetPositionAndRotation(objetivo.position, objetivo.rotation);
        transicionActual = null;
    }
}
