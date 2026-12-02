using UnityEngine;

/// <summary>Limits perception and wandering to CityLevel, without changing the portal connections.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-50)]
public sealed class CityZombieTerritory : MonoBehaviour
{
    public Vector3 localCenter = new Vector3(0f,8f,0f);
    public Vector3 size = new Vector3(222f,32f,222f);
    public Transform player;
    bool playerWasInside;
    float nextCheck;
    float nextAlert;

    public bool TryReserveAlert()
    {
        if(Time.time<nextAlert)return false;
        nextAlert=Time.time+2f;return true;
    }

    public bool Contains(Vector3 worldPosition)
    { return new Bounds(localCenter,size).Contains(transform.InverseTransformPoint(worldPosition)); }
    public bool CanTrack(Transform candidate)
    {
        Transform subject = candidate != null ? candidate : player;
        return subject != null && subject.gameObject.activeInHierarchy && Contains(subject.position);
    }
    public Vector3 RandomPosition()
    {
        return transform.TransformPoint(new Vector3(localCenter.x+Random.Range(-.45f,.45f)*size.x,
            0f,localCenter.z+Random.Range(-.45f,.45f)*size.z));
    }
    void OnEnable() { PortalTeleport.PlayerTeleported += CheckPlayer; }
    void OnDisable() { PortalTeleport.PlayerTeleported -= CheckPlayer; }
    void Update()
    {
        if(Time.time<nextCheck) return;
        nextCheck=Time.time+.15f;
        CheckPlayer();
    }
    void CheckPlayer()
    {
        if(player==null)
        {
            var movement=FindAnyObjectByType<PlayerMovement>();
            if(movement!=null) player=movement.transform;
        }
        bool inside=CanTrack(player);
        if(playerWasInside && !inside)
            foreach(var zombie in GetComponentsInChildren<CityZombieFlocking>(true))
                zombie.ReturnToWandering();
        playerWasInside=inside;
    }
    void OnDrawGizmosSelected()
    {
        Gizmos.color=new Color(.3f,.8f,.4f,.4f);
        Gizmos.matrix=transform.localToWorldMatrix;Gizmos.DrawWireCube(localCenter,size);
    }
}
