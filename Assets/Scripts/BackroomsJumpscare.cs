using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>A short first-person fatal bite, followed by the existing death/respawn screen.</summary>
public sealed class BackroomsJumpscare : MonoBehaviour
{
    public const int CinematicLayer=10;
    public float duration=2f;
    public float killSoundOffset;
    public bool IsPlaying {get;private set;}
    public Transform PresentedHead {get;private set;}
    Camera camera;
    PlayerStats victim;
    GameObject stage;
    RegionalAtmosphere atmosphere;
    bool atmosphereEnabled;
    Light flashlight;
    bool flashlightWasOn;
    CameraClearFlags clear;
    Color background;
    int mask;
    float near,far,fov,oldTime;
    Vector3 localPosition;
    Quaternion localRotation;
    Transform stagedModel,facialLight,lowerJaw;
    Quaternion facing,referenceHeadPose;
    float presentationTime;
    readonly List<Behaviour> looks=new List<Behaviour>();
    readonly List<bool> lookStates=new List<bool>();
    readonly List<Canvas> canvases=new List<Canvas>();
    readonly List<bool> canvasStates=new List<bool>();
    public bool Begin(PlayerStats player,BackroomsMonsterAI monster)
    {
        if(IsPlaying||player==null||monster==null||monster.visual==null||!player.IsDead)return false;
        camera=player.GetComponentInChildren<Camera>();if(camera==null)return false;victim=player;
        IsPlaying=true;
        try
        {
            atmosphere=camera.GetComponent<RegionalAtmosphere>();atmosphereEnabled=atmosphere!=null&&atmosphere.enabled;if(atmosphereEnabled)atmosphere.enabled=false;
            clear=camera.clearFlags;background=camera.backgroundColor;mask=camera.cullingMask;near=camera.nearClipPlane;far=camera.farClipPlane;fov=camera.fieldOfView;
            localPosition=camera.transform.localPosition;localRotation=camera.transform.localRotation;oldTime=Time.timeScale;
            flashlight=player.GetComponentInChildren<FlashlightController>()?.focoLinterna;
            if(flashlight!=null){flashlightWasOn=flashlight.enabled;flashlight.enabled=false;}
            looks.Clear();lookStates.Clear();foreach(var look in player.GetComponentsInChildren<MouseLook>()){looks.Add(look);lookStates.Add(look.enabled);look.enabled=false;}
            canvases.Clear();canvasStates.Clear();if(player.uiManager!=null)foreach(var canvas in player.uiManager.GetComponentsInChildren<Canvas>(true)){canvases.Add(canvas);canvasStates.Add(canvas.enabled);canvas.enabled=false;}
            UIManager.Instance?.SetGameplayInputBlocked(true);CollectibleItem2.ClearPlayerInteraction();
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.cullingMask=1<<CinematicLayer;camera.nearClipPlane=.015f;camera.farClipPlane=6f;camera.fieldOfView=72f;
            stage=new GameObject("Jumpscare_Mordida_Primera_Persona");
            var model=Instantiate(monster.visual,stage.transform);model.name="Monstruo_Mordiendo";model.transform.localScale=Vector3.one*Mathf.Max(1.38f,monster.visual.transform.lossyScale.y);model.SetActive(true);
            foreach(var item in model.GetComponentsInChildren<Transform>(true))item.gameObject.layer=CinematicLayer;
            foreach(var collider in model.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            foreach(var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true)){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
            string path=monster.head!=null?RelativePath(monster.head,monster.visual.transform):"";
            PresentedHead=!string.IsNullOrEmpty(path)?model.transform.Find(path):model.transform;
            // Extend the same bite segment while preserving the close framing and camera motion timing.
            var animator=model.GetComponentInChildren<Animator>();if(animator!=null){animator.applyRootMotion=false;animator.updateMode=AnimatorUpdateMode.UnscaledTime;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.speed=2.6f*.58f/Mathf.Max(.58f,duration);animator.Play("Bite",0,.1f);animator.Update(0f);}
            referenceHeadPose=PresentedHead!=null?Quaternion.Inverse(model.transform.rotation)*PresentedHead.rotation:Quaternion.identity;
            foreach(var bone in model.GetComponentsInChildren<Transform>())if(bone.name=="jaw2"){lowerJaw=bone;break;}
            var lampObject=new GameObject("Luz_Facial");lampObject.transform.SetParent(stage.transform,false);
            var lamp=lampObject.AddComponent<Light>();lamp.type=LightType.Spot;lamp.range=5f;lamp.spotAngle=90f;lamp.intensity=.8f;lamp.color=new Color(.82f,.9f,1f);lamp.cullingMask=1<<CinematicLayer;lamp.renderMode=LightRenderMode.ForcePixel;
            var sound=stage.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=0f;sound.volume=.8f;sound.priority=0;sound.ignoreListenerPause=true;
            sound.clip=monster.GetComponent<BackroomsMonsterAudio>()?.killPlayer;if(sound.clip!=null){sound.Play();sound.time=Mathf.Clamp(killSoundOffset,0f,Mathf.Max(0f,sound.clip.length-duration));}
            Time.timeScale=0f;Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
            StartCoroutine(Present(model.transform,lampObject.transform));return true;
        }
        catch(System.Exception error){Debug.LogException(error);Restore();IsPlaying=false;return false;}
    }
    IEnumerator Present(Transform model,Transform light)
    {
        stagedModel=model;facialLight=light;facing=Quaternion.Euler(0f,victim.transform.eulerAngles.y,0f);presentationTime=0f;
        FramePresentation();
        for(float t=0f;t<duration;t+=Time.unscaledDeltaTime)
        {
            if(camera==null||victim==null)break;
            presentationTime=t;yield return null;
        }
        var player=victim;Restore();IsPlaying=false;
        if(player!=null&&player.IsDead)DeathScreenController.ShowFor(player);
    }
    void LateUpdate()
    {
        // Frame after the accelerated skeletal animation, so its lunge cannot pass through the lens.
        if(IsPlaying&&stagedModel!=null&&camera!=null)FramePresentation();
    }
    void FramePresentation()
    {
            float t=presentationTime;
            float approach=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t/.18f));
            float distance=Mathf.Lerp(.60f,.38f,approach);
            float intensity=Mathf.Clamp01(t/.08f);
            float impact=Mathf.Exp(-Mathf.Pow((t-.34f)/.065f,2f));
            camera.transform.rotation=facing*Quaternion.Euler(Mathf.Sin(t*83f)*5f*intensity+impact*14f,Mathf.Sin(t*59f)*3f*intensity-impact*4f,Mathf.Sin(t*71f)*8f*intensity+impact*10f);
            camera.transform.localPosition=localPosition+new Vector3(Mathf.Sin(t*91f)*.025f*intensity,Mathf.Sin(t*67f)*.03f*intensity,-impact*.10f);
            Quaternion modelFacing=facing*Quaternion.Euler(0f,180f,0f);stagedModel.rotation=modelFacing;
            if(PresentedHead!=null)
            {
                Quaternion animatedHeadPose=Quaternion.Inverse(stagedModel.rotation)*PresentedHead.rotation;
                stagedModel.rotation=modelFacing*referenceHeadPose*Quaternion.Inverse(animatedHeadPose);
            }
            Vector3 focus=PresentedHead!=null?PresentedHead.position:stagedModel.position+Vector3.up*1.7f;
            if(lowerJaw!=null)focus=Vector3.Lerp(focus,lowerJaw.position,.35f);
            stagedModel.position+=camera.transform.position+camera.transform.forward*distance+camera.transform.up*.08f-focus;
            facialLight.SetPositionAndRotation(camera.transform.position-camera.transform.up*.1f,camera.transform.rotation);
    }
    static string RelativePath(Transform child,Transform root)
    {string path=child.name;while(child.parent!=null&&child.parent!=root){child=child.parent;path=child.name+"/"+path;}return child==root?"":path;}
    void Restore()
    {
        if(stage!=null)Destroy(stage);stage=null;PresentedHead=null;stagedModel=null;facialLight=null;lowerJaw=null;
        if(flashlight!=null)flashlight.enabled=flashlightWasOn;
        if(camera!=null)
        {
            camera.cullingMask=mask;camera.clearFlags=clear;camera.backgroundColor=background;camera.nearClipPlane=near;camera.farClipPlane=far;camera.fieldOfView=fov;
            camera.transform.localPosition=localPosition;camera.transform.localRotation=localRotation;
        }
        for(int i=0;i<looks.Count;i++)if(looks[i]!=null)looks[i].enabled=lookStates[i];
        for(int i=0;i<canvases.Count;i++)if(canvases[i]!=null)canvases[i].enabled=canvasStates[i];
        if(atmosphere!=null&&atmosphereEnabled)atmosphere.enabled=true;
    }
    void OnDisable()
    {
        if(!IsPlaying)return;StopAllCoroutines();Restore();IsPlaying=false;Time.timeScale=oldTime;
        if(victim!=null&&victim.IsDead&&victim.gameObject.scene.isLoaded)DeathScreenController.ShowFor(victim);
    }
}
