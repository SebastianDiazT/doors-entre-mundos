using UnityEngine;

/// <summary>
/// Punto de aparición del jugador. Instancia el prefab Player o reposiciona uno existente.
/// </summary>
[DisallowMultipleComponent]
public class PlayerSpawn : MonoBehaviour
{
    [Header("Prefab")]
    [Tooltip("Prefab jugable completo (Assets/Prefabs/Player).")]
    [SerializeField] private GameObject playerPrefab;

    [Tooltip("Fallback: modelo Stick Man. Si no hay Player prefab, se le añaden los componentes de juego.")]
    [SerializeField] private GameObject characterVisualPrefab;

    [Header("Comportamiento")]
    [Tooltip("Si hay un Player en la escena y hay prefab, lo reemplaza por una instancia nueva.")]
    [SerializeField] private bool replaceExistingPlayer = true;

    [Tooltip("Si no hay prefab, mueve el Player existente a este punto.")]
    [SerializeField] private bool repositionExistingIfNoPrefab = true;

    private void Awake()
    {
        GameObject existing = FindExistingPlayer();

        if (existing != null && !replaceExistingPlayer)
        {
            Place(existing.transform);
            return;
        }

        if (existing != null && replaceExistingPlayer && (playerPrefab != null || characterVisualPrefab != null))
        {
            existing.SetActive(false);
            Destroy(existing);
            existing = null;
        }

        if (playerPrefab != null)
        {
            Spawn(playerPrefab);
            return;
        }

        if (characterVisualPrefab != null)
        {
            GameObject visual = Instantiate(characterVisualPrefab, transform.position, transform.rotation);
            EnsurePlayablePlayer(visual);
            return;
        }

        if (existing != null && repositionExistingIfNoPrefab)
        {
            Place(existing.transform);
            return;
        }

        Debug.LogError(
            "PlayerSpawn: asigna Player (prefab) o Free Pack - Stick Man (fallback) en el Inspector.",
            this);
    }

    private void Spawn(GameObject prefab)
    {
        GameObject instance = Instantiate(prefab, transform.position, transform.rotation);
        instance.name = "Player";

        if (!instance.CompareTag("Player"))
        {
            instance.tag = "Player";
        }

        EnsurePlayablePlayer(instance);
    }

    /// <summary>
    /// Garantiza CharacterController, movimiento, cámara y GroundCheck en el root.
    /// </summary>
    private static void EnsurePlayablePlayer(GameObject root)
    {
        root.name = "Player";
        root.tag = "Player";

        CharacterController controller = root.GetComponent<CharacterController>();
        if (controller == null)
        {
            controller = root.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.skinWidth = 0.08f;
        }

        PlayerMovement movement = root.GetComponent<PlayerMovement>();
        if (movement == null)
        {
            movement = root.AddComponent<PlayerMovement>();
        }

        Transform groundCheck = root.transform.Find("GroundCheck");
        if (groundCheck == null)
        {
            GameObject groundCheckObject = new GameObject("GroundCheck");
            groundCheckObject.transform.SetParent(root.transform, false);
            groundCheckObject.transform.localPosition = Vector3.zero;
            groundCheck = groundCheckObject.transform;
        }

        movement.groundCheck = groundCheck;
        movement.groundMask = 1 << 3; // capa Suelo

        Transform cameraTransform = root.transform.Find("Main Camera");
        if (cameraTransform == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraTransform = cameraObject.transform;
            cameraTransform.SetParent(root.transform, false);
            cameraTransform.localPosition = new Vector3(0f, 1.5f, 0.13f);

            cameraObject.tag = "MainCamera";
            cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();

            MouseLook look = cameraObject.AddComponent<MouseLook>();
            look.playerBody = root.transform;
        }
        else
        {
            MouseLook look = cameraTransform.GetComponent<MouseLook>();
            if (look != null && look.playerBody == null)
            {
                look.playerBody = root.transform;
            }
        }

        if (root.GetComponent<CharacterAppearance>() == null)
        {
            root.AddComponent<CharacterAppearance>();
        }

        if (root.GetComponent<PlayerDiegeticAudio>() == null)
        {
            root.AddComponent<PlayerDiegeticAudio>();
        }

        if (root.GetComponent<PlayerInventory>() == null)
        {
            root.AddComponent<PlayerInventory>();
        }

        if (root.GetComponent<InventoryHUD>() == null)
        {
            root.AddComponent<InventoryHUD>();
        }

        BackpackVisual backpack = root.GetComponent<BackpackVisual>();
        if (backpack == null)
        {
            backpack = root.AddComponent<BackpackVisual>();
        }

        backpack.EnsureVisual();

        Animator animator = root.GetComponent<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
        }
    }

    private static GameObject FindExistingPlayer()
    {
        try
        {
            GameObject tagged = GameObject.FindGameObjectWithTag("Player");
            if (tagged != null)
            {
                return tagged;
            }
        }
        catch (UnityException)
        {
            // Tag Player no definido en el proyecto.
        }

        PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
        return movement != null ? movement.gameObject : null;
    }

    private void Place(Transform player)
    {
        CharacterController controller = player.GetComponent<CharacterController>();

        if (controller != null)
        {
            controller.enabled = false;
        }

        player.SetPositionAndRotation(transform.position, transform.rotation);

        if (controller != null)
        {
            controller.enabled = true;
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.85f, 0.4f, 0.85f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, 0.35f);
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * 1.2f);
    }
#endif
}
