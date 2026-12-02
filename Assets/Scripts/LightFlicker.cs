using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Light))]
public class LightFlicker : MonoBehaviour
{
    private Light lamp;

    [Header("Intensidad")]
    public float normalIntensity = 2.5f;
    public float flickerIntensity = 0.4f;

    [Header("Tiempo entre parpadeos")]
    public float minWaitTime = 5f;
    public float maxWaitTime = 10f;

    [Header("Cantidad de parpadeos")]
    public int minFlickers = 2;
    public int maxFlickers = 5;

    [Header("Velocidad del parpadeo")]
    public float minFlickerSpeed = 0.04f;
    public float maxFlickerSpeed = 0.12f;

    void Start()
    {
        lamp = GetComponent<Light>();
        lamp.intensity = normalIntensity;

        StartCoroutine(FlickerRoutine());
    }

    IEnumerator FlickerRoutine()
    {
        while (true)
        {
            // Espera varios segundos antes de volver a parpadear
            yield return new WaitForSeconds(Random.Range(minWaitTime, maxWaitTime));

            int flickers = Random.Range(minFlickers, maxFlickers + 1);

            for (int i = 0; i < flickers; i++)
            {
                lamp.intensity = flickerIntensity;
                yield return new WaitForSeconds(Random.Range(minFlickerSpeed, maxFlickerSpeed));

                lamp.intensity = normalIntensity;
                yield return new WaitForSeconds(Random.Range(minFlickerSpeed, maxFlickerSpeed));
            }
        }
    }
}