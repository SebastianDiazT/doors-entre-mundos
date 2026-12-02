#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CityOrbSetup
{
    const string Request="Temp/CityOrb.request",Result="Temp/CityOrb.result.txt";
    static CityOrbSetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Request))return;
        string action=File.ReadAllText(Request).Trim();File.Delete(Request);
        try
        {
            if(action=="build")Build();
            else if(action=="save")
            {AssetDatabase.SaveAssets();EditorSceneManager.SaveOpenScenes();File.WriteAllText(Result,"ALL_ASSETS_AND_SCENES_SAVED\nPlaying: "+EditorApplication.isPlaying+"\nDirty: "+SceneManager.GetActiveScene().isDirty);}
        }
        catch(Exception ex){File.WriteAllText(Result,ex.ToString());Debug.LogException(ex);}
    }
    [MenuItem("Tools/CGVCM/CityLevel/Añadir orbe de cinco capturas")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Salir de Play antes de configurar.");
        var scene=SceneManager.GetActiveScene();var city=scene.GetRootGameObjects().First(g=>g.name=="CityLevel");
        if(city.GetComponentInChildren<CityOrbChallenge>(true)!=null)throw new InvalidOperationException("El orbe ya esta configurado; se conservo sin duplicarlo.");
        EditorSceneManager.SaveScene(scene);Directory.CreateDirectory("Temp/CityHordeBackups");
        File.Copy(scene.path,"Temp/CityHordeBackups/Before_CityOrb_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".unity");
        var before=Snapshot(scene);
        var portals=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PortalTeleport>(true)).ToDictionary(p=>p,p=>EditorJsonUtility.ToJson(p));
        var territory=city.GetComponentInChildren<CityZombieTerritory>();
        var group=new GameObject("11_Orbe_de_Energia");group.transform.SetParent(city.transform,false);Undo.RegisterCreatedObjectUndo(group,"Añadir orbe de ciudad");
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Inventory/Orbe.prefab");
        if(prefab==null)throw new FileNotFoundException("No se encontro el prefab compartido del orbe.");
        var orb=(GameObject)PrefabUtility.InstantiatePrefab(prefab,group.transform);orb.name="Orbe_Energia_Ciudad";
        orb.transform.localPosition=Vector3.zero;orb.transform.localRotation=Quaternion.identity;
        var pickup=orb.GetComponentInChildren<CollectibleItem2>();
        if(pickup==null||pickup.itemId!="orbe")throw new InvalidOperationException("El prefab debe usar el mismo itemId orbe del inventario.");
        pickup.bobHeight=0f;pickup.spinSpeed=0f;pickup.displayName="Orbe de energía";
        pickup.description="Su brillo es más tenue. Aún conserva energía suficiente para la nave.";
        var settings=new SerializedObject(pickup);settings.FindProperty("pickupRoot").objectReferenceValue=orb;
        settings.ApplyModifiedPropertiesWithoutUndo();pickup.GetComponent<Collider>().isTrigger=true;
        Physics.SyncTransforms();Vector3 center=Ground(city.transform,0f,0f)+Vector3.up*1.25f;
        orb.transform.position+=center-pickup.GetComponent<Collider>().bounds.center;
        var challenge=orb.AddComponent<CityOrbChallenge>();challenge.orbRoot=orb.transform;challenge.pickup=pickup;challenge.territory=territory;challenge.requiredCaptures=5;challenge.captureDistance=2f;
        challenge.corners=new Transform[4];
        Vector2[] coordinates={new Vector2(-76f,76f),new Vector2(76f,76f),new Vector2(76f,-76f),new Vector2(-76f,-76f)};
        string[] names={"Esquina_noroeste","Esquina_noreste","Esquina_sureste","Esquina_suroeste"};
        var filter=new NavMeshQueryFilter{agentTypeID=city.GetComponentInChildren<CityZombieFlocking>().agentTypeID,areaMask=NavMesh.AllAreas};
        NavMesh.SamplePosition(city.transform.TransformPoint(new Vector3(24f,.2f,-50f)),out NavMeshHit start,3f,filter);
        var report=new StringBuilder("CITY_ORB_CONFIGURED\n");report.AppendLine("Centro: "+center.ToString("F2"));
        for(int i=0;i<4;i++)
        {
            Vector3 ground=Ground(city.transform,coordinates[i].x,coordinates[i].y);
            if(!NavMesh.SamplePosition(ground+Vector3.up*.1f,out NavMeshHit corner,2f,filter))throw new InvalidOperationException("Esquina fuera de calles transitables: "+names[i]);
            var path=new NavMeshPath();if(!NavMesh.CalculatePath(start.position,corner.position,filter,path)||path.status!=NavMeshPathStatus.PathComplete)throw new InvalidOperationException("Esquina sin conexion con las calles: "+names[i]);
            if(Physics.CheckCapsule(corner.position+Vector3.up*.45f,corner.position+Vector3.up*1.4f,.4f,1<<3,QueryTriggerInteraction.Ignore))throw new InvalidOperationException("Esquina obstruida: "+names[i]);
            var point=new GameObject(names[i]);point.transform.SetParent(group.transform,false);point.transform.position=corner.position+Vector3.up*1.25f;
            challenge.corners[i]=point.transform;report.AppendLine(names[i]+": "+point.transform.position.ToString("F2")+" | ruta completa");
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(orb.transform);PrefabUtility.RecordPrefabInstancePropertyModifications(pickup);
        PrefabUtility.RecordPrefabInstancePropertyModifications(pickup.GetComponent<Collider>());PrefabUtility.RecordPrefabInstancePropertyModifications(orb);
        Physics.SyncTransforms();var after=Snapshot(scene);int kept=before.Count(p=>after.TryGetValue(p.Key,out string value)&&value==p.Value);
        int keptPortals=portals.Count(p=>p.Key!=null&&EditorJsonUtility.ToJson(p.Key)==p.Value);
        if(kept!=before.Count||keptPortals!=portals.Count)throw new InvalidOperationException("Se detecto un cambio inesperado en objetos existentes.");
        EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);Selection.activeGameObject=orb;
        report.AppendLine("Quinta llegada: recogida. Cuatro huidas visibles con estela por calles; sin contador ni avisos de destino.");
        report.AppendLine("Transforms anteriores conservados: "+kept+"/"+before.Count+"; portales: "+keptPortals+"/"+portals.Count);
        report.AppendLine("Sin cinemáticas, cambios de cámara, pausas ni bloqueo del jugador.");
        File.WriteAllText(Result,report.ToString());File.WriteAllText("Documentation/CityLevel/Orbe_Configuracion.txt",report.ToString());
    }
    static Vector3 Ground(Transform city,float x,float z)
    {
        Vector3 position=city.TransformPoint(new Vector3(x,0f,z));
        var hits=Physics.RaycastAll(position+Vector3.up*5f,Vector3.down,8f,1<<3,QueryTriggerInteraction.Ignore)
            .Where(h=>Mathf.Abs(h.point.y-city.position.y)<.7f).OrderByDescending(h=>h.point.y).ToArray();
        if(hits.Length==0)throw new InvalidOperationException("No hay suelo para el orbe en "+position);return hits[0].point;
    }
    static Dictionary<string,string> Snapshot(Scene scene)
    {
        return scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(
            t=>GlobalObjectId.GetGlobalObjectIdSlow(t).ToString(),t=>t.localPosition.ToString("R")+t.localRotation.ToString("R")+t.localScale.ToString("R")+t.gameObject.activeSelf);
    }
}
#endif
