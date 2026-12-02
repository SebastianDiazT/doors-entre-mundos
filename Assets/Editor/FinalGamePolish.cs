#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class FinalGamePolish
{
    static readonly List<float> frameTimes=new List<float>();
    static double benchmarkStart;static int lastFrame=-1,renderCount;static bool benchmarking;
    static FinalGamePolish(){EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=Changed;File.WriteAllText("Temp/FinalGame.loaded.txt","Finalization_v4 "+DateTime.UtcNow.ToString("O"));}
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("FinalGame.Benchmark",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {benchmarking=true;frameTimes.Clear();renderCount=0;lastFrame=-1;benchmarkStart=EditorApplication.timeSinceStartup;Camera.onPreRender+=CountRender;}
        if(state==PlayModeStateChange.EnteredEditMode){benchmarking=false;SessionState.SetBool("FinalGame.Benchmark",false);Camera.onPreRender-=CountRender;}
    }
    static void CountRender(Camera camera)
    {if(benchmarking&&EditorApplication.timeSinceStartup-benchmarkStart>2f&&camera.cameraType==CameraType.Game)renderCount++;}
    static void Poll()
    {
        if(benchmarking&&EditorApplication.isPlaying)
        {
            double elapsed=EditorApplication.timeSinceStartup-benchmarkStart;
            if(elapsed>2f&&Time.frameCount!=lastFrame){lastFrame=Time.frameCount;frameTimes.Add(Time.unscaledDeltaTime*1000f);}
            if(elapsed>8f)
            {
                Camera.onPreRender-=CountRender;benchmarking=false;
                var sorted=frameTimes.OrderBy(t=>t).ToArray();string label=SessionState.GetString("FinalGame.BenchmarkLabel","Baseline");
                string report="EDITOR_GAMEVIEW_MEASUREMENT "+label+"\nSamples: "+sorted.Length+"\nMean frame ms: "+(sorted.Length>0?sorted.Average():0f)+
                    "\nP95 frame ms: "+(sorted.Length>0?sorted[Mathf.Min(sorted.Length-1,(int)(sorted.Length*.95f))]:0f)+
                    "\nGame camera renders per sampled frame: "+(renderCount/(float)Mathf.Max(1,sorted.Length))+"\nMeasurement includes editor overhead. Not a standalone build FPS guarantee.\n";
                Directory.CreateDirectory("Documentation/Finalizacion");File.WriteAllText("Documentation/Finalizacion/Rendimiento_"+label+".txt",report);File.WriteAllText("Temp/FinalGame.result.txt",report);
                if(label=="Despues")FinalGameValidation.CaptureFinalViews();EditorApplication.isPlaying=false;
            }
            return;
        }
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists("Temp/FinalGame.request"))return;
        string action;
        try{action=File.ReadAllText("Temp/FinalGame.request").Trim();File.Delete("Temp/FinalGame.request");}catch(IOException){return;}
        try{if(action=="refresh")AssetDatabase.Refresh();else if(action=="survey")Survey();else if(action=="audititems")AuditItems();else if(action=="build")Build();else if(action=="apply")FinalGameWorldBuilder.Apply();else if(action=="configure")Configure();else if(action=="baseline"||action=="benchmark")
        {EditorSceneManager.SaveOpenScenes();SessionState.SetBool("FinalGame.Benchmark",true);SessionState.SetString("FinalGame.BenchmarkLabel",action=="baseline"?"Antes":"Despues");EditorApplication.isPlaying=true;}}
        catch(Exception ex){File.WriteAllText("Temp/FinalGame.result.txt",ex.ToString());Debug.LogException(ex);}
    }
    static void AuditItems()
    {
        Physics.SyncTransforms();var scene=SceneManager.GetActiveScene();var levels=scene.GetRootGameObjects().Where(g=>g.name.EndsWith("Level")).ToArray();
        var csv=new StringBuilder("Zona;Item;Objeto;X;Y;Z\n");var report=new StringBuilder("PHYSICAL_PICKUP_AUDIT\n");int total=0;
        foreach(var item in Object.FindObjectsByType<CollectibleItem2>().OrderBy(p=>p.itemId).ThenBy(p=>p.name))
        {
            var level=levels.FirstOrDefault(g=>item.transform.IsChildOf(g.transform));if(level==null)continue;
            if(item.itemId=="orbe"&&level.name=="CampLevel"){item.displayName="Orbe de energía";item.description="Una de las seis fuentes de energía necesarias para reactivar la nave.";EditorUtility.SetDirty(item);PrefabUtility.RecordPrefabInstancePropertyModifications(item);}
            Vector3 p=item.GetComponent<Collider>().bounds.center;
            csv.AppendLine(level.name+";"+item.itemId+";"+PathOf(item.transform)+";"+p.x.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+";"+p.y.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+";"+p.z.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
            if(item.itemId=="orbe")continue;
            var support=Physics.RaycastAll(p+Vector3.up*.1f,Vector3.down,3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                .Where(h=>h.collider.GetComponentInParent<CollectibleItem2>()==null&&h.collider.transform.IsChildOf(level.transform)).OrderBy(h=>h.distance).ToArray();
            if(support.Length==0)report.AppendLine("REVIEW_SUPPORT "+PathOf(item.transform)+" center="+p.ToString("R"));
            else report.AppendLine("SUPPORTED "+PathOf(item.transform)+" clearance="+(p.y-support[0].point.y).ToString("F2"));
            total++;
        }
        report.AppendLine("Non-orb pickups checked: "+total);File.WriteAllText("Documentation/Finalizacion/Distribucion_Items.csv",csv.ToString());
        File.WriteAllText("Documentation/Finalizacion/Soporte_Fisico_Items.txt",report.ToString());File.WriteAllText("Temp/FinalGame.result.txt",report.ToString());
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
    static void Build()
    {
        EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();string folder="Builds/Windows_Final_"+DateTime.Now.ToString("yyyyMMdd_HHmmss");Directory.CreateDirectory(folder);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),locationPathName=folder+"/FinalProject_CGVCM.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.CompressWithLz4HC});
        var summary=report.summary;var text=new StringBuilder("WINDOWS_BUILD_"+summary.result+"\nPath: "+summary.outputPath+"\nSize bytes: "+summary.totalSize+"\nDuration: "+summary.totalTime+"\nErrors: "+summary.totalErrors+"\nWarnings: "+summary.totalWarnings+"\n");
        foreach(var step in report.steps)foreach(var message in step.messages)if(message.type==LogType.Error||message.type==LogType.Exception)text.AppendLine(message.content);
        File.WriteAllText("Documentation/Finalizacion/Compilacion_Windows.txt",text.ToString());File.WriteAllText("Temp/FinalGameBuild.result.txt",text.ToString());
    }
    static void Configure()
    {
        EditorSceneManager.SaveOpenScenes();Directory.CreateDirectory("Temp/FinalGameBackups");
        foreach(var path in new[]{"ProjectSettings/QualitySettings.asset","ProjectSettings/EditorBuildSettings.asset","ProjectSettings/GraphicsSettings.asset"})
            File.Copy(path,"Temp/FinalGameBackups/"+System.IO.Path.GetFileName(path)+"."+DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        var quality=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);var levels=quality.FindProperty("m_QualitySettings");
        for(int i=0;i<levels.arraySize;i++)
        {
            var q=levels.GetArrayElementAtIndex(i);var distance=q.FindPropertyRelative("shadowDistance");distance.floatValue=Mathf.Min(distance.floatValue,70f);
            var lights=q.FindPropertyRelative("pixelLightCount");lights.intValue=Mathf.Min(lights.intValue,2);q.FindPropertyRelative("vSyncCount").intValue=0;
        }
        quality.ApplyModifiedProperties();
        var graphics=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);var shaders=graphics.FindProperty("m_AlwaysIncludedShaders");
        foreach(var name in new[]{"CGVCM/RegionalSky","Legacy Shaders/Particles/Additive","Legacy Shaders/Particles/Alpha Blended"})
        {
            Shader shader=Shader.Find(name);if(shader==null)throw new Exception("Shader requerido no importado: "+name);
            bool exists=false;for(int i=0;i<shaders.arraySize;i++)if(shaders.GetArrayElementAtIndex(i).objectReferenceValue==shader)exists=true;
            if(!exists){shaders.InsertArrayElementAtIndex(shaders.arraySize);shaders.GetArrayElementAtIndex(shaders.arraySize-1).objectReferenceValue=shader;}
        }
        graphics.ApplyModifiedProperties();
        EditorBuildSettings.scenes=EditorBuildSettings.scenes.Select(s=>s.path.Contains("/Palmov Island/")?new EditorBuildSettingsScene(s.path,false):s).ToArray();
        var report=new StringBuilder("SCENE_FLOW_AND_RENDERING_CONFIGURED\n");
        string restore=SceneManager.GetActiveScene().path;
        try
        {
            foreach(var path in new[]{"Assets/Scenes/PrincipalMenu.unity","Assets/Scenes/Level_Tutorial.unity","Assets/Scenes/IntroLanding.unity","Assets/Scenes/Level_Main.unity"})
            {
                var scene=EditorSceneManager.OpenScene(path);File.Copy(path,"Temp/FinalGameBackups/"+scene.name+"_before_camera_limits_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity");
                int missing=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                if(missing>0)throw new Exception("Scripts faltantes en "+scene.name+": "+missing);
                var cameras=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)).ToArray();
                if(scene.name=="Level_Main")
                {
                    var environment=Object.FindAnyObjectByType<WorldRegionEnvironment>();environment.regions[0].farClip=100f;environment.regions[0].fogEnd=90f;EditorUtility.SetDirty(environment);
                }
                foreach(var camera in cameras)
                {
                    camera.useOcclusionCulling=true;
                    if(scene.name=="PrincipalMenu")camera.farClipPlane=Mathf.Min(camera.farClipPlane,250f);
                    else if(scene.name=="Level_Tutorial")camera.farClipPlane=Mathf.Min(camera.farClipPlane,180f);
                    SaveCamera(camera);
                }
                report.AppendLine(scene.name+": cameras="+cameras.Length+", missing scripts=0");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
        }
        finally{if(SceneManager.GetActiveScene().path!=restore)EditorSceneManager.OpenScene(restore);}
        AssetDatabase.SaveAssets();report.AppendLine("Shadow distance capped at 70 m; pixel lights capped at 2; 60 fps runtime budget; physics timestep unchanged.");
        report.AppendLine("Main menu -> Level_Tutorial -> IntroLanding -> Level_Main -> PrincipalMenu. Imported sample excluded from build.");
        File.WriteAllText("Documentation/Finalizacion/Flujo_Y_Configuracion.txt",report.ToString());File.WriteAllText("Temp/FinalGame.result.txt",report.ToString());
    }
    static void SaveCamera(Camera camera)
    {EditorUtility.SetDirty(camera);if(PrefabUtility.IsPartOfPrefabInstance(camera))PrefabUtility.RecordPrefabInstancePropertyModifications(camera);}
    static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
    static Bounds BoundsOf(GameObject root)
    {
        var renderers=root.GetComponentsInChildren<Renderer>(true).Where(r=>!(r is ParticleSystemRenderer)&&!(r is LineRenderer)&&!(r is TrailRenderer)).ToArray();
        var bounds=new Bounds(root.transform.position,Vector3.zero);if(renderers.Length>0)bounds=renderers[0].bounds;
        foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);return bounds;
    }
    static void Survey()
    {
        var scene=SceneManager.GetActiveScene();var report=new StringBuilder("FINAL_GAME_SURVEY "+scene.path+"\n");
        foreach(var root in scene.GetRootGameObjects())report.AppendLine("ROOT "+root.name+" pos="+root.transform.position.ToString("R")+" bounds="+BoundsOf(root));
        foreach(var pickup in Object.FindObjectsByType<CollectibleItem2>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            report.AppendLine("ITEM "+pickup.itemId+" "+PathOf(pickup.transform)+" active="+pickup.gameObject.activeInHierarchy+" root="+pickup.transform.position.ToString("R")+" center="+pickup.GetComponent<Collider>().bounds.center.ToString("R"));
        foreach(var camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            report.AppendLine("CAMERA "+PathOf(camera.transform)+" active="+camera.gameObject.activeInHierarchy+" enabled="+camera.enabled+" far="+camera.farClipPlane+" pos="+camera.transform.position.ToString("R")+" rt="+(camera.targetTexture==null?"screen":camera.targetTexture.width+"x"+camera.targetTexture.height));
        foreach(var transform in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>System.Text.RegularExpressions.Regex.IsMatch(t.name,"tent|tienda|table|mesa|bed|cama|spawn|cohete",System.Text.RegularExpressions.RegexOptions.IgnoreCase)))
            report.AppendLine("LANDMARK "+PathOf(transform)+" pos="+transform.position.ToString("R")+" forward="+transform.forward.ToString("R")+" bounds="+BoundsOf(transform.gameObject));
        foreach(var ship in Object.FindObjectsByType<ShipEngine>(FindObjectsSortMode.None))report.AppendLine("SHIP "+PathOf(ship.transform)+" needed="+ship.orbesNecesarios+" bounds="+BoundsOf(ship.gameObject));
        foreach(var portal in Object.FindObjectsByType<PortalTeleport>(FindObjectsSortMode.None))report.AppendLine("PORTAL "+PathOf(portal.transform)+" pos="+portal.transform.position.ToString("R")+" destination="+(portal.puertaDestino==null?"MISSING":portal.puertaDestino.position.ToString("R")));
        var lights=Object.FindObjectsByType<Light>(FindObjectsInactive.Include,FindObjectsSortMode.None);report.AppendLine("LIGHTS total="+lights.Length+" shadow="+lights.Count(l=>l.shadows!=LightShadows.None));
        report.AppendLine("QUALITY "+QualitySettings.names[QualitySettings.GetQualityLevel()]+" shadowDistance="+QualitySettings.shadowDistance+" AA="+QualitySettings.antiAliasing+" pixelLights="+QualitySettings.pixelLightCount);
        foreach(var prefabPath in new[]{"Assets/Prefabs/Inventory/Orbe.prefab","Assets/Prefabs/Inventory/EnergySoda.prefab","Assets/Prefabs/Inventory/PizzaHeal.prefab","Assets/Prefabs/Inventory/CollectibleSmallRock.prefab"})
        {var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);var pickup=prefab.GetComponentInChildren<CollectibleItem2>(true);report.AppendLine("PREFAB "+prefabPath+" item="+pickup.itemId+" bounds="+BoundsOf(prefab)+" collider="+pickup.GetComponent<Collider>().GetType().Name);}
        Directory.CreateDirectory("Documentation/Finalizacion");File.WriteAllText("Documentation/Finalizacion/Diagnostico_Inicial.txt",report.ToString());File.WriteAllText("Temp/FinalGame.result.txt",report.ToString());
    }
}
#endif
