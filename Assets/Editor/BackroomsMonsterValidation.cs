#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static partial class BackroomsMonsterValidation
{
    const string Flag="BackroomsMonsterValidation.Active";
    static IEnumerator routine;static double next;static StringBuilder report;static int passed;
    static readonly List<string> errors=new List<string>();
    static BackroomsMonsterValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Tick()
    {
        if(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&File.Exists("Temp/BackroomsMonsterValidation.request"))
        {SessionState.SetString("BackroomsMonsterValidation.Mode",File.ReadAllText("Temp/BackroomsMonsterValidation.request").Trim());File.Delete("Temp/BackroomsMonsterValidation.request");EditorSceneManager.SaveOpenScenes();SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;}
        if(routine==null||!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<next)return;
        try{if(!routine.MoveNext()){Finish();return;}next=EditorApplication.timeSinceStartup+(routine.Current is float delay?delay:0f);}
        catch(Exception ex){report.AppendLine("FAIL: "+ex);Finish();}
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){report=new StringBuilder("BACKROOMS_MONSTER_PLAYMODE\n");passed=0;errors.Clear();Application.logMessageReceived+=Log;string mode=SessionState.GetString("BackroomsMonsterValidation.Mode","");routine=mode=="duration"?BiteDurationRun():mode=="visual"?VisualRun():mode=="refinements"?RefinementsRun():Run();next=0f;}
        if(state==PlayModeStateChange.EnteredEditMode){SessionState.SetBool(Flag,false);Application.logMessageReceived-=Log;}
    }
    static void Log(string text,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(text);}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);report.AppendLine("PASS "+(++passed)+": "+message);File.WriteAllText("Temp/BackroomsMonsterValidation.progress.txt",report.ToString());}
    static void Finish()
    {
        routine=null;Application.logMessageReceived-=Log;foreach(var error in errors.Distinct())report.AppendLine("RUNTIME_ERROR: "+error);
        report.AppendLine("Passed: "+passed);if(!report.ToString().Contains("FAIL:")&&errors.Count==0)report.AppendLine("BACKROOMS_MONSTER_PLAYMODE_OK");
        string mode=SessionState.GetString("BackroomsMonsterValidation.Mode","");string file=mode=="duration"?"Mordida_Duracion_Validacion":mode=="visual"?"Monstruo_Revision_Visual":mode=="refinements"?"Ajustes_Validacion_PlayMode":"Monstruo_Validacion_PlayMode";
        File.WriteAllText("Documentation/Backrooms/"+file+".txt",report.ToString());File.WriteAllText("Temp/BackroomsMonsterValidation.result.txt",report.ToString());Time.timeScale=1f;EditorApplication.isPlaying=false;
    }
    static void Move(GameObject player,Vector3 point,Vector3 look)=>BackroomsValidation.Move(player,point,look);
    static void Capture(Camera camera,string filename)
    {
        var previous=camera.targetTexture;var active=RenderTexture.active;float aspect=camera.aspect;var rt=new RenderTexture(1280,720,24);camera.targetTexture=rt;camera.aspect=16f/9f;camera.Render();RenderTexture.active=rt;
        var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0f,0f,1280,720),0,0);texture.Apply();File.WriteAllBytes("Documentation/Backrooms/Capturas/"+filename+".png",texture.EncodeToPNG());
        camera.targetTexture=previous;camera.aspect=aspect;RenderTexture.active=active;Object.Destroy(texture);rt.Release();Object.Destroy(rt);
    }
    static object Invoke(object target,string name)=>target.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,null);
    static IEnumerator Run()
    {
        yield return 1.5f;
        var brain=Object.FindAnyObjectByType<BackroomsMonsterAI>();var level=brain.level;var audio=brain.GetComponent<BackroomsMonsterAudio>();var soundscape=level.GetComponentInChildren<BackroomsSoundscape>();
        var player=PlayerInventory2.Instance.gameObject;var inventory=PlayerInventory2.Instance;var stats=player.GetComponent<PlayerStats>();var camera=player.GetComponentInChildren<Camera>();
        player.GetComponent<PlayerMovement>().enabled=false;foreach(var look in player.GetComponentsInChildren<MouseLook>())look.enabled=false;
        Check(brain!=null&&Object.FindObjectsByType<BackroomsMonsterAI>().Length==1,"Un unico MonsterMutant7 configurado en Backrooms");
        Check(brain.CurrentState==BackroomsMonsterAI.State.Dormant&&!brain.visual.activeSelf&&!brain.Agent.enabled,"El monstruo permanece inactivo fuera de su nivel");
        Check(!soundscape.Inside&&!soundscape.Source.isPlaying&&!DayNightCycle.Instance.InteriorAmbienceActive,"Sin audio de Backrooms ni mute exterior fuera del nivel");
        Check(Mathf.Approximately(brain.damage,50f)&&brain.patrolPoints.Length==143,"Daño fijo de 50 y 143 posiciones de navegacion");
        Check(brain.Agent.agentTypeID!=0&&Mathf.Approximately(NavMesh.GetSettingsByID(0).agentRadius,.5f),"Perfil NavMesh exclusivo sin alterar el radio de enemigos anteriores");
        Check(new[]{audio.wandering,audio.detected,audio.near,audio.nearAlternative,audio.pursuit,audio.running,audio.killPlayer,soundscape.ambience}.All(c=>c!=null&&c.length>0f),"Los ocho audios del diseño son clips validos asignados");
        var cc=player.GetComponent<CharacterController>();cc.height=.8f;cc.center=Vector3.up*.4f;
        Move(player,level.entrance.position+Vector3.right*.6f,level.entrance.position+Vector3.right*4f+Vector3.up*.7f);
        brain.attackDistance=0f;yield return .8f;
        Check(brain.IsActive&&brain.Agent.enabled&&brain.Agent.isOnNavMesh&&brain.visual.activeSelf,"Al entrar aparece patrullando sobre su NavMesh");
        Check(soundscape.Inside&&soundscape.Source.isPlaying&&soundscape.Source.loop&&soundscape.Source.volume>.25f&&DayNightCycle.Instance.InteriorAmbienceActive,"Ambiente de horror continuo y exterior silenciado dentro");
        Check(player.GetComponent<BackroomsPlayerNoise>()!=null&&player.GetComponent<PlayerMovement>().IsCrouching,"La deteccion usa el estado real de la capsula agachada");
        int complete=brain.patrolPoints.Count(p=>brain.PathDistance(level.entrance.position,p)>=0f);
        Check(complete==143,"Las 143 celdas estan conectadas para el agente del monstruo");
        int inRange=0,samples=0;Vector3 previous=brain.transform.position;float travelled=0f;double deadline=EditorApplication.timeSinceStartup+15f;
        while(EditorApplication.timeSinceStartup<deadline)
        {
            yield return .25f;float distance=brain.PathDistance(player.transform.position,brain.transform.position);if(distance>=brain.orbitMinimum-4f&&distance<=brain.orbitMaximum+5f)inRange++;samples++;
            float step=Vector3.Distance(previous,brain.transform.position);travelled+=step;CheckStep(step<2f,"El patrullaje se desplaza sin teletransportes visibles");previous=brain.transform.position;
        }
        report.AppendLine("ORBIT samples="+samples+" in expanded target range="+inRange+" travelled="+travelled.ToString("F2"));
        Check(inRange>=samples*.6f&&travelled>3f,"Deambula mayormente en el entorno del jugador y se desplaza fisicamente");
        Check(brain.CurrentState==BackroomsMonsterAI.State.Wander,"Moverse agachado/en silencio no revela automaticamente al jugador");
        Check(!brain.HearNoise(player.transform.position,1f,"prueba"),"No oye sonidos por fuera de su radio");
        var point=brain.patrolPoints.First(p=>{float d=brain.PathDistance(player.transform.position,p);return d>=8f&&d<=10f;});brain.Agent.Warp(point);yield return .1f;
        var noise=player.GetComponent<BackroomsPlayerNoise>();yield return .6f;int before=noise.EmittedSteps;
        Check(!noise.ObserveMotion(player.transform.position+Vector3.right*.3f,true,false,true,.1f)&&noise.EmittedSteps==before,"Una muestra de movimiento agachado no emite pasos audibles");
        yield return .6f;
        Check(noise.ObserveMotion(player.transform.position+Vector3.right*.35f,false,false,true,.1f),"Una muestra de caminar emite ruido");
        Check(brain.CurrentState==BackroomsMonsterAI.State.Search&&Time.time-brain.LastHeardTime<.2f,"El primer paso cercano provoca busqueda, sin persecucion inmediata");yield return .6f;
        Check(noise.ObserveMotion(player.transform.position+Vector3.right*.35f,false,false,true,.1f),"Un segundo paso confirma la sospecha");
        Check(brain.CurrentState==BackroomsMonsterAI.State.Chase,"Dos pasos cercanos dentro del intervalo confirman persecucion");
        Check(audio.VoiceSource.isPlaying&&audio.VoiceSource.clip==audio.detected,"La deteccion reproduce monster_findsyou");yield return .5f;
        Check(noise.ObserveMotion(player.transform.position+Vector3.right*.4f,false,true,true,.1f),"Correr tambien emite ruido y usa un alcance mayor");
        Check(noise.runningRadius>noise.walkingRadius,"La carrera se oye mas lejos que la marcha");yield return .4f;
        Check(audio.MovementSource.isPlaying&&audio.MovementSource.clip==audio.running&&audio.MovementSource.spatialBlend==1f,"Persecucion con sonido de carrera 3D desde el monstruo");
        Vector3 last=brain.LastKnownPosition;
        var distant=brain.patrolPoints.OrderByDescending(p=>brain.PathDistance(last,p)).First();Move(player,distant,distant+Vector3.forward*3f+Vector3.up*.7f);yield return .25f;
        Check(Vector3.Distance(brain.LastKnownPosition,last)<.8f,"No obtiene la nueva posicion silenciosa del jugador a traves de paredes");
        yield return 4f;Check(brain.CurrentState==BackroomsMonsterAI.State.Search||brain.CurrentState==BackroomsMonsterAI.State.Wander,"Si pierde el ruido y la vista pasa a buscar el ultimo lugar conocido");
        Move(player,new Vector3(0f,.15f,0f),Vector3.forward*3f+Vector3.up);yield return .8f;
        Check(!brain.IsActive&&!brain.visual.activeSelf&&!brain.Agent.enabled,"Al salir deja de perseguir y no abandona el nivel");
        Check(!soundscape.Source.isPlaying&&!DayNightCycle.Instance.InteriorAmbienceActive&&!audio.VoiceSource.isPlaying&&!audio.MovementSource.isPlaying,"Al salir se apaga el audio del monstruo y vuelve el ambiente exterior");
        Move(player,level.entrance.position+Vector3.right*.6f,level.entrance.position+Vector3.right*4f+Vector3.up);yield return .6f;
        Check(brain.IsActive&&brain.CurrentState==BackroomsMonsterAI.State.Wander,"Reingreso reinicia el deambular, sin target anterior");
        var gate=level.doors[0];var filter=new NavMeshQueryFilter{agentTypeID=brain.Agent.agentTypeID,areaMask=NavMesh.AllAreas};var path=new NavMeshPath();
        Vector3 a=gate.transform.position+new Vector3(-1f,.15f,0f),b=gate.transform.position+new Vector3(1f,.15f,0f);
        NavMesh.SamplePosition(a,out var ah,.5f,filter);NavMesh.SamplePosition(b,out var bh,.5f,filter);NavMesh.CalculatePath(ah.position,bh.position,filter,path);
        Check(path.status!=NavMeshPathStatus.PathComplete,"Una cerradura cerrada corta el camino del NavMesh: no atraviesa la puerta");
        inventory.TryAdd(gate.keyId);Move(player,gate.transform.position+new Vector3(-1.4f,.125f,0f),gate.transform.TransformPoint(gate.interactionPoint));yield return .2f;
        Check(gate.TryUnlock(inventory),"Se conserva la apertura de puerta con su llave");yield return .05f;
        Check(gate.DoorAudio!=null&&gate.DoorAudio.isPlaying&&gate.openingSound.name=="Door_Open"&&gate.DoorAudio.spatialBlend==1f,"La cerradura reproduce el audio de apertura en 3D");yield return 1.55f;
        deadline=EditorApplication.timeSinceStartup+3f;
        do{NavMesh.CalculatePath(ah.position,bh.position,filter,path);if(path.status==NavMeshPathStatus.PathComplete)break;yield return .1f;}while(EditorApplication.timeSinceStartup<deadline);
        report.AppendLine("OPEN_GATE_NAV "+path.status+" hinge="+gate.hinge.localEulerAngles+" obstacle="+gate.hinge.GetComponentInChildren<NavMeshObstacle>(true).enabled+" a="+ah.position+" b="+bh.position);
        Check(path.status==NavMeshPathStatus.PathComplete,"Al abrir la puerta la ruta vuelve a estar disponible");
        var traversal=TraverseAllDoors(brain,player,inventory);while(traversal.MoveNext())yield return traversal.Current;
        // Real attack logic, navigation and line of sight. Only placement is accelerated by the test.
        cc.height=1.8f;cc.center=Vector3.up*.9f;
        Vector3 encounter=level.transform.TransformPoint(new Vector3(10.5f,.15f,11.5f));Move(player,encounter,encounter+Vector3.forward*2f+Vector3.up*1.8f);
        brain.Agent.Warp(encounter+Vector3.forward*1.1f);brain.transform.rotation=Quaternion.Euler(0f,180f,0f);brain.attackDistance=1.35f;stats.currentHealth=100f;stats.UpdateUI();
        var flashlight=player.GetComponentInChildren<FlashlightController>();flashlight.focoLinterna.enabled=true;
        deadline=EditorApplication.timeSinceStartup+5f;while(stats.currentHealth>=100f&&EditorApplication.timeSinceStartup<deadline)yield return .05f;
        Check(Mathf.Approximately(stats.currentHealth,50f)&&!stats.IsDead,"El primer golpe real quita exactamente 50 puntos sin matar");
        Check(!brain.GetComponent<BackroomsJumpscare>().IsPlaying,"El golpe no letal no dispara el jumpscare");
        Check(Vector3.Dot(camera.transform.forward,brain.head.position-camera.transform.position)>.1f,"El abalanzarse mantiene la cabeza delante de la camara en el golpe cercano");Capture(camera,"08_Monstruo_Primer_Golpe");
        int originalMask=camera.cullingMask;var originalClear=camera.clearFlags;float originalFov=camera.fieldOfView;int orbCount=inventory.mochila.TryGetValue("orbe",out int n)?n:0;
        deadline=EditorApplication.timeSinceStartup+8f;var jumpscare=brain.GetComponent<BackroomsJumpscare>();while(!jumpscare.IsPlaying&&EditorApplication.timeSinceStartup<deadline)yield return .03f;
        Check(stats.IsDead&&stats.currentHealth==0f&&jumpscare.IsPlaying,"El segundo golpe mata e inicia la mordida en primera persona");
        Check(Time.timeScale==0f&&UIManager.Instance.GameplayInputBlocked&&camera.cullingMask==(1<<10)&&camera.clearFlags==CameraClearFlags.SolidColor,"Jumpscare bloquea controles y muestra solo al monstruo sobre fondo negro");
        Check(jumpscare.PresentedHead!=null&&jumpscare.PresentedHead.GetComponentInParent<Animator>().updateMode==AnimatorUpdateMode.UnscaledTime,"La animacion de mordida continua aunque el mundo este detenido");
        Check(jumpscare.duration>=2f&&Vector3.Distance(jumpscare.PresentedHead.position,camera.transform.position)<.75f,"Mordida cercana con duracion de al menos dos segundos");
        yield return .08f;Capture(camera,"09_Jumpscare_Mordida_Inicio");yield return .14f;
        if(jumpscare.IsPlaying)Capture(camera,"10_Jumpscare_Mordida_Cerca");
        yield return jumpscare.duration+.15f;
        Check(!jumpscare.IsPlaying&&stats.IsDead&&Time.timeScale==0f,"La escena breve termina y conserva el estado de muerte");
        Check(camera.cullingMask==originalMask&&camera.clearFlags==originalClear&&Mathf.Approximately(camera.fieldOfView,originalFov)&&camera.GetComponent<RegionalAtmosphere>().enabled,"La camara y la atmosfera se restauran tras el jumpscare");
        var death=Object.FindAnyObjectByType<DeathScreenController>();Check(death!=null&&death.transform.Find("PantallaMuerte").gameObject.activeSelf,"La pantalla normal permite reaparecer despues de la mordida");
        Check(Object.FindObjectsByType<AudioListener>().Count(l=>l.enabled)==1,"El jumpscare conserva un unico AudioListener");
        Invoke(death,"Respawn");yield return .8f;
        Check(!stats.IsDead&&stats.currentHealth==stats.maxHealth&&Time.timeScale==1f&&!UIManager.Instance.GameplayInputBlocked,"Reaparecer recupera vida, controles y tiempo normal");
        Check((inventory.mochila.TryGetValue("orbe",out int count)?count:0)==orbCount&&level.doors[0].IsOpen,"Reaparecer conserva inventario y progreso del puzzle");
        Check(!brain.IsActive&&!soundscape.Source.isPlaying&&!DayNightCycle.Instance.InteriorAmbienceActive,"Reaparecer en campamento limpia persecucion y ambiente de horror");
        stats.TakeDamage(1000f);yield return .1f;Check(stats.IsDead&&!jumpscare.IsPlaying&&death.transform.Find("PantallaMuerte").gameObject.activeSelf,"Otras muertes mantienen su pantalla normal sin jumpscare del monstruo");Invoke(death,"Respawn");
        Check(errors.Count==0,"Sin errores ni excepciones durante las pruebas");
        report.AppendLine("Ataques, animacion, audio y navegacion ejecutados en Play Mode. Las muestras de ruido usan la misma funcion con movimiento agachado/caminando/corriendo; no se simulo pulsacion de teclas. Las ubicaciones de prueba y el inventario se descartan al detener Play.");
    }
    static void CheckStep(bool ok,string message){if(!ok)throw new Exception(message);}
    static IEnumerator VisualRun()
    {
        yield return 1.4f;
        var brain=Object.FindAnyObjectByType<BackroomsMonsterAI>();var level=brain.level;var player=PlayerInventory2.Instance.gameObject;var camera=player.GetComponentInChildren<Camera>();
        player.GetComponent<PlayerMovement>().enabled=false;foreach(var look in player.GetComponentsInChildren<MouseLook>())look.enabled=false;
        Vector3 encounter=level.transform.TransformPoint(new Vector3(10.5f,.15f,11.5f));Move(player,encounter,encounter+Vector3.forward*3f+Vector3.up*1.7f);yield return .4f;
        brain.attackDistance=0f;brain.Agent.Warp(encounter+Vector3.forward*2f);brain.Agent.ResetPath();brain.transform.rotation=Quaternion.Euler(0,180,0);yield return .1f;
        var flashlight=player.GetComponentInChildren<FlashlightController>();flashlight.focoLinterna.enabled=true;
        foreach(var state in new[]{"Idle","Walk","Run","Attack"})
        {
            brain.Agent.isStopped=true;brain.animator.Play(state,0,.3f);brain.animator.Update(0f);
            report.AppendLine(state+" root="+brain.transform.position+" visualLocal="+brain.visual.transform.localPosition+" head="+brain.head.position+" headOffset="+(brain.head.position-brain.transform.position)+" angle="+Vector3.Angle(camera.transform.forward,brain.head.position-camera.transform.position));
            foreach(var renderer in brain.visual.GetComponentsInChildren<SkinnedMeshRenderer>())report.AppendLine(" R "+renderer.name+" enabled="+renderer.enabled+" bounds="+renderer.bounds+" layer="+renderer.gameObject.layer);
            Move(player,encounter,brain.head.position);Capture(camera,"Visual_"+state);yield return .2f;
        }
        Check(errors.Count==0,"Poses de reposo, caminar, correr y ataque sin errores");
    }
}
#endif
