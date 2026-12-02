#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static partial class BackroomsMonsterSetup
{
    const string Import="Assets/Imports/MonsterMutant 7/";
    const string Output="Assets/Generated/Backrooms/Monster";
    static BackroomsMonsterSetup(){EditorApplication.update+=Poll;File.WriteAllText("Temp/BackroomsMonster.loaded.txt",DateTime.UtcNow.ToString("O"));}
    static void Poll()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists("Temp/BackroomsMonster.request"))return;
        string action;try{action=File.ReadAllText("Temp/BackroomsMonster.request").Trim();File.Delete("Temp/BackroomsMonster.request");}catch(IOException){return;}
        try{if(action=="survey")Survey();else if(action=="build")Build();else if(action=="navigation")DiagnoseNavigation();else if(action=="rebake")RebakeNavigation();}
        catch(Exception ex){File.WriteAllText("Temp/BackroomsMonster.result.txt",ex.ToString());Debug.LogException(ex);}
    }
    static void Survey()
    {
        var s=new StringBuilder("MONSTER_ASSET_SURVEY\n");
        var obj=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Import+"Prefab/Base mesh MonsterMutant7 skin1.prefab"));obj.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        foreach(var r in obj.GetComponentsInChildren<SkinnedMeshRenderer>())s.AppendLine("MESH "+r.name+" bounds="+r.bounds+" material="+string.Join(",",r.sharedMaterials.Select(m=>m.name+":"+m.shader.name)));
        foreach(var t in obj.GetComponentsInChildren<Transform>())if(t.name.ToLower().Contains("head")||t.name.ToLower().Contains("jaw"))s.AppendLine("BONE "+t.name+" "+t.position.ToString("F3"));
        foreach(var animator in obj.GetComponentsInChildren<Animator>())s.AppendLine("ANIMATOR "+animator.name+" scale="+animator.transform.lossyScale+" avatar="+(animator.avatar!=null?animator.avatar.name:"null"));
        Object.DestroyImmediate(obj);
        foreach(var name in new[]{"idle1","walk1","walk2","run1","run2","attack1","attack3","attack5","rage"})
        {
            var path=Import+"Animations/MutantMonster2@"+name+".fbx";
            foreach(var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")))s.AppendLine("CLIP "+clip.name+" duration="+clip.length+" events="+AnimationUtility.GetAnimationEvents(clip).Length+" loop="+clip.isLooping);
        }
        foreach(var path in AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Resources/AudioClips"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileName(p).StartsWith("monster_")||Path.GetFileName(p).StartsWith("horror_")))
        {var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);s.AppendLine("AUDIO "+clip.name+" duration="+clip.length+" channels="+clip.channels+" rate="+clip.frequency);}
        var player=Object.FindAnyObjectByType<PlayerInventory2>();if(player!=null){var camera=player.GetComponentInChildren<Camera>();s.AppendLine("CAMERA "+camera.transform.position+" local="+camera.transform.localPosition+" parent="+camera.transform.parent.name);}
        for(int i=0;i<NavMesh.GetSettingsCount();i++){var setting=NavMesh.GetSettingsByIndex(i);s.AppendLine("NAV "+setting.agentTypeID+" "+NavMesh.GetSettingsNameFromID(setting.agentTypeID)+" radius="+setting.agentRadius+" height="+setting.agentHeight);}
        File.WriteAllText("Temp/BackroomsMonster.result.txt",s.ToString());
    }
}
#endif
