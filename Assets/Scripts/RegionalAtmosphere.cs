using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>Scopes fog/sky to each camera, including the destination view of a portal.</summary>
[RequireComponent(typeof(Camera))]
public class RegionalAtmosphere : MonoBehaviour
{
    protected virtual bool IsCinematic => false;
    Camera target;
    Material sky;
    bool applied,oldFog;
    FogMode oldMode;
    Color oldColor;
    float oldStart,oldEnd,oldDensity,originalFar;
    CameraClearFlags originalClear;
    Material oldSky;
    static readonly WorldRegionEnvironment.Region fallback=new WorldRegionEnvironment.Region
    {name="Exterior",horizon=new Color(.43f,.53f,.56f),zenith=new Color(.16f,.32f,.49f)};
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;}
    static void Install(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!=SceneNames.LevelMain)return;
        foreach(var root in scene.GetRootGameObjects())foreach(var camera in root.GetComponentsInChildren<Camera>(true))
            if(camera.GetComponent<RegionalAtmosphere>()==null)camera.gameObject.AddComponent<RegionalAtmosphere>();
    }
    protected virtual void OnEnable()
    {
        target=GetComponent<Camera>();originalFar=target.farClipPlane;originalClear=target.clearFlags;
        RenderPipelineManager.beginCameraRendering+=Begin;RenderPipelineManager.endCameraRendering+=End;
    }
    protected virtual void OnPreCull(){var region=Profile();target.farClipPlane=IsCinematic?480f:region.farClip;Apply();}
    WorldRegionEnvironment.Region Profile()=>WorldRegionEnvironment.Instance!=null?WorldRegionEnvironment.Instance.RegionAt(transform.position)??fallback:fallback;
    protected virtual void OnPreRender()=>Apply();
    protected virtual void OnPostRender()=>Restore();
    void Begin(ScriptableRenderContext context,Camera camera){if(camera==target)Apply();}
    void End(ScriptableRenderContext context,Camera camera){if(camera==target)Restore();}
    void Apply()
    {
        if(applied)return;
        oldFog=RenderSettings.fog;oldMode=RenderSettings.fogMode;oldColor=RenderSettings.fogColor;
        oldStart=RenderSettings.fogStartDistance;oldEnd=RenderSettings.fogEndDistance;oldDensity=RenderSettings.fogDensity;oldSky=RenderSettings.skybox;applied=true;
        var region=Profile();float daylight=DayNightCycle.Instance==null?1f:(DayNightCycle.Instance.horaActual>=6f&&DayNightCycle.Instance.horaActual<=18f?1f:.12f);
        Color horizon=region.interior?region.horizon:Color.Lerp(new Color(.035f,.055f,.08f),region.horizon,daylight);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=horizon;
        RenderSettings.fogStartDistance=IsCinematic?85f:region.fogStart;RenderSettings.fogEndDistance=IsCinematic?360f:region.fogEnd;
        if(sky==null)
        {
            Shader shader=WorldRegionEnvironment.Instance!=null?WorldRegionEnvironment.Instance.skyShader:null;
            if(shader==null)shader=Shader.Find("CGVCM/RegionalSky");
            if(shader!=null)sky=new Material(shader){name="Cielo_regional_"+name};
        }
        if(sky!=null)
        {
            sky.SetColor("_Horizon",horizon);sky.SetColor("_Zenith",region.interior?region.zenith:Color.Lerp(new Color(.006f,.014f,.035f),region.zenith,daylight));
            sky.SetFloat("_Daylight",daylight);RenderSettings.skybox=sky;target.clearFlags=CameraClearFlags.Skybox;
        }
        else{target.clearFlags=CameraClearFlags.SolidColor;target.backgroundColor=horizon;}
    }
    void Restore()
    {
        if(!applied)return;
        RenderSettings.fog=oldFog;RenderSettings.fogMode=oldMode;RenderSettings.fogColor=oldColor;
        RenderSettings.fogStartDistance=oldStart;RenderSettings.fogEndDistance=oldEnd;RenderSettings.fogDensity=oldDensity;RenderSettings.skybox=oldSky;applied=false;
    }
    protected virtual void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering-=Begin;RenderPipelineManager.endCameraRendering-=End;Restore();
        if(target!=null){target.farClipPlane=originalFar;target.clearFlags=originalClear;}
        if(sky!=null)Destroy(sky);sky=null;
    }
}
