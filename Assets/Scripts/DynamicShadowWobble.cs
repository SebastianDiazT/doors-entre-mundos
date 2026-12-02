using UnityEngine;

/// <summary>
/// Mueve ligeramente la luz para que las sombras se deslicen aunque no haya nadie.
/// </summary>
[RequireComponent(typeof(Light))]
public class DynamicShadowWobble : MonoBehaviour
{
    [SerializeField] private float radius = 0.35f;
    [SerializeField] private float speed = 0.35f;
    [SerializeField] private bool pulseIntensity;
    [SerializeField] private float intensityPulse = 0.12f;

    private Light lamp;
    private Vector3 origin;
    private float baseIntensity;
    private float seed;

    private void Awake()
    {
        lamp = GetComponent<Light>();
        origin = transform.localPosition;
        baseIntensity = lamp.intensity;
        seed = Random.Range(0f, 100f);
        lamp.shadows = LightShadows.Soft;
    }

    private void Update()
    {
        float t = Time.time * speed + seed;
        Vector3 offset = new Vector3(
            Mathf.Sin(t * 1.1f) * radius,
            Mathf.Sin(t * 0.7f) * radius * 0.35f,
            Mathf.Cos(t * 0.9f) * radius);

        transform.localPosition = origin + offset;

        if (pulseIntensity)
        {
            lamp.intensity = baseIntensity * (1f + Mathf.Sin(t * 1.7f) * intensityPulse);
        }
    }
}
