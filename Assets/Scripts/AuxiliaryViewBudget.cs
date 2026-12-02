using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Refresh a reflection texture only when its surface can be seen by the screen camera.</summary>
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Camera))]
public sealed class AuxiliaryViewBudget : MonoBehaviour
{
    readonly List<Renderer> surfaces=new List<Renderer>();
    readonly List<RawImage> overlays=new List<RawImage>();
    readonly Plane[] planes=new Plane[6];
    Camera source,viewer;
    bool originalEnabled;
    float nextRender,nextViewer;
    void Awake()
    {
        source=GetComponent<Camera>();originalEnabled=source.enabled;
        if(source.targetTexture==null){enabled=false;return;}
        foreach(var renderer in Object.FindObjectsByType<Renderer>())foreach(var material in renderer.sharedMaterials)
            if(material!=null&&material.HasProperty("_MainTex")&&material.GetTexture("_MainTex")==source.targetTexture){surfaces.Add(renderer);break;}
        foreach(var image in Object.FindObjectsByType<RawImage>(FindObjectsInactive.Include))if(image.texture==source.targetTexture)overlays.Add(image);
        // An unrecognized render target retains its original behavior.
        if(surfaces.Count==0&&overlays.Count==0){enabled=false;return;}
        source.enabled=false;
    }
    void LateUpdate()
    {
        source.enabled=false;if(Time.unscaledTime<nextRender)return;
        if((viewer==null||!viewer.enabled)&&Time.unscaledTime>=nextViewer)
        {nextViewer=Time.unscaledTime+.5f;viewer=Camera.main;}
        if(viewer==null||viewer==source||!viewer.enabled)return;
        foreach(var image in overlays)if(image!=null&&image.isActiveAndEnabled&&!image.canvasRenderer.cull){nextRender=Time.unscaledTime+1f/30f;source.Render();return;}
        GeometryUtility.CalculateFrustumPlanes(viewer,planes);
        foreach(var surface in surfaces)
        {
            if(surface==null||!surface.enabled||!surface.gameObject.activeInHierarchy||surface.bounds.SqrDistance(viewer.transform.position)>3600f||!GeometryUtility.TestPlanesAABB(planes,surface.bounds))continue;
            nextRender=Time.unscaledTime+1f/30f;source.Render();return;
        }
        nextRender=Time.unscaledTime+.12f;
    }
    void OnDisable(){if(source!=null)source.enabled=originalEnabled;}
}
