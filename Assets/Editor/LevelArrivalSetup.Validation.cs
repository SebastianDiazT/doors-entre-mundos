#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static partial class LevelArrivalSetup
{
    const string Active="LevelArrival.Validation";
    static IEnumerator validation;static double next;static StringBuilder log;static int passed;
    static readonly List<string> errors=new List<string>();
    [InitializeOnLoadMethod] static void RegisterValidation(){EditorApplication.update+=TickValidation;EditorApplication.playModeStateChanged+=Changed;}
    static partial void StartValidation(){EditorSceneManager.SaveOpenScenes();SessionState.SetBool(Active,true);EditorApplication.isPlaying=true;}
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Active,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){log=new StringBuilder("LEVEL_ARRIVAL_PLAYMODE\n");passed=0;errors.Clear();Application.logMessageReceived+=Log;validation=RunValidation();next=0;}
        if(state==PlayModeStateChange.EnteredEditMode){SessionState.SetBool(Active,false);Application.logMessageReceived-=Log;}
    }
    static void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message);}
    static void TickValidation()
    {
        if(validation==null||!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<next)return;
        try{if(!validation.MoveNext()){Finish();return;}next=EditorApplication.timeSinceStartup+(validation.Current is float wait?wait:0f);}
        catch(Exception error){log.AppendLine("FAIL: "+error);Finish();}
    }
    static void Check(bool value,string message){if(!value)throw new Exception(message);log.AppendLine("PASS "+(++passed)+": "+message);File.WriteAllText("Temp/LevelArrival.progress.txt",log.ToString());}
    static void Finish()
    {
        validation=null;Application.logMessageReceived-=Log;foreach(string error in errors.Distinct())log.AppendLine("RUNTIME_ERROR: "+error);
        log.AppendLine("Passed: "+passed);if(!log.ToString().Contains("FAIL:")&&errors.Count==0)log.AppendLine("LEVEL_ARRIVAL_PLAYMODE_OK");
        File.WriteAllText(Report+"/Validacion_PlayMode.txt",log.ToString());File.WriteAllText(Result,log.ToString());Time.timeScale=1f;EditorApplication.isPlaying=false;
    }
    static void Capture(Camera camera,string name)
    {
        var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;float aspect=camera.aspect;
        var rt=new RenderTexture(1280,720,24);camera.targetTexture=rt;camera.aspect=16f/9f;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
        var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();File.WriteAllBytes(Report+"/Capturas/"+name+".png",image.EncodeToPNG());
        camera.targetTexture=oldTarget;camera.aspect=aspect;RenderTexture.active=oldActive;Object.Destroy(image);rt.Release();Object.Destroy(rt);
    }
    static IEnumerator Watch(LevelArrivalCinematics director,string region,bool skip=false)
    {
        var player=PlayerInventory2.Instance;var stats=player.GetComponent<PlayerStats>();var movement=player.GetComponent<PlayerMovement>();var camera=player.GetComponentInChildren<Camera>();
        var entry=director.entries.Single(e=>e.regionName==region);Vector3 body=player.transform.position,localCamera=camera.transform.localPosition;Quaternion localRotation=camera.transform.localRotation;
        var inventory=player.mochila.ToDictionary(p=>p.Key,p=>p.Value);float health=stats.currentHealth,frozen=Time.time;
        Check(director.IsPlaying&&director.CurrentRegion==region,region+": primera llegada activa automaticamente su presentacion");
        Check(Time.timeScale==0f&&UIManager.Instance.GameplayInputBlocked&&!movement.enabled&&!camera.enabled&&director.PresentationCamera.enabled,region+": cambio de camara, mundo detenido y controles bloqueados");
        Check(Object.FindObjectsByType<AudioListener>().Count(listener=>listener.enabled)==1,region+": un solo AudioListener activo");
        stats.TakeDamage(200f);Check(stats.currentHealth==health&&!stats.IsDead,region+": los ataques no pueden danar ni matar al jugador durante la escena");
        double limit=EditorApplication.timeSinceStartup+entry.seconds+4f;
        while(director.IsPlaying&&director.Progress<.15f&&EditorApplication.timeSinceStartup<limit)yield return .025f;
        Check(director.IsPlaying&&director.CurrentThought==entry.thoughts[0],region+": primer comentario del personaje visible");
        Capture(director.PresentationCamera,region+"_01_Presentacion");Vector3 shotStart=director.PresentationCamera.transform.position;
        while(director.IsPlaying&&director.Progress<.72f&&EditorApplication.timeSinceStartup<limit)yield return .025f;
        Check(director.IsPlaying&&director.CurrentThought==entry.thoughts[entry.thoughts.Length-1],region+": el segundo comentario explica el desafio");
        Check(Vector3.Distance(shotStart,director.PresentationCamera.transform.position)>(entry.entranceOnly ? .1f : .3f),region+": la camara se desplaza suavemente durante la escena");
        Capture(director.PresentationCamera,region+"_02_Objetivo");
        if(entry.entranceOnly)
        {
            Check(entry.focus==null&&Vector3.Distance(director.PresentationCamera.transform.position,camera.transform.position)<1.8f,"Backrooms: solo un vistazo corto desde la entrada, sin referencias a orbe o llaves");
            var maze=Object.FindAnyObjectByType<BackroomsLevel>();Check(maze.doors.All(door=>!door.IsOpen),"Backrooms: la cinematica no abre cerraduras ni resuelve el laberinto");
        }
        else
        {
            Vector3 viewport=director.PresentationCamera.WorldToViewportPoint(entry.focus.position);
            Check(viewport.z>0f&&viewport.x>.03f&&viewport.x<.97f&&viewport.y>.23f&&viewport.y<.91f,region+": el orbe esta dentro del encuadre visible, fuera de las bandas de texto");
            Check(LevelArrivalCinematics.ClearPath(entry.focus.position,director.PresentationCamera.transform.position,null,entry.focus),region+": el objetivo se ve sin paredes delante");
        }
        Check(Mathf.Approximately(Time.time,frozen)&&Vector3.Distance(player.transform.position,body)<.01f&&stats.currentHealth==health,region+": tiempo, posicion y salud permanecen protegidos durante toda la toma");
        if(skip){director.Skip();log.AppendLine("SKIP_TEST "+region+" via same Skip method used by Space/Enter/Escape.");}
        while(director.IsPlaying&&EditorApplication.timeSinceStartup<limit)yield return .025f;
        Check(!director.IsPlaying&&Time.timeScale==1f&&!UIManager.Instance.GameplayInputBlocked&&camera.enabled&&!director.PresentationCamera.enabled,region+": al terminar vuelven la camara de juego, el tiempo y la interaccion");
        Check(Vector3.Distance(camera.transform.localPosition,localCamera)<.001f&&Quaternion.Angle(camera.transform.localRotation,localRotation)<.1f,region+": se conserva el encuadre original del jugador");
        Check(Object.FindObjectsByType<AudioListener>().Count(listener=>listener.enabled)==1&&inventory.Count==player.mochila.Count&&inventory.All(pair=>player.mochila.TryGetValue(pair.Key,out int count)&&count==pair.Value),region+": audio e inventario intactos");
        Check(director.HasVisited(region)&&!director.TryBegin(region),region+": no se reproduce de nuevo una zona ya presentada");
        if(region=="CampLevel")Check(movement.enabled&&player.GetComponentsInChildren<MouseLook>().All(look=>look.enabled),"El inicio devuelve los controles que estaban activos antes de la cinematica");
    }
    static IEnumerator Cross(LevelArrivalCinematics director,string sourceName,string destinationRegion)
    {
        var portal=Object.FindObjectsByType<PortalTeleport>().Single(p=>p.puertaOrigen!=null&&p.puertaOrigen.name==sourceName);var root=portal.puertaOrigen;
        var player=PlayerInventory2.Instance.gameObject;player.GetComponent<PlayerMovement>().enabled=false;foreach(var look in player.GetComponentsInChildren<MouseLook>())look.enabled=false;
        if(!portal.scriptPuerta.open)portal.scriptPuerta.OpenDoor();yield return 1.15f;
        BackroomsValidation.Move(player,root.position+root.forward*1.6f,root.position-root.forward*3f+Vector3.up*1.5f);yield return .08f;
        var cc=player.GetComponent<CharacterController>();
        for(int i=0;i<60&&!director.IsPlaying;i++){cc.Move(-root.forward*.065f);yield return .02f;}
        Check(director.IsPlaying&&director.CurrentRegion==destinationRegion,"Cruce fisico de "+sourceName+" inicia la presentacion de "+destinationRegion);
    }
    static IEnumerator RunValidation()
    {
        yield return 1f;
        var director=Object.FindAnyObjectByType<LevelArrivalCinematics>();var player=PlayerInventory2.Instance;var stats=player.GetComponent<PlayerStats>();
        Check(director.entries.Length==6&&director.entries.Select(e=>e.regionName).Distinct().Count()==6,"Seis presentaciones configuradas: campamento, hospital, rocas, desierto, ciudad y Backrooms");
        var watch=Watch(director,"CampLevel");while(watch.MoveNext())yield return watch.Current;
        float health=stats.currentHealth;stats.TakeDamage(1f);Check(Mathf.Approximately(stats.currentHealth,health-1f),"Al terminar deja de existir la proteccion y el dano vuelve a funcionar");stats.Heal(1f);
        string[] portals={"Portal1E","Portal2E","Portal11E","Portal12E","Portal13E"};string[] regions={"HospitalLevel","RocksLevel","DesertLevel","CityLevel","BackroomsLevel"};
        for(int i=0;i<regions.Length;i++)
        {
            var cross=Cross(director,portals[i],regions[i]);while(cross.MoveNext())yield return cross.Current;
            watch=Watch(director,regions[i],i==0);while(watch.MoveNext())yield return watch.Current;
            if(regions[i]=="DesertLevel"){var chase=Object.FindAnyObjectByType<DesertOrbChase>();Check(!chase.IsIntroducing&&!chase.IsRunning&&chase.WaypointCount==10,"La presentacion del desierto no dispara el escape ni modifica sus diez waypoints");}
            if(regions[i]=="CityLevel"){var chase=Object.FindAnyObjectByType<CityOrbChallenge>();Check(chase.Captures==0&&!chase.IsEscaping&&!chase.Completed,"La presentacion de la ciudad no adelanta capturas ni mueve su orbe");}
        }
        Check(director.PlayedCount==6,"Se registraron exactamente seis primeras llegadas");
        var exit=Object.FindObjectsByType<PortalTeleport>().Single(p=>p.puertaOrigen!=null&&p.puertaOrigen.name=="Portal14E");if(!exit.scriptPuerta.open)exit.scriptPuerta.OpenDoor();yield return 1.15f;
        var root=exit.puertaOrigen;BackroomsValidation.Move(player.gameObject,root.position+root.forward*1.6f,root.position-root.forward*3f+Vector3.up*1.5f);yield return .1f;
        var cc=player.GetComponent<CharacterController>();for(int i=0;i<60&&Vector3.Distance(player.transform.position,exit.puertaDestino.position)>3f;i++){cc.Move(-root.forward*.065f);yield return .02f;}
        yield return .3f;
        Check(Vector3.Distance(player.transform.position,exit.puertaDestino.position)<3f&&!director.IsPlaying&&director.PlayedCount==6,"Volver al campamento por 14E no repite la cinematica");
        stats.TakeDamage(stats.maxHealth+10f);Check(stats.IsDead&&!director.IsPlaying,"Tras las presentaciones la muerte normal sigue funcionando");
        var death=Object.FindAnyObjectByType<DeathScreenController>();death.GetType().GetMethod("Respawn",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(death,null);
        yield return .3f;Check(!stats.IsDead&&!director.IsPlaying&&director.PlayedCount==6&&Time.timeScale==1f,"Reaparecer desde la pantalla de muerte conserva las seis zonas presentadas");
        Check(!director.TryBegin("NoExiste")&&Time.timeScale==1f,"Una zona inexistente no bloquea el juego");
        // A new scene component represents the new-run lifetime; preserve the original director's visited set.
        director.enabled=false;var freshObject=new GameObject("TEST_Nueva_Partida");var fresh=freshObject.AddComponent<LevelArrivalCinematics>();fresh.entries=director.entries;
        var main=SceneManager.GetActiveScene();var backdrop=SceneManager.CreateScene("TEST_Paisaje_Aditivo");SceneManager.SetActiveScene(backdrop);yield return .8f;
        Check(!fresh.TryBegin("CampLevel")&&!fresh.IsPlaying&&fresh.PlayedCount==0,"El paisaje cargado aditivamente para el aterrizaje no activa estas cinematicas");
        SceneManager.SetActiveScene(main);UIManager.Instance.ToggleInventario();
        Check(UIManager.Instance.IsInventoryOpen&&!fresh.TryBegin("CampLevel")&&!fresh.IsPlaying,"Una mochila abierta pospone la primera presentacion sin cerrar el inventario");
        UIManager.Instance.ToggleInventario();double limit=EditorApplication.timeSinceStartup+2f;while(!fresh.IsPlaying&&EditorApplication.timeSinceStartup<limit)yield return .025f;
        Check(fresh.IsPlaying&&fresh.PlayedCount==1,"Una nueva partida puede presentar de nuevo el campamento");fresh.enabled=false;
        Check(!fresh.IsPlaying&&Time.timeScale==1f&&!UIManager.Instance.GameplayInputBlocked&&player.GetComponentInChildren<Camera>().enabled,"Una interrupcion del director restaura tiempo, camara y controles");
        Object.Destroy(freshObject);SceneManager.UnloadSceneAsync(backdrop);yield return .1f;
        var alternateEntry=Object.FindObjectsByType<PortalTeleport>().Single(p=>p.puertaOrigen!=null&&p.puertaOrigen.name=="Portal14E").puertaOrigen;
        BackroomsValidation.Move(player.gameObject,alternateEntry.position-alternateEntry.forward*.25f,alternateEntry.position+alternateEntry.forward*3f+Vector3.up*1.5f);
        var alternateObject=new GameObject("TEST_Primera_Llegada_Backrooms_14");var alternate=alternateObject.AddComponent<LevelArrivalCinematics>();alternate.entries=director.entries;
        limit=EditorApplication.timeSinceStartup+2f;while(!alternate.IsPlaying&&EditorApplication.timeSinceStartup<limit)yield return .025f;
        Check(alternate.IsPlaying&&alternate.CurrentRegion=="BackroomsLevel","Llegar por el portal oculto 14 tambien presenta solo el pasillo inmediato");
        watch=Watch(alternate,"BackroomsLevel");while(watch.MoveNext())yield return watch.Current;
        alternate.enabled=false;Object.Destroy(alternateObject);director.enabled=true;
        Check(errors.Count==0,"Sin errores ni excepciones durante la validacion");
        log.AppendLine("Campamento automatico y cinco primeras entradas mediante cruces fisicos de portales. Capturas de camara con subtitulos reales. Omitir usa la misma funcion que las teclas, sin simular teclado. Cambios de preparacion descartados al detener Play.");
    }
}
#endif
