#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static partial class FullGameFlowValidation
{
    const string Request="Temp/FullGameFlow.request",Result="Temp/FullGameFlow.result.txt",Active="FullGameFlow.Active",Report="Documentation/Flujo_Completo";
    static IEnumerator routine;static double next;static int passed;static StringBuilder log;
    static readonly List<string> errors=new List<string>(),warnings=new List<string>();
    static readonly string[] intKeys={"Unlocked_PrincipalMenu","Unlocked_Lobby","Unlocked_Level_01","Unlocked_Level_02","Unlocked_Level_Tutorial","Unlocked_IntroLanding","Unlocked_Level_Main","CharacterColorIndex","Fullscreen"};
    static FullGameFlowValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;File.WriteAllText("Temp/FullGameFlow.loaded.txt",DateTime.UtcNow.ToString("O"));}
    static void Tick()
    {
        if(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&File.Exists(Request))
        {
            string action;try{action=File.ReadAllText(Request).Trim();File.Delete(Request);}catch(IOException){return;}
            try{if(action=="survey")Survey();else if(action=="main-survey")MainSurvey();else if(action=="run"||action=="probe"){SessionState.SetBool("FullFlow.Probe",action=="probe");StartRun();}}catch(Exception error){File.WriteAllText(Result,error.ToString());Debug.LogException(error);}
        }
        if(routine==null||!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<next)return;
        try{if(!routine.MoveNext()){Finish();return;}next=EditorApplication.timeSinceStartup+(routine.Current is float delay?delay:0f);}
        catch(Exception error){log.AppendLine("FAIL: "+error);Finish();}
    }
    static void StartRun()
    {
        EditorSceneManager.SaveOpenScenes();Directory.CreateDirectory(Report+"/Capturas");SavePreferences();
        EditorSceneManager.OpenScene(SessionState.GetBool("FullFlow.Probe",false)?"Assets/Scenes/Level_Main.unity":"Assets/Scenes/PrincipalMenu.unity");SessionState.SetBool(Active,true);EditorApplication.isPlaying=true;
    }
    static void SavePreferences()
    {
        foreach(string key in intKeys){SessionState.SetBool("FullFlow.Has."+key,PlayerPrefs.HasKey(key));SessionState.SetInt("FullFlow.Int."+key,PlayerPrefs.GetInt(key));}
        foreach(string key in new[]{"MasterVolume","MouseSensitivity"}){SessionState.SetBool("FullFlow.Has."+key,PlayerPrefs.HasKey(key));SessionState.SetFloat("FullFlow.Float."+key,PlayerPrefs.GetFloat(key));}
        SessionState.SetBool("FullFlow.Has.LastReachedLevel",PlayerPrefs.HasKey("LastReachedLevel"));SessionState.SetString("FullFlow.LastReachedLevel",PlayerPrefs.GetString("LastReachedLevel"));
    }
    static void RestorePreferences()
    {
        foreach(string key in intKeys){if(SessionState.GetBool("FullFlow.Has."+key,false))PlayerPrefs.SetInt(key,SessionState.GetInt("FullFlow.Int."+key,0));else PlayerPrefs.DeleteKey(key);}
        foreach(string key in new[]{"MasterVolume","MouseSensitivity"}){if(SessionState.GetBool("FullFlow.Has."+key,false))PlayerPrefs.SetFloat(key,SessionState.GetFloat("FullFlow.Float."+key,0f));else PlayerPrefs.DeleteKey(key);}
        if(SessionState.GetBool("FullFlow.Has.LastReachedLevel",false))PlayerPrefs.SetString("LastReachedLevel",SessionState.GetString("FullFlow.LastReachedLevel",""));else PlayerPrefs.DeleteKey("LastReachedLevel");PlayerPrefs.Save();GameSettings.Apply();
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Active,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){passed=0;errors.Clear();warnings.Clear();log=new StringBuilder("FULL_GAME_FLOW_PLAYMODE\n");Application.logMessageReceived+=Log;routine=Run();next=0;}
        if(state==PlayModeStateChange.EnteredEditMode){SessionState.SetBool(Active,false);Application.logMessageReceived-=Log;RestorePreferences();File.Delete("Temp/FullGameFlow.awaiting.txt");}
    }
    static void Log(string message,string stack,LogType type)
    {if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+stack);else if(type==LogType.Warning)warnings.Add(message);}
    static void Check(bool value,string message){if(!value)throw new Exception(message);log.AppendLine("PASS "+(++passed)+": "+message);Progress();}
    static void Note(string message){log.AppendLine(message);Progress();}
    static void Progress()=>File.WriteAllText("Temp/FullGameFlow.progress.txt",log.ToString());
    static void Finish()
    {
        routine=null;File.Delete("Temp/FullGameFlow.awaiting.txt");Application.logMessageReceived-=Log;
        foreach(string error in errors.Distinct())log.AppendLine("RUNTIME_ERROR: "+error);foreach(string warning in warnings.Distinct())log.AppendLine("WARNING: "+warning);
        log.AppendLine("Passed: "+passed);if(!log.ToString().Contains("FAIL:")&&errors.Count==0)log.AppendLine(SessionState.GetBool("FullFlow.Probe",false)?"FLOW_PREPARATION_PLAYMODE_OK":"FULL_GAME_FLOW_PLAYMODE_OK");
        File.WriteAllText(Report+(SessionState.GetBool("FullFlow.Probe",false)?"/Preparacion_PlayMode.txt":"/Validacion_PlayMode.txt"),log.ToString());File.WriteAllText(Result,log.ToString());Time.timeScale=1f;EditorApplication.isPlaying=false;
    }
    static object Field(object target,string name)=>target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(target);
    static object Call(object target,string name,params object[] args)=>target.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(target,args);
    static T[] Find<T>() where T:Object=>Object.FindObjectsByType<T>(FindObjectsSortMode.None);
    static int Orbs()=>PlayerInventory2.Instance!=null&&PlayerInventory2.Instance.mochila.TryGetValue("orbe",out int n)?n:0;
    static GameObject Level(string name)=>SceneManager.GetActiveScene().GetRootGameObjects().Single(g=>g.name==name);
    static void Move(Vector3 position,Vector3 look)
    {var player=PlayerInventory2.Instance.gameObject;player.GetComponent<PlayerMovement>().enabled=false;foreach(var mouse in player.GetComponentsInChildren<MouseLook>())mouse.enabled=false;BackroomsValidation.Move(player,position,look);player.GetComponent<CharacterController>().Move(Vector3.down*.005f);}
    static void Near(CollectibleItem2 item)
    {
        var player=PlayerInventory2.Instance.transform;Vector3 target=item.GetComponent<Collider>().bounds.center;
        foreach(Vector3 direction in new[]{Vector3.back,Vector3.left,Vector3.forward,Vector3.right})
        {Vector3 point=target+direction*1.35f-Vector3.up*.95f;if(LevelArrivalCinematics.ClearPath(point+Vector3.up*1.5f,target,player,item.transform)){Move(point,target);return;}}
        Move(target+Vector3.back*1.2f-Vector3.up*.95f,target);
    }
    static void Await(string stage){File.WriteAllText("Temp/FullGameFlow.awaiting.txt",stage);Note("REAL_INPUT_PENDING "+stage);}
    static void ClearAwait()=>File.Delete("Temp/FullGameFlow.awaiting.txt");
    static IEnumerator SceneWait(string scene,float seconds=35f)
    {double deadline=EditorApplication.timeSinceStartup+seconds;while(SceneManager.GetActiveScene().name!=scene&&EditorApplication.timeSinceStartup<deadline)yield return .1f;Check(SceneManager.GetActiveScene().name==scene,"Escena activa: "+scene);yield return .8f;}
    static IEnumerator Screen(string name)
    {ScreenCapture.CaptureScreenshot(Path.GetFullPath(Report+"/Capturas/"+name+".png"));yield return .25f;}
    static void Survey()
    {
        EditorSceneManager.SaveOpenScenes();var original=SceneManager.GetActiveScene();var text=new StringBuilder("FULL_FLOW_SCENE_SURVEY\n");
        foreach(string path in new[]{"Assets/Scenes/PrincipalMenu.unity","Assets/Scenes/Level_Tutorial.unity"})
        {
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            foreach(var root in scene.GetRootGameObjects())
            {
                foreach(var button in root.GetComponentsInChildren<Button>(true))text.AppendLine(scene.name+" BUTTON "+button.name+" active="+button.gameObject.activeInHierarchy+" actions="+string.Join(",",Enumerable.Range(0,button.onClick.GetPersistentEventCount()).Select(i=>button.onClick.GetPersistentMethodName(i))));
                foreach(var p in root.GetComponentsInChildren<PortalTeleport>(true))text.AppendLine("PORTAL "+p.puertaOrigen?.name+" @"+p.puertaOrigen?.position+" forward="+p.puertaOrigen?.forward+" -> "+p.puertaDestino?.name+" key="+p.scriptPuerta?.requiredItemId+" requires="+p.scriptPuerta?.requiresItemToOpen);
                foreach(var item in root.GetComponentsInChildren<CollectibleItem2>(true))text.AppendLine("PICKUP "+item.itemId+" "+item.name+" @"+item.transform.position);
                foreach(var exit in root.GetComponentsInChildren<LevelExit>(true))text.AppendLine("EXIT "+exit.name+" bounds="+exit.GetComponent<Collider>().bounds);
            }
            EditorSceneManager.CloseScene(scene,true);
        }
        SceneManager.SetActiveScene(original);File.WriteAllText(Result,text.ToString());
    }
    static void MainSurvey()
    {
        var original=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene("Assets/Scenes/Level_Main.unity",OpenSceneMode.Additive);var report=new StringBuilder();
        foreach(var root in scene.GetRootGameObjects())
        {
            foreach(var engine in root.GetComponentsInChildren<ShipEngine>())report.AppendLine("ENGINE "+engine.transform.position+" "+engine.GetComponent<Collider>().bounds);
            foreach(var console in root.GetComponentsInChildren<ShipConsole>())report.AppendLine("CONSOLE "+console.transform.position+" "+console.GetComponent<Collider>().bounds);
            foreach(var cc in root.GetComponentsInChildren<CharacterController>())report.AppendLine("PLAYER "+cc.name+" "+cc.transform.position+" center="+cc.center+" height="+cc.height+" radius="+cc.radius);
            foreach(var portal in root.GetComponentsInChildren<PortalTeleport>().Where(p=>p.puertaOrigen!=null&&p.puertaOrigen.name=="Portal13S"))
            {report.AppendLine("PORTAL "+portal.puertaOrigen.position+" forward="+portal.puertaOrigen.forward+" trigger="+portal.GetComponent<Collider>().bounds);foreach(var col in portal.puertaOrigen.GetComponentsInChildren<Collider>())report.AppendLine(" COLLIDER "+col.name+" "+col.bounds+" trigger="+col.isTrigger);}
        }
        EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(original);File.WriteAllText("Temp/FullGameFlow.survey.txt",report.ToString());
    }
    static IEnumerator Run()
    {
        if(SessionState.GetBool("FullFlow.Probe",false)){var probe=Flatten(RunPreparationProbe());while(probe.MoveNext())yield return probe.Current;yield break;}
        var menu=Flatten(RunMenuAndTutorial());while(menu.MoveNext())yield return menu.Current;
        var game=Flatten(RunMain());while(game.MoveNext())yield return game.Current;
        Check(errors.Count==0,"Flujo completo sin errores ni excepciones");
    }
    static IEnumerator Flatten(IEnumerator source)
    {
        while(source.MoveNext())
        {
            if(source.Current is IEnumerator child){var nested=Flatten(child);while(nested.MoveNext())yield return nested.Current;}
            else yield return source.Current;
        }
    }
    private static partial IEnumerator RunMenuAndTutorial();
    private static partial IEnumerator RunMain();
}
#endif
