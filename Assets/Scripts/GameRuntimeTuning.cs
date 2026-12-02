using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Rendering budget only. Physics, simulation clocks and enemy rules keep their original rates.</summary>
public static class GameRuntimeTuning
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        QualitySettings.shadowDistance=Mathf.Min(QualitySettings.shadowDistance,70f);QualitySettings.pixelLightCount=Mathf.Min(QualitySettings.pixelLightCount,2);
        SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;
    }
    static void Loaded(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!=SceneNames.PrincipalMenu&&scene.name!="Level_Tutorial")return;
        float limit=scene.name==SceneNames.PrincipalMenu?250f:180f;
        foreach(var root in scene.GetRootGameObjects())foreach(var camera in root.GetComponentsInChildren<Camera>(true))
        {
            camera.farClipPlane=Mathf.Min(camera.farClipPlane,limit);
            if(camera.targetTexture!=null&&camera.GetComponent<PortalPerspective>()==null&&camera.GetComponent<AuxiliaryViewBudget>()==null)camera.gameObject.AddComponent<AuxiliaryViewBudget>();
        }
    }
}
