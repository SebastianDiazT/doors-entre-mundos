#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using DoorScript;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static partial class PortalReview
{
    const string Request="Temp/PortalReview.request",Result="Temp/PortalReview.result.txt";
    const string Folder="Assets/Generated/PortalReview",Report="Documentation/Portales";
    static PortalReview(){EditorApplication.update+=Poll;File.WriteAllText("Temp/PortalReview.loaded.txt",DateTime.UtcNow.ToString("O"));}
    static void Poll()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Request))return;
        string action;try{action=File.ReadAllText(Request).Trim();File.Delete(Request);}catch(IOException){return;}
        try{if(action=="survey")Survey();else if(action=="apply")Apply();else if(action=="audit")StartAudit();else if(action=="sides")StartSideAudit();else if(action=="frames"){SessionState.SetBool("PortalReview.Frames",true);StartAudit();}}
        catch(Exception ex){File.WriteAllText(Result,ex.ToString());Debug.LogException(ex);}
    }
    static string PathOf(Transform t)=>t==null?"MISSING":t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
    static PortalTeleport[] Portals()=>Object.FindObjectsByType<PortalTeleport>(FindObjectsInactive.Include,FindObjectsSortMode.None).OrderBy(p=>p.puertaOrigen==null?p.name:p.puertaOrigen.name,StringComparer.Ordinal).ToArray();
    static void Mark(Object obj){EditorUtility.SetDirty(obj);if(PrefabUtility.IsPartOfPrefabInstance(obj))PrefabUtility.RecordPrefabInstancePropertyModifications(obj);}
    static Bounds BoundsOf(GameObject root)
    {
        var renderers=root.GetComponentsInChildren<MeshRenderer>(true);var bounds=new Bounds(root.transform.position,Vector3.zero);
        if(renderers.Length>0){bounds=renderers[0].bounds;foreach(var renderer in renderers.Skip(1))bounds.Encapsulate(renderer.bounds);}return bounds;
    }
    static void Survey()
    {
        var s=new StringBuilder("PORTAL_REVIEW_SURVEY\n");
        foreach(var p in Portals())
        {
            var root=p.puertaOrigen;var camera=root.GetComponentInChildren<Camera>(true);var view=camera?.GetComponent<PortalPerspective>();var quad=root.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r=>r.name=="Quad");
            s.AppendLine(PathOf(root)+" -> "+PathOf(p.puertaDestino)+" @"+root.position.ToString("F3")+" fwd="+root.forward.ToString("F3")+" scale="+root.lossyScale.ToString("F2"));
            s.AppendLine("  trigger="+PathOf(p.transform)+" fwd="+p.transform.forward+" door="+PathOf(p.scriptPuerta?.transform)+" sync="+PathOf(p.scriptPuerta?.otraPuerta?.transform)+" required="+p.scriptPuerta?.requiredItemId);
            s.AppendLine("  view="+(view==null?"MISSING":("from="+PathOf(view.portalEntrada)+" to="+PathOf(view.portalSalida)+" self="+(view.portalCamera==camera)+" player="+PathOf(view.playerCamera)))+" RT="+AssetDatabase.GetAssetPath(camera?.targetTexture)+" surface="+(quad==null?"MISSING":quad.sharedMaterial.name+":"+quad.sharedMaterial.shader.name+" bounds="+quad.bounds));
        }
        var camp=SceneManager.GetActiveScene().GetRootGameObjects().First(g=>g.name=="CampLevel");
        foreach(Transform t in camp.transform)s.AppendLine("CAMP "+PathOf(t)+" pos="+t.position+" fwd="+t.forward+" bounds="+BoundsOf(t.gameObject));
        foreach(var t in camp.GetComponentsInChildren<Transform>().Where(t=>t.name.IndexOf("tent",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("tienda",StringComparison.OrdinalIgnoreCase)>=0))s.AppendLine("TENT "+PathOf(t)+" pos="+t.position+" fwd="+t.forward+" bounds="+BoundsOf(t.gameObject));
        var maze=Object.FindAnyObjectByType<BackroomsLevel>();s.AppendLine("MAZE "+maze.transform.position+" passages="+string.Join(",",maze.passages));
        foreach(var point in new[]{new Vector3(48f,.125f,40f),new Vector3(48f,.125f,0f),new Vector3(0f,.125f,40f)})
            s.AppendLine("MAZE_END "+point+" colliders="+string.Join(",",Physics.OverlapCapsule(maze.transform.TransformPoint(point)+Vector3.up*.4f,maze.transform.TransformPoint(point)+Vector3.up*1.7f,.35f,~0,QueryTriggerInteraction.Ignore).Select(c=>PathOf(c.transform))));
        File.WriteAllText(Result,s.ToString());
    }
    static partial void Apply();
    static partial void StartAudit();
    static partial void StartSideAudit();
}
#endif
