using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(LineRenderer))]
public class TribalSpearThrowerAI : MonoBehaviour
{
    public enum EstadoTribal { Patrullando, Persiguiendo, Apuntando, Cooldown }

    [Header("Tipo de Enemigo")]
    [Tooltip("Si se marca, el enemigo se quedará fijo en la torre/atalaya con mayor rango y no usará NavMesh.")]
    public bool esGuardiaAtalaya = false;

    [Header("Estado")]
    public EstadoTribal estadoActual = EstadoTribal.Patrullando;

    [Header("Referencias")]
    public Transform jugador;
    public Transform puntoLanzamiento; // Punto cerca de la mano/hombro
    public GameObject prefabLanza;
    public LayerMask capaObstaculos;

    [Header("Detección y Rangos (Círculo 360°)")]
    public float rangoDeteccion = 15f;    // En Atalaya pon ej: 35f
    public float rangoLanzamiento = 12f;   // En Atalaya pon ej: 30f

    [Header("Tiempos de Ataque")]
    public float tiempoApuntado = 1.2f;        // Tiempo total de dibujado de línea
    public float tiempoCongeladoPrevio = 0.4f; // Tiempo final donde la línea se fija para poder esquivar
    public float tiempoVueloLanza = 0.8f;
    public float cooldownEntreAtaques = 2.5f;

    [Header("Sonido de Lanzamiento")]
    public AudioClip sonidoLanzamiento;
    [Range(0f, 1f)] public float volumenLanzamiento = 0.7f;

    [Header("Patrulla (Solo si NO es Atalaya)")]
    public float velocidadPatrulla = 3f;
    public float velocidadPersecucion = 4.5f;
    public float radioPatrulla = 10f;

    [Header("Visualización de Trayectoria")]
    public int puntosLinea = 25;

    [Header("Presentación")]
    [Tooltip("Anima proceduralmente el rig Generic del guardia. Desactívalo al instalar un controlador con animaciones propias.")]
    public bool animacionProcedural = true;

    private NavMeshAgent agent;
    private LineRenderer lineRenderer;
    private bool estaAtacando = false;
    private Vector3 objetivoBloqueado;
    private TribalSpearPresentation presentation;
    private EnemyStun stun;
    public bool IsStunned => stun != null && stun.IsStunned;

    public Vector3 AimTarget => objetivoBloqueado;
    private Vector3 LaunchPosition => presentation != null ? presentation.LaunchPosition : puntoLanzamiento.position;

    void Start()
    {
        if (sonidoLanzamiento == null) sonidoLanzamiento = Resources.Load<AudioClip>("AudioClips/spear_lanzamiento");
        agent = GetComponent<NavMeshAgent>();
        stun = GetComponent<EnemyStun>();
        if (stun == null) stun = gameObject.AddComponent<EnemyStun>();
        lineRenderer = GetComponent<LineRenderer>();

        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }

        ConfigurarLineRenderer();

        if (puntoLanzamiento == null)
        {
            puntoLanzamiento = new GameObject("Spear release point").transform;
            puntoLanzamiento.SetParent(transform, false);
            puntoLanzamiento.localPosition = new Vector3(0.35f, 1.35f, 0.4f);
        }
        if (animacionProcedural)
        {
            presentation = GetComponent<TribalSpearPresentation>();
            if (presentation == null) presentation = gameObject.AddComponent<TribalSpearPresentation>();
            presentation.Initialize(this);
        }

        // Configurar según el tipo de enemigo
        if (esGuardiaAtalaya)
        {
            if (agent != null) agent.enabled = false; // Desactivar movimiento
        }
        else if (agent != null)
        {
            agent.speed = velocidadPatrulla;
            IrANuevoPuntoPatrulla();
        }

        PortalTeleport.PlayerTeleported += OnJugadorTeletransportado;
    }

    void OnDestroy()
    {
        PortalTeleport.PlayerTeleported -= OnJugadorTeletransportado;
    }

    void Update()
    {
        if (IsStunned) return;
        if (jugador == null) return;

        // Detección puramente por CÍRCULO / RADIO 360°
        float distanciaAlJugador = Vector3.Distance(transform.position, jugador.position);
        bool estaEnRadioDeteccion = distanciaAlJugador <= rangoDeteccion;
        bool tieneLineaDeVision = tieneContactoVisual(distanciaAlJugador);

        switch (estadoActual)
        {
            case EstadoTribal.Patrullando:
                lineRenderer.enabled = false;

                if (estaEnRadioDeteccion && tieneLineaDeVision && !estaAtacando)
                {
                    if (distanciaAlJugador <= rangoLanzamiento)
                    {
                        StartCoroutine(RutinaAtaqueLanza());
                    }
                    else if (!esGuardiaAtalaya)
                    {
                        // Si está en radio de visión pero lejos del rango de tiro, persigue
                        estadoActual = EstadoTribal.Persiguiendo;
                    }
                }
                else if (!esGuardiaAtalaya && agent != null && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
                {
                    IrANuevoPuntoPatrulla();
                }
                break;

            case EstadoTribal.Persiguiendo:
                if (!esGuardiaAtalaya && agent != null)
                {
                    agent.isStopped = false;
                    agent.speed = velocidadPersecucion;
                    agent.SetDestination(jugador.position);

                    if (distanciaAlJugador <= rangoLanzamiento && tieneLineaDeVision && !estaAtacando)
                    {
                        StartCoroutine(RutinaAtaqueLanza());
                    }
                    else if (!estaEnRadioDeteccion)
                    {
                        estadoActual = EstadoTribal.Patrullando;
                        agent.speed = velocidadPatrulla;
                        IrANuevoPuntoPatrulla();
                    }
                }
                break;

            case EstadoTribal.Apuntando:
                // Rotar el cuerpo suavemente hacia el jugador
                Vector3 direccionMirada = (objetivoBloqueado - transform.position).normalized;
                direccionMirada.y = 0;
                if (direccionMirada != Vector3.zero)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direccionMirada), Time.deltaTime * 8f);
                }
                break;

            case EstadoTribal.Cooldown:
                lineRenderer.enabled = false;
                break;
        }
    }

    private IEnumerator RutinaAtaqueLanza()
    {
        estaAtacando = true;
        estadoActual = EstadoTribal.Apuntando;

        if (!esGuardiaAtalaya && agent != null)
        {
            agent.isStopped = true;
        }

        lineRenderer.enabled = true;
        lineRenderer.startColor = new Color(1f, 0.58f, 0.18f, 0.8f);
        lineRenderer.endColor = new Color(1f, 0.58f, 0.18f, 0.2f);

        float tiempoSeguimiento = Mathf.Max(0.1f, tiempoApuntado - tiempoCongeladoPrevio);
        float tiempoCongelado = Mathf.Max(0f, tiempoCongeladoPrevio);
        float duracionTotal = tiempoSeguimiento + tiempoCongelado;
        float tiempoTranscurrido = 0f;

        // FASE 1: La línea roja sigue la posición dinámica del jugador
        while (tiempoTranscurrido < tiempoSeguimiento)
        {
            tiempoTranscurrido += Time.deltaTime;
            objetivoBloqueado = jugador.position + Vector3.up * 0.9f; 
            if (presentation != null) presentation.Aim(tiempoTranscurrido / duracionTotal);
            DibujarTrayectoria(LaunchPosition, objetivoBloqueado);
            yield return null;
        }

        // FASE 2: La línea se CONGELA en la última posición registrada para permitir la esquiva
        tiempoTranscurrido = 0f;
        lineRenderer.startColor = new Color(1f, 0.16f, 0.08f, 0.95f);
        lineRenderer.endColor = new Color(1f, 0.16f, 0.08f, 0.35f);
        while (tiempoTranscurrido < tiempoCongelado)
        {
            tiempoTranscurrido += Time.deltaTime;
            if (presentation != null) presentation.Aim((tiempoSeguimiento + tiempoTranscurrido) / duracionTotal);
            // Se dibuja hacia el objetivo congelado
            DibujarTrayectoria(LaunchPosition, objetivoBloqueado);
            yield return null;
        }

        // FASE 3: Lanzamiento final
        if (presentation != null) presentation.PrepareRelease();
        LanzarLanza(objetivoBloqueado);
        if (presentation != null) presentation.Released();

        lineRenderer.enabled = false;
        estadoActual = EstadoTribal.Cooldown;

        yield return new WaitForSeconds(cooldownEntreAtaques);

        if (!esGuardiaAtalaya && agent != null)
        {
            agent.isStopped = false;
        }

        estadoActual = EstadoTribal.Patrullando;
        if (!esGuardiaAtalaya) IrANuevoPuntoPatrulla();
        estaAtacando = false;
    }

    private void LanzarLanza(Vector3 destino)
    {
        if (prefabLanza == null || puntoLanzamiento == null) return;

        Vector3 origen = LaunchPosition;
        Vector3 velocidadInicial = CalcularVelocidadInicial(origen, destino, tiempoVueloLanza);
        SpearProjectile projectile = prefabLanza.GetComponent<SpearProjectile>();
        Vector3 offset = projectile != null ? projectile.rotacionOffset : new Vector3(90f, 0f, 0f);
        GameObject lanzaObj = Instantiate(prefabLanza, origen, Quaternion.LookRotation(velocidadInicial) * Quaternion.Euler(offset));
        SpearAudio.Play(sonidoLanzamiento, origen, volumenLanzamiento, "Lanza_Lanzamiento");
        Rigidbody rbLanza = lanzaObj.GetComponent<Rigidbody>();

        // The shaft now starts at the animated hand and must not hit its own thrower.
        Collider[] proyectilColliders = lanzaObj.GetComponentsInChildren<Collider>();
        foreach (Collider propio in GetComponentsInChildren<Collider>())
            foreach (Collider proyectil in proyectilColliders)
                Physics.IgnoreCollision(propio, proyectil);

        if (rbLanza != null)
        {
            rbLanza.linearVelocity = velocidadInicial;
            rbLanza.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
    }

    private void DibujarTrayectoria(Vector3 origen, Vector3 destino)
    {
        Vector3 velocidadInicial = CalcularVelocidadInicial(origen, destino, tiempoVueloLanza);
        int cantidadPuntos = Mathf.Max(2, puntosLinea);
        lineRenderer.positionCount = cantidadPuntos;

        float pasoTiempo = tiempoVueloLanza / (cantidadPuntos - 1);

        for (int i = 0; i < cantidadPuntos; i++)
        {
            float t = pasoTiempo * i;
            Vector3 punto = origen + velocidadInicial * t + 0.5f * Physics.gravity * (t * t);
            lineRenderer.SetPosition(i, punto);
        }
    }

    private Vector3 CalcularVelocidadInicial(Vector3 origen, Vector3 destino, float tiempoVuelo)
    {
        tiempoVuelo = Mathf.Max(0.05f, tiempoVuelo);
        Vector3 distancia = destino - origen;
        Vector3 distanciaXZ = distancia;
        distanciaXZ.y = 0;

        float velocidadY = (distancia.y - 0.5f * Physics.gravity.y * (tiempoVuelo * tiempoVuelo)) / tiempoVuelo;
        Vector3 velocidadXZ = distanciaXZ / tiempoVuelo;

        return new Vector3(velocidadXZ.x, velocidadY, velocidadXZ.z);
    }

    private void ConfigurarLineRenderer()
    {
        lineRenderer.startWidth = 0.08f;
        lineRenderer.endWidth = 0.02f;
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));

        Gradient gradiente = new Gradient();
        gradiente.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.red, 0.0f), new GradientColorKey(Color.red, 1.0f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.8f, 0.0f), new GradientAlphaKey(0.2f, 1.0f) }
        );
        lineRenderer.colorGradient = gradiente;
        lineRenderer.enabled = false;
    }

    private bool tieneContactoVisual(float distancia)
    {
        if (distancia > rangoDeteccion) return false;

        // Sight stays at eye height rather than following the animated weapon hand.
        Vector3 origen = transform.TransformPoint(new Vector3(0f, 1.4f, 0f));
        Vector3 destino = jugador.position + Vector3.up * 0.9f;

        return !Physics.Linecast(origen, destino, capaObstaculos);
    }

    private void IrANuevoPuntoPatrulla()
    {
        if (esGuardiaAtalaya || agent == null || !agent.enabled) return;

        Vector3 puntoAleatorio = Random.insideUnitSphere * radioPatrulla + transform.position;
        if (NavMesh.SamplePosition(puntoAleatorio, out NavMeshHit hit, radioPatrulla, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
    }

    private void OnJugadorTeletransportado()
    {
        if (IsStunned) return;
        if (estaAtacando)
        {
            StopAllCoroutines();
            lineRenderer.enabled = false;
            estaAtacando = false;
            if (presentation != null) presentation.CancelAttack();
            if (!esGuardiaAtalaya && agent != null) agent.isStopped = false;
            estadoActual = EstadoTribal.Patrullando;
            if (!esGuardiaAtalaya) IrANuevoPuntoPatrulla();
        }
    }

    public void InterruptForStun()
    {
        StopAllCoroutines();
        estaAtacando = false;
        if (lineRenderer != null) lineRenderer.enabled = false;
        if (presentation != null) presentation.CancelAttack();
        estadoActual = EstadoTribal.Patrullando;
        if (!esGuardiaAtalaya && agent != null && agent.enabled && agent.isOnNavMesh)
            agent.isStopped = false;
    }
}
