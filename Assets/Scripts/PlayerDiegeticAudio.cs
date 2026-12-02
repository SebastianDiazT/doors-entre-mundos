using UnityEngine;

/// <summary>
/// Pasos y respiración del personaje. Se atenúan o callan en zonas de silencio.
/// </summary>
[DisallowMultipleComponent]
public class PlayerDiegeticAudio : MonoBehaviour
{
    [SerializeField] private float stepIntervalWalk = 0.48f;
    [SerializeField] private float stepIntervalRun = 0.32f;
    [SerializeField] private float breathVolume = 0.07f;
    [SerializeField] private float stepVolume = 0.22f;

    private AudioSource stepsSource;
    private AudioSource breathSource;
    private AudioClip[] stepClips;
    private CharacterController controller;
    private PlayerMovement movement;
    private float stepTimer;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<PlayerMovement>();

        stepsSource = gameObject.AddComponent<AudioSource>();
        stepsSource.playOnAwake = false;
        stepsSource.spatialBlend = 1f;
        stepsSource.volume = stepVolume;

        breathSource = gameObject.AddComponent<AudioSource>();
        breathSource.playOnAwake = true;
        breathSource.loop = true;
        breathSource.spatialBlend = 0f;
        breathSource.volume = breathVolume;
        breathSource.clip = RuntimeAudioFactory.CreateBreathLoop("BreathLoop");
        breathSource.Play();

        stepClips = new[]
        {
            RuntimeAudioFactory.CreateNoiseBurst("StepA", 0.08f, 0.55f),
            RuntimeAudioFactory.CreateNoiseBurst("StepB", 0.07f, 0.5f),
            RuntimeAudioFactory.CreateNoiseBurst("StepC", 0.09f, 0.45f),
        };
    }

    private void Update()
    {
        HorrorAtmosphereController atmosphere = HorrorAtmosphereController.Instance;
        bool silence = atmosphere != null && atmosphere.InSilenceZone;
        float portal = atmosphere != null ? atmosphere.PortalProximity : 0f;

        breathSource.volume = silence ? 0f : breathVolume * (0.7f + portal * 0.8f);
        breathSource.pitch = 0.9f + portal * 0.25f;

        if (silence || controller == null || (movement != null && movement.HasMovementLoopAudio))
        {
            return;
        }

        Vector3 horizontal = new Vector3(controller.velocity.x, 0f, controller.velocity.z);
        float speed = horizontal.magnitude;
        if (speed < 0.35f || !controller.isGrounded)
        {
            return;
        }

        bool running = Input.GetKey(KeyCode.LeftShift) && Input.GetAxis("Vertical") > 0.1f;
        float interval = running ? stepIntervalRun : stepIntervalWalk;
        stepTimer += Time.deltaTime;

        if (stepTimer >= interval)
        {
            stepTimer = 0f;
            stepsSource.pitch = Random.Range(0.85f, 1.1f);
            stepsSource.PlayOneShot(stepClips[Random.Range(0, stepClips.Length)], stepVolume);
        }
    }
}
