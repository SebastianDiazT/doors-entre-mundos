using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class BackroomsMonsterAI : MonoBehaviour
{
    public enum State { Dormant,Wander,Chase,Search,Attack,Execution }
    public static BackroomsMonsterAI Instance {get;private set;}
    public BackroomsLevel level;
    public GameObject visual;
    public Animator animator;
    public Transform head;
    public Vector3[] patrolPoints;
    public float wanderSpeed=1.65f,chaseSpeed=4.8f,damage=50f,attackDistance=1.35f;
    public float orbitMinimum=18f,orbitMaximum=32f,visionDistance=4.5f;
    public State CurrentState {get;private set;}=State.Dormant;
    public Vector3 LastKnownPosition {get;private set;}
    public float LastHeardTime {get;private set;}=-100f;
    public bool IsActive=>CurrentState!=State.Dormant;
    public bool IsStunned=>stun!=null&&stun.IsStunned;
    public bool AgentMoving=>agent!=null&&agent.enabled&&agent.isOnNavMesh&&agent.velocity.sqrMagnitude>.08f;
    public float PlayerDistance=>player!=null?Vector3.Distance(transform.position,player.transform.position):999f;
    public NavMeshAgent Agent=>agent;
    NavMeshAgent agent;
    EnemyStun stun;
    BackroomsMonsterAudio sound;
    BackroomsJumpscare jumpscare;
    PlayerInventory2 player;
    PlayerStats stats;
    NavMeshPath path;
    readonly Vector3[] corners=new Vector3[256];
    readonly List<Vector3> candidates=new List<Vector3>();
    readonly System.Random random=new System.Random(71130);
    float nextSense,nextDestination,lastContact=-100f,searchUntil,attackStart,nextAttack,nextRepath,lastProgressTime;
    Vector3 lastProgressPoint;
    Vector3 visualRest;
    float attackVisualOffset;
    Vector3 visualRestScale;
    float sightExposure,lastWalkNoise=-100f;
    int walkingEvidence;
    bool appliedAttack;
    string currentAnimation;
    NavMeshQueryFilter Filter=>new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=NavMesh.AllAreas};
    void Awake(){path=new NavMeshPath();Instance=this;agent=GetComponent<NavMeshAgent>();stun=GetComponent<EnemyStun>();sound=GetComponent<BackroomsMonsterAudio>();jumpscare=GetComponent<BackroomsJumpscare>();agent.enabled=false;if(visual!=null){visualRest=visual.transform.localPosition;visualRestScale=visual.transform.localScale;visual.SetActive(false);}}
    void OnEnable(){Instance=this;PortalTeleport.PlayerTeleported+=PortalChanged;}
    void OnDisable(){PortalTeleport.PlayerTeleported-=PortalChanged;Suspend();if(Instance==this)Instance=null;}
    void PortalChanged(){if(level!=null&&PlayerInventory2.Instance!=null&&!level.Contains(PlayerInventory2.Instance.transform.position))Suspend();}
    void Update()
    {
        player=PlayerInventory2.Instance;stats=player!=null?player.GetComponent<PlayerStats>():null;
        if(CurrentState==State.Execution&&jumpscare!=null&&jumpscare.IsPlaying)return;
        if(player==null||stats==null||stats.IsDead||level==null||!level.Contains(player.transform.position)){Suspend();return;}
        if(CurrentState==State.Dormant){Wake();if(CurrentState==State.Dormant)return;}
        if(Time.timeScale<=0f||!player.GameplayInputAllowed)return;
        if(IsStunned){if(CurrentState==State.Attack){CurrentState=State.Search;searchUntil=Time.time+7f;}return;}
        if(!agent.enabled||!agent.isOnNavMesh)return;
        if(CurrentState==State.Attack){UpdateAttack();return;}
        if(Time.time>=nextSense)
        {
            nextSense=Time.time+.18f;
            if(CanSeePlayer())
            {
                var movement=player.GetComponent<PlayerMovement>();
                float confirmation=movement!=null&&movement.IsRunning ? .12f:movement!=null&&movement.IsMoving ? .65f:1.1f;
                sightExposure+=.18f;
                if(sightExposure>=confirmation||CurrentState==State.Chase){LastKnownPosition=player.transform.position;lastContact=Time.time;EnterChase();}
            }
            else sightExposure=0f;
            if(PlayerDistance<=attackDistance&&HasClearContact()){BeginAttack();return;}
        }
        if(CurrentState==State.Chase)
        {
            agent.speed=chaseSpeed;SetDestination(LastKnownPosition);
            if(Time.time-lastContact>3.5f&&Time.time-LastHeardTime>3.5f)
            {CurrentState=State.Search;searchUntil=Time.time+9f;nextDestination=0f;}
        }
        else if(CurrentState==State.Search)
        {
            agent.speed=2.15f;
            if(Time.time>=searchUntil){CurrentState=State.Wander;nextDestination=0f;}
            else if(Time.time>=nextDestination||Arrived()&&Time.time>=nextDestination-1f)ChooseDestination(LastKnownPosition,1f,8f,3f);
        }
        else
        {
            agent.speed=wanderSpeed;
            if(Time.time>=nextDestination||Arrived()&&Time.time>=nextDestination-1f)ChooseDestination(player.transform.position,orbitMinimum,orbitMaximum,5f);
        }
        if(AgentMoving){Face(agent.velocity);Play(CurrentState==State.Chase?"Run":"Walk");lastProgressPoint=transform.position;lastProgressTime=Time.time;}
        else
        {
            Play("Idle");
            if(!Arrived()&&Time.time-lastProgressTime>2f){nextRepath=0f;nextDestination=0f;lastProgressTime=Time.time;}
        }
    }
    void Wake()
    {
        if(patrolPoints==null||patrolPoints.Length==0)return;
        candidates.Clear();
        foreach(var point in patrolPoints)
        {
            float distance=PathDistance(player.transform.position,point);
            if(distance>=orbitMinimum+2f&&distance<=orbitMaximum+4f&&!ClearLine(player.transform.position+Vector3.up,point+Vector3.up*1.4f))candidates.Add(point);
        }
        if(candidates.Count==0)return; // Never materialize directly in front of the player.
        transform.position=candidates[random.Next(candidates.Count)];agent.enabled=true;
        if(!agent.Warp(transform.position)||!agent.isOnNavMesh){agent.enabled=false;return;}
        if(visual!=null)visual.SetActive(true);agent.isStopped=false;CurrentState=State.Wander;
        lastProgressTime=Time.time;nextDestination=0f;LastHeardTime=-100f;lastContact=-100f;sightExposure=0f;walkingEvidence=0;lastWalkNoise=-100f;currentAnimation=null;Play("Walk");
    }
    public void Suspend()
    {
        if(agent!=null&&agent.enabled){if(agent.isOnNavMesh){agent.ResetPath();agent.isStopped=true;}agent.enabled=false;}
        if(visual!=null)visual.SetActive(false);CurrentState=State.Dormant;LastHeardTime=-100f;lastContact=-100f;sightExposure=0f;walkingEvidence=0;lastWalkNoise=-100f;appliedAttack=false;sound?.StopSounds();
    }
    public bool HearNoise(Vector3 position,float radius,string kind)
    {
        if(!IsActive||CurrentState==State.Execution||IsStunned||stats==null||stats.IsDead||!level.Contains(position))return false;
        if((position-transform.position).sqrMagnitude>radius*radius)return false;
        float distance=PathDistance(transform.position,position);if(distance<0f||distance>radius)return false;
        LastKnownPosition=position;LastHeardTime=Time.time;lastContact=Time.time;
        if(kind=="pasos"&&CurrentState!=State.Chase&&CurrentState!=State.Attack)
        {
            walkingEvidence=Time.time-lastWalkNoise<=1.8f?walkingEvidence+1:1;lastWalkNoise=Time.time;
            if(walkingEvidence<2){CurrentState=State.Search;searchUntil=Time.time+5f;nextDestination=Time.time+3f;nextRepath=0f;agent.speed=2.15f;SetDestination(position);return true;}
        }
        EnterChase();return true;
    }
    void EnterChase()
    {
        if(CurrentState==State.Attack||CurrentState==State.Execution)return;
        if(CurrentState!=State.Chase)sound?.Alert();CurrentState=State.Chase;agent.isStopped=false;nextRepath=0f;
    }
    public bool CanSeePlayer()
    {
        if(player==null)return false;float range=visionDistance;var movement=player.GetComponent<PlayerMovement>();if(movement!=null&&movement.IsCrouching)range*=.55f;
        if(PlayerDistance>range)return false;
        Vector3 delta=player.transform.position-transform.position;delta.y=0f;
        return (delta.sqrMagnitude<1f||Vector3.Angle(transform.forward,delta)<48f)&&HasClearContact();
    }
    bool HasClearContact()
    {
        if(player==null)return false;var cc=player.GetComponent<CharacterController>();float height=cc!=null?cc.height*.65f:1f;
        return ClearLine(transform.position+Vector3.up*1.25f,player.transform.position+Vector3.up*height);
    }
    bool ClearLine(Vector3 from,Vector3 to)
    {
        foreach(var hit in Physics.RaycastAll(from,(to-from).normalized,Vector3.Distance(from,to),1<<9,QueryTriggerInteraction.Ignore))
            if(!hit.transform.IsChildOf(transform)&&(player==null||!hit.transform.IsChildOf(player.transform)))return false;
        return true;
    }
    bool Arrived()=>!agent.pathPending&&(!agent.hasPath||agent.remainingDistance<.55f);
    void ChooseDestination(Vector3 around,float minimum,float maximum,float seconds)
    {
        candidates.Clear();
        foreach(var point in patrolPoints)
        {
            float distance=PathDistance(around,point);
            if(distance<minimum||distance>maximum||(point-transform.position).sqrMagnitude<1f)continue;
            if(PathDistance(transform.position,point)>=0f)candidates.Add(point);
        }
        if(candidates.Count>0){nextRepath=0f;SetDestination(candidates[random.Next(candidates.Count)]);}
        nextDestination=Time.time+seconds+(float)random.NextDouble()*2f;
    }
    void SetDestination(Vector3 target)
    {
        if(Time.time<nextRepath)return;nextRepath=Time.time+.4f;
        if(!NavMesh.SamplePosition(target,out var hit,.85f,Filter))return;
        if(NavMesh.CalculatePath(transform.position,hit.position,Filter,path)&&path.status!=NavMeshPathStatus.PathInvalid){agent.isStopped=false;agent.SetPath(path);}
    }
    public float PathDistance(Vector3 from,Vector3 to)
    {
        if(agent==null||!NavMesh.SamplePosition(from,out var a,.85f,Filter)||!NavMesh.SamplePosition(to,out var b,.85f,Filter))return -1f;
        if(!NavMesh.CalculatePath(a.position,b.position,Filter,path)||path.status!=NavMeshPathStatus.PathComplete)return -1f;
        int count=path.GetCornersNonAlloc(corners);float distance=0f;for(int i=1;i<count;i++)distance+=Vector3.Distance(corners[i-1],corners[i]);return distance;
    }
    void BeginAttack()
    {
        if(Time.time<nextAttack||stats==null||stats.IsDead)return;
        CurrentState=State.Attack;attackStart=Time.time;appliedAttack=false;agent.isStopped=true;agent.velocity=Vector3.zero;Play("Attack",true);Face(player.transform.position-transform.position);
    }
    void UpdateAttack()
    {
        if(player==null||stats==null||stats.IsDead){Suspend();return;}
        Face(player.transform.position-transform.position);
        if(!appliedAttack&&Time.time-attackStart>=.58f)
        {
            appliedAttack=true;nextAttack=Time.time+2.1f;
            if(PlayerDistance<=attackDistance+.25f&&HasClearContact())stats.TakeDamage(damage,PresentFatalHit);
        }
        if(CurrentState==State.Execution)return;
        if(Time.time-attackStart>1.15f){CurrentState=State.Chase;agent.isStopped=false;LastKnownPosition=player.transform.position;lastContact=Time.time;nextRepath=0f;}
    }
    bool PresentFatalHit(PlayerStats victim)
    {
        CurrentState=State.Execution;agent.isStopped=true;sound?.StopSounds();
        return jumpscare!=null&&jumpscare.Begin(victim,this);
    }
    void Face(Vector3 direction){direction.y=0f;if(direction.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),Time.deltaTime*280f);}
    void LateUpdate()
    {
        if(visual==null||!visual.activeSelf||CurrentState==State.Execution)return;
        visual.transform.localPosition=visualRest;
        float doorway=0f;
        foreach(var door in level.doors)if(door!=null)
        {
            Vector3 delta=door.transform.position-transform.position;delta.y=0f;
            doorway=Mathf.Max(doorway,Mathf.InverseLerp(2.7f,.8f,delta.magnitude));
        }
        // The larger silhouette folds down in narrow frames; navigation/collision dimensions stay unchanged.
        Vector3 fit=Vector3.Lerp(Vector3.one,new Vector3(.68f,.82f,.94f),doorway);
        visual.transform.localScale=Vector3.Lerp(visual.transform.localScale,Vector3.Scale(visualRestScale,fit),Time.deltaTime*9f);
        Vector3 away=player!=null?transform.position-player.transform.position:transform.forward;away.y=0f;if(away.sqrMagnitude<.01f)away=transform.forward;away.Normalize();
        float desired=0f;
        if(CurrentState==State.Attack&&head!=null&&player!=null)
        {
            var camera=player.GetComponentInChildren<Camera>();
            if(camera!=null)desired=Mathf.Max(0f,.6f-Vector3.Dot(head.position-camera.transform.position,away));
        }
        attackVisualOffset=Mathf.Lerp(attackVisualOffset,desired,Time.deltaTime*24f);
        visual.transform.position+=away*attackVisualOffset;
    }
    void Play(string state,bool force=false)
    {if(animator==null||(!force&&currentAnimation==state))return;currentAnimation=state;animator.CrossFadeInFixedTime(state,.16f,0);}
}
