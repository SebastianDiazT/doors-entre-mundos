using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource), typeof(BoxCollider))]
public sealed class CityCarAlarm : MonoBehaviour
{
    [Tooltip("Separacion maxima entre la capsula del jugador y la carroceria.")]
    [Min(.02f)] public float activationDistance = .15f;
    [Min(1f)] public float alarmDuration = 3f;
    [Min(1f)] public float cooldown = 14f;
    [Min(1f)] public float hearingRadius = 75f;
    public AudioClip alarmClip;
    public Transform player;
    public bool IsRinging => Time.time < ringingUntil;
    public int ActivationCount { get; private set; }
    AudioSource source;
    BoxCollider carBody;
    PlayerStats stats;
    CharacterController playerController;
    bool wasNear;
    float ringingUntil = -1f, readyAt, nextPulse, nextPlayerSearch;
    void Awake()
    {
        source = GetComponent<AudioSource>(); carBody = GetComponent<BoxCollider>();
        if (alarmClip == null) alarmClip = Resources.Load<AudioClip>("AudioClips/alarma-coche-estacionamiento");
        source.clip = alarmClip; source.playOnAwake = false; source.loop = true;
        source.spatialBlend = 1f; source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 4f; source.maxDistance = hearingRadius; source.volume = .72f;
    }
    void Update()
    {
        if (player == null && Time.time >= nextPlayerSearch)
        {
            nextPlayerSearch = Time.time + 1f;
            var movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null) { player = movement.transform; stats = player.GetComponent<PlayerStats>(); }
        }
        if (player != null)
        {
            if (stats == null) stats = player.GetComponent<PlayerStats>();
            if(playerController==null)playerController=player.GetComponent<CharacterController>();
            Vector3 torso=player.position+Vector3.up*.7f;
            Vector3 nearest=carBody.ClosestPoint(torso);Vector3 flat=nearest-torso;flat.y=0f;
            float radius=playerController!=null?playerController.radius*Mathf.Max(Mathf.Abs(player.lossyScale.x),Mathf.Abs(player.lossyScale.z)):.3f;
            float gap=Mathf.Max(0f,flat.magnitude-radius);
            bool overlapsHeight=playerController==null || (playerController.bounds.min.y<=carBody.bounds.max.y&&playerController.bounds.max.y>=carBody.bounds.min.y);
            bool near=overlapsHeight&&gap<=activationDistance;
            if (near && !wasNear && (stats == null || !stats.IsDead)) TryActivate();
            wasNear = near;
        }
        if (IsRinging)
        {
            if (Time.time >= nextPulse)
            {
                CityNoise.Emit(transform.TransformPoint(carBody.center), hearingRadius, CityNoise.Kind.CarAlarm);
                nextPulse = Time.time + .75f;
            }
        }
        else if (source.isPlaying) source.Stop();
    }
    public bool TryActivate()
    {
        if (Time.time < readyAt || IsRinging) return false;
        ringingUntil = Time.time + alarmDuration; readyAt = ringingUntil + cooldown;
        nextPulse = Time.time; ActivationCount++;
        if (alarmClip != null) source.Play();
        return true;
    }
    void OnDisable() { if (source != null) source.Stop(); ringingUntil = -1f; wasNear = false; }
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, activationDistance);
        Gizmos.color = new Color(1f,.4f,0f,.3f); Gizmos.DrawWireSphere(transform.position, hearingRadius);
    }
}
