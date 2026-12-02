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
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Object=UnityEngine.Object;

/// <summary>Real main-scene progression and menu/tutorial/cinematic smoke checks. Play changes are discarded.</summary>
[InitializeOnLoad]
public static class FinalGameValidation
{
    const string Flag="FinalGameValidation.Active";
    static IEnumerator routine;static double resumeAt;static StringBuilder report;static int checks;
    static readonly List<string> errors=new List<string>();
    static readonly string[] progressKeys={"Unlocked_PrincipalMenu","Unlocked_Lobby","Unlocked_Level_01","Unlocked_Level_02","Unlocked_Level_Tutorial","Unlocked_IntroLanding","Unlocked_Level_Main"};
    static void SaveProgress()
    {
        foreach(var key in progressKeys){SessionState.SetBool("FinalCheck.Has."+key,PlayerPrefs.HasKey(key));SessionState.SetInt("FinalCheck.Value."+key,PlayerPrefs.GetInt(key));}
        SessionState.SetBool("FinalCheck.Has.Last",PlayerPrefs.HasKey("LastReachedLevel"));SessionState.SetString("FinalCheck.Value.Last",PlayerPrefs.GetString("LastReachedLevel"));
    }
    static void RestoreProgress()
    {
        foreach(var key in progressKeys){if(SessionState.GetBool("FinalCheck.Has."+key,false))PlayerPrefs.SetInt(key,SessionState.GetInt("FinalCheck.Value."+key,0));else PlayerPrefs.DeleteKey(key);}
        if(SessionState.GetBool("FinalCheck.Has.Last",false))PlayerPrefs.SetString("LastReachedLevel",SessionState.GetString("FinalCheck.Value.Last",""));else PlayerPrefs.DeleteKey("LastReachedLevel");PlayerPrefs.Save();
    }
    static FinalGameValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Tick()
    {
        if(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&File.Exists("Temp/FinalGameValidation.request"))
        {
            File.Delete("Temp/FinalGameValidation.request");EditorSceneManager.SaveOpenScenes();
            SaveProgress();SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
        }
        if(routine==null||!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<resumeAt)return;
        try{if(!routine.MoveNext()){Finish();return;}resumeAt=EditorApplication.timeSinceStartup+(routine.Current is float seconds?seconds:0f);}
        catch(Exception ex){report.AppendLine("FAIL: "+ex);Finish();}
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {
            checks=0;errors.Clear();report=new StringBuilder("FINAL_GAME_PLAYMODE_VALIDATION\n");Application.logMessageReceived+=Log;
            Directory.CreateDirectory("Documentation/Finalizacion/Capturas");routine=Run();resumeAt=0;
        }
        if(state==PlayModeStateChange.EnteredEditMode){RestoreProgress();SessionState.SetBool(Flag,false);Application.logMessageReceived-=Log;}
    }
    static void Log(string text,string trace,LogType type)
    {if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(text);}
    static void Check(bool ok,string message)
    {if(!ok)throw new Exception(message);report.AppendLine("PASS "+(++checks)+": "+message);File.WriteAllText("Temp/FinalGameValidation.progress.txt",report.ToString());}
    static void Finish()
    {
        routine=null;Time.timeScale=1f;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        Application.logMessageReceived-=Log;foreach(var error in errors.Distinct())report.AppendLine("RUNTIME_ERROR: "+error);
        report.AppendLine("Checks passed: "+checks);if(!report.ToString().Contains("FAIL:")&&errors.Count==0)report.AppendLine("FINAL_GAME_PLAYMODE_OK");
        File.WriteAllText("Documentation/Finalizacion/Validacion_PlayMode.txt",report.ToString());File.WriteAllText("Temp/FinalGameValidation.result.txt",report.ToString());EditorApplication.isPlaying=false;
    }
    static int OrbCount()=>PlayerInventory2.Instance!=null&&PlayerInventory2.Instance.mochila.TryGetValue("orbe",out int value)?value:0;
    static void Move(GameObject player,Vector3 point)
    {var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=point;cc.enabled=true;player.transform.rotation=Quaternion.identity;Physics.SyncTransforms();}
    static void Near(GameObject player,CollectibleItem2 pickup)=>Move(player,pickup.GetComponent<Collider>().bounds.center+new Vector3(0f,-1.05f,-1.4f));
    static object Invoke(object target,string method)=>target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,null);
    static void Capture(Camera camera,string name)
    {
        var previous=camera.targetTexture;float aspect=camera.aspect;var old=RenderTexture.active;var rt=new RenderTexture(1600,900,24);camera.targetTexture=rt;camera.aspect=16f/9f;camera.Render();RenderTexture.active=rt;
        var image=new Texture2D(1600,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0f,0f,1600f,900f),0,0);image.Apply();
        File.WriteAllBytes("Documentation/Finalizacion/Capturas/"+name+".png",image.EncodeToPNG());camera.targetTexture=previous;camera.aspect=aspect;RenderTexture.active=old;
        Object.Destroy(image);rt.Release();Object.Destroy(rt);
    }
    static void View(Vector3 position,Vector3 target,string name)
    {
        var observer=new GameObject("Evidence_"+name).AddComponent<Camera>();observer.transform.position=position;observer.transform.LookAt(target);observer.fieldOfView=62f;
        observer.gameObject.AddComponent<RegionalAtmosphere>();Capture(observer,name);Object.Destroy(observer.gameObject);
    }
    public static void CaptureFinalViews()
    {
        Directory.CreateDirectory("Documentation/Finalizacion/Capturas");
        View(new Vector3(-45f,2f,398f),new Vector3(-45f,7f,423f),"02_Rocas_Horizonte");
        var desert=GameObject.Find("DesertLevel");
        if(desert!=null)
        {var stand=desert.GetComponentsInChildren<TribalSpearThrowerAI>().First(t=>!t.esGuardiaAtalaya).transform.position;View(stand+Vector3.up*1.7f,stand+new Vector3(8f,2f,18f),"04_Desierto_Horizonte");}
        var city=GameObject.Find("CityLevel");if(city!=null)View(city.transform.position+new Vector3(24f,2f,-70f),city.transform.position+new Vector3(24f,2.2f,-30f),"05_Ciudad_Horizonte");
    }
    static IEnumerator Run()
    {
        yield return 1.5f;
        Check(SceneManager.GetActiveScene().name==SceneNames.LevelMain,"Validacion comienza en Level_Main guardado");
        var inventory=PlayerInventory2.Instance;var player=inventory.gameObject;var camera=player.GetComponentInChildren<Camera>();
        player.GetComponent<PlayerMovement>().enabled=false;foreach(var look in player.GetComponentsInChildren<MouseLook>())look.enabled=false;camera.transform.localRotation=Quaternion.identity;
        foreach(var zombie in Object.FindObjectsByType<CityZombieFlocking>())zombie.attackDistance=0f;
        foreach(var monster in Object.FindObjectsByType<BackroomsMonsterAI>())monster.enabled=false;
        foreach(var robot in Object.FindObjectsByType<PatrollingEnemyAI>())robot.cooldownAtaque=999f;
        foreach(var tribal in Object.FindObjectsByType<TribalSpearThrowerAI>()){tribal.StopAllCoroutines();tribal.enabled=false;}
        var roots=SceneManager.GetActiveScene().GetRootGameObjects();var pickups=Object.FindObjectsByType<CollectibleItem2>();
        string[] names={"CampLevel","RocksLevel","HospitalLevel","DesertLevel","CityLevel","BackroomsLevel"};
        foreach(var name in names)
        {
            var level=roots.First(g=>g.name==name);Check(pickups.Count(p=>p.itemId=="orbe"&&p.transform.IsChildOf(level.transform))==1,"Exactamente un orbe en "+name);
        }
        Check(pickups.Count(p=>p.itemId=="orbe")==6,"Hay seis orbes fisicos en total");
        var camp=roots.First(g=>g.name=="CampLevel");var hospital=roots.First(g=>g.name=="HospitalLevel");var desert=roots.First(g=>g.name=="DesertLevel");var city=roots.First(g=>g.name=="CityLevel");
        Check(pickups.Count(p=>p.itemId=="pizza"&&p.transform.IsChildOf(camp.transform))==1&&pickups.Count(p=>p.itemId=="soda"&&p.transform.IsChildOf(camp.transform))==1,"Tienda del campamento con una pizza y una bebida");
        Check(pickups.Count(p=>p.itemId=="soda"&&p.transform.IsChildOf(hospital.transform))==1&&pickups.Count(p=>p.itemId=="pizza"&&p.transform.IsChildOf(hospital.transform))==0,"Hospital con una bebida y sin pizzas");
        Check(pickups.Count(p=>p.itemId=="pizza"&&p.transform.IsChildOf(desert.transform))==3&&pickups.Count(p=>p.itemId=="roca"&&p.transform.IsChildOf(desert.transform))==14,"Desierto con tres pizzas y catorce rocas");
        Check(pickups.Count(p=>p.itemId=="pizza"&&p.transform.IsChildOf(city.transform))==8&&pickups.Count(p=>p.itemId=="soda"&&p.transform.IsChildOf(city.transform))==8&&pickups.Count(p=>p.itemId=="roca"&&p.transform.IsChildOf(city.transform))==1,"Ciudad con ocho pizzas, ocho bebidas y una roca");
        Check(roots.First(g=>g.name=="RocksLevel").GetComponentsInChildren<CollectibleItem2>().Count(p=>p.itemId=="roca")==12,"Doce rocas repartidas en RocksLevel, incluidas plataformas");
        Check(Object.FindAnyObjectByType<ShipEngine>().orbesNecesarios==6,"La nave exige seis orbes");
        Check(Object.FindAnyObjectByType<MainMissionPresentation>()!=null,"El objetivo global de seis orbes se instala tambien al iniciar desde el Editor");
        var environment=WorldRegionEnvironment.Instance;
        Check(environment!=null&&environment.regions.Length==6&&environment.skyShader.isSupported,"Seis perfiles de atmosfera con shader valido");
        Check(environment.GetComponentsInChildren<Collider>().Length==0&&environment.GetComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild,"Fondos visuales sin colision y excluidos del NavMesh");
        Check(Object.FindObjectsByType<PortalPerspective>().All(p=>p.portalCamera!=null&&!p.portalCamera.enabled),"Las camaras de portal no renderizan automaticamente lejos del jugador");
        var campOrb=camp.GetComponentsInChildren<CollectibleItem2>().First(p=>p.itemId=="orbe");Near(player,campOrb);yield return .25f;
        bool fog=RenderSettings.fog;Color fogColor=RenderSettings.fogColor;Capture(camera,"01_Campamento_Orbe");
        Check(RenderSettings.fog==fog&&RenderSettings.fogColor==fogColor,"El render regional restaura el estado global de niebla");
        Check(camera.farClipPlane<=100.1f,"El campamento limita la vision antes de alcanzar otros niveles");
        Check(OrbCount()==0&&!campOrb.IsCollected&&CollectibleItem2.HasFocusedPickup,"El primer orbe se ve y espera la tecla E");
        File.WriteAllText("Temp/FinalGameCampE.awaiting","READY_FOR_REAL_E_KEY");double deadline=EditorApplication.timeSinceStartup+120f;
        while(!campOrb.IsCollected&&EditorApplication.timeSinceStartup<deadline)yield return .1f;File.Delete("Temp/FinalGameCampE.awaiting");
        Check(OrbCount()==1,"La E real recoge el orbe del campamento");yield return .2f;
        View(new Vector3(-45f,2f,398f),new Vector3(-45f,7f,423f),"02_Rocas_Horizonte");
        var rockOrb=roots.First(g=>g.name=="RocksLevel").GetComponentsInChildren<CollectibleItem2>().First(p=>p.itemId=="orbe");Near(player,rockOrb);
        Check(rockOrb.TryCollectByProximity(inventory,2f)&&OrbCount()==2,"El orbe de RocksLevel suma una unidad al inventario comun");
        View(new Vector3(-190.5f,1.5f,2.6f),new Vector3(-185.5f,1.1f,4.5f),"03_Hospital");
        var hospitalOrb=hospital.GetComponentsInChildren<CollectibleItem2>().First(p=>p.itemId=="orbe");Near(player,hospitalOrb);
        Check(hospitalOrb.TryCollectByProximity(inventory,2f)&&OrbCount()==3,"El orbe del hospital conserva su recogida");
        var desertStand=desert.GetComponentsInChildren<TribalSpearThrowerAI>().First(t=>!t.esGuardiaAtalaya).transform.position;
        View(desertStand+Vector3.up*1.7f,desertStand+new Vector3(8f,2f,18f),"04_Desierto_Horizonte");
        var desertOrb=desert.GetComponentsInChildren<CollectibleItem2>().First(p=>p.itemId=="orbe");Near(player,desertOrb);Check(!desertOrb.TryCollectByProximity(inventory,2f),"El orbe del desierto conserva su huida inicial");yield return 4.5f;
        Check(desert.GetComponentInChildren<DesertOrbChase>().IsRunning&&Mathf.Approximately(Time.timeScale,1f),"La introduccion del desierto devuelve el control y activa el circuito");Near(player,desertOrb);
        Check(desertOrb.TryCollectByProximity(inventory,2f)&&OrbCount()==4,"El orbe movil del desierto se puede capturar");
        View(city.transform.position+new Vector3(24f,2f,-70f),city.transform.position+new Vector3(24f,2.2f,-30f),"05_Ciudad_Horizonte");
        foreach(var zombie in Object.FindObjectsByType<CityZombieFlocking>())zombie.gameObject.SetActive(false);
        var challenge=city.GetComponentInChildren<CityOrbChallenge>();
        for(int attempt=1;attempt<=4;attempt++)
        {
            Near(player,challenge.pickup);yield return .15f;Check(challenge.Captures==attempt&&challenge.IsEscaping&&OrbCount()==4,"Huida de ciudad "+attempt+" mantiene el desafio sin regalar el orbe");
            Move(player,city.transform.position+new Vector3(0f,.1f,-8f));Time.timeScale=4f;deadline=EditorApplication.timeSinceStartup+20f;
            while(challenge.IsEscaping&&EditorApplication.timeSinceStartup<deadline)yield return .1f;Time.timeScale=1f;Check(!challenge.IsEscaping,"El orbe llega de forma continua a su destino "+attempt);yield return .5f;
        }
        Near(player,challenge.pickup);yield return .3f;Check(challenge.ReadyForFinalPickup&&OrbCount()==4,"Al final de la ciudad espera la E y no se recoge automaticamente");
        File.WriteAllText("Temp/FinalGameCityE.awaiting","READY_FOR_REAL_E_KEY");deadline=EditorApplication.timeSinceStartup+120f;
        while(!challenge.Completed&&EditorApplication.timeSinceStartup<deadline)yield return .1f;File.Delete("Temp/FinalGameCityE.awaiting");Check(OrbCount()==5&&challenge.Completed,"La E real obtiene la quinta orbe, sin duplicarla");yield return .2f;
        var backrooms=Object.FindAnyObjectByType<BackroomsLevel>();
        foreach(var anchor in backrooms.keyLocations)
        {
            var key=anchor.GetComponent<CollectibleItem2>();Vector3 target=key.GetComponent<Collider>().bounds.center;
            BackroomsValidation.Move(player,new Vector3(target.x-1.3f,backrooms.transform.position.y+.125f,target.z-.7f),target);yield return .2f;Invoke(key,"TryCollect");yield return .15f;
        }
        foreach(var gate in backrooms.doors)
        {BackroomsValidation.Move(player,gate.transform.position+new Vector3(-1.4f,.125f,0f),gate.transform.TransformPoint(gate.interactionPoint));yield return .2f;Check(gate.TryUnlock(inventory),"Llave exclusiva abre puerta de Backrooms: "+gate.keyName);yield return 1.3f;}
        BackroomsValidation.Move(player,backrooms.orb.transform.position+new Vector3(-1.35f,-1.025f,0f),backrooms.orb.transform.position);yield return .2f;Invoke(backrooms.orb,"TryCollect");
        Check(OrbCount()==6,"El nuevo puzzle de tres cerraduras entrega la sexta orbe");
        var ship=Object.FindAnyObjectByType<ShipEngine>();var console=Object.FindAnyObjectByType<ShipConsole>();CollectibleItem2.ClearPlayerInteraction();
        Move(player,new Vector3(-2f,3.6f,4f));
        for(int i=0;i<5;i++){inventory.EquiparObjeto("orbe");Invoke(ship,"IntentarDepositarOrbe");}
        Invoke(console,"InteractuarConConsola");Check(ship.orbesDepositados==5&&!ship.navePreparada,"Cinco orbes no habilitan la consola");
        ship.navePreparada=true;ship.IniciarDespegue();yield return .1f;
        Check(!(bool)typeof(ShipEngine).GetField("despegando",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(ship),"La proteccion del motor impide despegar con cinco orbes");ship.navePreparada=false;
        inventory.EquiparObjeto("orbe");Invoke(ship,"IntentarDepositarOrbe");Invoke(console,"InteractuarConConsola");
        Check(ship.orbesDepositados==6&&ship.navePreparada&&OrbCount()==0,"Depositar las seis permite preparar la nave");
        ship.IniciarDespegue();yield return .6f;var launch=Object.FindAnyObjectByType<RocketLaunchCamera>();
        Check(launch!=null&&launch.GetComponent<Camera>().enabled&&Object.FindAnyObjectByType<WorldRegionEnvironment>()!=null,"Despegue con camara cinematica y superficie planetaria activa");Capture(launch.GetComponent<Camera>(),"06_Despegue_Plataforma");yield return 2.6f;Capture(launch.GetComponent<Camera>(),"07_Despegue_Planeta");
        deadline=EditorApplication.timeSinceStartup+15f;while(SceneManager.GetActiveScene().name!=SceneNames.PrincipalMenu&&EditorApplication.timeSinceStartup<deadline)yield return .2f;
        Check(SceneManager.GetActiveScene().name==SceneNames.PrincipalMenu,"La secuencia final regresa al menu principal");yield return 1f;
        var menu=Object.FindAnyObjectByType<MainMenuController>();Check(menu!=null,"Controlador del menu principal disponible");menu.AbrirConfiguracion();yield return .2f;menu.VolverAlMenu();menu.AbrirPersonalizar();yield return .5f;menu.VolverAlMenu();
        Check(Object.FindObjectsByType<AudioListener>().Count(l=>l.enabled&&l.gameObject.activeInHierarchy)==1,"El menu mantiene un unico AudioListener activo");
        foreach(var cam in Object.FindObjectsByType<Camera>())report.AppendLine("MENU_CAMERA "+cam.name+" enabled="+cam.enabled+" target="+(cam.targetTexture!=null));
        var start=Object.FindObjectsByType<Button>(FindObjectsInactive.Include).First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentMethodName(i)=="IniciarJuego"));start.onClick.Invoke();
        deadline=EditorApplication.timeSinceStartup+20f;while(SceneManager.GetActiveScene().name!="Level_Tutorial"&&EditorApplication.timeSinceStartup<deadline)yield return .2f;
        Check(SceneManager.GetActiveScene().name=="Level_Tutorial","El boton Jugar conserva la carga del tutorial");yield return 1f;
        Check(Object.FindAnyObjectByType<Level01Tutorial>()!=null&&PlayerInventory2.Instance!=null&&Object.FindObjectsByType<PortalTeleport>().All(p=>p.puertaOrigen!=null&&p.puertaDestino!=null),"Tutorial, inventario y portales inicializan correctamente");
        Check(LevelManager.Instance.NextSceneName==SceneNames.IntroLanding,"La salida del tutorial apunta al aterrizaje");LevelManager.Instance.CompleteLevel();
        deadline=EditorApplication.timeSinceStartup+10f;while(Object.FindAnyObjectByType<LandingIntroController>()==null&&EditorApplication.timeSinceStartup<deadline)yield return .1f;
        Check(Object.FindAnyObjectByType<LandingIntroController>()!=null,"El flujo del tutorial inicia la introduccion");yield return 3f;
        var introCamera=Object.FindObjectsByType<Camera>().FirstOrDefault(c=>c.name=="Camara_Aterrizaje");Check(introCamera!=null&&introCamera.enabled,"Camara de aterrizaje activa");Capture(introCamera,"08_Aterrizaje_Aproximacion");yield return 6f;Capture(introCamera,"09_Aterrizaje_Superficie");
        Check(Object.FindAnyObjectByType<EmergencyLandingFx>()!=null,"Aterrizaje con propulsores, alerta y polvo de impacto");
        deadline=EditorApplication.timeSinceStartup+25f;while(SceneManager.GetActiveScene().name!=SceneNames.LevelMain&&EditorApplication.timeSinceStartup<deadline)yield return .2f;
        Check(SceneManager.GetActiveScene().name==SceneNames.LevelMain,"La introduccion termina en una partida nueva de Level_Main");yield return 1f;
        Check(Object.FindAnyObjectByType<ShipEngine>().orbesNecesarios==6&&OrbCount()==0&&Object.FindObjectsByType<CollectibleItem2>().Count(p=>p.itemId=="orbe")==6,"La partida nueva conserva las seis orbes y comienza con inventario limpio");
        Check(errors.Count==0,"Flujo completo sin errores ni excepciones de ejecucion");
        report.AppendLine("Los viajes de prueba usan recolocacion del jugador para verificar las recogidas; la E se pulso realmente en campamento y final de ciudad. Se descartan todos los cambios de Play Mode.");
    }
}
#endif
