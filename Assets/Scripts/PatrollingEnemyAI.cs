using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class PatrollingEnemyAI : MonoBehaviour
{
    public enum EstadoEnemigo { Patrullando, Persiguiendo, InvestigandoPortal }

    [Header("Estado Actual")]
    public EstadoEnemigo estadoActual = EstadoEnemigo.Patrullando;

    [Header("Referencias de Estructura")]
    public Transform cabeza; // Arrastra la esfera/cubo de los ojos aquí
    public Transform jugador;
    public LayerMask capaObstaculos;

    [Header("Visión")]
    public float rangoVision = 12f;
    [Range(0, 360)] public float anguloVision = 90f;

    [Header("Velocidades de Agente")]
    public float velocidadPatrulla = 2.5f;
    public float velocidadPersecucion = 5f;
    [Min(.1f)] public float intervaloActualizarRuta = .3f;

    [Header("Patrulla y Escaneo Visual")]
    public float radioPatrulla = 15f;
    public float tiempoEsperaPunto = 3f;
    public float velocidadGiroCabeza = 4f;
    public float anguloBarridoCabeza = 45f;

    [Header("Ataque y Daño")]
    public float cantidadDaño = 20f;
    public float cooldownAtaque = 1.5f;
    private float tiempoUltimoAtaque;

    // Componentes y variables privadas
    private NavMeshAgent agent;
    private bool esperandoEnPunto;
    private Vector3 ultimaPosicionConocida;
    private Quaternion rotacionCabezaBase;
    private Coroutine corrutinaEscaneo;
    private StoneSentinelPresentation presentation;
    private EnemyStun stun;
    private NavMeshPath ruta;
    private float siguienteRuta, siguienteBusquedaJugador, siguienteRecuperacion;
    private Vector3 destinoSolicitado, puntoFinalRuta, posicionProgreso;
    private float ultimoProgreso;
    private bool tieneDestino;
    private NavMeshQueryFilter Filtro => new NavMeshQueryFilter { agentTypeID=agent.agentTypeID, areaMask=agent.areaMask };
    public bool IsStunned => stun != null && stun.IsStunned;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        ruta = new NavMeshPath();posicionProgreso=transform.position;ultimoProgreso=Time.time;
        stun = GetComponent<EnemyStun>();
        if (stun == null) stun = gameObject.AddComponent<EnemyStun>();

        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }

        if (cabeza != null)
        {
            rotacionCabezaBase = cabeza.localRotation;
        }

        presentation = GetComponent<StoneSentinelPresentation>();
        if (presentation == null) presentation = gameObject.AddComponent<StoneSentinelPresentation>();
        presentation.Initialize(this);

        agent.speed = velocidadPatrulla;
        IrANuevoPuntoPatrulla();

        PortalTeleport.PlayerTeleported += OnJugadorTeletransportado;
    }

    void OnDestroy()
    {
        PortalTeleport.PlayerTeleported -= OnJugadorTeletransportado;
    }

    void Update()
    {
        if (IsStunned) return;
        ActualizarReferenciaJugador();
        if(!AsegurarNavegacion())return;
        bool veAlJugador = PuedeVerAlJugador();

        if (veAlJugador)
        {
            // Si estaba escaneando el entorno y ve al jugador, cancelamos el escaneo inmediatamente
            DetenerEscaneo();

            if(estadoActual!=EstadoEnemigo.Persiguiendo)
            {siguienteRuta=0f;posicionProgreso=transform.position;ultimoProgreso=Time.time;}
            estadoActual = EstadoEnemigo.Persiguiendo;
            ultimaPosicionConocida = jugador.position;
        }

        switch (estadoActual)
        {
            case EstadoEnemigo.Patrullando:
                ComportamientoPatrulla();
                break;

            case EstadoEnemigo.Persiguiendo:
                ComportamientoPersecucion(veAlJugador);
                break;

            case EstadoEnemigo.InvestigandoPortal:
                ComportamientoInvestigacion();
                break;
        }
    }

    #region Comportamientos de IA
    private void ComportamientoPatrulla()
    {
        agent.speed = velocidadPatrulla;

        if (LlegoAlDestino() && !esperandoEnPunto)
        {
            corrutinaEscaneo = StartCoroutine(RutinaEscanearEntorno());
        }
        else if (!esperandoEnPunto)
        {
            if(!agent.hasPath&&!agent.pathPending&&Time.time>=siguienteRuta)IrANuevoPuntoPatrulla();
            ApuntarCabezaSuavemente(transform.rotation);
        }
    }

    private IEnumerator RutinaEscanearEntorno()
    {
        esperandoEnPunto = true;
        agent.isStopped = true;

        float tiempo = 0f;
        while (tiempo < tiempoEsperaPunto)
        {
            tiempo += Time.deltaTime;
            float anguloOculacion = Mathf.Sin(tiempo * velocidadGiroCabeza) * anguloBarridoCabeza;
            Quaternion rotacionDeseada = transform.rotation * Quaternion.Euler(0, anguloOculacion, 0);

            ApuntarCabezaSuavemente(rotacionDeseada);
            yield return null;
        }

        if (cabeza != null)
        {
            cabeza.localRotation = rotacionCabezaBase;
        }

        if(AsegurarNavegacion())agent.isStopped = false;
        IrANuevoPuntoPatrulla();
        esperandoEnPunto = false;
        corrutinaEscaneo = null;
    }

    private void DetenerEscaneo()
    {
        if (corrutinaEscaneo != null)
        {
            StopCoroutine(corrutinaEscaneo);
            corrutinaEscaneo = null;
        }
        esperandoEnPunto = false;
        if (agent != null&&agent.enabled&&agent.isOnNavMesh) agent.isStopped = false;
    }

    private void ComportamientoPersecucion(bool veAlJugadorDirectamente)
    {
        agent.isStopped = false; // Asegura que el agente esté en movimiento
        agent.speed = velocidadPersecucion;

        if (cabeza != null && jugador != null)
        {
            Vector3 dirJugador = (jugador.position - cabeza.position).normalized;
            if (dirJugador != Vector3.zero)
            {
                Quaternion rotacionTarget = Quaternion.LookRotation(dirJugador);
                cabeza.rotation = Quaternion.Slerp(cabeza.rotation, rotacionTarget, Time.deltaTime * 10f);
            }
        }

        bool hayRuta=ActualizarRuta(veAlJugadorDirectamente?jugador.position:ultimaPosicionConocida);
        // A partial route still has useful corners: walk to the last reachable point before giving up.
        if(!veAlJugadorDirectamente&&(!hayRuta||LlegoAlDestino()))
        {estadoActual=EstadoEnemigo.Patrullando;IrANuevoPuntoPatrulla();return;}
        if(Vector3.Distance(transform.position,posicionProgreso)>.2f)
        {posicionProgreso=transform.position;ultimoProgreso=Time.time;}
        else if(Time.time-ultimoProgreso>1.5f&&hayRuta&&!LlegoAlDestino())
        {
            // Recover a stale/blocked route without moving the robot through rocks.
            agent.ResetPath();ActualizarRuta(ultimaPosicionConocida,true);ultimoProgreso=Time.time;
        }
    }

    private void ComportamientoInvestigacion()
    {
        if (!ActualizarRuta(ultimaPosicionConocida)||LlegoAlDestino())
        {
            estadoActual = EstadoEnemigo.Patrullando;
            IrANuevoPuntoPatrulla();
        }
    }

    private void ApuntarCabezaSuavemente(Quaternion rotacionMundoTarget)
    {
        if (cabeza == null) return;
        cabeza.rotation = Quaternion.Slerp(cabeza.rotation, rotacionMundoTarget, Time.deltaTime * velocidadGiroCabeza);
    }

    private void OnJugadorTeletransportado()
    {
        if (IsStunned) return;
        if (estadoActual == EstadoEnemigo.Persiguiendo)
        {
            estadoActual = EstadoEnemigo.InvestigandoPortal;
            agent.speed = velocidadPatrulla;
            ActualizarRuta(ultimaPosicionConocida,true);
        }
    }

    private void IrANuevoPuntoPatrulla()
    {
        if(!AsegurarNavegacion())return;
        tieneDestino=false;siguienteRuta=Time.time+1f;
        for(int intento=0;intento<16;intento++)
        {
            Vector2 desplazamiento=Random.insideUnitCircle*radioPatrulla;
            Vector3 candidato=transform.position+new Vector3(desplazamiento.x,0f,desplazamiento.y);
            if(!NavMesh.SamplePosition(candidato,out NavMeshHit punto,2f,Filtro)||
                Vector3.Distance(transform.position,punto.position)<2f||!agent.CalculatePath(punto.position,ruta)||
                ruta.status!=NavMeshPathStatus.PathComplete)continue;
            agent.isStopped=false;
            if(!agent.SetPath(ruta))continue;
            destinoSolicitado=punto.position;puntoFinalRuta=ruta.corners[ruta.corners.Length-1];tieneDestino=true;return;
        }
    }

    private void ActualizarReferenciaJugador()
    {
        if(jugador!=null&&jugador.gameObject.activeInHierarchy)return;
        jugador=null;
        if(Time.time<siguienteBusquedaJugador)return;
        siguienteBusquedaJugador=Time.time+.5f;
        var actual=GameObject.FindGameObjectWithTag("Player");
        if(actual!=null)jugador=actual.transform;
    }
    private bool AsegurarNavegacion()
    {
        if(agent==null||!agent.enabled)return false;
        if(agent.isOnNavMesh)return true;
        if(Time.time<siguienteRecuperacion)return false;
        siguienteRecuperacion=Time.time+.5f;
        return NavMesh.SamplePosition(transform.position,out NavMeshHit cerca,1.5f,Filtro)&&agent.Warp(cerca.position);
    }
    private bool ActualizarRuta(Vector3 destino,bool forzar=false)
    {
        if(!AsegurarNavegacion())return false;
        if(!forzar&&Time.time<siguienteRuta)return agent.hasPath;
        siguienteRuta=Time.time+intervaloActualizarRuta;
        if(!forzar&&tieneDestino&&agent.hasPath&&!agent.isPathStale&&(destino-destinoSolicitado).sqrMagnitude<.09f)return true;
        if(!NavMesh.SamplePosition(destino,out NavMeshHit objetivo,2f,Filtro)||!agent.CalculatePath(objetivo.position,ruta)||ruta.status==NavMeshPathStatus.PathInvalid)
        {tieneDestino=false;agent.ResetPath();return false;}
        agent.isStopped=false;
        tieneDestino=agent.SetPath(ruta);destinoSolicitado=destino;
        if(tieneDestino&&ruta.corners.Length>0)puntoFinalRuta=ruta.corners[ruta.corners.Length-1];
        return tieneDestino;
    }
    private bool LlegoAlDestino()
    {
        if(!tieneDestino||agent.pathPending)return false;
        float distancia=agent.hasPath?agent.remainingDistance:Vector3.Distance(transform.position,puntoFinalRuta);
        return distancia<=Mathf.Max(.25f,agent.stoppingDistance);
    }

    public bool PuedeVerAlJugador()
    {
        if (IsStunned) return false;
        if (jugador == null || cabeza == null) return false;

        Vector3 direccionAlJugador = (jugador.position - cabeza.position);
        float distancia = direccionAlJugador.magnitude;

        if (distancia <= rangoVision)
        {
            float angulo = Vector3.Angle(cabeza.forward, direccionAlJugador.normalized);

            if (angulo <= anguloVision / 2f)
            {
                Vector3 origenOjos = cabeza.position;
                Vector3 destinoObjetivo = jugador.position + Vector3.up * 0.8f;

                if (!Physics.Linecast(origenOjos, destinoObjetivo, capaObstaculos))
                {
                    return true;
                }
            }
        }

        return false;
    }
    #endregion

    #region Ataque y Daño por Contacto
    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            IntentarHacerDaño(collision.gameObject);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            IntentarHacerDaño(other.gameObject);
        }
    }

    private void IntentarHacerDaño(GameObject objetoJugador)
    {
        if (IsStunned) return;
        if (Time.time >= tiempoUltimoAtaque + cooldownAtaque)
        {
            tiempoUltimoAtaque = Time.time;

            PlayerStats stats = objetoJugador.GetComponent<PlayerStats>();
            if (stats != null)
            {
                stats.TakeDamage(cantidadDaño);
                if (presentation != null) presentation.ShowContactAttack();
            }
        }
    }
    #endregion

    public void InterruptForStun()
    {
        DetenerEscaneo();
        estadoActual = EstadoEnemigo.Patrullando;
        if(agent!=null&&agent.enabled&&agent.isOnNavMesh)agent.ResetPath();
        tieneDestino=false;siguienteRuta=0f;
        tiempoUltimoAtaque = Time.time;
        if (cabeza != null) cabeza.localRotation = rotacionCabezaBase;
    }
}
