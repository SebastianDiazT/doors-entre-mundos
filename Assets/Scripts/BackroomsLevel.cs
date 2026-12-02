using UnityEngine;

/// <summary>Authored layout references; the monster has separate navigation and audio components.</summary>
public sealed class BackroomsLevel : MonoBehaviour
{
    public Bounds localBounds;
    public Transform entrance;
    public Transform[] keyLocations;
    public BackroomsLockedDoor[] doors;
    public CollectibleItem2 orb;
    public int columns, rows;
    public float cellSize;
    // Four bits per cell: east, north, west, south. Used to document and validate the maze.
    public int[] passages;
    bool hinted;
    float nextCheck;
    Light flashlight;
    float originalIntensity,originalRange;
    bool adjusted;
    public bool Contains(Vector3 point)=>localBounds.Contains(transform.InverseTransformPoint(point));
    void Update()
    {
        if(Time.time<nextCheck||entrance==null)return;
        nextCheck=Time.time+.2f;
        var player=PlayerInventory2.Instance;
        bool inside=player!=null&&Contains(player.transform.position);
        if(inside&&!adjusted)
        {
            var controller=player.GetComponentInChildren<FlashlightController>();
            if(controller!=null&&controller.focoLinterna!=null)
            {
                flashlight=controller.focoLinterna;originalIntensity=flashlight.intensity;originalRange=flashlight.range;
                flashlight.intensity=Mathf.Min(originalIntensity,.8f);flashlight.range=Mathf.Min(originalRange,18f);adjusted=true;
            }
        }
        else if(!inside)RestoreFlashlight();
        if(hinted||!inside||!player.GameplayInputAllowed)return;
        hinted=true;
        UIManager.Instance?.MostrarNotificacion("No se ve casi nada... Necesito la linterna. [F]",5f);
    }
    void RestoreFlashlight()
    {
        if(adjusted&&flashlight!=null){flashlight.intensity=originalIntensity;flashlight.range=originalRange;}
        adjusted=false;flashlight=null;
    }
    void OnDisable()=>RestoreFlashlight();
    void OnDrawGizmosSelected()
    {
        Gizmos.color=new Color(.8f,.65f,.2f,.7f);Gizmos.matrix=transform.localToWorldMatrix;
        Gizmos.DrawWireCube(localBounds.center,localBounds.size);
    }
}
