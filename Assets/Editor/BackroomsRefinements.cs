#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static partial class BackroomsRefinements
{
    const string Folder="Assets/Generated/Backrooms/Refinements";
    static BackroomsRefinements(){EditorApplication.update+=Poll;File.WriteAllText("Temp/BackroomsRefinements.loaded.txt",DateTime.UtcNow.ToString("O"));}
    static void Poll()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists("Temp/BackroomsRefinements.request"))return;
        string action;try{action=File.ReadAllText("Temp/BackroomsRefinements.request").Trim();File.Delete("Temp/BackroomsRefinements.request");}catch(IOException){return;}
        try{if(action=="survey")Survey();else if(action=="apply")Apply();else if(action=="duration")SetBiteDuration();}
        catch(Exception ex){File.WriteAllText("Temp/BackroomsRefinements.result.txt",ex.ToString());Debug.LogException(ex);}
    }
    static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
    static Transform PortalRoot(PortalTeleport portal)
    {
        if(portal.puertaOrigen!=null)return portal.puertaOrigen;
        for(var t=portal.transform;t!=null;t=t.parent)if(t.name=="Portal13E"||t.name=="Portal13S")return t;
        return portal.transform.parent;
    }
    static PortalTeleport[] Relevant(BackroomsLevel level)=>Object.FindObjectsByType<PortalTeleport>(FindObjectsInactive.Include).Where(p=>PathOf(p.transform).Contains("Portal13E/")||PathOf(p.transform).Contains("Portal13S/")||p.transform.IsChildOf(level.transform)||p.puertaDestino!=null&&p.puertaDestino.IsChildOf(level.transform)).ToArray();
    static void Mark(Object obj){EditorUtility.SetDirty(obj);if(PrefabUtility.IsPartOfPrefabInstance(obj))PrefabUtility.RecordPrefabInstancePropertyModifications(obj);}
    static void Survey()
    {
        var level=Object.FindAnyObjectByType<BackroomsLevel>();var s=new StringBuilder("BACKROOMS_REFINEMENTS_SURVEY\n");s.AppendLine("LEVEL "+level.transform.position);
        foreach(var p in Relevant(level))
        {
            var root=PortalRoot(p);s.AppendLine("PORTAL "+PathOf(root)+" pos="+root.position+" forward="+root.forward+" destination="+(p.puertaDestino==null?"MISSING":PathOf(p.puertaDestino)));
            foreach(var c in root.GetComponentsInChildren<Camera>(true)){var v=c.GetComponent<PortalPerspective>();s.AppendLine(" CAMERA "+c.name+" RT="+(c.targetTexture!=null?AssetDatabase.GetAssetPath(c.targetTexture):"null")+" from="+(v?.portalEntrada==null?"null":PathOf(v.portalEntrada))+" to="+(v?.portalSalida==null?"null":PathOf(v.portalSalida)));}
            s.AppendLine(" PARTICLES "+root.GetComponentsInChildren<ParticleSystem>(true).Length);
        }
        var brain=level.GetComponentInChildren<BackroomsMonsterAI>(true);s.AppendLine("MONSTER visualScale="+brain.visual.transform.localScale+" orbit="+brain.orbitMinimum+".."+brain.orbitMaximum);
        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/AudioClips/monster_kill_player.mp3");clip.LoadAudioData();
        var data=new float[clip.samples*clip.channels];float best=0f;int bestSample=0;
        if(clip.GetData(data,0))for(int i=0;i<data.Length;i+=Mathf.Max(1,clip.frequency*clip.channels/20))
        {float energy=0f;int end=Mathf.Min(data.Length,i+clip.frequency*clip.channels/20);for(int j=i;j<end;j++)energy+=data[j]*data[j];if(energy>best){best=energy;bestSample=i;}}
        s.AppendLine("KILL_AUDIO_PEAK_SECONDS "+bestSample/(float)(clip.frequency*clip.channels));
        foreach(var path in new[]{"Assets/Imports/Free Wood Door Pack/Audio/Door_Open.wav","Assets/Resources/AudioClips/locked_door.mp3"}){var a=AssetDatabase.LoadAssetAtPath<AudioClip>(path);s.AppendLine("DOOR_AUDIO "+path+" "+a.length);}
        File.WriteAllText("Temp/BackroomsRefinements.result.txt",s.ToString());
    }
    static partial void Apply();
    static void SetBiteDuration()
    {
        EditorSceneManager.SaveOpenScenes();
        var bite=Object.FindAnyObjectByType<BackroomsJumpscare>();if(bite==null)throw new Exception("No se encontro la mordida del monstruo.");
        bite.duration=2f;Mark(bite);AssetDatabase.SaveAssets();EditorSceneManager.SaveOpenScenes();
        File.WriteAllText("Temp/BackroomsRefinements.result.txt","BITE_DURATION_SAVED: 2 seconds. Framing, approach and camera shake preserved.");
    }
}
#endif
