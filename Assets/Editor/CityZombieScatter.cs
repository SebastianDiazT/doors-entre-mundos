#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

/// <summary>Redistributes existing characters; never regenerates the edited buildings or vehicles.</summary>
[InitializeOnLoad]
public static class CityZombieScatter
{
    static CityZombieScatter(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/CityZombieScatter.request"))return;
        File.Delete("Temp/CityZombieScatter.request");
        try{Apply();}catch(Exception ex){File.WriteAllText("Temp/CityZombieScatter.result.txt",ex.ToString());Debug.LogException(ex);}
    }
    [MenuItem("Tools/CGVCM/CityLevel/Dispersar zombis y configurar deambular")]
    static void Apply()
    {
        var scene=SceneManager.GetActiveScene();var city=scene.GetRootGameObjects().First(g=>g.name=="CityLevel");
        EditorSceneManager.SaveScene(scene);Directory.CreateDirectory("Temp/CityHordeBackups");
        File.Copy(scene.path,"Temp/CityHordeBackups/Before_Wandering_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity");
        string report=Disperse(city);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        File.WriteAllText("Temp/CityZombieScatter.result.txt",report);
        File.WriteAllText("Documentation/CityLevel/Dispersion_Inicial.txt",report);Debug.Log(report);
    }
    public static string Disperse(GameObject city)
    {
        var zombies=city.GetComponentsInChildren<CityZombieFlocking>(true);
        if(zombies.Length==0)throw new InvalidOperationException("No hay zombis existentes que dispersar.");
        var parent=city.transform.Find("10_Horda_Zombi");
        var territory=parent.GetComponent<CityZombieTerritory>();
        if(territory==null)territory=Undo.AddComponent<CityZombieTerritory>(parent.gameObject);
        var movement=Object.FindAnyObjectByType<PlayerMovement>();territory.player=movement==null?null:movement.transform;
        var filter=new NavMeshQueryFilter{agentTypeID=zombies[0].agentTypeID,areaMask=NavMesh.AllAreas};
        if(!NavMesh.SamplePosition(city.transform.TransformPoint(new Vector3(24f,.15f,-50f)),out NavMeshHit center,4f,filter))throw new InvalidOperationException("Falta la navegacion de la ciudad.");
        Physics.SyncTransforms();var random=new System.Random(20261129);var candidates=new List<Vector3>();var route=new NavMeshPath();
        for(float x=-100f;x<=100f;x+=8f)for(float z=-100f;z<=100f;z+=8f)
        {
            Vector3 proposed=city.transform.TransformPoint(new Vector3(x+(float)(random.NextDouble()-.5)*3f,.15f,z+(float)(random.NextDouble()-.5)*3f));
            if(!NavMesh.SamplePosition(proposed,out NavMeshHit hit,2.75f,filter)||!territory.Contains(hit.position)||Mathf.Abs(hit.position.y-city.transform.position.y)>.7f)continue;
            if(Physics.CheckCapsule(hit.position+Vector3.up*.43f,hit.position+Vector3.up*1.4f,.39f,1<<3,QueryTriggerInteraction.Ignore))continue;
            if(!NavMesh.CalculatePath(center.position,hit.position,filter,route)||route.status!=NavMeshPathStatus.PathComplete)continue;
            candidates.Add(hit.position);
        }
        if(candidates.Count<zombies.Length)throw new InvalidOperationException("No hay suficientes puntos transitables y conectados: "+candidates.Count);
        var selected=new List<Vector3>();selected.Add(candidates[random.Next(candidates.Count)]);
        while(selected.Count<zombies.Length)
        {
            float best=-1f;Vector3 chosen=Vector3.zero;
            foreach(Vector3 candidate in candidates)
            {
                float nearest=float.PositiveInfinity;
                foreach(Vector3 existing in selected){Vector3 delta=candidate-existing;delta.y=0f;nearest=Mathf.Min(nearest,delta.sqrMagnitude);}
                if(nearest>best){best=nearest;chosen=candidate;}
            }
            if(best<12f*12f)throw new InvalidOperationException("No se puede mantener la dispersion de 12 m; se preservaron las posiciones anteriores.");
            selected.Add(chosen);
        }
        for(int i=0;i<zombies.Length;i++)
        {
            var ai=zombies[i];Undo.RecordObject(ai.transform,"Dispersar zombi");Undo.RecordObject(ai,"Configurar deambular");
            ai.transform.position=selected[i]+Vector3.up*.035f;ai.transform.localRotation=Quaternion.Euler(0f,random.Next(360),0f);
            ai.territory=territory;ai.wanderSpeed=1.05f+(i%6)*.08f;ai.wanderRadius=28f+(i%4)*4f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(ai.transform);PrefabUtility.RecordPrefabInstancePropertyModifications(ai);EditorUtility.SetDirty(ai);
        }
        EditorUtility.SetDirty(territory);
        float minimum=float.PositiveInfinity;
        for(int i=0;i<selected.Count;i++)for(int j=i+1;j<selected.Count;j++)minimum=Mathf.Min(minimum,Vector3.Distance(selected[i],selected[j]));
        return "CITY_ZOMBIES_SCATTERED\nZombis existentes: "+zombies.Length+"\nSeparacion inicial minima: "+minimum.ToString("F2")+
            " m\nPuntos candidatos transitables y conectados: "+candidates.Count+"\nDeambular individual: 1.05 a 1.45 m/s\nRestablecimiento de deambular al salir por portal: configurado\nEdificios, autos y portales conservados.\n";
    }
}
#endif
