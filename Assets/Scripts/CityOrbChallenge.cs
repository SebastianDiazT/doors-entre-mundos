using System.Collections.Generic;
using UnityEngine;

/// <summary>A visible energy chase communicated by the orb and its trail, without a checklist.</summary>
[DisallowMultipleComponent]
public sealed class CityOrbChallenge : MonoBehaviour
{
    public Transform orbRoot;
    public CollectibleItem2 pickup;
    public Transform[] corners=new Transform[0];
    public CityZombieTerritory territory;
    [Min(1)] public int requiredCaptures=5;
    [Min(.5f)] public float captureDistance=2f;
    [Min(1f)] public float escapeSpeed=14f;
    [Min(1f)] public float finalEscapeSpeed=9f;
    public float hoverHeight=1.25f;
    public LayerMask environmentLayer=1<<3;
    public int navigationAgentType;
    public int Captures {get;private set;}
    public bool Completed {get;private set;}
    public bool IsEscaping {get;private set;}
    public bool ReadyForFinalPickup => !Completed&&!IsEscaping&&Captures>=requiredCaptures-1;
    public int ThoughtCount {get;private set;}
    public string DestinationName {get;private set;}="Centro de la ciudad";
    public Vector3 OrbPosition => orbRoot.position+centerOffset;
    public TrailRenderer EnergyWake => wake;
    public LineRenderer GroundTrace => trace;
    public Vector3[] FlightRoute => flightRoute;
    public float CurrentEscapeSpeed {get;private set;}
    Vector3 centerOffset;
    int[] order;
    int lastCaptureFrame=-1,routeIndex;
    float readyAt;
    Vector3[] flightRoute;
    TrailRenderer wake;
    LineRenderer trace;
    Material energyMaterial;
    readonly List<Vector3> tracePoints=new List<Vector3>();
    System.Func<PlayerInventory2,bool> previousAttempt;

    void Start()
    {
        if(orbRoot==null)orbRoot=transform;
        if(pickup==null)pickup=orbRoot.GetComponentInChildren<CollectibleItem2>();
        if(pickup==null||corners.Length<4||System.Array.Exists(corners,p=>p==null))
        {Debug.LogError("CityOrbChallenge necesita el orbe y las cuatro esquinas transitables.",this);enabled=false;return;}
        centerOffset=pickup.GetComponent<Collider>().bounds.center-orbRoot.position;
        pickup.ExternalMotionControlled=true;pickup.ExternalInteractionControlled=true;pickup.bobHeight=0f;pickup.spinSpeed=0f;
        previousAttempt=pickup.CollectionAttempt;pickup.CollectionAttempt=HandleAttempt;
        order=new int[corners.Length];for(int i=0;i<order.Length;i++)order[i]=i;
        for(int i=order.Length-1;i>0;i--){int j=Random.Range(0,i+1);int swap=order[i];order[i]=order[j];order[j]=swap;}
        CreateTrails();
    }
    void CreateTrails()
    {
        Shader shader=Shader.Find("Legacy Shaders/Particles/Additive");if(shader==null)shader=Shader.Find("Sprites/Default");
        energyMaterial=new Material(shader){name="Estela_de_energia_ciudad"};
        var glow=new GameObject("Estela_del_Orbe");glow.transform.SetParent(pickup.transform,false);
        wake=glow.AddComponent<TrailRenderer>();wake.sharedMaterial=energyMaterial;wake.time=2.2f;wake.minVertexDistance=.12f;
        wake.startWidth=.28f;wake.endWidth=.01f;wake.startColor=new Color(.55f,1f,1f,.9f);wake.endColor=new Color(.1f,.6f,1f,0f);
        wake.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;wake.receiveShadows=false;wake.emitting=false;
        var mark=new GameObject("Rastro_de_energia_en_el_suelo");mark.transform.SetParent(transform,false);
        trace=mark.AddComponent<LineRenderer>();trace.sharedMaterial=energyMaterial;trace.useWorldSpace=true;trace.positionCount=0;
        trace.startWidth=.12f;trace.endWidth=.12f;trace.startColor=new Color(.18f,.8f,1f,.55f);trace.endColor=new Color(.35f,.95f,1f,.7f);
        trace.numCapVertices=3;trace.numCornerVertices=3;trace.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;trace.receiveShadows=false;
    }
    void Update()
    {
        if(Completed||pickup==null||pickup.IsCollected||!isActiveAndEnabled)return;
        if(IsEscaping){Advance(Time.deltaTime);return;}
        if(Time.time<readyAt||ReadyForFinalPickup)return;
        var inventory=PlayerInventory2.Instance;
        if(inventory==null||!inventory.GameplayInputAllowed||(territory!=null&&!territory.CanTrack(inventory.transform)))return;
        pickup.TryCollectByProximity(inventory,captureDistance);
    }
    bool HandleAttempt(PlayerInventory2 inventory)
    {
        if(!isActiveAndEnabled||Completed||IsEscaping||Time.time<readyAt||lastCaptureFrame==Time.frameCount)return false;
        if(previousAttempt!=null&&!previousAttempt(inventory))return false;
        if(Captures+1>=requiredCaptures){lastCaptureFrame=Time.frameCount;Captures++;Completed=true;return true;}
        Transform destination=corners[order[Captures%order.Length]];
        if(!CityOrbRoutePlanner.TryBuild(OrbPosition,destination.position,territory,navigationAgentType,hoverHeight,environmentLayer,out Vector3[] route))
        {Debug.LogWarning("No se encontro una ruta visible para el orbe.",this);readyAt=Time.time+1f;return false;}
        lastCaptureFrame=Time.frameCount;Captures++;DestinationName=destination.name.Replace('_',' ');
        flightRoute=route;routeIndex=1;IsEscaping=true;
        CurrentEscapeSpeed=Mathf.Lerp(escapeSpeed,finalEscapeSpeed,(Captures-1f)/Mathf.Max(1f,requiredCaptures-2f));
        wake.Clear();wake.emitting=true;tracePoints.Clear();trace.positionCount=0;DepositTrace(OrbPosition,true);
        CollectibleItem2.ClearPlayerInteraction();
        if(ThoughtCount==0)
        {
            ThoughtCount++;
            UIManager.Instance?.MostrarNotificacion("Otra vez detrás de estas orbes... Con la energía que le queda, no creo que pueda huir mucho más.",5f);
        }
        return false;
    }
    void Advance(float deltaTime)
    {
        float remaining=CurrentEscapeSpeed*Mathf.Max(0f,deltaTime);
        while(remaining>0f&&routeIndex<flightRoute.Length)
        {
            Vector3 current=OrbPosition,target=flightRoute[routeIndex];float distance=Vector3.Distance(current,target);
            if(distance<=remaining)
            {orbRoot.position=target-centerOffset;remaining-=distance;DepositTrace(target,true);routeIndex++;}
            else
            {orbRoot.position=Vector3.MoveTowards(current,target,remaining)-centerOffset;remaining=0f;DepositTrace(OrbPosition,false);}
        }
        Physics.SyncTransforms();
        if(routeIndex>=flightRoute.Length)
        {
            IsEscaping=false;wake.emitting=false;readyAt=Time.time+.45f;DepositTrace(OrbPosition,true);
            if(ReadyForFinalPickup)
            {
                pickup.ProximityCollectionAllowed=false;pickup.ExternalInteractionControlled=false;
                readyAt=Time.time;CollectibleItem2.ClearPlayerInteraction();
            }
        }
    }
    void DepositTrace(Vector3 orb,bool force)
    {
        Vector3 point=orb-Vector3.up*(hoverHeight-.08f);
        if(tracePoints.Count>0&&Vector3.Distance(tracePoints[tracePoints.Count-1],point)<(force ? .03f : .65f))return;
        tracePoints.Add(point);trace.positionCount=tracePoints.Count;trace.SetPosition(tracePoints.Count-1,point);
    }
    void OnDestroy()
    {
        if(pickup!=null&&pickup.CollectionAttempt==HandleAttempt)
        {pickup.CollectionAttempt=previousAttempt;pickup.ExternalInteractionControlled=false;pickup.ProximityCollectionAllowed=true;}
        if(energyMaterial!=null)Destroy(energyMaterial);
    }
    void OnDrawGizmosSelected()
    {Gizmos.color=Color.cyan;foreach(Transform corner in corners)if(corner!=null)Gizmos.DrawWireSphere(corner.position,.6f);}
}
