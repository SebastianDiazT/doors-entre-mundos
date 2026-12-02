using UnityEngine;

/// <summary>One continuous local ambience; the exterior day/night loops keep their playback but are muted inside.</summary>
public sealed class BackroomsSoundscape : MonoBehaviour
{
    public BackroomsLevel level;
    public AudioClip ambience;
    [Range(0f,1f)] public float volume=.32f;
    AudioSource source;
    DayNightCycle mutedCycle;
    public bool Inside {get;private set;}
    public AudioSource Source=>source;
    void Awake(){source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;source.clip=ambience;source.spatialBlend=0f;source.volume=0f;source.priority=90;}
    void Update()
    {
        var player=PlayerInventory2.Instance;
        Inside=player!=null&&level!=null&&level.Contains(player.transform.position);
        if(player!=null&&player.GetComponent<BackroomsPlayerNoise>()==null)player.gameObject.AddComponent<BackroomsPlayerNoise>();
        if(mutedCycle!=DayNightCycle.Instance){if(mutedCycle!=null)mutedCycle.SetInteriorAmbience(false);mutedCycle=DayNightCycle.Instance;}
        if(mutedCycle!=null)mutedCycle.SetInteriorAmbience(Inside);
        if(Inside&&!source.isPlaying&&source.clip!=null)source.Play();
        source.volume=Mathf.MoveTowards(source.volume,Inside?volume:0f,Time.unscaledDeltaTime*.65f);
        if(!Inside&&source.volume<.001f&&source.isPlaying)source.Stop();
    }
    void OnDisable(){if(source!=null)source.Stop();if(mutedCycle!=null)mutedCycle.SetInteriorAmbience(false);Inside=false;}
}
