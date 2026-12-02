#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static partial class LevelArrivalSetup
{
    const string Request="Temp/LevelArrival.request",Result="Temp/LevelArrival.result.txt",Report="Documentation/Cinematicas_Llegada";
    static LevelArrivalSetup(){EditorApplication.update+=Poll;File.WriteAllText("Temp/LevelArrival.loaded.txt",DateTime.UtcNow.ToString("O"));}
    static void Poll()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Request))return;
        string action;try{action=File.ReadAllText(Request).Trim();File.Delete(Request);}catch(IOException){return;}
        try{if(action=="survey")Survey();else if(action=="apply")Apply();else if(action=="test")StartValidation();}
        catch(Exception error){File.WriteAllText(Result,error.ToString());Debug.LogException(error);}
    }
    static void Survey()
    {
        var text=new StringBuilder("LEVEL_ARRIVAL_SURVEY\n");
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if(!root.name.EndsWith("Level"))continue;
            foreach(var orb in root.GetComponentsInChildren<CollectibleItem2>(true).Where(item=>item.itemId=="orbe"))text.AppendLine(root.name+" orb="+orb.GetComponent<Collider>().bounds.center.ToString("R")+" position="+orb.transform.position.ToString("R"));
        }
        foreach(var region in Object.FindAnyObjectByType<WorldRegionEnvironment>().regions)text.AppendLine(region.name+" "+region.bounds.ToString("R"));
        var player=Object.FindAnyObjectByType<PlayerInventory2>();text.AppendLine("PLAYER "+player.transform.position+" camera="+player.GetComponentInChildren<Camera>().transform.position);
        File.WriteAllText(Result,text.ToString());
    }
    static partial void Apply();
    static partial void StartValidation();
}
#endif
