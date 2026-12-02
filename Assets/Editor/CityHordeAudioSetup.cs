#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

/// <summary>Updates existing alarms and voices while preserving the player's edited portal connections.</summary>
[InitializeOnLoad]
public static class CityHordeAudioSetup
{
    static CityHordeAudioSetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists("Temp/CityHordeAudio.request"))return;
        File.Delete("Temp/CityHordeAudio.request");
        try{Apply();}catch(Exception ex){File.WriteAllText("Temp/CityHordeAudio.result.txt",ex.ToString());Debug.LogException(ex);}
    }
    [MenuItem("Tools/CGVCM/CityLevel/Actualizar alarmas y voces de zombis")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Salir de Play antes de guardar ajustes.");
        var scene=SceneManager.GetActiveScene();var city=scene.GetRootGameObjects().First(g=>g.name=="CityLevel");
        EditorSceneManager.SaveScene(scene);Directory.CreateDirectory("Temp/CityHordeBackups");
        File.Copy(scene.path,"Temp/CityHordeBackups/Before_Voices_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".unity");
        var positions=Snapshot(scene);
        var portals=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PortalTeleport>(true)).ToDictionary(p=>p,p=>EditorJsonUtility.ToJson(p));
        string prefabPath="Assets/Prefabs/CityLevel/Horde/CityZombie.prefab";var contents=PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var voice=contents.GetComponent<CityZombieAudio>();if(voice==null)voice=contents.AddComponent<CityZombieAudio>();
            AssignClips(voice);PrefabUtility.SaveAsPrefabAsset(contents,prefabPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(contents);}
        var zombies=city.GetComponentsInChildren<CityZombieFlocking>(true);
        foreach(var zombie in zombies)
        {
            var voice=zombie.GetComponent<CityZombieAudio>();if(voice==null)voice=Undo.AddComponent<CityZombieAudio>(zombie.gameObject);
            Undo.RecordObject(voice,"Asignar voces de zombi");AssignClips(voice);EditorUtility.SetDirty(voice);
            if(PrefabUtility.IsPartOfPrefabInstance(voice))PrefabUtility.RecordPrefabInstancePropertyModifications(voice);
        }
        var cars=city.GetComponentsInChildren<CityCarAlarm>(true);
        foreach(var car in cars){Undo.RecordObject(car,"Alarma por contacto cercano");car.alarmDuration=3f;car.activationDistance=.15f;EditorUtility.SetDirty(car);if(PrefabUtility.IsPartOfPrefabInstance(car))PrefabUtility.RecordPrefabInstancePropertyModifications(car);}
        foreach(var challenge in city.GetComponentsInChildren<CityOrbChallenge>(true))
        {
            var serialized=new SerializedObject(challenge.pickup);serialized.FindProperty("requirePressE").boolValue=true;
            serialized.ApplyModifiedProperties();
        }
        AssetDatabase.SaveAssets();
        var after=Snapshot(scene);int kept=positions.Count(p=>after.TryGetValue(p.Key,out string value)&&value==p.Value);
        int keptPortals=portals.Count(p=>p.Key!=null&&EditorJsonUtility.ToJson(p.Key)==p.Value);
        if(kept!=positions.Count||keptPortals!=portals.Count)throw new InvalidOperationException("Cambio inesperado en posiciones o conexiones; revisar antes de guardar.");
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var report=new StringBuilder("CITY_HORDE_AUDIO_CONFIGURED\n");
        report.AppendLine("Alarmas de 3 segundos: "+cars.Length);report.AppendLine("Activacion: separacion maxima de 0.15 m entre la capsula del jugador y la carroceria");report.AppendLine("Zombis con cuatro clips: "+zombies.Length);
        report.AppendLine("Rugidos y respiracion durante persecucion: volumen 0.45, alcance 32 m, hasta cuatro voces simultaneas");
        report.AppendLine("Orbe: primeras cuatro aproximaciones inician la huida; recogida final con E");
        report.AppendLine("Transforms conservados: "+kept+"/"+positions.Count);report.AppendLine("Portales y conexiones conservados: "+keptPortals+"/"+portals.Count);
        foreach(var clip in new[]{zombies[0].GetComponent<CityZombieAudio>().growl,zombies[0].GetComponent<CityZombieAudio>().breathing,zombies[0].GetComponent<CityZombieAudio>().alertScream,zombies[0].GetComponent<CityZombieAudio>().bite})
            report.AppendLine(clip.name+": "+clip.length.ToString("F2")+" s");
        File.WriteAllText("Temp/CityHordeAudio.result.txt",report.ToString());File.WriteAllText("Documentation/CityLevel/Audios_y_Prioridad.txt",report.ToString());Debug.Log(report);
    }
    static Dictionary<string,string> Snapshot(Scene scene)
    {
        return scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(
            t=>GlobalObjectId.GetGlobalObjectIdSlow(t).ToString(),t=>t.localPosition.ToString("R")+t.localRotation.ToString("R")+t.localScale.ToString("R")+t.gameObject.activeSelf);
    }
    static void AssignClips(CityZombieAudio voice)
    {
        voice.pursuitVolume=.45f;
        voice.growl=Clip("zombie-growl");voice.breathing=Clip("zombie_breathing");voice.alertScream=Clip("zombie_alerta");voice.bite=Clip("zombie_bite");
    }
    static AudioClip Clip(string name)
    {
        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/AudioClips/"+name+".mp3");
        if(clip==null||clip.length<=0f)throw new FileNotFoundException("Audio de zombi no valido: "+name);return clip;
    }
}
#endif
