using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    private CharacterController controller;
    private Animator animator;
    private PlayerStats stats; // Referencia a tu sistema de vida y estamina

    [Header("Velocidades")]
    public float walkSpeed = 4f;
    public float runSpeed = 7f;
    public float crouchSpeed = 2f;
    private float currentSpeed;
    private Transform viewCamera;
    private float standingEyeHeight;

    [Header("Físicas y Salto")]
    public float gravity = -19.62f;
    public float jumpHeight = 2f;
    private Vector3 velocity;
    private bool isGrounded;

    [Header("Detección de Suelo")]
    public Transform groundCheck;
    public float groundDistance = 0.1f;
    public LayerMask groundMask;

    [Header("Mecánica de Agachado")]
    public float normalHeight = 1.8f;
    public float crouchHeight = 0.8f;

    [Header("Ajustes de Estabilización")]
    public float velocidadEnderezar = 10f;

    [Header("Daño por Caída")]
    [Tooltip("Altura mínima (en metros) desde la que se empieza a recibir daño")]
    public float distanciaMinimaDanio = 10f;
    [Tooltip("Puntos de vida perdidos por cada metro de caída extra")]
    public float multiplicadorDanioCaida = 5f;
    
    private float puntoMasAltoY;
    private bool estabaEnElAire = false;

    [Header("Audio")]
    private AudioSource audioSource;
    public AudioClip walking, running, hurt;
    [SerializeField, Range(0f, 1f)] private float movimientoVolumen = 0.32f;
    [SerializeField, Range(0f, 1f)] private float danoVolumen = 0.75f;
    private AudioSource danoSource;

    public bool HasMovementLoopAudio => audioSource != null && (walking != null || running != null);
    public bool IsRunning { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsCrouching => controller != null && controller.height < normalHeight - .1f;
    public bool IsGrounded => isGrounded;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        
        // Obtenemos el componente PlayerStats que está en este mismo jugador
        stats = GetComponent<PlayerStats>(); 

        if (groundCheck == null)
        {
            groundCheck = transform.Find("GroundCheck");
        }

        if (groundCheck == null)
        {
            GameObject groundCheckObject = new GameObject("GroundCheck");
            groundCheckObject.transform.SetParent(transform, false);
            groundCheckObject.transform.localPosition = Vector3.zero;
            groundCheck = groundCheckObject.transform;
        }

        if (groundMask.value == 0)
        {
            groundMask = 1 << 3; // Capa Suelo
        }
        
        currentSpeed = walkSpeed;
        Camera view=GetComponentInChildren<Camera>();
        if(view!=null){viewCamera=view.transform;standingEyeHeight=viewCamera.localPosition.y;}
        PrepararAudio();
        // PlayerSpawn can replace the scene player with a fresh prefab at startup.
        if (GetComponent<PlayerCityNoise>() == null)
        {
            gameObject.AddComponent<PlayerCityNoise>();
        }
    }

    void Update()
    {
        IsRunning = false;
        IsMoving = false;
        if (stats != null && stats.IsDead)
        {
            return;
        }

        // --- ESTABILIZADOR POST-PORTAL ---
        Vector3 rotacionActual = transform.eulerAngles;
        // Forzamos X y Z a 0, mantenemos la Y (dirección de la mirada)
        Quaternion rotacionObjetivo = Quaternion.Euler(0, rotacionActual.y, 0);
        // Suavizamos el movimiento de regreso a la verticalidad
        transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, Time.deltaTime * velocidadEnderezar);

        // --- DETECCIÓN DE SUELO Y DAÑO POR CAÍDA ---
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);
        
        // Control de transición Aire -> Suelo
        if (isGrounded)
        {
            if (estabaEnElAire)
            {
                CalcularYAplicarDanioCaida();
                estabaEnElAire = false;
            }

            if (velocity.y < 0)
            {
                velocity.y = -2f; 
            }
        }
        else
        {
            // Control del inicio de caída/salto
            if (!estabaEnElAire)
            {
                puntoMasAltoY = transform.position.y;
                estabaEnElAire = true;
            }
            else
            {
                // Si el jugador sigue subiendo (por un salto), actualizamos el punto más alto
                if (transform.position.y > puntoMasAltoY)
                {
                    puntoMasAltoY = transform.position.y;
                }
            }
        }

        // Enviar el estado de salto al Animator
        if (animator != null)
        {
            animator.SetBool("IsJumping", !isGrounded);
        }

        // --- INPUT DE MOVIMIENTO ---
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        Vector3 move = transform.right * x + transform.forward * z;

        // Variable para saber si nos estamos moviendo físicamente
        float moveMagnitude = move.magnitude; 
        bool isMoving = moveMagnitude > 0.1f;
        IsMoving = isMoving;

        // --- LÓGICA DE ESTADOS Y ESTAMINA ---
        bool isTryingToRun = Input.GetKey(KeyCode.LeftShift) && z > 0;
        bool isCrouching = Input.GetKey(KeyCode.LeftControl);

        bool estaCorriendo = false;
        if (isCrouching)
        {
            currentSpeed = crouchSpeed;
            controller.height = crouchHeight;
            if (animator != null)
            {
                animator.SetBool("IsCrouching", true);
            }
            
            // Si estamos agachados, descansamos y recuperamos estamina
            stats?.RegenerateStamina();
        }
        // Verificamos si queremos correr, si TENEMOS estamina y si nos estamos moviendo
        else if (isTryingToRun && (stats == null || stats.CanRun()) && isMoving)
        {
            estaCorriendo = true;
            currentSpeed = runSpeed;
            controller.height = normalHeight;
            if (animator != null)
            {
                animator.SetBool("IsCrouching", false);
            }
            
            // Consumir estamina mientras corremos
            stats?.UseStamina();
        }
        else
        {
            currentSpeed = walkSpeed;
            controller.height = normalHeight;
            if (animator != null)
            {
                animator.SetBool("IsCrouching", false);
            }
            
            // Recuperar estamina mientras caminamos o estamos quietos
            stats?.RegenerateStamina();
        }

        ActualizarAudioMovimiento(isMoving && isGrounded && !isCrouching, estaCorriendo);
        // Keep the feet at the floor when the capsule changes height.
        Vector3 capsuleCenter = controller.center;
        capsuleCenter.y = controller.height * .5f;
        controller.center = capsuleCenter;
        if(viewCamera!=null)
        {
            Vector3 eye=viewCamera.localPosition;
            eye.y=Mathf.Lerp(eye.y,isCrouching?Mathf.Min(standingEyeHeight,.66f):standingEyeHeight,Time.deltaTime*12f);
            viewCamera.localPosition=eye;
        }
        IsRunning = estaCorriendo && isGrounded;

        // --- APLICAR MOVIMIENTO HORIZONTAL ---
        float speedMultiplier = stats != null ? stats.multiplicadorVelocidad : 1f;
        controller.Move(move * (currentSpeed * speedMultiplier) * Time.deltaTime);
        
        // --- ANIMADOR ---
        if (animator != null)
        {
            animator.SetFloat("Speed", isMoving ? currentSpeed : 0f);
        }

        // --- SALTO Y GRAVEDAD ---
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    // --- CÁLCULO DE DAÑO DE CAÍDA ---
    private void CalcularYAplicarDanioCaida()
    {
        float distanciaCaida = puntoMasAltoY - transform.position.y;

        if (distanciaCaida > distanciaMinimaDanio)
        {
            float metrosExceso = distanciaCaida - distanciaMinimaDanio;
            float danioTotal = metrosExceso * multiplicadorDanioCaida;

            if (stats != null)
            {
                stats.TakeDamage(danioTotal);
            }
        }
    }

    public void PlayHurt()
    {
        if (danoSource != null && hurt != null)
        {
            danoSource.PlayOneShot(hurt, danoVolumen);
        }
    }

    private void PrepararAudio()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        // Fallback para los clips ya incluidos en Assets/Resources/AudioClips.
        if (walking == null) walking = Resources.Load<AudioClip>("AudioClips/walkingmp3");
        if (running == null) running = Resources.Load<AudioClip>("AudioClips/running");
        if (hurt == null) hurt = Resources.Load<AudioClip>("AudioClips/hurt");

        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f;
        audioSource.volume = movimientoVolumen;

        danoSource = gameObject.AddComponent<AudioSource>();
        danoSource.playOnAwake = false;
        danoSource.spatialBlend = 0f;
        danoSource.volume = danoVolumen;
    }

    private void ActualizarAudioMovimiento(bool moviendo, bool corriendo)
    {
        if (audioSource == null) return;
        AudioClip clipObjetivo = corriendo ? running : walking;
        if (!moviendo || clipObjetivo == null)
        {
            if (audioSource.isPlaying) audioSource.Stop();
            return;
        }

        if (audioSource.clip != clipObjetivo)
        {
            audioSource.clip = clipObjetivo;
            audioSource.time = 0f;
        }
        if (!audioSource.isPlaying) audioSource.Play();
    }
}
