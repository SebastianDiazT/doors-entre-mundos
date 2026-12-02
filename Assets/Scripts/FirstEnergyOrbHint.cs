using UnityEngine;

public sealed class FirstEnergyOrbHint : MonoBehaviour
{
    public Transform orb;
    bool shown;float nextCheck;
    void Update()
    {
        if(shown||orb==null||Time.time<nextCheck)return;nextCheck=Time.time+.3f;
        var inventory=PlayerInventory2.Instance;
        if(inventory==null||!inventory.GameplayInputAllowed)return;
        Vector3 origin=inventory.transform.position+Vector3.up*1.4f;
        if((origin-orb.position).sqrMagnitude>64f||Physics.Linecast(origin,orb.position,1<<3,QueryTriggerInteraction.Ignore))return;
        int required=FindAnyObjectByType<ShipEngine>()?.orbesNecesarios??6;
        shown=true;UIManager.Instance?.MostrarNotificacion($"Ese brillo... una fuente de energía. La nave necesita {required} orbes para volver a despegar.",5f);enabled=false;
    }
}
