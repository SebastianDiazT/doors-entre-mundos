#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class CityChaseRevision
{
    static CityChaseRevision(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/CityChaseRevision.request"))return;
        string action=File.ReadAllText("Temp/CityChaseRevision.request").Trim();File.Delete("Temp/CityChaseRevision.request");
        try{if(action=="survey")Survey();else if(action=="apply")Apply();}
        catch(Exception ex){File.WriteAllText("Temp/CityChaseRevision.result.txt",ex.ToString());Debug.LogException(ex);}
    }
    [MenuItem("Tools/CGVCM/CityLevel/Actualizar huida visible del orbe")]
    static void Apply()
    {
        var scene=SceneManager.GetActiveScene();var city=scene.GetRootGameObjects().First(g=>g.name=="CityLevel");
        EditorSceneManager.SaveScene(scene);Directory.CreateDirectory("Temp/CityHordeBackups");
        File.Copy(scene.path,"Temp/CityHordeBackups/Before_VisibleChase_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".unity");
        var transforms=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t,t=>t.localPosition.ToString("R")+t.localRotation.ToString("R")+t.localScale.ToString("R"));
        var portals=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PortalTeleport>(true)).ToDictionary(p=>p,p=>EditorJsonUtility.ToJson(p));
        var orb=city.GetComponentInChildren<CityOrbChallenge>();orb.escapeSpeed=14f;orb.finalEscapeSpeed=9f;orb.hoverHeight=1.25f;orb.environmentLayer=1<<3;orb.navigationAgentType=0;
        orb.pickup.description="Su brillo es más tenue. Aún conserva energía suficiente para la nave.";
        Physics.SyncTransforms();var report=new StringBuilder("VISIBLE_CITY_CHASE_CONFIGURED\n");
        var starts=new[]{orb.pickup.GetComponent<Collider>().bounds.center}.Concat(orb.corners.Select(t=>t.position)).ToArray();
        int verified=0;
        for(int i=0;i<starts.Length;i++)for(int j=0;j<orb.corners.Length;j++)
        {
            if(Vector3.Distance(starts[i],orb.corners[j].position)<.1f)continue;
            if(!CityOrbRoutePlanner.TryBuild(starts[i],orb.corners[j].position,orb.territory,0,orb.hoverHeight,orb.environmentLayer,out Vector3[] route))
                throw new InvalidOperationException("Ruta visible bloqueada: origen "+i+" hacia "+orb.corners[j].name);
            report.AppendLine("Ruta "+i+" -> "+orb.corners[j].name+": "+route.Length+" puntos, sin atravesar obstaculos");verified++;
        }
        int kept=transforms.Count(p=>p.Key!=null&&p.Value==p.Key.localPosition.ToString("R")+p.Key.localRotation.ToString("R")+p.Key.localScale.ToString("R"));
        int wired=portals.Count(p=>p.Key!=null&&p.Value==EditorJsonUtility.ToJson(p.Key));
        if(kept!=transforms.Count||wired!=portals.Count)throw new InvalidOperationException("Cambio inesperado en posiciones o portales.");
        PrefabUtility.RecordPrefabInstancePropertyModifications(orb.pickup);EditorUtility.SetDirty(orb);EditorUtility.SetDirty(orb.pickup);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        report.AppendLine("Rutas verificadas: "+verified+"; transforms conservados: "+kept+"; portales: "+wired);
        report.AppendLine("Sin contador, distancia ni avisos de destino. Una observacion del personaje, estela y rastro progresivo.");
        File.WriteAllText("Temp/CityChaseRevision.result.txt",report.ToString());File.WriteAllText("Documentation/CityLevel/Huida_Visible_Configuracion.txt",report.ToString());
    }
    static void Survey()
    {
        var city=SceneManager.GetActiveScene().GetRootGameObjects().First(g=>g.name=="CityLevel");
        var orb=city.GetComponentInChildren<CityOrbChallenge>();var pickup=orb.pickup.GetComponent<Collider>();Physics.SyncTransforms();
        var sb=new StringBuilder();var filter=new NavMeshQueryFilter{agentTypeID=0,areaMask=NavMesh.AllAreas};
        NavMesh.SamplePosition(pickup.bounds.center-Vector3.up*1.25f,out NavMeshHit from,3f,filter);
        foreach(var corner in orb.corners)
        {
            NavMesh.SamplePosition(corner.position-Vector3.up*1.25f,out NavMeshHit to,3f,filter);var path=new NavMeshPath();
            bool ok=NavMesh.CalculatePath(from.position,to.position,filter,path);
            sb.AppendLine(corner.name+" path="+ok+" "+path.status+" corners="+path.corners.Length);
        }
        foreach(Vector3 gate in new[]{new Vector3(0f,0f,24f),new Vector3(24f,0f,0f),new Vector3(0f,0f,-24f),new Vector3(-24f,0f,0f)})
        {
            Vector3 end=city.transform.TransformPoint(gate)+Vector3.up*pickup.bounds.center.y;
            Vector3 d=end-pickup.bounds.center;
            bool blocked=Physics.SphereCast(pickup.bounds.center,.22f,d.normalized,out RaycastHit hit,d.magnitude,1<<3,QueryTriggerInteraction.Ignore);
            sb.AppendLine("Gate "+gate+" blocked="+blocked+" hit="+(blocked?hit.collider.name:"none"));
        }
        var preview=EditorSceneManager.NewPreviewScene();
        try
        {
            var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/CityLevel/Horde/CityZombie.prefab"),preview);
            go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            foreach(Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer=30;
                if(t.name.ToLower().Contains("head")||t.name.ToLower().Contains("neck")||t.parent==go.transform)
                    sb.AppendLine("Bone "+t.name+" local="+t.localPosition+" rotation="+t.localEulerAngles+" forward="+t.forward);
            }
            var model=go.GetComponentInChildren<Animator>().gameObject;
            var camera=new GameObject("SurveyCamera").AddComponent<Camera>();SceneManager.MoveGameObjectToScene(camera.gameObject,preview);
            camera.scene=preview;camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.18f,.2f,.22f);camera.fieldOfView=38f;
            var light=new GameObject("SurveyLight").AddComponent<Light>();SceneManager.MoveGameObjectToScene(light.gameObject,preview);light.type=LightType.Directional;light.intensity=1.5f;light.cullingMask=1<<30;light.transform.rotation=Quaternion.Euler(40f,-30f,0f);
            foreach(string clipName in new[]{"Idle","WalkFastFWD"})
            {
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Prefabs/CityLevel/Horde/"+clipName+".anim");clip.SampleAnimation(model,.5f);
                sb.AppendLine("Sample "+clipName+" model rotation="+model.transform.localEulerAngles);
                foreach(float side in new[]{1f,-1f})
                {
                    camera.transform.position=new Vector3(0f,1.05f,side*3.8f);camera.transform.LookAt(new Vector3(0f,1f,0f));
                    Capture(camera,"Temp/Zombie_"+clipName+(side>0f?"_PositiveZ.png":"_NegativeZ.png"));
                }
            }
        }
        finally{EditorSceneManager.ClosePreviewScene(preview);}
        File.WriteAllText("Temp/CityChaseRevision.result.txt",sb.ToString());
    }
    static void Capture(Camera camera,string path)
    {
        var rt=new RenderTexture(700,700,24);camera.targetTexture=rt;camera.Render();var previous=RenderTexture.active;RenderTexture.active=rt;
        var texture=new Texture2D(700,700,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,700,700),0,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());
        camera.targetTexture=null;RenderTexture.active=previous;Object.DestroyImmediate(texture);rt.Release();Object.DestroyImmediate(rt);
    }
}
#endif
