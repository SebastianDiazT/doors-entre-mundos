#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

/// <summary>Inspect the actual rock-world navigation without rebuilding the user's level.</summary>
[InitializeOnLoad]
public static class RocksRobotValidation
{
    const string Fixture="Assets/Editor/RocksRobotCheck.unity",Flag="RocksRobotValidation.Active";
    static IEnumerator routine;static float resumeAt;static int checks;static StringBuilder validation;
    static RocksRobotValidation(){EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=Changed;}
    static void Poll()
    {
        if(routine!=null&&EditorApplication.isPlaying&&Time.time>=resumeAt)
        {
            try{if(!routine.MoveNext()){Finish();return;}resumeAt=Time.time+(routine.Current is float seconds?seconds:0f);}
            catch(Exception ex){validation.AppendLine("FAIL: "+ex);Finish();}return;
        }
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists("Temp/RocksRobot.request"))return;
        string action=File.ReadAllText("Temp/RocksRobot.request").Trim();File.Delete("Temp/RocksRobot.request");
        try {if(action=="survey")Survey();else if(action=="apply")Apply();else if(action=="validate")Prepare();}
        catch(Exception ex){File.WriteAllText("Temp/RocksRobot.result.txt",ex.ToString());Debug.LogException(ex);}
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){checks=0;validation=new StringBuilder("ROCKS_ROBOT_PLAYMODE_VALIDATION\n");resumeAt=0f;routine=Run();}
        if(state==PlayModeStateChange.EnteredEditMode)
        {SessionState.SetBool(Flag,false);EditorSceneManager.OpenScene(SessionState.GetString("RocksRobotValidation.Main","Assets/Scenes/Level_Main.unity"));AssetDatabase.DeleteAsset(Fixture);}
    }
    static void Prepare()
    {
        var main=SceneManager.GetActiveScene();EditorSceneManager.SaveScene(main);SessionState.SetString("RocksRobotValidation.Main",main.path);
        var rocks=main.GetRootGameObjects().First(g=>g.name=="RocksLevel");var robot=Object.FindAnyObjectByType<PatrollingEnemyAI>();
        var desert=main.GetRootGameObjects().First(g=>g.name=="DesertLevel").GetComponentInChildren<Unity.AI.Navigation.NavMeshSurface>();
        var work=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(work);
        Object.Instantiate(rocks).name="RocksLevel";var clone=Object.Instantiate(robot.gameObject);clone.name="Robot_Validation";clone.GetComponent<PatrollingEnemyAI>().jugador=null;
        // Keep the actual desert mesh loaded too: this exercises the original overlap failure.
        var other=new GameObject("DesertNavigation_Validation");other.transform.SetPositionAndRotation(desert.transform.position,desert.transform.rotation);
        var surface=other.AddComponent<Unity.AI.Navigation.NavMeshSurface>();surface.agentTypeID=desert.agentTypeID;surface.navMeshData=desert.navMeshData;surface.AddData();
        foreach(var portal in Object.FindObjectsByType<PortalTeleport>(FindObjectsSortMode.None).Where(p=>p.gameObject.scene==work))portal.enabled=false;
        var player=new GameObject("Player_Robot_Validation");player.tag="Player";player.transform.position=robot.transform.position+Vector3.back*40f;
        var cc=player.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.3f;cc.center=Vector3.up*.9f;
        player.AddComponent<PlayerStats>();player.AddComponent<PlayerMovement>();
        var camera=new GameObject("ValidationCamera").AddComponent<Camera>();camera.gameObject.AddComponent<AudioListener>();
        camera.transform.position=robot.transform.position+new Vector3(0f,22f,-17f);camera.transform.LookAt(robot.transform.position);camera.farClipPlane=250f;
        var sun=new GameObject("ValidationSun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.1f;sun.transform.rotation=Quaternion.Euler(48f,-25f,0f);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.5f,.52f,.53f);
        EditorSceneManager.SaveScene(work,Fixture);EditorSceneManager.OpenScene(Fixture,OpenSceneMode.Single);SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    static void Check(bool ok,string message)
    {if(!ok)throw new Exception(message);validation.AppendLine("PASS "+(++checks)+": "+message);File.WriteAllText("Temp/RocksRobotValidation.progress.txt",validation.ToString());}
    static void Finish()
    {
        routine=null;Time.timeScale=1f;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        validation.AppendLine("Checks passed: "+checks);if(!validation.ToString().Contains("FAIL:"))validation.AppendLine("ROCKS_ROBOT_PLAYMODE_OK");
        Directory.CreateDirectory("Documentation/RocksLevel");File.WriteAllText("Documentation/RocksLevel/Robot_Validacion_PlayMode.txt",validation.ToString());
        File.WriteAllText("Temp/RocksRobotValidation.result.txt",validation.ToString());EditorApplication.isPlaying=false;
    }
    static void Move(GameObject player,Vector3 position)
    {var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=position+Vector3.up*.05f;cc.enabled=true;Physics.SyncTransforms();}
    static void Set(PatrollingEnemyAI robot,string field,object value)=>typeof(PatrollingEnemyAI).GetField(field,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(robot,value);
    static bool Waiting(PatrollingEnemyAI robot)=>(bool)typeof(PatrollingEnemyAI).GetField("esperandoEnPunto",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(robot);
    static int[] Grid(Vector3 start,NavMeshQueryFilter filter)
    {
        int complete=0,partial=0;var path=new NavMeshPath();
        for(int x=-20;x<=20;x+=4)for(int z=-20;z<=20;z+=4)
        {
            if(!NavMesh.SamplePosition(start+new Vector3(x,0f,z),out NavMeshHit to,2f,filter))continue;
            if(NavMesh.CalculatePath(start,to.position,filter,path))
            {if(path.status==NavMeshPathStatus.PathComplete)complete++;else if(path.status==NavMeshPathStatus.PathPartial)partial++;}
        }
        return new[]{complete,partial};
    }
    static IEnumerator Run()
    {
        yield return .8f;
        var robot=Object.FindAnyObjectByType<PatrollingEnemyAI>();var agent=robot.GetComponent<NavMeshAgent>();
        var player=GameObject.Find("Player_Robot_Validation");player.GetComponent<PlayerMovement>().enabled=false;robot.jugador=player.transform;robot.cooldownAtaque=999f;
        robot.enabled=false;agent.ResetPath();Check(agent.isOnNavMesh,"El robot se inicia sobre su NavMesh real");
        Vector3 home=agent.nextPosition;var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
        var grid=Grid(home,filter);var desert=GameObject.Find("DesertNavigation_Validation").GetComponent<Unity.AI.Navigation.NavMeshSurface>();
        desert.RemoveData();var isolated=Grid(home,filter);desert.AddData();
        Check(grid.SequenceEqual(isolated),"Cargar el NavMesh del desierto ya no fragmenta las rutas del robot");
        Check(grid[0]>100,"Mas de 100 destinos cercanos conectados en RocksLevel: "+grid[0]+" completos, "+grid[1]+" parciales");
        var targets=new List<Vector3>();var path=new NavMeshPath();
        foreach(var offset in new[]{new Vector3(0f,0f,8f),new Vector3(8f,0f,0f),new Vector3(4f,0f,-12f),new Vector3(12f,0f,-8f)})
        {
            if(NavMesh.SamplePosition(home+offset,out NavMeshHit target,2f,filter)&&agent.CalculatePath(target.position,path)&&path.status==NavMeshPathStatus.PathComplete&&
               !Physics.Linecast(robot.cabeza.position,target.position+Vector3.up*.8f,robot.capaObstaculos,QueryTriggerInteraction.Ignore))targets.Add(target.position);
        }
        Check(targets.Count>=3,"Existen varios objetivos visibles con rutas alrededor de las rocas");
        foreach(var target in targets)
        {
            robot.InterruptForStun();agent.Warp(home);Move(player,target);robot.cabeza.rotation=Quaternion.LookRotation(player.transform.position-robot.cabeza.position);
            robot.enabled=true;Check(robot.PuedeVerAlJugador(),"Vision real detecta objetivo "+target.ToString("F1"));yield return 1f;
            Check(robot.estadoActual==PatrollingEnemyAI.EstadoEnemigo.Persiguiendo&&!agent.isStopped,"Deteccion cambia a persecucion activa");
            Check(Vector3.Distance(robot.transform.position,home)>1f&&agent.velocity.magnitude>.1f,"El robot avanza tras detectar, conservando la ruta");
            Check(agent.pathStatus==NavMeshPathStatus.PathComplete,"La ruta de persecucion sigue completa con ambos niveles cargados");robot.enabled=false;
        }
        robot.InterruptForStun();agent.Warp(home);Move(player,home+Vector3.back*50f);
        Set(robot,"tieneDestino",true);Set(robot,"puntoFinalRuta",home);Set(robot,"destinoSolicitado",home);robot.enabled=true;yield return .15f;
        Check(Waiting(robot)&&agent.isStopped,"La patrulla conserva su pausa de escaneo");
        Move(player,targets[0]);robot.cabeza.rotation=Quaternion.LookRotation(player.transform.position-robot.cabeza.position);yield return .25f;
        Check(!Waiting(robot)&&!agent.isStopped&&robot.estadoActual==PatrollingEnemyAI.EstadoEnemigo.Persiguiendo,"Detectar al jugador cancela la pausa y reanuda la marcha");yield return .65f;
        Check(Vector3.Distance(robot.transform.position,home)>1f,"El escaneo cancelado no vuelve a detener la persecucion");
        var replacement=new GameObject("Replacement_Player_Validation");replacement.tag="Player";replacement.transform.position=targets[1];player.SetActive(false);yield return .7f;
        Check(robot.jugador==replacement.transform,"El robot recupera la referencia cuando se reemplaza al jugador");
        replacement.SetActive(false);player.SetActive(true);Move(player,targets[0]);yield return .7f;Object.Destroy(replacement);
        Check(robot.jugador==player.transform,"La referencia al jugador activo se vuelve a actualizar");
        robot.enabled=false;robot.InterruptForStun();agent.Warp(home);Move(player,targets[0]);robot.cabeza.rotation=Quaternion.LookRotation(player.transform.position-robot.cabeza.position);robot.enabled=true;yield return .15f;
        Vector3 before=robot.transform.position;agent.ResetPath();yield return .9f;
        Check(agent.hasPath&&Vector3.Distance(robot.transform.position,before)>.4f,"Una ruta perdida se reconstruye sin dejar al robot quieto");
        robot.enabled=false;robot.InterruptForStun();agent.Warp(home);Move(player,targets[0]);robot.cabeza.rotation=Quaternion.LookRotation(player.transform.position-robot.cabeza.position);robot.enabled=true;yield return .15f;
        var stun=robot.GetComponent<EnemyStun>();stun.Apply(1.2f);before=robot.transform.position;yield return .5f;
        Check(stun.IsStunned&&Vector3.Distance(before,robot.transform.position)<.05f,"El aturdimiento conserva la inmovilizacion del robot");yield return 1.1f;
        Check(!stun.IsStunned&&agent.isOnNavMesh&&!agent.isStopped&&agent.velocity.magnitude>.1f,"Al terminar el aturdimiento vuelve a perseguir al jugador visible");
        // Real portal trigger: the robot investigates the last position instead of pathing to another level.
        Move(player,targets[0]);robot.cabeza.rotation=Quaternion.LookRotation(player.transform.position-robot.cabeza.position);yield return .2f;
        var portal=new GameObject("Portal_Validation");portal.transform.position=player.transform.position+Vector3.forward*1.5f;
        var trigger=portal.AddComponent<BoxCollider>();trigger.center=Vector3.up;trigger.size=new Vector3(3f,2.5f,.7f);trigger.isTrigger=true;
        portal.AddComponent<Rigidbody>().isKinematic=true;
        var door=new GameObject("Door_Validation").AddComponent<DoorScript.Door>();door.open=true;door.enabled=false;
        var exit=new GameObject("Exit_Validation");exit.transform.position=new Vector3(0f,0f,0f);
        var teleport=portal.AddComponent<PortalTeleport>();teleport.puertaOrigen=portal.transform;teleport.puertaDestino=exit.transform;teleport.scriptPuerta=door;
        bool investigated=false;Action onPortal=()=>investigated=robot.estadoActual==PatrollingEnemyAI.EstadoEnemigo.InvestigandoPortal;
        PortalTeleport.PlayerTeleported+=onPortal;Physics.SyncTransforms();player.GetComponent<CharacterController>().Move(Vector3.forward*1.5f);yield return .3f;PortalTeleport.PlayerTeleported-=onPortal;
        Check(Vector3.Distance(player.transform.position,home)>200f&&investigated,"Cruzar un portal real cambia la persecucion por investigacion de la ultima posicion");
        Check(Vector3.Distance(agent.destination,home)<50f,"El robot permanece en RocksLevel y no persigue a traves del portal");
        yield return 6f;
        Check(robot.estadoActual==PatrollingEnemyAI.EstadoEnemigo.Patrullando,"Tras investigar vuelve a patrullar sin quedar detenido");
        validation.AppendLine("Copia temporal de RocksLevel y su robot, con el NavMesh del desierto cargado. No se guardan cambios de juego.");
    }
    static void Survey()
    {
        var robot=Object.FindAnyObjectByType<PatrollingEnemyAI>();var agent=robot.GetComponent<NavMeshAgent>();
        var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
        var report=new StringBuilder("ROCKS_ROBOT_NAVIGATION_SURVEY\n");
        report.AppendLine("Robot: "+robot.transform.position.ToString("R")+" head="+robot.cabeza.position.ToString("R"));
        report.AppendLine("Player: "+robot.jugador.position.ToString("R")+" stop="+agent.stoppingDistance+" onMesh="+agent.isOnNavMesh);
        if(!NavMesh.SamplePosition(robot.transform.position,out NavMeshHit from,2f,filter))throw new Exception("Robot sin NavMesh cercano");
        report.AppendLine("Nearest mesh: "+from.position.ToString("R"));
        var path=new NavMeshPath();int complete=0,partial=0,invalid=0,missing=0;
        for(int x=-20;x<=20;x+=4)for(int z=-20;z<=20;z+=4)
        {
            Vector3 candidate=from.position+new Vector3(x,0f,z);
            if(!NavMesh.SamplePosition(candidate,out NavMeshHit to,2f,filter)){missing++;continue;}
            bool valid=NavMesh.CalculatePath(from.position,to.position,filter,path);
            if(valid&&path.status==NavMeshPathStatus.PathComplete)complete++;else if(valid&&path.status==NavMeshPathStatus.PathPartial)partial++;else invalid++;
            if(valid&&path.status==NavMeshPathStatus.PathComplete&&path.corners.Length>2)
                report.AppendLine("Detour candidate: "+to.position.ToString("R")+" corners="+path.corners.Length+" visible="+!Physics.Linecast(robot.cabeza.position,to.position+Vector3.up*.8f,robot.capaObstaculos,QueryTriggerInteraction.Ignore));
        }
        report.AppendLine("Grid complete="+complete+" partial="+partial+" invalid="+invalid+" missing="+missing);
        foreach(var surface in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsSortMode.None))
            report.AppendLine("Surface "+surface.name+" position="+surface.transform.position+" data="+AssetDatabase.GetAssetPath(surface.navMeshData)+" bounds="+surface.navMeshData.sourceBounds);
        foreach(var name in new[]{"RocksLevel","DesertLevel"})
        {var level=SceneManager.GetActiveScene().GetRootGameObjects().First(g=>g.name==name);report.AppendLine(name+" geometry bounds: "+LevelBounds(level));}
        var surfaces=Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsSortMode.None);
        try
        {
            foreach(var surface in surfaces)surface.RemoveData();
            foreach(var surface in surfaces)
            {
                surface.AddData();complete=partial=invalid=missing=0;
                if(NavMesh.SamplePosition(robot.transform.position,out from,2f,filter))
                {
                    for(int x=-20;x<=20;x+=4)for(int z=-20;z<=20;z+=4)
                    {
                        if(!NavMesh.SamplePosition(from.position+new Vector3(x,0f,z),out NavMeshHit to,2f,filter)){missing++;continue;}
                        bool valid=NavMesh.CalculatePath(from.position,to.position,filter,path);
                        if(valid&&path.status==NavMeshPathStatus.PathComplete)complete++;else if(valid&&path.status==NavMeshPathStatus.PathPartial)partial++;else invalid++;
                    }
                }
                else missing=121;
                report.AppendLine("Only "+surface.name+": complete="+complete+" partial="+partial+" invalid="+invalid+" missing="+missing);
                surface.RemoveData();
            }
        }
        finally{foreach(var surface in surfaces)surface.AddData();}
        foreach(var tribal in Object.FindObjectsByType<TribalSpearThrowerAI>(FindObjectsSortMode.None))
        {
            if(tribal.esGuardiaAtalaya){report.AppendLine("Desert guard: "+tribal.name+"; stationary tower role, no navigation required");continue;}
            var tribalAgent=tribal.GetComponent<NavMeshAgent>();
            var tribalFilter=new NavMeshQueryFilter{agentTypeID=tribalAgent.agentTypeID,areaMask=tribalAgent.areaMask};
            if(!NavMesh.SamplePosition(tribal.transform.position,out NavMeshHit start,1.5f,tribalFilter))throw new Exception("Patrullero del desierto sin NavMesh: "+tribal.name);
            var options=Grid(start.position,tribalFilter);if(options[0]<2)throw new Exception("Patrullero del desierto sin destinos conectados: "+tribal.name);
            report.AppendLine("Desert patrol: "+tribal.name+"; spawn on mesh, connected nearby destinations="+options[0]);
        }
        File.WriteAllText("Temp/RocksRobot.result.txt",report.ToString());
    }
    static Bounds LevelBounds(GameObject level)
    {
        var renderers=level.GetComponentsInChildren<Renderer>(true).Where(r=>!(r is ParticleSystemRenderer)&&!(r is LineRenderer)&&!(r is TrailRenderer)).ToArray();
        var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
        bounds.Expand(4f);return bounds;
    }
    static Dictionary<string,string> Snapshot(Scene scene)
    {
        return scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(
            t=>GlobalObjectId.GetGlobalObjectIdSlow(t).ToString(),t=>t.localPosition.ToString("R")+t.localRotation.ToString("R")+t.localScale.ToString("R")+t.gameObject.activeSelf);
    }
    static void Apply()
    {
        var scene=SceneManager.GetActiveScene();EditorSceneManager.SaveScene(scene);
        Directory.CreateDirectory("Temp/CombatRevisionBackups");File.Copy(scene.path,"Temp/CombatRevisionBackups/Level_Main_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".unity");
        var transforms=Snapshot(scene);var portals=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PortalTeleport>(true)).ToDictionary(p=>p,p=>EditorJsonUtility.ToJson(p));
        var report=new StringBuilder("COMBAT_AND_ROCKS_NAVIGATION_CONFIGURED\n");
        foreach(var name in new[]{"RocksLevel","DesertLevel"})
        {
            var level=scene.GetRootGameObjects().First(g=>g.name==name);var surface=level.GetComponentInChildren<Unity.AI.Navigation.NavMeshSurface>();
            var bounds=LevelBounds(level);
            if(bounds.size.x>500f||bounds.size.z>500f)throw new Exception("Volumen inesperado de nivel: "+name+" "+bounds);
            Undo.RecordObject(surface,"Limitar navegacion al nivel");
            surface.collectObjects=Unity.AI.Navigation.CollectObjects.Volume;
            surface.center=Quaternion.Inverse(surface.transform.rotation)*(bounds.center-surface.transform.position);surface.size=bounds.size;
            surface.BuildNavMesh();if(surface.navMeshData==null)throw new Exception("No se pudo calcular la navegacion de "+name);
            string path="Assets/Scenes/Level_Main/NavMesh-"+name+".asset";
            if(AssetDatabase.LoadAssetAtPath<NavMeshData>(path)!=null)throw new Exception("Ya existe la navegacion corregida; se evita sobrescribirla: "+path);
            AssetDatabase.CreateAsset(surface.navMeshData,path);EditorUtility.SetDirty(surface);
            if(PrefabUtility.IsPartOfPrefabInstance(surface))PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
            report.AppendLine(name+": volumen propio "+bounds+" asset="+path);
        }
        const string zombiePath="Assets/Prefabs/CityLevel/Horde/CityZombie.prefab";
        var prefab=PrefabUtility.LoadPrefabContents(zombiePath);
        try{prefab.GetComponent<CityZombieFlocking>().attackDamagePercent=15f;PrefabUtility.SaveAsPrefabAsset(prefab,zombiePath);}
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
        var zombies=Object.FindObjectsByType<CityZombieFlocking>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        foreach(var zombie in zombies)
        {Undo.RecordObject(zombie,"Danio zombi de 15 por ciento");zombie.attackDamagePercent=15f;EditorUtility.SetDirty(zombie);if(PrefabUtility.IsPartOfPrefabInstance(zombie))PrefabUtility.RecordPrefabInstancePropertyModifications(zombie);}
        var after=Snapshot(scene);int kept=transforms.Count(p=>after.TryGetValue(p.Key,out string value)&&value==p.Value);
        int keptPortals=portals.Count(p=>p.Key!=null&&EditorJsonUtility.ToJson(p.Key)==p.Value);
        if(kept!=transforms.Count||keptPortals!=portals.Count)throw new Exception("Se detecto un cambio inesperado en geometria o portales");
        report.AppendLine("Zombis configurados: "+zombies.Length+"; danio por impacto = salud maxima * 0.15");
        report.AppendLine("Transforms conservados: "+kept+"/"+transforms.Count);report.AppendLine("Portales conservados: "+keptPortals+"/"+portals.Count);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Directory.CreateDirectory("Documentation/RocksLevel");File.WriteAllText("Documentation/RocksLevel/Correccion_Navegacion.txt",report.ToString());
        File.WriteAllText("Temp/RocksRobot.result.txt",report.ToString());
    }
}
#endif
