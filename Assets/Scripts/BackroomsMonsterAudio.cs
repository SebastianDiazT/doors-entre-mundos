using UnityEngine;

public sealed class BackroomsMonsterAudio : MonoBehaviour
{
    public AudioClip wandering,detected,near,nearAlternative,pursuit,running,killPlayer;
    public AudioSource MovementSource {get;private set;}
    public AudioSource VoiceSource {get;private set;}
    BackroomsMonsterAI brain;
    float nextVoice,lastAlert=-100f;
    bool alternate;
    void Awake(){brain=GetComponent<BackroomsMonsterAI>();MovementSource=Create("Movimiento",.32f,true);VoiceSource=Create("Voz",.55f,false);}
    AudioSource Create(string label,float volume,bool loop)
    {
        var obj=new GameObject("Audio_"+label);obj.transform.SetParent(transform,false);obj.transform.localPosition=Vector3.up*1.5f;
        var source=obj.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=loop;source.spatialBlend=1f;source.rolloffMode=AudioRolloffMode.Linear;
        source.minDistance=1.4f;source.maxDistance=25f;source.volume=volume;source.dopplerLevel=0f;source.priority=100;return source;
    }
    void Update()
    {
        if(brain==null||!brain.IsActive||brain.IsStunned||brain.CurrentState==BackroomsMonsterAI.State.Execution){StopSounds();return;}
        bool chasing=brain.CurrentState==BackroomsMonsterAI.State.Chase||brain.CurrentState==BackroomsMonsterAI.State.Attack;
        AudioClip movement=brain.AgentMoving?(chasing?running:wandering):null;
        if(movement==null)MovementSource.Stop();
        else if(MovementSource.clip!=movement||!MovementSource.isPlaying){MovementSource.clip=movement;MovementSource.volume=chasing ? .42f:.28f;MovementSource.Play();}
        if(Time.time<nextVoice||VoiceSource.isPlaying)return;
        AudioClip clip=null;
        if(chasing){clip=pursuit;nextVoice=Time.time+5f;}
        else if(brain.PlayerDistance<12f){alternate=!alternate;clip=alternate?near:nearAlternative;nextVoice=Time.time+10f;}
        if(clip!=null){VoiceSource.clip=clip;VoiceSource.Play();}
        else nextVoice=Time.time+1f;
    }
    public void Alert()
    {
        if(Time.time-lastAlert<8f||detected==null)return;lastAlert=Time.time;
        VoiceSource.Stop();VoiceSource.clip=detected;VoiceSource.Play();nextVoice=Time.time+Mathf.Max(3f,detected.length);
    }
    public void StopSounds(){if(MovementSource!=null)MovementSource.Stop();if(VoiceSource!=null)VoiceSource.Stop();}
    void OnDisable()=>StopSounds();
}
