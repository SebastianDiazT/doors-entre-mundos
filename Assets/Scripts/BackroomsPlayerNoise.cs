using UnityEngine;

/// <summary>Hearing uses movement, never speaker volume or keyboard intent alone.</summary>
[DisallowMultipleComponent]
public sealed class BackroomsPlayerNoise : MonoBehaviour
{
    public float walkingRadius=12f,runningRadius=40f;
    PlayerMovement movement;
    CharacterController controller;
    Vector3 previous;
    bool initialized;
    float nextStep;
    public int EmittedSteps {get;private set;}
    void Awake(){movement=GetComponent<PlayerMovement>();controller=GetComponent<CharacterController>();}
    void OnEnable(){PortalTeleport.PlayerTeleported+=ResetSample;ResetSample();}
    void OnDisable(){PortalTeleport.PlayerTeleported-=ResetSample;}
    void ResetSample(){previous=transform.position;initialized=true;nextStep=Time.time+.45f;}
    void LateUpdate()
    {
        var inventory=PlayerInventory2.Instance;
        bool allowed=inventory!=null&&inventory.gameObject==gameObject&&inventory.GameplayInputAllowed&&movement!=null&&movement.enabled&&movement.IsMoving&&controller!=null&&controller.enabled;
        ObserveMotion(transform.position,movement!=null&&movement.IsCrouching,movement!=null&&movement.IsRunning,allowed&&(controller.isGrounded||movement.IsGrounded),Time.deltaTime);
    }
    public bool ObserveMotion(Vector3 point,bool crouching,bool running,bool grounded,float deltaTime)
    {
        Vector3 delta=point-previous;previous=point;if(!initialized){initialized=true;return false;}
        delta.y=0f;
        var monster=BackroomsMonsterAI.Instance;
        if(monster==null||monster.level==null||!monster.level.Contains(point)||!grounded||crouching||deltaTime<=0f||delta.sqrMagnitude>9f||delta.sqrMagnitude<deltaTime*deltaTime*.64f||Time.time<nextStep)return false;
        nextStep=Time.time+(running ? .26f:.5f);EmittedSteps++;
        monster.HearNoise(point,running?runningRadius:walkingRadius,running?"carrera":"pasos");return true;
    }
}
