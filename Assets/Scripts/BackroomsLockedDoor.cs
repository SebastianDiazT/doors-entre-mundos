using UnityEngine;

/// <summary>A unique coloured key permanently unlocks one physical door.</summary>
public sealed class BackroomsLockedDoor : MonoBehaviour
{
    public string keyId;
    public string keyName;
    public Transform hinge;
    public Vector3 interactionPoint=new Vector3(0f,1.25f,0f);
    public float interactionDistance=2.3f;
    public float openAngle=100f;
    public float openingSeconds=1.1f;
    public BackroomsLockedDoor previousDoor;
    public AudioClip openingSound;
    [Range(0f,1f)] public float openingVolume=.65f;
    public AudioSource DoorAudio {get;private set;}
    public bool IsOpen {get;private set;}
    Quaternion closedRotation;
    float opening;
    string prompt;
    UnityEngine.AI.NavMeshObstacle navigationObstacle;
    void Awake()
    {
        if(hinge!=null){closedRotation=hinge.localRotation;navigationObstacle=hinge.GetComponentInChildren<UnityEngine.AI.NavMeshObstacle>();}
        DoorAudio=gameObject.AddComponent<AudioSource>();DoorAudio.playOnAwake=false;DoorAudio.spatialBlend=1f;DoorAudio.minDistance=1f;DoorAudio.maxDistance=15f;DoorAudio.dopplerLevel=0f;DoorAudio.volume=openingVolume;
    }
    void Update()
    {
        if(!IsOpen||hinge==null)return;
        opening=Mathf.MoveTowards(opening,1f,Time.deltaTime/Mathf.Max(.1f,openingSeconds));
        hinge.localRotation=closedRotation*Quaternion.Euler(0f,Mathf.SmoothStep(0f,1f,opening)*openAngle,0f);
        if(opening>=.95f&&navigationObstacle!=null)navigationObstacle.enabled=false;
    }
    void LateUpdate()
    {
        var inventory=PlayerInventory2.Instance;
        if(IsOpen||!CanReach(inventory)||CollectibleItem2.HasFocusedPickup){ClearPrompt();return;}
        string text=inventory.Has(keyId)?$"[E] Usar {keyName}":$"Cerradura · {keyName}";
        if(text!=prompt){prompt=text;UIManager.Instance?.MostrarInteraccion(text,this);}
        if(Input.GetKeyDown(KeyCode.E))TryUnlock(inventory);
    }
    public bool TryUnlock(PlayerInventory2 inventory)
    {
        if(IsOpen||!CanReach(inventory)||previousDoor!=null&&!previousDoor.IsOpen)return false;
        if(!inventory.TryConsume(keyId))
        {
            UIManager.Instance?.MostrarNotificacion($"Necesito la {keyName.ToLower()} para esta cerradura.",3f);
            return false;
        }
        IsOpen=true;if(openingSound!=null)DoorAudio.PlayOneShot(openingSound);ClearPrompt();return true;
    }
    bool CanReach(PlayerInventory2 inventory)
    {
        if(inventory==null||!inventory.GameplayInputAllowed)return false;
        var camera=inventory.GetComponentInChildren<Camera>();if(camera==null)return false;
        Vector3 target=transform.TransformPoint(interactionPoint),delta=target-camera.transform.position;
        if(delta.sqrMagnitude>interactionDistance*interactionDistance||Vector3.Angle(camera.transform.forward,delta)>60f)return false;
        foreach(var hit in Physics.RaycastAll(camera.transform.position,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!hit.transform.IsChildOf(inventory.transform)&&!hit.transform.IsChildOf(transform))return false;
        return true;
    }
    void ClearPrompt(){if(prompt==null)return;UIManager.Instance?.OcultarInteraccion(this);prompt=null;}
    void OnDisable()=>ClearPrompt();
}
