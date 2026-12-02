using UnityEngine;

/// <summary>Retains the normal E pickup, only after every lock has been opened.</summary>
public sealed class BackroomsOrbSeal : MonoBehaviour
{
    public BackroomsLockedDoor[] doors;
    CollectibleItem2 pickup;
    public bool Released
    {
        get
        {
            if(doors==null||doors.Length!=3)return false;
            foreach(var door in doors)if(door==null||!door.IsOpen)return false;
            return true;
        }
    }
    void Awake()
    {
        pickup=GetComponentInChildren<CollectibleItem2>();
        if(pickup!=null){pickup.CollectionAttempt=CanCollect;pickup.ExternalInteractionControlled=!Released;}
    }
    bool CanCollect(PlayerInventory2 inventory)=>Released;
    void Update(){if(pickup!=null)pickup.ExternalInteractionControlled=!Released;}
    void OnDestroy(){if(pickup!=null)pickup.CollectionAttempt=null;}
}
