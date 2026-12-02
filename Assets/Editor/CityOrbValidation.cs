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
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

/// <summary>Play Mode checks in a disposable copy of the current city and its real inventory pickup.</summary>
[InitializeOnLoad]
public static class CityOrbValidation
{
    const string Flag="CityOrbValidation.Active",Fixture="Assets/Editor/CityOrbCheck.unity";
    static IEnumerator routine;static float resumeAt;static StringBuilder report;static int checks;
    static CityOrbValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Tick()
    {
        if(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&File.Exists("Temp/CityOrbValidation.request"))
        {File.Delete("Temp/CityOrbValidation.request");try{Prepare();}catch(Exception ex){File.WriteAllText("Temp/CityOrbValidation.result.txt",ex.ToString());}}
        if(routine==null||!EditorApplication.isPlaying||Time.time<resumeAt)return;
        try{if(!routine.MoveNext()){Finish();return;}resumeAt=Time.time+(routine.Current is float seconds?seconds:0f);}
        catch(Exception ex){report.AppendLine("FAIL: "+ex);Finish();}
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){checks=0;report=new StringBuilder("CITY_ORB_PLAYMODE_VALIDATION\n");routine=Run();resumeAt=0f;}
        if(state==PlayModeStateChange.EnteredEditMode)
        {SessionState.SetBool(Flag,false);EditorSceneManager.OpenScene(SessionState.GetString("CityOrbValidation.Main","Assets/Scenes/Level_Main.unity"));AssetDatabase.DeleteAsset(Fixture);}
    }
    [MenuItem("Tools/CGVCM/CityLevel/Validar orbe de cinco capturas")]
    static void Prepare()
    {
        var main=SceneManager.GetActiveScene();var city=main.GetRootGameObjects().First(g=>g.name=="CityLevel");
        if(city.GetComponentInChildren<CityOrbChallenge>()==null)throw new InvalidOperationException("Configurar primero el orbe.");
        EditorSceneManager.SaveScene(main);SessionState.SetString("CityOrbValidation.Main",main.path);
        var work=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(work);
        var clone=Object.Instantiate(city);clone.name="CityLevel";
        foreach(var ai in clone.GetComponentsInChildren<CityZombieFlocking>(true))ai.player=null;
        foreach(var car in clone.GetComponentsInChildren<CityCarAlarm>(true))car.player=null;
        clone.GetComponentInChildren<CityZombieTerritory>().player=null;
        var player=new GameObject("Player_Orb_Validation");player.tag="Player";player.transform.position=city.transform.TransformPoint(new Vector3(0f,.2f,-95f));
        var cc=player.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.4f;cc.center=Vector3.up*.9f;
        var stats=player.AddComponent<PlayerStats>();stats.maxHealth=5000f;player.AddComponent<PlayerMovement>();
        var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.transform.SetParent(player.transform,false);camera.transform.localPosition=new Vector3(0f,1.5f,.1f);
        camera.tag="MainCamera";camera.fieldOfView=65f;camera.farClipPlane=450f;camera.gameObject.AddComponent<AudioListener>();
        camera.gameObject.AddComponent<MouseLook>().playerBody=player.transform;player.AddComponent<PlayerInventory2>();
        var sun=new GameObject("ValidationSun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.1f;sun.transform.rotation=Quaternion.Euler(48f,-25f,0f);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.5f,.52f,.53f);
        EditorSceneManager.SaveScene(work,Fixture);EditorSceneManager.OpenScene(Fixture,OpenSceneMode.Single);SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    static void Check(bool condition,string message)
    {if(!condition)throw new Exception(message);report.AppendLine("PASS "+(++checks)+": "+message);File.WriteAllText("Temp/CityOrbValidation.progress.txt",report.ToString());}
    static void Finish()
    {
        routine=null;Time.timeScale=1f;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        report.AppendLine("Checks passed: "+checks);if(!report.ToString().Contains("FAIL:"))report.AppendLine("CITY_ORB_PLAYMODE_OK");
        File.WriteAllText("Temp/CityOrbValidation.result.txt",report.ToString());File.WriteAllText("Documentation/CityLevel/Orbe_Validacion_PlayMode.txt",report.ToString());EditorApplication.isPlaying=false;
    }
    static void MovePlayer(GameObject player,Vector3 position)
    {var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=position;cc.enabled=true;Physics.SyncTransforms();}
    static Vector3 Near(Vector3 orb)=>orb+new Vector3(0f,-1.15f,-1.3f);
    static int Count(PlayerInventory2 inventory)=>inventory.mochila.TryGetValue("orbe",out int count)?count:0;
    static IEnumerator Run()
    {
        yield return .8f;
        var city=GameObject.Find("CityLevel");Vector3 origin=city.transform.position;
        var challenge=city.GetComponentInChildren<CityOrbChallenge>();var pickup=challenge.pickup;
        var player=GameObject.Find("Player_Orb_Validation");var inventory=player.GetComponent<PlayerInventory2>();var movement=player.GetComponent<PlayerMovement>();
        var camera=player.GetComponentInChildren<Camera>();var look=camera.GetComponent<MouseLook>();look.mouseSensitivity=0f;
        var enemies=city.GetComponentsInChildren<CityZombieFlocking>();
        foreach(var enemy in enemies){enemy.player=player.transform;enemy.ReturnToWandering();enemy.gameObject.SetActive(false);}
        var probe=enemies[0];Vector3 savedProbe=probe.transform.position;Quaternion savedRotation=probe.transform.rotation;
        Vector3[] starts={new Vector3(24f,.1f,-55f),new Vector3(24f,.1f,-35f),new Vector3(-55f,.1f,-24f),new Vector3(-35f,.1f,-24f)};
        Vector3[] directions={Vector3.forward,Vector3.back,Vector3.right,Vector3.left};
        for(int d=0;d<directions.Length;d++)
        {
            probe.ReturnToWandering();probe.gameObject.SetActive(true);
            var body=probe.GetComponent<Rigidbody>();body.position=origin+starts[d];body.rotation=Quaternion.LookRotation(-directions[d]);probe.transform.SetPositionAndRotation(body.position,body.rotation);probe.ResetMotion();
            probe.GetComponentInChildren<Animator>().transform.localRotation=Quaternion.Euler(0f,180f,0f);
            MovePlayer(player,body.position+directions[d]*23f);Physics.SyncTransforms();
            CityNoise.Emit(probe.transform.position,34f,CityNoise.Kind.Running,player.transform);body.angularVelocity=Vector3.up*6f;
            yield return .65f;
            Vector3 travel=body.linearVelocity;travel.y=0f;
            Check(travel.magnitude>.5f,"Zombi avanza en prueba cardinal "+d);
            Check(Vector3.Dot(probe.VisualForward,travel.normalized)>.98f,"Cabeza y cuerpo visibles miran hacia su desplazamiento real "+d);
            Check(probe.HasPlayerTarget,"La correccion de orientacion conserva la persecucion "+d);
            if(d==0)CaptureZombie(probe);
            probe.gameObject.SetActive(false);
        }
        probe.transform.SetPositionAndRotation(savedProbe,savedRotation);
        probe.GetComponent<Rigidbody>().position=savedProbe;probe.GetComponent<Rigidbody>().rotation=savedRotation;
        foreach(var enemy in enemies){enemy.ReturnToWandering();enemy.gameObject.SetActive(true);}
        MovePlayer(player,origin+new Vector3(0f,.2f,-95f));yield return .2f;
        Check(challenge.requiredCaptures==5&&challenge.corners.Length==4&&challenge.Captures==0,"Quinta llegada configurada para obtener el orbe");
        Check(typeof(CityOrbChallenge).GetMethod("OnGUI",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)==null,"No existe el contador ni el indicador de distancia en pantalla");
        Check(Vector2.Distance(new Vector2(challenge.OrbPosition.x,challenge.OrbPosition.z),new Vector2(origin.x,origin.z))<.1f,"Orbe colocado en el centro");
        Check(pickup.itemId=="orbe"&&pickup.ExternalInteractionControlled&&pickup.ExternalMotionControlled,"Se conserva el item comun del inventario");
        Check(challenge.EnergyWake!=null&&challenge.GroundTrace!=null&&challenge.EnergyWake.sharedMaterial.shader.isSupported,"Estela y rastro con material valido");
        inventory.TryAdd("orbe");inventory.TryAdd("orbe");int initial=Count(inventory);
        Vector3 target=challenge.OrbPosition;MovePlayer(player,Near(target));
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.layer=3;wall.transform.position=target+new Vector3(0f,-.2f,-.65f);wall.transform.localScale=new Vector3(3f,2f,.2f);Physics.SyncTransforms();
        yield return .2f;Check(challenge.Captures==0,"El orbe no reacciona a traves de una pared");
        wall.GetComponent<Collider>().enabled=false;Physics.SyncTransforms();Time.timeScale=0f;
        Check(!pickup.TryCollectByProximity(inventory,2f)&&challenge.Captures==0,"El juego pausado no cuenta un intento");
        MovePlayer(player,origin+new Vector3(0f,.15f,-8f));Time.timeScale=1f;Object.Destroy(wall);yield return .1f;
        var visited=new HashSet<Transform>();float previousSpeed=float.PositiveInfinity;
        for(int attempt=1;attempt<=4;attempt++)
        {
            target=challenge.OrbPosition;MovePlayer(player,Near(target));player.transform.rotation=Quaternion.Euler(0f,180f,0f);
            Vector3 cameraPosition=camera.transform.localPosition;float fov=camera.fieldOfView;float clock=Time.time;
            Vector3[] enemyStarts=enemies.Select(a=>a.transform.position).ToArray();yield return .15f;
            Check(challenge.Captures==attempt,"Acercamiento "+attempt+" procesado sin pulsar E");
            Check(movement.enabled&&look.enabled&&Mathf.Approximately(Time.timeScale,1f)&&Time.time>clock,"Intento "+attempt+" no bloquea controles ni pausa el juego");
            Check(Vector3.Distance(camera.transform.localPosition,cameraPosition)<.001f&&Mathf.Approximately(camera.fieldOfView,fov),"Intento "+attempt+" conserva camara y FOV");
            Check(enemies.Where((a,i)=>Vector3.Distance(a.transform.position,enemyStarts[i])>.005f).Any(),"Zombis siguen moviendose durante el intento "+attempt);
            if(attempt<5)
            {
                Check(challenge.IsEscaping&&!challenge.Completed&&Count(inventory)==initial,"El orbe inicia una huida visible sin entregarse "+attempt);
                float firstMove=Vector3.Distance(target,challenge.OrbPosition);
                Check(firstMove>.05f&&firstMove<8f,"Huida "+attempt+" avanza de forma gradual, sin teletransporte");
                Check(challenge.EnergyWake.emitting&&challenge.GroundTrace.positionCount>=2,"Huida "+attempt+" deja estela y rastro en tiempo real");
                Check(challenge.CurrentEscapeSpeed<=previousSpeed,"El orbe reduce su impulso entre huidas");previousSpeed=challenge.CurrentEscapeSpeed;
                Check(challenge.ThoughtCount==1,"Solo se realiza una observacion del personaje, sin instrucciones ni cifras");
                Vector3[] route=challenge.FlightRoute;
                Check(route.Length>=2&&Enumerable.Range(1,route.Length-1).All(i=>CityOrbRoutePlanner.Clear(route[i-1],route[i],1<<3)),"Ruta de huida "+attempt+" libre de edificios y obstaculos");
                MovePlayer(player,Near(challenge.OrbPosition));pickup.TryCollectByProximity(inventory,2f);
                Check(challenge.Captures==attempt,"Alcanzarlo durante la huida no multiplica los intentos");
                MovePlayer(player,origin+new Vector3(0f,.15f,-8f));
                if(attempt==2)MovePlayer(player,origin+new Vector3(150f,.2f,0f));
                float deadline=Time.time+60f;Vector3 previous=challenge.OrbPosition;float before=Time.time;bool continuous=true;
                // Speed up only the test's waiting period; captures above were checked at normal time.
                Time.timeScale=4f;
                while(challenge.IsEscaping&&Time.time<deadline)
                {
                    yield return .2f;
                    float elapsed=Time.time-before;float moved=Vector3.Distance(previous,challenge.OrbPosition);
                    if(moved>challenge.CurrentEscapeSpeed*elapsed+.35f)continuous=false;
                    previous=challenge.OrbPosition;before=Time.time;
                    if(attempt==1&&Time.time-clock>.4f&&Time.time-clock<1f)CaptureFlight(challenge,origin);
                }
                Time.timeScale=1f;
                Check(!challenge.IsEscaping&&continuous,"Huida "+attempt+" llega mediante movimiento continuo a la esquina");
                Transform reached=challenge.corners.FirstOrDefault(c=>Vector3.Distance(c.position,challenge.OrbPosition)<.02f);
                Check(reached!=null&&visited.Add(reached),"Destino "+attempt+" es una esquina distinta");
                int trailCount=challenge.GroundTrace.positionCount;yield return .5f;
                Check(trailCount>15&&challenge.GroundTrace.positionCount==trailCount&&!challenge.EnergyWake.emitting,"El rastro queda visible para seguirlo despues de la llegada");
                if(attempt==2)Check(challenge.Captures==2&&!challenge.Completed,"Salir del nivel conserva el avance y permite que el orbe termine su trayecto");
                MovePlayer(player,origin+new Vector3(0f,.15f,-8f));
            }
        }
        foreach(var enemy in enemies)enemy.gameObject.SetActive(false);
        MovePlayer(player,Near(challenge.OrbPosition));player.transform.rotation=Quaternion.identity;yield return .5f;
        Check(challenge.ReadyForFinalPickup&&!challenge.Completed&&challenge.Captures==4&&Count(inventory)==initial,"La quinta llegada mantiene el orbe quieto y no lo entrega automaticamente");
        Check(!pickup.ExternalInteractionControlled&&!pickup.ProximityCollectionAllowed&&CollectibleItem2.HasFocusedPickup,"Solo al final se habilita el enfoque para recoger con E");
        Check(!pickup.TryCollectByProximity(inventory,2f)&&Count(inventory)==initial,"La recogida por proximidad no puede saltarse la E final");
        File.WriteAllText("Temp/CityOrbFinalE.awaiting","READY_FOR_REAL_E_KEY");
        float keyDeadline=Time.realtimeSinceStartup+90f;
        while(!challenge.Completed&&Time.realtimeSinceStartup<keyDeadline)yield return .1f;
        File.Delete("Temp/CityOrbFinalE.awaiting");
        Check(challenge.Completed&&challenge.Captures==5&&Count(inventory)==initial+1,"La pulsacion real de E obtiene exactamente un orbe al final");
        foreach(var enemy in enemies)enemy.gameObject.SetActive(true);
        yield return .2f;
        Check(city.GetComponentInChildren<CityOrbChallenge>()==null&&city.GetComponentsInChildren<CityZombieFlocking>().Length==72,"Solo desaparece el orbe obtenido; los 72 zombis permanecen");
        Check(!pickup.TryCollectByProximity(inventory,2f)&&Count(inventory)==initial+1,"La recompensa no puede duplicarse");
        var normal=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Inventory/Orbe.prefab"));
        var normalPickup=normal.GetComponentInChildren<CollectibleItem2>();Physics.SyncTransforms();
        Vector3 normalCenter=origin+new Vector3(0f,1.3f,0f);normal.transform.position+=normalCenter-normalPickup.GetComponent<Collider>().bounds.center;normalPickup.ResumeIdleMotion();Physics.SyncTransforms();
        MovePlayer(player,Near(normalCenter));player.transform.rotation=Quaternion.identity;yield return .18f;
        Check(!normalPickup.IsCollected&&!normalPickup.ExternalInteractionControlled&&Count(inventory)==initial+1,"Los orbes de los otros niveles siguen necesitando E");
        normalPickup.CollectionAttempt=_=>false;Check(!normalPickup.TryCollectByProximity(inventory,2f),"Se conserva el hook de recogida de los otros desafios");
        normalPickup.CollectionAttempt=null;Check(normalPickup.TryCollectByProximity(inventory,2f)&&Count(inventory)==initial+2,"El inventario comun sigue funcionando");
        report.AppendLine("Prueba en copia temporal. Se vuelve a Level_Main sin guardar cambios de juego.");
    }
    static void CaptureFlight(CityOrbChallenge challenge,Vector3 origin)
    {
        var observer=new GameObject("EvidenceCamera").AddComponent<Camera>();observer.transform.position=origin+new Vector3(6f,4f,-8f);
        observer.transform.LookAt(challenge.OrbPosition);observer.fieldOfView=60f;observer.farClipPlane=300f;
        var rt=new RenderTexture(1600,900,24);observer.targetTexture=rt;observer.Render();var old=RenderTexture.active;RenderTexture.active=rt;
        var texture=new Texture2D(1600,900,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1600,900),0,0);texture.Apply();
        File.WriteAllBytes("Documentation/CityLevel/Orbe_Huida_Visible.png",texture.EncodeToPNG());observer.targetTexture=null;RenderTexture.active=old;
        Object.Destroy(texture);rt.Release();Object.Destroy(rt);Object.Destroy(observer.gameObject);
    }
    static void CaptureZombie(CityZombieFlocking zombie)
    {
        var observer=new GameObject("FacingEvidenceCamera").AddComponent<Camera>();
        observer.transform.position=zombie.transform.position+zombie.VisualForward*3.5f+Vector3.up*1.1f;
        observer.transform.LookAt(zombie.transform.position+Vector3.up);observer.fieldOfView=38f;
        var rt=new RenderTexture(700,700,24);observer.targetTexture=rt;observer.Render();var old=RenderTexture.active;RenderTexture.active=rt;
        var texture=new Texture2D(700,700,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,700,700),0,0);texture.Apply();
        File.WriteAllBytes("Documentation/CityLevel/Zombi_Orientacion_Corregida.png",texture.EncodeToPNG());
        observer.targetTexture=null;RenderTexture.active=old;Object.Destroy(texture);rt.Release();Object.Destroy(rt);Object.Destroy(observer.gameObject);
    }
}
#endif
