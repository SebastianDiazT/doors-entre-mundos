using System.Collections.Generic;
using UnityEngine;

/// <summary>Spatial voices for wandering and pursuit, with a separate detection scream and bite.</summary>
[DisallowMultipleComponent]
public sealed class CityZombieAudio : MonoBehaviour
{
    public AudioClip growl, breathing, alertScream, bite;
    [Range(0f,1f)] public float idleVolume=.28f;
    [Range(0f,1f)] public float alertVolume=.82f;
    [Range(0f,1f)] public float biteVolume=.65f;
    [Range(0f,1f)] public float pursuitVolume=.45f;
    public AudioSource VoiceSource => voice;
    public AudioSource BiteSource => impact;
    public int AlertPlayCount {get;private set;}
    public int BitePlayCount {get;private set;}
    public int AmbientPlayCount {get;private set;}
    public int PursuitPlayCount {get;private set;}
    static readonly HashSet<CityZombieAudio> ambientVoices=new HashSet<CityZombieAudio>();
    static readonly HashSet<CityZombieAudio> pursuitVoices=new HashSet<CityZombieAudio>();
    CityZombieFlocking ai;
    AudioSource voice,impact;
    bool playingAmbient;
    bool playingPursuit;
    float nextAmbient;
    float nextPursuit,pursuitUntil;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetVoices(){ambientVoices.Clear();pursuitVoices.Clear();}
    void Awake()
    {
        ai=GetComponent<CityZombieFlocking>();
        if(growl==null)growl=Resources.Load<AudioClip>("AudioClips/zombie-growl");
        if(breathing==null)breathing=Resources.Load<AudioClip>("AudioClips/zombie_breathing");
        if(alertScream==null)alertScream=Resources.Load<AudioClip>("AudioClips/zombie_alerta");
        if(bite==null)bite=Resources.Load<AudioClip>("AudioClips/zombie_bite");
        voice=Source("Voz_Zombi",1.4f,24f,100);
        impact=Source("Mordida_Zombi",.9f,13f,80);
    }
    AudioSource Source(string name,float height,float distance,int priority)
    {
        var go=new GameObject(name);go.transform.SetParent(transform,false);go.transform.localPosition=Vector3.up*height;
        var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=false;source.spatialBlend=1f;
        source.minDistance=2f;source.maxDistance=distance;source.rolloffMode=AudioRolloffMode.Linear;source.dopplerLevel=0f;source.priority=priority;
        return source;
    }
    void OnEnable(){nextAmbient=Time.time+Random.Range(2f,8f);nextPursuit=Time.time+Random.Range(.6f,1.6f);}
    void Update()
    {
        if(playingAmbient && !voice.isPlaying){playingAmbient=false;ambientVoices.Remove(this);}
        if(playingPursuit&&(!voice.isPlaying||Time.time>=pursuitUntil))
        {voice.Stop();playingPursuit=false;pursuitVoices.Remove(this);}
        if(ai!=null&&ai.HasPlayerTarget)
        {
            if(playingAmbient){voice.Stop();playingAmbient=false;ambientVoices.Remove(this);nextPursuit=Time.time+Random.Range(.3f,.8f);}
            if(!voice.isPlaying&&Time.time>=nextPursuit)
            {
                nextPursuit=Time.time+Random.Range(.5f,1.1f);
                if(ListenerNearby(35f))TryPlayPursuit(Random.value<.4f);
            }
            return;
        }
        if(playingPursuit){voice.Stop();playingPursuit=false;pursuitVoices.Remove(this);}
        if(ai!=null && ai.IsAlerted)
        {
            if(playingAmbient)StopForWandering();
            return;
        }
        if(Time.time<nextAmbient||voice.isPlaying)return;
        nextAmbient=Time.time+Random.Range(7f,16f);
        if(!ListenerNearby(28f))return;
        TryPlayAmbient(Random.value<.5f);
    }
    bool ListenerNearby(float distance)
    {
        Transform listener=ai!=null?ai.player:null;
        if(listener==null&&ai!=null&&ai.territory!=null)listener=ai.territory.player;
        return listener!=null&&(listener.position-transform.position).sqrMagnitude<=distance*distance;
    }
    public bool TryPlayPursuit(bool useBreathing)
    {
        if(voice==null||ai==null||!ai.HasPlayerTarget||voice.isPlaying||pursuitVoices.Count>=4)return false;
        AudioClip clip=useBreathing?breathing:growl;if(clip==null)return false;
        voice.clip=clip;voice.maxDistance=32f;voice.priority=65;voice.volume=useBreathing?pursuitVolume*.8f:pursuitVolume;
        voice.pitch=Random.Range(1f,1.12f);voice.Play();playingPursuit=true;pursuitVoices.Add(this);PursuitPlayCount++;
        float duration=useBreathing?4f:Mathf.Min(3f,clip.length/voice.pitch+.05f);
        pursuitUntil=Time.time+duration;nextPursuit=pursuitUntil+Random.Range(.7f,1.6f);return true;
    }
    public bool TryPlayAmbient(bool useBreathing)
    {
        if(voice==null || (ai!=null&&ai.IsAlerted)||voice.isPlaying||ambientVoices.Count>=3)return false;
        AudioClip clip=useBreathing?breathing:growl;if(clip==null)return false;
        voice.clip=clip;voice.maxDistance=24f;voice.priority=100;voice.volume=useBreathing?idleVolume*.7f:idleVolume;
        voice.pitch=Random.Range(.94f,1.06f);voice.Play();playingAmbient=true;ambientVoices.Add(this);AmbientPlayCount++;return true;
    }
    public void PlayAlert()
    {
        if(voice==null||alertScream==null)return;
        ambientVoices.Remove(this);pursuitVoices.Remove(this);playingAmbient=false;playingPursuit=false;voice.Stop();voice.clip=alertScream;
        voice.maxDistance=55f;voice.volume=alertVolume;voice.priority=40;voice.pitch=Random.Range(.96f,1.04f);voice.Play();AlertPlayCount++;
    }
    public void PlayBite()
    {
        if(impact==null||bite==null)return;
        impact.clip=bite;impact.volume=biteVolume;impact.pitch=Random.Range(.95f,1.05f);impact.Play();BitePlayCount++;
    }
    public void StopForWandering()
    {
        ambientVoices.Remove(this);pursuitVoices.Remove(this);playingAmbient=false;playingPursuit=false;
        if(voice!=null)voice.Stop();if(impact!=null)impact.Stop();nextAmbient=Time.time+Random.Range(2f,7f);nextPursuit=Time.time+Random.Range(.4f,1.4f);
    }
    void OnDisable(){StopForWandering();}
}
