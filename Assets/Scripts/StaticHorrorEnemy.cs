using UnityEngine;

/// <summary>
/// Enemigo estático mirando la jaula. Al distraerlo camina al ruido y luego vuelve.
/// </summary>
public class StaticHorrorEnemy : MonoBehaviour
{
    [SerializeField] private Transform lookTarget;
    [SerializeField] private Transform homePoint;
    [SerializeField] private float moveSpeed = 2.4f;
    [SerializeField] private float distractSeconds = 7f;
    [SerializeField] private float catchRadius = 1.15f;
    [SerializeField] private Transform playerCatchPoint;

    private enum State
    {
        Watching,
        Distracted,
        Returning
    }

    private State state = State.Watching;
    private Transform distractTarget;
    private float distractUntil;
    private Vector3 homePosition;
    private EnemyStun stun;

    private void Awake()
    {
        stun = GetComponent<EnemyStun>();
        if (stun == null) stun = gameObject.AddComponent<EnemyStun>();
        homePosition = homePoint != null ? homePoint.position : transform.position;
        if (lookTarget == null)
        {
            GameObject cage = GameObject.Find("Cage");
            if (cage != null)
            {
                lookTarget = cage.transform;
            }
        }
    }

    private void Update()
    {
        if (stun != null && stun.IsStunned) return;
        switch (state)
        {
            case State.Watching:
                Face(lookTarget != null ? lookTarget.position : transform.position + transform.forward);
                TryCatchPlayer();
                break;

            case State.Distracted:
                if (distractTarget != null)
                {
                    MoveTowards(distractTarget.position);
                    Face(distractTarget.position);
                }

                if (Time.time >= distractUntil)
                {
                    state = State.Returning;
                }

                break;

            case State.Returning:
                MoveTowards(homePosition);
                Face(homePosition);
                if (Vector3.Distance(transform.position, homePosition) < 0.15f)
                {
                    state = State.Watching;
                }

                TryCatchPlayer();
                break;
        }
    }

    public void Distract(Transform target)
    {
        if (target == null)
        {
            return;
        }

        distractTarget = target;
        distractUntil = Time.time + distractSeconds;
        state = State.Distracted;
    }

    private void MoveTowards(Vector3 world)
    {
        Vector3 next = Vector3.MoveTowards(transform.position, world, moveSpeed * Time.deltaTime);
        next.y = transform.position.y;
        transform.position = next;
    }

    private void Face(Vector3 world)
    {
        Vector3 dir = world - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f)
        {
            return;
        }

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            Quaternion.LookRotation(dir),
            8f * Time.deltaTime);
    }

    private void TryCatchPlayer()
    {
        GameObject player = null;
        try
        {
            player = GameObject.FindGameObjectWithTag("Player");
        }
        catch
        {
            return;
        }

        if (player == null)
        {
            return;
        }

        Vector3 check = playerCatchPoint != null ? playerCatchPoint.position : player.transform.position;
        if (Vector3.Distance(transform.position, check) > catchRadius)
        {
            return;
        }

        // Empuja al jugador fuera de la zona de la jaula (susto, no game over duro).
        CharacterController cc = player.GetComponent<CharacterController>();
        Vector3 push = (player.transform.position - transform.position).normalized;
        push.y = 0f;
        if (cc != null)
        {
            cc.Move(push * 2.5f);
        }
        else
        {
            player.transform.position += push * 2.5f;
        }

        InventoryPrompt.Show("¡Te ha visto!");
    }
}
