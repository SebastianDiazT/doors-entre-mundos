using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class SpearProjectile : MonoBehaviour
{
    [Header("Configuración de Daño")]
    public float daño = 25f;
    public float tiempoVidaTrasImpacto = 5f;

    [Header("Sonido de Impacto")]
    public AudioClip sonidoImpacto;
    [Range(0f, 1f)] public float volumenImpacto = 0.85f;

    [Header("Ajuste Visual de Punta")]
    [Tooltip("Si la lanza no vuela de punta, ajusta este offset. Ejemplos comunes: (90, 0, 0), (-90, 0, 0) o (0, 90, 0)")]
    public Vector3 rotacionOffset = new Vector3(90f, 0f, 0f); // Inclinación por defecto habitual

    private Rigidbody rb;
    private bool haImpactado = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (sonidoImpacto == null) sonidoImpacto = Resources.Load<AudioClip>("AudioClips/spear_impact");
    }

    void Update()
    {
        // Rota la lanza siguiendo la curvatura real de la parábola
        if (!haImpactado && rb != null && rb.linearVelocity.sqrMagnitude > 0.1f)
        {
            Quaternion rotacionTrayectoria = Quaternion.LookRotation(rb.linearVelocity);
            transform.rotation = rotacionTrayectoria * Quaternion.Euler(rotacionOffset);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (haImpactado) return;

        haImpactado = true;
        Vector3 puntoImpacto = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
        SpearAudio.Play(sonidoImpacto, puntoImpacto, volumenImpacto, "Lanza_Impacto");

        // Desactivar físicas para que la lanza quede clavada
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.isKinematic = true;
        }

        // Quedarse clavada en el objeto/suelo golpeado
        transform.SetParent(collision.transform);

        // Si golpea al jugador, le resta vida
        if (collision.gameObject.CompareTag("Player"))
        {
            PlayerStats stats = collision.gameObject.GetComponent<PlayerStats>();
            if (stats != null)
            {
                stats.TakeDamage(daño);
            }
        }

        Destroy(gameObject, tiempoVidaTrasImpacto);
    }
}
