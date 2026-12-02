#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static partial class BackroomsLevelBuilder
{
    const string Source="Assets/Imports/Asset/BackroomsLikeAsset/";
    const string Output="Assets/Generated/Backrooms";
    const string ReportDir="Documentation/Backrooms";
    static BackroomsLevelBuilder()
    {
        EditorApplication.update+=Poll;
        File.WriteAllText("Temp/Backrooms.loaded.txt","Backrooms_v1 "+DateTime.UtcNow.ToString("O"));
    }
    static void Poll()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists("Temp/Backrooms.request"))return;
        string action;
        try{action=File.ReadAllText("Temp/Backrooms.request").Trim();File.Delete("Temp/Backrooms.request");}catch(IOException){return;}
        try
        {
            if(action=="survey")Survey();
            else if(action=="build")BuildLevel();
            else if(action=="polish")Polish();
        }
        catch(Exception ex){File.WriteAllText("Temp/Backrooms.result.txt",ex.ToString());Debug.LogException(ex);}
    }
    static Bounds BoundsOf(GameObject obj)
    {
        var renderers=obj.GetComponentsInChildren<Renderer>(true).Where(r=>!(r is ParticleSystemRenderer)&&!(r is TrailRenderer)).ToArray();
        if(renderers.Length==0)return new Bounds(obj.transform.position,Vector3.zero);
        var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);return bounds;
    }
    static void Survey()
    {
        var s=new StringBuilder("BACKROOMS_ASSET_SURVEY\n");
        foreach(var name in new[]{"Walls/Wall","Walls/Wall_2m","Walls/WallDoor_A","Walls/Wall_DoorSnapper","Tiles/Tiles_01_Fill","Tiles/Tiles_BasicSide_01_A","Tiles/Tiles_+Cross","Props/Props_Table1","Props/Props_Locker","Props/Props_Chair","Props/Props_Chest","Props/Props_Padlock"})
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Source+"prefab/"+name+".prefab");if(prefab==null)continue;
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab);obj.transform.position=Vector3.zero;obj.transform.rotation=Quaternion.identity;
            s.AppendLine(name+" bounds="+BoundsOf(obj).ToString("F3")+" colliders="+obj.GetComponentsInChildren<Collider>(true).Length);
            foreach(var r in obj.GetComponentsInChildren<Renderer>(true))s.AppendLine("  "+r.name+" "+r.bounds.ToString("F3")+" mats="+string.Join(",",r.sharedMaterials.Select(m=>m==null?"null":m.name+":"+m.shader.name)));
            Object.DestroyImmediate(obj);
        }
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())s.AppendLine("ROOT "+root.name+" "+root.transform.position.ToString("F2"));
        foreach(var p in Object.FindObjectsByType<PortalTeleport>(FindObjectsSortMode.None))
            s.AppendLine("PORTAL "+PathOf(p.transform)+" "+p.transform.position.ToString("F2")+" JSON="+EditorJsonUtility.ToJson(p));
        var player=Object.FindAnyObjectByType<PlayerInventory2>();if(player!=null)s.AppendLine("PLAYER "+EditorJsonUtility.ToJson(player.GetComponent<CharacterController>()));
        File.WriteAllText("Temp/Backrooms.result.txt",s.ToString());
    }
    static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
}
#endif
