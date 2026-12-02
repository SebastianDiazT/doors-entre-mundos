using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Una deteccion fija al jugador como objetivo hasta que salga de CityLevel.
/// NavMesh aporta las esquinas; el Rigidbody y las fuerzas de flocking controlan el movimiento.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public sealed class CityZombieFlocking : MonoBehaviour
{
    public Transform player;
    [Header("Flocking")]
    [Min(.1f)] public float detectionDistance = 6f;
    public LayerMask enemyLayer = 1 << 8;
    [Min(0f)] public float followWeight = 2.8f;
    [Min(0f)] public float separationWeight = 2.1f;
    [Min(0f)] public float alignmentWeight = .65f;
    [Min(0f)] public float cohesionWeight = .55f;
    [Min(.1f)] public float moveSpeed = 3.5f;
    [Min(.1f)] public float separationDistance = 1.35f;
    [Min(.1f)] public float stoppingDistance = 1.25f;
    [Min(.1f)] public float acceleration = 8f;
    [Header("Percepcion: oido dominante")]
    [Min(1f)] public float hearingDistance = 80f;
    [Min(1f)] public float sightDistance = 8f;
    [Range(1f,180f)] public float sightAngle = 80f;
    [Tooltip("Solo para investigar ruidos cuando todavia no se identifico al jugador.")]
    [Min(1f)] public float memorySeconds = 9f;
    public LayerMask environmentLayer = 1 << 3;
    [Header("Navegacion y contacto")]
    public int agentTypeID;
    [Min(.2f)] public float repathInterval = .65f;
    public float attackDistance = 1.65f;
    public float attackCooldown = 1.6f;
    [Tooltip("Porcentaje de la salud maxima del jugador que resta cada impacto confirmado.")]
    [Range(0f,100f)] public float attackDamagePercent = 15f;
    [Header("Deambular individual dentro de CityLevel")]
    public CityZombieTerritory territory;
    [Min(.1f)] public float wanderSpeed = 1.2f;
    [Min(5f)] public float wanderRadius = 30f;
    public Vector2 wanderPause = new Vector2(.6f,2.5f);
    [Header("Alerta de deteccion")]
    [Min(1f)] public float screamHearingRadius=48f;
    public Vector3 Velocity { get; private set; }
    public bool HasPlayerTarget => hasPlayerTarget;
    public bool IsAlerted => hasPlayerTarget || Time.time < lastStimulusTime + memorySeconds;
    public Vector3 LastKnownPosition => lastKnownPosition;
    public int NeighborCount => neighbors.Count;
    public string Awareness => hasPlayerTarget ? "Persiguiendo al jugador" : (IsAlerted ? "Investigando ruido" : "Deambulando");
    public bool HasWanderTarget => hasWanderTarget;
    public Vector3 WanderDestination => wanderDestination;
    public Vector3 SeparationForce { get; private set; }
    public Vector3 AlignmentForce { get; private set; }
    public Vector3 CohesionForce { get; private set; }
    public Vector3 VisualForward => animator!=null?animator.transform.forward:transform.forward;

    Rigidbody body;
    Animator animator;
    CityZombieAudio zombieAudio;
    PlayerStats playerStats;
    NavMeshPath path;
    readonly List<CityZombieFlocking> neighbors = new List<CityZombieFlocking>(32);
    readonly Collider[] overlaps = new Collider[96];
    Vector3[] corners = new Vector3[0];
    int cornerIndex;
    Vector3 lastKnownPosition, lastPathTarget;
    float lastStimulusTime = float.NegativeInfinity, nextSense, nextPath, nextAttack, hitAt = -1f;
    bool seesPlayer, pendingHit;
    bool hasPlayerTarget;
    bool hasWanderTarget;
    Vector3 wanderDestination, wanderProgressPosition;
    float nextWanderDecision, nextWanderProgress;
    NavMeshPath wanderPath;
    NavMeshQueryFilter Filter => new NavMeshQueryFilter { agentTypeID = agentTypeID, areaMask = NavMesh.AllAreas };

    void Awake()
    {
        body = GetComponent<Rigidbody>(); animator = GetComponentInChildren<Animator>(); path = new NavMeshPath();wanderPath=new NavMeshPath();
        if(territory==null) territory=GetComponentInParent<CityZombieTerritory>();
        zombieAudio=GetComponent<CityZombieAudio>();if(zombieAudio==null)zombieAudio=gameObject.AddComponent<CityZombieAudio>();
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        if (animator != null) animator.applyRootMotion = false;
        nextSense = Time.time + Random.Range(0f,.2f); nextPath = Time.time + Random.Range(0f,repathInterval);
        nextWanderDecision=Time.time+Random.Range(0f,2f);
    }
    void OnEnable() { CityNoise.Emitted += Hear; }
    void OnDisable() { CityNoise.Emitted -= Hear; if (body != null) ResetMotion(); }
    void Hear(CityNoise.Stimulus noise)
    {
        if(!CanTrackPlayer()) return;
        float radius = Mathf.Min(noise.radius, hearingDistance);
        if ((noise.position - transform.position).sqrMagnitude > radius * radius) return;
        if(noise.kind==CityNoise.Kind.ZombieAlert) { AcquirePlayer(noise.target,false);return; }
        if(noise.kind==CityNoise.Kind.Running) { AcquirePlayer(player!=null?player:(territory!=null?territory.player:null),true);return; }
        if(hasPlayerTarget)return; // An alarm must never displace an identified player.
        Remember(noise.position, noise.time);
    }
    void AcquirePlayer(Transform target,bool announce)
    {
        if(target==null || (territory!=null&&!territory.CanTrack(target)))return;
        var stats=target.GetComponent<PlayerStats>();if(stats!=null&&stats.IsDead)return;
        player=target;playerStats=stats;
        if(hasPlayerTarget)return;
        hasPlayerTarget=true;lastKnownPosition=player.position;lastStimulusTime=Time.time;
        hasWanderTarget=false;corners=new Vector3[0];cornerIndex=0;nextPath=Time.time;
        if(announce && (territory==null || territory.TryReserveAlert()))
        {
            zombieAudio.PlayAlert();
            CityNoise.Emit(transform.position,screamHearingRadius,CityNoise.Kind.ZombieAlert,player);
        }
    }
    void Remember(Vector3 position, float originalTime)
    {
        if (originalTime <= lastStimulusTime) return;
        if(!IsAlerted) { corners=new Vector3[0];nextPath=Time.time;hasWanderTarget=false; }
        lastKnownPosition = position; lastStimulusTime = originalTime;
    }
    bool CanTrackPlayer()
    { return territory==null || territory.CanTrack(player); }
    public void ReturnToWandering()
    {
        hasPlayerTarget=false;lastStimulusTime=float.NegativeInfinity;seesPlayer=false;pendingHit=false;hitAt=-1f;
        corners=new Vector3[0];cornerIndex=0;nextPath=Time.time;
        hasWanderTarget=false;nextWanderDecision=Time.time+Random.Range(0f,.6f);
        if(animator!=null) animator.ResetTrigger("Attack");
        if(zombieAudio!=null)zombieAudio.StopForWandering();
    }
    public void ResetMotion()
    {
        Velocity = Vector3.zero; body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
    }
    public List<CityZombieFlocking> GetNeighbors()
    {
        neighbors.Clear();
        int count = Physics.OverlapSphereNonAlloc(body.position, detectionDistance, overlaps, enemyLayer, QueryTriggerInteraction.Ignore);
        for (int i=0;i<count;i++)
        {
            CityZombieFlocking other = overlaps[i].GetComponentInParent<CityZombieFlocking>();
            if (other != null && other != this && other.isActiveAndEnabled && !neighbors.Contains(other))
                neighbors.Add(other);
        }
        return neighbors;
    }
    public Vector3 CalculateSeparationForce()
    {
        Vector3 force = Vector3.zero;
        foreach (CityZombieFlocking other in neighbors)
        {
            Vector3 away = Flat(body.position - other.body.position); float distance = away.magnitude;
            if (distance >= separationDistance) continue;
            if (distance < .001f) away = GetInstanceID() < other.GetInstanceID() ? Vector3.right : Vector3.left;
            force += away.normalized * (separationDistance / Mathf.Max(distance,.05f) - 1f);
        }
        return Vector3.ClampMagnitude(force, 2.5f);
    }
    public Vector3 ApplyAlignment()
    {
        Vector3 direction = Vector3.zero; int count = 0;
        foreach (CityZombieFlocking other in neighbors)
            if (other.IsAlerted && other.Velocity.sqrMagnitude > .05f) { direction += Flat(other.transform.forward); count++; }
        return count == 0 ? Vector3.zero : direction.normalized;
    }
    public Vector3 ApplyCohesion()
    {
        Vector3 center = Vector3.zero; int count = 0;
        foreach (CityZombieFlocking other in neighbors)
            if (other.IsAlerted) { center += other.body.position; count++; }
        return count == 0 ? Vector3.zero : Vector3.ClampMagnitude(Flat(center / count - body.position) / detectionDistance, 1f);
    }
    public bool CanSeePlayer()
    {
        if (player == null || !CanTrackPlayer() || (playerStats != null && playerStats.IsDead)) return false;
        Vector3 delta = player.position + Vector3.up * .9f - (body.position + Vector3.up * 1.5f);
        if (delta.sqrMagnitude > sightDistance * sightDistance || Mathf.Abs(delta.y) > 3f) return false;
        if (Flat(delta).sqrMagnitude > 2.25f && Vector3.Angle(transform.forward,Flat(delta)) > sightAngle * .5f) return false;
        return !Physics.Linecast(body.position + Vector3.up * 1.5f, player.position + Vector3.up * .9f,
            environmentLayer, QueryTriggerInteraction.Ignore);
    }
    void Sense()
    {
        if (player == null)
        {
            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null) player = movement.transform;
        }
        if (player != null && playerStats == null) playerStats = player.GetComponent<PlayerStats>();
        if(!CanTrackPlayer() || (playerStats!=null&&playerStats.IsDead)) { seesPlayer=false;return; }
        seesPlayer = CanSeePlayer();
        if (seesPlayer) AcquirePlayer(player,true);
        // Recruit nearby individuals, retaining the ORIGINAL timestamp: no immortal alert loops.
        foreach (CityZombieFlocking other in neighbors)
            if (other.IsAlerted &&
                !Physics.Linecast(body.position + Vector3.up, other.body.position + Vector3.up, environmentLayer, QueryTriggerInteraction.Ignore))
            {
                if(other.HasPlayerTarget)AcquirePlayer(other.player,false);
                else if(!hasPlayerTarget&&other.lastStimulusTime>lastStimulusTime)Remember(other.lastKnownPosition,other.lastStimulusTime);
            }
    }
    Vector3 FollowPath(Vector3 destination,float stopDistance)
    {
        NavMeshQueryFilter filter = Filter;
        if (!NavMesh.SamplePosition(body.position, out NavMeshHit origin, 1.5f, filter)) return Vector3.zero;
        if (Time.time >= nextPath)
        {
            nextPath = Time.time + repathInterval;
            if (NavMesh.SamplePosition(destination, out NavMeshHit goal, 3f, filter) &&
                NavMesh.CalculatePath(origin.position, goal.position, filter, path))
            { corners = path.corners; cornerIndex = corners.Length > 1 ? 1 : 0; lastPathTarget = destination; }
            else corners = new Vector3[0];
        }
        while (cornerIndex < corners.Length - 1 && Flat(corners[cornerIndex] - body.position).sqrMagnitude < .8f * .8f) cornerIndex++;
        if (cornerIndex >= corners.Length) return Vector3.zero;
        float remaining = Flat(lastPathTarget - body.position).magnitude;
        Vector3 direction = Flat(corners[cornerIndex] - body.position).normalized;
        return direction * Mathf.Clamp01((remaining - stopDistance) / 1.5f);
    }
    Vector3 Wander()
    {
        if(hasWanderTarget)
        {
            if(Flat(wanderDestination-body.position).sqrMagnitude<2.25f)
            {hasWanderTarget=false;corners=new Vector3[0];nextWanderDecision=Time.time+Random.Range(wanderPause.x,wanderPause.y);}
            else if(Time.time>=nextWanderProgress)
            {
                if(Flat(body.position-wanderProgressPosition).sqrMagnitude<.5f)
                {hasWanderTarget=false;corners=new Vector3[0];nextWanderDecision=Time.time+.2f;}
                nextWanderProgress=Time.time+7f;wanderProgressPosition=body.position;
            }
        }
        if(!hasWanderTarget && Time.time>=nextWanderDecision) PickWanderTarget();
        return hasWanderTarget?FollowPath(wanderDestination,.7f):Vector3.zero;
    }
    void PickWanderTarget()
    {
        nextWanderDecision=Time.time+1.5f;
        if(!NavMesh.SamplePosition(body.position,out NavMeshHit from,1.5f,Filter)) return;
        for(int attempt=0;attempt<16;attempt++)
        {
            // Independent choices: no alignment or cohesion until a threat brings them together.
            Vector2 offset=Random.insideUnitCircle.normalized*Random.Range(10f,wanderRadius);
            Vector3 candidate=body.position+new Vector3(offset.x,0f,offset.y);
            if(territory!=null && Random.value<.15f) candidate=territory.RandomPosition();
            if(territory!=null && !territory.Contains(candidate)) continue;
            if(!NavMesh.SamplePosition(candidate,out NavMeshHit goal,3f,Filter) ||
                Mathf.Abs(goal.position.y-from.position.y)>1f || Flat(goal.position-body.position).sqrMagnitude<36f ||
                (territory!=null&&!territory.Contains(goal.position))) continue;
            if(!NavMesh.CalculatePath(from.position,goal.position,Filter,wanderPath)||wanderPath.status!=NavMeshPathStatus.PathComplete) continue;
            wanderDestination=goal.position;hasWanderTarget=true;
            corners=wanderPath.corners;cornerIndex=corners.Length>1?1:0;
            lastPathTarget=wanderDestination;nextPath=Time.time+repathInterval;
            wanderProgressPosition=body.position;nextWanderProgress=Time.time+7f;return;
        }
    }
    Vector3 AvoidObstacles(Vector3 forward)
    {
        if (forward.sqrMagnitude < .01f) return Vector3.zero;
        if (!Physics.SphereCast(body.position + Vector3.up * .85f, .42f, forward.normalized,
                out RaycastHit hit, 1.3f, environmentLayer, QueryTriggerInteraction.Ignore)) return Vector3.zero;
        Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
        float left = Physics.Raycast(body.position + Vector3.up, -side, out RaycastHit l, 2f, environmentLayer) ? l.distance : 2f;
        float right = Physics.Raycast(body.position + Vector3.up, side, out RaycastHit r, 2f, environmentLayer) ? r.distance : 2f;
        return Flat(hit.normal) * 1.8f + side * (right >= left ? 1f : -1f);
    }
    void FixedUpdate()
    {
        GetNeighbors();
        if (Time.time >= nextSense) { nextSense = Time.time + .2f; Sense(); }
        if ((!CanTrackPlayer() || (playerStats != null && playerStats.IsDead)) && (IsAlerted||seesPlayer||pendingHit))
            ReturnToWandering();
        if(hasPlayerTarget && player!=null)lastKnownPosition=player.position;
        bool alerted=IsAlerted;
        Vector3 follow = alerted ? FollowPath(lastKnownPosition,stoppingDistance) : Wander();
        SeparationForce = CalculateSeparationForce(); AlignmentForce = alerted?ApplyAlignment():Vector3.zero; CohesionForce = alerted?ApplyCohesion():Vector3.zero;
        float distance = Flat(lastKnownPosition - body.position).magnitude;
        float flockFade = Mathf.Clamp01((distance - stoppingDistance) / 3f);
        Vector3 force = follow * followWeight + SeparationForce * separationWeight +
            (AlignmentForce * alignmentWeight + CohesionForce * cohesionWeight) * flockFade + AvoidObstacles(follow) * 2.4f;
        float speed=alerted?moveSpeed:wanderSpeed;
        Vector3 target = force.sqrMagnitude < .0025f ? Vector3.zero : force.normalized * speed * Mathf.Min(1f,force.magnitude);
        if (alerted && distance < stoppingDistance) target = Vector3.ClampMagnitude(SeparationForce,1f) * .8f;
        Velocity = Vector3.MoveTowards(Velocity,target,acceleration * Time.fixedDeltaTime);
        // Project the next step onto this city mesh, keeping boids out of buildings and over ledges.
        if (Velocity.sqrMagnitude > .001f && NavMesh.SamplePosition(body.position,out NavMeshHit start,1.5f,Filter) &&
            NavMesh.Raycast(start.position,start.position + Velocity * Time.fixedDeltaTime * 3f,out NavMeshHit edge,Filter))
        {
            Vector3 along = Vector3.ProjectOnPlane(Velocity,Flat(edge.normal).normalized);
            Velocity = Flat(along) * .6f;
        }
        Vector3 actual = Velocity; actual.y = body.linearVelocity.y;
        body.linearVelocity = actual;
        body.angularVelocity=Vector3.zero;
        if (Velocity.sqrMagnitude > .025f)
            body.MoveRotation(Quaternion.RotateTowards(body.rotation,Quaternion.LookRotation(Velocity),360f * Time.fixedDeltaTime));
        if (animator != null) animator.SetFloat("Speed",Velocity.magnitude,.15f,Time.fixedDeltaTime);
        Attack();
    }
    void LateUpdate()
    {
        if(animator==null||body==null)return;
        // Correct the rendered head/body after animation and rigidbody interpolation.
        Vector3 heading=Flat(body.linearVelocity);
        if(heading.sqrMagnitude<.04f&&hasPlayerTarget&&player!=null)heading=Flat(player.position-body.position);
        if(heading.sqrMagnitude>.01f)animator.transform.rotation=Quaternion.LookRotation(heading,Vector3.up);
    }
    void Attack()
    {
        if(!CanTrackPlayer() || !IsAlerted) {pendingHit=false;return;}
        if (pendingHit && Time.time >= hitAt)
        {
            pendingHit = false;
            if (playerStats != null && !playerStats.IsDead && Flat(player.position - body.position).sqrMagnitude <= attackDistance * attackDistance &&
                Mathf.Abs(player.position.y - body.position.y) < 2f &&
                !Physics.Linecast(body.position + Vector3.up,player.position + Vector3.up,environmentLayer,QueryTriggerInteraction.Ignore))
            {
                playerStats.TakeDamage(playerStats.maxHealth*attackDamagePercent*.01f);zombieAudio.PlayBite();
            }
        }
        if (!seesPlayer || !IsAlerted || playerStats == null || playerStats.IsDead || Time.time < nextAttack) return;
        if ((player.position - body.position).sqrMagnitude > attackDistance * attackDistance) return;
        nextAttack = Time.time + attackCooldown; pendingHit = true; hitAt = Time.time + .4f;
        if (animator != null) animator.SetTrigger("Attack");
    }
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(transform.position,detectionDistance);
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position,separationDistance);
        Gizmos.color = new Color(1f,.4f,0f,.3f); Gizmos.DrawWireSphere(transform.position,hearingDistance);
        Gizmos.color = Color.red;
        Vector3 eye = transform.position + Vector3.up * 1.5f;
        Gizmos.DrawRay(eye,Quaternion.Euler(0f,-sightAngle*.5f,0f)*transform.forward*sightDistance);
        Gizmos.DrawRay(eye,Quaternion.Euler(0f,sightAngle*.5f,0f)*transform.forward*sightDistance);
        if (Application.isPlaying && IsAlerted) Gizmos.DrawLine(eye,lastKnownPosition+Vector3.up);
        else if(Application.isPlaying && hasWanderTarget) { Gizmos.color=Color.green;Gizmos.DrawLine(eye,wanderDestination+Vector3.up); }
    }
}
