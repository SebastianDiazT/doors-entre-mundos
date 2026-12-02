using System.Collections;
using UnityEngine;

/// <summary>
/// Al entrar al laboratorio, monitores se encienden con estática y una figura breve.
/// </summary>
[RequireComponent(typeof(Collider))]
public class MonitorStaticScare : MonoBehaviour
{
    [SerializeField] private Renderer[] monitors;
    [SerializeField] private GameObject figureSilhouette;
    [SerializeField] private Color staticColor = new Color(0.85f, 0.85f, 0.9f, 1f);
    [SerializeField] private float figureDuration = 0.35f;

    private bool triggered;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void Awake()
    {
        if (figureSilhouette != null)
        {
            figureSilhouette.SetActive(false);
        }

        if (monitors != null)
        {
            for (int i = 0; i < monitors.Length; i++)
            {
                if (monitors[i] != null)
                {
                    monitors[i].enabled = false;
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggered || !other.CompareTag("Player"))
        {
            return;
        }

        triggered = true;
        StartCoroutine(ScareRoutine());
    }

    private IEnumerator ScareRoutine()
    {
        if (monitors != null)
        {
            for (int i = 0; i < monitors.Length; i++)
            {
                if (monitors[i] == null)
                {
                    continue;
                }

                monitors[i].enabled = true;
                monitors[i].material.color = staticColor;
            }
        }

        if (figureSilhouette != null)
        {
            figureSilhouette.SetActive(true);
        }

        yield return new WaitForSeconds(figureDuration);

        if (figureSilhouette != null)
        {
            figureSilhouette.SetActive(false);
        }
    }
}
