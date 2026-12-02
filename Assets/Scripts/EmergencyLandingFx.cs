using UnityEngine;

/// <summary>Small, bounded landing effects on the disposable cinematic copy of the ship.</summary>
public sealed class EmergencyLandingFx : MonoBehaviour
{
    ParticleSystem exhaust,dust;
    AudioSource engine,warning;
    AudioClip beep,impact;
    Material flameMaterial,dustMaterial;
    Texture2D particleTexture;
    bool landed;float nextBeep;
    public void Initialize(Transform ship,Vector3 landingPoint)
    {
        particleTexture=new Texture2D(32,32,TextureFormat.RGBA32,false){name="Particula_radial",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var pixels=new Color[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float r=new Vector2((x-15.5f)/15.5f,(y-15.5f)/15.5f).magnitude;pixels[y*32+x]=new Color(1f,1f,1f,Mathf.Pow(Mathf.Clamp01(1f-r),2f));}
        particleTexture.SetPixels(pixels);particleTexture.Apply();
        var engineObject=new GameObject("Motor_Aterrizaje");engineObject.transform.SetParent(ship,false);engineObject.transform.position=landingPoint+Vector3.up*.1f;
        Vector3 scale=ship.lossyScale;engineObject.transform.localScale=new Vector3(1f/Mathf.Abs(scale.x),1f/Mathf.Abs(scale.y),1f/Mathf.Abs(scale.z));
        engineObject.transform.rotation=Quaternion.Euler(90f,0f,0f);exhaust=engineObject.AddComponent<ParticleSystem>();
        var main=exhaust.main;main.startLifetime=new ParticleSystem.MinMaxCurve(.18f,.45f);main.startSpeed=new ParticleSystem.MinMaxCurve(4f,8f);
        main.startSize=new ParticleSystem.MinMaxCurve(.35f,.7f);main.startColor=new Color(1f,.6f,.15f,.7f);main.maxParticles=96;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=exhaust.emission;emission.rateOverTime=35f;var shape=exhaust.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=12f;shape.radius=.35f;
        flameMaterial=new Material(Shader.Find("Legacy Shaders/Particles/Additive")){mainTexture=particleTexture};exhaust.GetComponent<ParticleSystemRenderer>().sharedMaterial=flameMaterial;
        var dustObject=new GameObject("Polvo_del_Aterrizaje");dustObject.transform.SetParent(transform,false);dustObject.transform.position=landingPoint+Vector3.up*.1f;
        dustObject.transform.rotation=Quaternion.Euler(-90f,0f,0f);dust=dustObject.AddComponent<ParticleSystem>();
        main=dust.main;main.startLifetime=new ParticleSystem.MinMaxCurve(1.2f,2.1f);main.startSpeed=new ParticleSystem.MinMaxCurve(3f,6f);
        main.startSize=new ParticleSystem.MinMaxCurve(.6f,1.8f);main.startColor=new Color(.49f,.43f,.32f,1f);main.maxParticles=160;main.simulationSpace=ParticleSystemSimulationSpace.World;
        emission=dust.emission;emission.rateOverTime=0f;shape=dust.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=78f;shape.radius=2f;
        var color=dust.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(new Color(.49f,.43f,.32f),0f),new GradientColorKey(new Color(.53f,.5f,.44f),1f)},new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(.16f,.15f),new GradientAlphaKey(0f,1f)});color.color=gradient;
        dustMaterial=new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended")){mainTexture=particleTexture};dust.GetComponent<ParticleSystemRenderer>().sharedMaterial=dustMaterial;
        engine=engineObject.AddComponent<AudioSource>();engine.playOnAwake=false;engine.clip=Resources.Load<AudioClip>("AudioClips/rocket_launch");engine.loop=true;
        engine.spatialBlend=1f;engine.minDistance=12f;engine.maxDistance=120f;engine.dopplerLevel=0f;engine.volume=.26f;if(engine.clip!=null)engine.Play();
        warning=gameObject.AddComponent<AudioSource>();warning.playOnAwake=false;warning.spatialBlend=0f;warning.volume=.32f;
        beep=RuntimeAudioFactory.CreateTone("Alerta_energia_critica",.18f,540f,.2f);impact=RuntimeAudioFactory.CreateNoiseBurst("Impacto_aterrizaje",.45f,.32f);nextBeep=Time.unscaledTime+1f;
    }
    public void SetProgress(float progress)
    {
        if(engine!=null)engine.volume=.26f*Mathf.Lerp(1f,.25f,Mathf.InverseLerp(.82f,1f,progress));
        if(dust!=null){var emission=dust.emission;emission.rateOverTime=progress>.78f?Mathf.Lerp(8f,45f,Mathf.InverseLerp(.78f,1f,progress)):0f;}
        if(!landed&&Time.unscaledTime>=nextBeep){nextBeep=Time.unscaledTime+2.1f;warning.PlayOneShot(beep);}
    }
    public void Touchdown()
    {landed=true;if(engine!=null)engine.Stop();if(exhaust!=null)exhaust.Stop();if(dust!=null){var emission=dust.emission;emission.rateOverTime=0f;dust.Emit(60);}if(warning!=null)warning.PlayOneShot(impact,.75f);}
    void OnDestroy(){if(beep!=null)Destroy(beep);if(impact!=null)Destroy(impact);if(flameMaterial!=null)Destroy(flameMaterial);if(dustMaterial!=null)Destroy(dustMaterial);if(particleTexture!=null)Destroy(particleTexture);}
}
