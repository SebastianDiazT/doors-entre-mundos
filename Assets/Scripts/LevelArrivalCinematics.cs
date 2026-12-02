using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>One objective reveal per region and per run, with full restoration of gameplay ownership.</summary>
[DisallowMultipleComponent]
public sealed class LevelArrivalCinematics : MonoBehaviour
{
    [Serializable]
    public sealed class Entry
    {
        public string regionName, title;
        public Transform focus;
        public Vector3 widePosition, closePosition, wideLookOffset;
        public bool fromPlayer, entranceOnly;
        [Min(3f)] public float seconds=8f;
        public float wideFov=58f,closeFov=44f;
        [TextArea(2,4)] public string[] thoughts;
    }
    public Entry[] entries=Array.Empty<Entry>();
    public static LevelArrivalCinematics Instance {get;private set;}
    public bool IsPlaying {get;private set;}
    public string CurrentRegion {get;private set;}
    public float Progress {get;private set;}
    public string CurrentThought=>presentation!=null?presentation.Thought:"";
    public Camera PresentationCamera=>cinematicCamera;
    public int PlayedCount=>visited.Count;
    readonly HashSet<string> visited=new HashSet<string>();
    readonly List<Renderer> hiddenRenderers=new List<Renderer>();
    readonly List<bool> rendererStates=new List<bool>();
    readonly List<AudioSource> pausedSteps=new List<AudioSource>();
    Camera cinematicCamera,playerCamera;
    AudioListener cinematicListener;
    AudioListener[] listeners;bool[] listenerStates;
    Canvas[] canvases;bool[] canvasStates;
    MouseLook[] looks;bool[] lookStates;
    PlayerInventory2 player;
    PlayerStats protectedPlayer;
    PlayerMovement movement;
    UIManager ui;
    ArrivalCinematicPresentation presentation;
    Coroutine sequence;
    float readyAt,nextCheck,previousTimeScale,startedAt;
    bool previousMovement,previousCamera,previousInput,ownsState,skipRequested;
    CursorLockMode previousCursorLock;bool previousCursorVisible;

    public bool HasVisited(string region)=>visited.Contains(region);
    public static bool Protects(PlayerStats stats)=>Instance!=null&&Instance.IsPlaying&&Instance.protectedPlayer==stats;
    void OnEnable(){Instance=this;readyAt=Time.unscaledTime+.1f;PortalTeleport.PlayerTeleported+=OnPortalArrival;}
    void OnDisable(){PortalTeleport.PlayerTeleported-=OnPortalArrival;StopAllCoroutines();Restore();if(Instance==this)Instance=null;}
    void OnPortalArrival(){if(Time.unscaledTime>=readyAt)CheckArrival();}
    void Update()
    {
        if(IsPlaying)
        {
            if(player==null||protectedPlayer==null||protectedPlayer.IsDead||!IsPlayableScene()){StopAllCoroutines();Restore();return;}
            if(Time.unscaledTime-startedAt>.65f&&(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Escape)))Skip();
            return;
        }
        if(Time.unscaledTime<readyAt||Time.unscaledTime<nextCheck)return;
        nextCheck=Time.unscaledTime+.15f;CheckArrival();
    }
    bool IsPlayableScene()=>gameObject.scene.name==SceneNames.LevelMain&&SceneManager.GetActiveScene()==gameObject.scene;
    void CheckArrival()
    {
        if(!IsPlayableScene()||WorldRegionEnvironment.Instance==null||PlayerInventory2.Instance==null)return;
        var region=WorldRegionEnvironment.Instance.RegionAt(PlayerInventory2.Instance.transform.position);
        if(region==null)return;
        var bounds=region.bounds;bounds.Expand(3f);
        Vector3 point=PlayerInventory2.Instance.transform.position;point.y=bounds.center.y;
        if(bounds.Contains(point))TryBegin(region.name);
    }
    public bool TryBegin(string region)
    {
        if(IsPlaying||!isActiveAndEnabled||!IsPlayableScene()||visited.Contains(region)||Time.unscaledTime<readyAt)return false;
        Entry entry=Array.Find(entries,e=>e.regionName==region);
        if(entry==null||(!entry.entranceOnly&&entry.focus==null))return false;
        player=PlayerInventory2.Instance;ui=UIManager.Instance;
        if(player==null||!player.GameplayInputAllowed)return false;
        protectedPlayer=player.GetComponent<PlayerStats>();playerCamera=player.GetComponentInChildren<Camera>();
        if(protectedPlayer==null||protectedPlayer.IsDead||playerCamera==null||!playerCamera.enabled)return false;
        EnsurePresentation();Snapshot();
        IsPlaying=true;ownsState=true;skipRequested=false;CurrentRegion=region;Progress=0f;startedAt=Time.unscaledTime;
        visited.Add(region);
        try
        {
            Time.timeScale=0f;ui?.SetGameplayInputBlocked(true);CollectibleItem2.ClearPlayerInteraction();InventoryPrompt.Hide();
            if(movement!=null)movement.enabled=false;
            pausedSteps.Clear();
            foreach(var source in player.GetComponentsInChildren<AudioSource>(true))
                if(source.isPlaying&&source.loop&&movement!=null&&(source.clip==movement.walking||source.clip==movement.running)){source.Pause();pausedSteps.Add(source);}
            foreach(var look in looks)look.enabled=false;
            foreach(var canvas in canvases)canvas.enabled=false;
            foreach(var renderer in player.GetComponentsInChildren<Renderer>(true)){hiddenRenderers.Add(renderer);rendererStates.Add(renderer.forceRenderingOff);renderer.forceRenderingOff=true;}
            foreach(var listener in listeners)if(listener!=null)listener.enabled=false;
            playerCamera.enabled=false;
            cinematicCamera.CopyFrom(playerCamera);cinematicCamera.targetTexture=null;cinematicCamera.rect=new Rect(0f,0f,1f,1f);
            cinematicCamera.nearClipPlane=.06f;cinematicCamera.cullingMask&=~(1<<BackroomsJumpscare.CinematicLayer);cinematicCamera.depth=playerCamera.depth+2f;
            cinematicCamera.transform.SetPositionAndRotation(playerCamera.transform.position,playerCamera.transform.rotation);
            cinematicCamera.enabled=true;cinematicListener.enabled=true;
            Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
            presentation.Begin(entry.title,cinematicCamera);
            sequence=StartCoroutine(Play(entry));return true;
        }
        catch(Exception error){Debug.LogException(error,this);visited.Remove(region);Restore();return false;}
    }
    void EnsurePresentation()
    {
        if(cinematicCamera!=null)return;
        var cameraObject=new GameObject("Camara_Presentacion_de_Zona");cameraObject.SetActive(false);cameraObject.transform.SetParent(transform,false);
        cinematicCamera=cameraObject.AddComponent<Camera>();cinematicCamera.enabled=false;cameraObject.AddComponent<RegionalAtmosphere>();
        cinematicListener=cameraObject.AddComponent<AudioListener>();cinematicListener.enabled=false;cameraObject.SetActive(true);
        presentation=gameObject.AddComponent<ArrivalCinematicPresentation>();
    }
    void Snapshot()
    {
        previousTimeScale=Time.timeScale;previousCamera=playerCamera.enabled;previousInput=ui!=null&&ui.GameplayInputBlocked;
        previousCursorLock=Cursor.lockState;previousCursorVisible=Cursor.visible;
        movement=player.GetComponent<PlayerMovement>();previousMovement=movement!=null&&movement.enabled;
        looks=player.GetComponentsInChildren<MouseLook>(true);lookStates=Array.ConvertAll(looks,look=>look.enabled);
        canvases=ui!=null?ui.GetComponentsInChildren<Canvas>(true):Array.Empty<Canvas>();canvasStates=Array.ConvertAll(canvases,canvas=>canvas.enabled);
        listeners=UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include);listenerStates=Array.ConvertAll(listeners,listener=>listener.enabled);
        hiddenRenderers.Clear();rendererStates.Clear();
    }
    IEnumerator Play(Entry entry)
    {
        try
        {
            yield return Fade(0f,1f,.18f);
            Vector3 focus=entry.entranceOnly?playerCamera.transform.position+Vector3.ProjectOnPlane(playerCamera.transform.forward,Vector3.up).normalized*3f:entry.focus.position;
            Vector3 start=entry.widePosition,end=entry.closePosition;
            if(entry.entranceOnly)
            {
                start=playerCamera.transform.position;Vector3 forward=Vector3.ProjectOnPlane(playerCamera.transform.forward,Vector3.up).normalized;
                if(forward.sqrMagnitude<.5f)forward=player.transform.forward;
                // The entrance faces a wall in some cells. Look only into an immediately
                // adjoining open passage, without selecting keys, doors or a route to the orb.
                var maze=UnityEngine.Object.FindAnyObjectByType<BackroomsLevel>();
                if(maze!=null&&maze.cellSize>0f&&maze.passages!=null)
                {
                    Vector3 local=maze.transform.InverseTransformPoint(player.transform.position);
                    int x=Mathf.Clamp(Mathf.RoundToInt(local.x/maze.cellSize),0,maze.columns-1),z=Mathf.Clamp(Mathf.RoundToInt(local.z/maze.cellSize),0,maze.rows-1);
                    int cell=z*maze.columns+x;
                    Vector3 cellCenter=maze.transform.TransformPoint(new Vector3(x*maze.cellSize,0f,z*maze.cellSize));cellCenter.y=start.y;
                    if(cell<maze.passages.Length)
                    {
                        Vector3[] directions={Vector3.right,Vector3.forward,Vector3.left,Vector3.back};float best=-2f;Vector3 incoming=forward;
                        for(int i=0;i<directions.Length;i++)if((maze.passages[cell]&(1<<i))!=0)
                        {Vector3 direction=maze.transform.TransformDirection(directions[i]);float alignment=Vector3.Dot(direction,incoming);if(alignment>best){best=alignment;forward=direction;}}
                    }
                    // A portal may leave the player beside its swung-open leaf.
                    // Frame the adjoining passage from inside this same entrance
                    // cell, checking both the camera volume and the view ahead.
                    foreach(Vector3 candidate in new[]{cellCenter+forward*.7f,cellCenter+forward*.35f,cellCenter,Vector3.Lerp(start,cellCenter,.85f)})
                    {
                        if(Vector3.Distance(candidate,playerCamera.transform.position)>2.4f)continue;
                        if(Array.Exists(Physics.OverlapSphere(candidate,.15f,~0,QueryTriggerInteraction.Ignore),collider=>!collider.transform.IsChildOf(player.transform)))continue;
                        if(!ClearPath(candidate,candidate+forward*.8f,player.transform,null))continue;
                        start=candidate;break;
                    }
                }
                end=start+forward*.35f;focus=start+forward*3f;
                if(!ClearPath(start,end,player.transform,null))end=start;
            }
            else if(entry.fromPlayer&&ClearPath(playerCamera.transform.position,end,player.transform,entry.focus))start=playerCamera.transform.position;
            cinematicCamera.transform.SetPositionAndRotation(start,Quaternion.LookRotation(focus+entry.wideLookOffset-start));cinematicCamera.fieldOfView=entry.wideFov;
            presentation.SetThought(entry.thoughts!=null&&entry.thoughts.Length>0?entry.thoughts[0]:"");
            yield return Fade(1f,0f,.28f);
            float travel=Mathf.Max(2f,entry.seconds-.9f);
            for(float time=0f;time<travel&&!skipRequested;time+=Time.unscaledDeltaTime)
            {
                float blend=Mathf.SmoothStep(0f,1f,time/travel);Progress=blend;
                if(!entry.entranceOnly&&entry.focus!=null)focus=entry.focus.position;
                cinematicCamera.transform.position=Vector3.Lerp(start,end,blend);
                Vector3 look=focus+Vector3.Lerp(entry.wideLookOffset,Vector3.zero,blend);
                if(entry.entranceOnly)look+=playerCamera.transform.right*(Mathf.Sin(blend*Mathf.PI)*.35f);
                cinematicCamera.transform.rotation=Quaternion.LookRotation(look-cinematicCamera.transform.position);
                cinematicCamera.fieldOfView=Mathf.Lerp(entry.wideFov,entry.closeFov,blend);
                if(entry.thoughts!=null&&entry.thoughts.Length>0)presentation.SetThought(entry.thoughts[Mathf.Min(entry.thoughts.Length-1,(int)(time/travel*entry.thoughts.Length))]);
                yield return null;
            }
            yield return Fade(0f,1f,.18f);
            cinematicCamera.transform.SetPositionAndRotation(playerCamera.transform.position,playerCamera.transform.rotation);cinematicCamera.fieldOfView=playerCamera.fieldOfView;
            presentation.HideCaptions();
            for(int i=0;i<hiddenRenderers.Count;i++)if(hiddenRenderers[i]!=null)hiddenRenderers[i].forceRenderingOff=rendererStates[i];
            yield return Fade(1f,0f,.26f);
        }
        finally{Restore();}
    }
    IEnumerator Fade(float from,float to,float seconds)
    {for(float time=0f;time<seconds;time+=Time.unscaledDeltaTime){presentation.SetFade(Mathf.Lerp(from,to,time/seconds));yield return null;}presentation.SetFade(to);}
    public void Skip(){if(IsPlaying)skipRequested=true;}
    public static bool ClearPath(Vector3 from,Vector3 to,Transform playerRoot,Transform focus)
    {
        Vector3 delta=to-from;if(delta.sqrMagnitude<.001f)return true;
        foreach(var hit in Physics.SphereCastAll(from,.15f,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore))
            if((playerRoot==null||!hit.transform.IsChildOf(playerRoot))&&(focus==null||!hit.transform.IsChildOf(focus)))return false;
        return true;
    }
    void Restore()
    {
        if(!ownsState)return;ownsState=false;
        if(cinematicCamera!=null)cinematicCamera.enabled=false;if(cinematicListener!=null)cinematicListener.enabled=false;
        if(presentation!=null)presentation.Close();
        if(playerCamera!=null)playerCamera.enabled=previousCamera;
        if(listeners!=null)for(int i=0;i<listeners.Length;i++)if(listeners[i]!=null)listeners[i].enabled=listenerStates[i];
        for(int i=0;i<hiddenRenderers.Count;i++)if(hiddenRenderers[i]!=null)hiddenRenderers[i].forceRenderingOff=rendererStates[i];
        if(canvases!=null)for(int i=0;i<canvases.Length;i++)if(canvases[i]!=null)canvases[i].enabled=canvasStates[i];
        bool dead=protectedPlayer!=null&&protectedPlayer.IsDead;
        if(movement!=null)movement.enabled=!dead&&previousMovement;
        foreach(var source in pausedSteps)if(source!=null&&!dead)source.UnPause();pausedSteps.Clear();
        if(looks!=null)for(int i=0;i<looks.Length;i++)if(looks[i]!=null)looks[i].enabled=!dead&&lookStates[i];
        if(ui!=null)ui.SetGameplayInputBlocked(dead||previousInput);
        Time.timeScale=dead?0f:previousTimeScale;Cursor.lockState=previousCursorLock;Cursor.visible=previousCursorVisible;
        IsPlaying=false;CurrentRegion=null;protectedPlayer=null;sequence=null;Progress=0f;
    }
}
