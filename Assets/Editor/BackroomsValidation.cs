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
using Object=UnityEngine.Object;

/// <summary>Checks the authored maze and the actual saved scene in Play Mode; no test changes are saved.</summary>
[InitializeOnLoad]
public static class BackroomsValidation
{
    const string Active="BackroomsValidation.Active";
    static IEnumerator routine;
    static double resume;
    static StringBuilder report;
    static int checks;
    static readonly List<string> errors=new List<string>();
    static BackroomsValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=State;}
    static void Tick()
    {
        if(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&File.Exists("Temp/BackroomsValidation.request"))
        {
            string mode=File.ReadAllText("Temp/BackroomsValidation.request").Trim();File.Delete("Temp/BackroomsValidation.request");SessionState.SetString("BackroomsValidation.Mode",mode);EditorSceneManager.SaveOpenScenes();SessionState.SetBool(Active,true);EditorApplication.isPlaying=true;
        }
        if(routine==null||!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<resume)return;
        try{if(!routine.MoveNext()){Finish();return;}resume=EditorApplication.timeSinceStartup+(routine.Current is float value?value:0f);}
        catch(Exception ex){report.AppendLine("FAIL: "+ex);Finish();}
    }
    static void State(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Active,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {report=new StringBuilder("BACKROOMS_SAVED_SCENE_PLAYMODE\n");checks=0;errors.Clear();Application.logMessageReceived+=Log;routine=SessionState.GetString("BackroomsValidation.Mode","")=="walk"?WalkPortals():Run();resume=0f;}
        if(state==PlayModeStateChange.EnteredEditMode){SessionState.SetBool(Active,false);Application.logMessageReceived-=Log;}
    }
    static void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message);}
    static void Check(bool ok,string message)
    {if(!ok)throw new Exception(message);report.AppendLine("PASS "+(++checks)+": "+message);File.WriteAllText("Temp/BackroomsValidation.progress.txt",report.ToString());}
    static void Finish()
    {
        routine=null;Application.logMessageReceived-=Log;Time.timeScale=1f;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        foreach(var error in errors.Distinct())report.AppendLine("RUNTIME_ERROR: "+error);
        report.AppendLine("Passed: "+checks);if(errors.Count==0&&!report.ToString().Contains("FAIL:"))report.AppendLine("BACKROOMS_PLAYMODE_OK");
        string filename=SessionState.GetString("BackroomsValidation.Mode","")=="walk"?"Validacion_Acceso_Fisico":"Validacion_PlayMode";
        Directory.CreateDirectory("Documentation/Backrooms");File.WriteAllText("Documentation/Backrooms/"+filename+".txt",report.ToString());File.WriteAllText("Temp/BackroomsValidation.result.txt",report.ToString());EditorApplication.isPlaying=false;
    }
    public static void Move(GameObject player,Vector3 point,Vector3 look)
    {
        var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=point;cc.enabled=true;
        var camera=player.GetComponentInChildren<Camera>();player.transform.rotation=Quaternion.Euler(0f,Quaternion.LookRotation(look-camera.transform.position).eulerAngles.y,0f);
        camera.transform.rotation=Quaternion.LookRotation(look-camera.transform.position);Physics.SyncTransforms();
    }
    static object Invoke(object target,string method)=>target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,null);
    static int Amount(PlayerInventory2 inventory,string id)=>inventory.mochila.TryGetValue(id,out int value)?value:0;
    static void Capture(Camera camera,string filename)
    {
        var previous=camera.targetTexture;float aspect=camera.aspect;var active=RenderTexture.active;
        var rt=new RenderTexture(1280,720,24);camera.targetTexture=rt;camera.aspect=16f/9f;camera.Render();RenderTexture.active=rt;
        var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0f,0f,1280,720),0,0);texture.Apply();
        File.WriteAllBytes("Documentation/Backrooms/Capturas/"+filename+".png",texture.EncodeToPNG());
        var pixels=texture.GetPixels32();double average=pixels.Average(c=>(c.r+c.g+c.b)/(3d*255d));report.AppendLine("RENDER "+filename+" averageRGB="+average.ToString("F5"));
        camera.targetTexture=previous;camera.aspect=aspect;RenderTexture.active=active;Object.Destroy(texture);rt.Release();Object.Destroy(rt);
    }
    static void CheckMaze(BackroomsLevel level)
    {
        int width=level.columns,height=level.rows;var cells=level.passages;int start=5*width;
        var seen=new HashSet<int>{start};var queue=new Queue<int>();queue.Enqueue(start);
        var directions=new[]{Vector2Int.right,Vector2Int.up,Vector2Int.left,Vector2Int.down};int edges=0,deadEnds=0;
        for(int i=0;i<cells.Length;i++)
        {
            if((cells[i]&(cells[i]-1))==0)deadEnds++;
            for(int d=0;d<4;d++)if((cells[i]&(1<<d))!=0)
            {var p=new Vector2Int(i%width,i/width)+directions[d];if(p.x<0||p.y<0||p.x>=width||p.y>=height||(cells[p.y*width+p.x]&(1<<((d+2)%4)))==0)throw new Exception("Passage does not match neighbour");edges++;}
        }
        while(queue.Count>0)
        {
            int i=queue.Dequeue();for(int d=0;d<4;d++)if((cells[i]&(1<<d))!=0)
            {var p=new Vector2Int(i%width,i/width)+directions[d];int j=p.y*width+p.x;if(seen.Add(j))queue.Enqueue(j);}
        }
        Check(seen.Count==width*height,"Las 143 celdas son accesibles desde la entrada, con conexiones reciprocas");
        Check(deadEnds>=8&&edges/2>cells.Length-1,"Laberinto con callejones y circuitos alternativos (dead ends="+deadEnds+", edges="+edges/2+")");
        int segments=0;var blocked=new List<string>();
        for(int i=0;i<cells.Length;i++)for(int d=0;d<2;d++)if((cells[i]&(1<<d))!=0)
        {
            var p=new Vector3((i%width)*4f,.125f,(i/width)*4f);var delta=new Vector3(directions[d].x,0,directions[d].y)*4f;
            // Trace a player-sized capsule along every open connection, including its interior.
            for(int step=0;step<=8;step++)
            {
                var point=level.transform.TransformPoint(p+delta*(step/8f));
                if(Physics.OverlapCapsule(point+Vector3.up*.43f,point+Vector3.up*1.4f,.3f,1<<9,QueryTriggerInteraction.Ignore).Any(c=>c.GetComponentInParent<BackroomsLockedDoor>()==null))
                {blocked.Add(i+"/"+d+" step "+step);break;}
            }
            segments++;
        }
        report.AppendLine("Blocked connections: "+string.Join(", ",blocked));
        Check(blocked.Count==0,"Capsula de jugador transita las "+segments+" conexiones sin paredes ni mobiliario que las bloquee");
        int supported=0,ceiling=0;
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)
        {
            var centre=level.transform.TransformPoint(new Vector3(x*4f,1.3f,y*4f));
            if(Physics.Raycast(centre,Vector3.down,2f,1<<9,QueryTriggerInteraction.Ignore))supported++;
            if(Physics.Raycast(centre,Vector3.up,4f,1<<9,QueryTriggerInteraction.Ignore))ceiling++;
        }
        Check(supported==143&&ceiling==143,"Cada celda tiene suelo y techo fisicos, sin huecos al exterior");
    }
    static IEnumerator Run()
    {
        yield return 1.3f;
        foreach(var monster in Object.FindObjectsByType<BackroomsMonsterAI>())monster.enabled=false;
        var level=Object.FindAnyObjectByType<BackroomsLevel>();Check(level!=null,"BackroomsLevel existe en Level_Main guardado");
        var inventory=PlayerInventory2.Instance;var player=inventory.gameObject;var camera=player.GetComponentInChildren<Camera>();
        player.GetComponent<PlayerMovement>().enabled=false;foreach(var look in player.GetComponentsInChildren<MouseLook>())look.enabled=false;
        var roots=SceneManager.GetActiveScene().GetRootGameObjects();var items=Object.FindObjectsByType<CollectibleItem2>();
        Check(Object.FindAnyObjectByType<ShipEngine>().orbesNecesarios==6&&items.Count(p=>p.itemId=="orbe")==6,"Seis orbes fisicas y nave con requisito de seis");
        Check(level.keyLocations.Length==3&&level.doors.Length==3&&level.keyLocations.Select(t=>t.GetComponent<CollectibleItem2>().itemId).Distinct().Count()==3,"Tres llaves independientes y tres puertas consecutivas");
        Check(items.Count(p=>p.itemId=="llave"&&p.transform.IsChildOf(roots.First(g=>g.name=="HospitalLevel").transform))==1,"La llave original del hospital se conserva");
        Physics.SyncTransforms();CheckMaze(level);
        Check(level.GetComponentsInChildren<BackroomsFlickeringLight>().Length==2,"Solo dos fluorescentes activos con parpadeo");
        Check(level.GetComponentsInChildren<Renderer>().Where(r=>r.gameObject.layer==9).All(r=>r.sharedMaterials.All(m=>m!=null&&m.shader.name=="CGVCM/BackroomsInterior"&&m.shader.isSupported)),"Materiales del import convertidos, con texturas e iluminacion local compatibles");
        Check(Object.FindObjectsByType<Light>().Where(l=>l.type==LightType.Directional).All(l=>(l.cullingMask&(1<<9))==0),"El sol no ilumina el interior");
        Check((player.GetComponent<PlayerMovement>().groundMask&(1<<9))!=0,"El jugador reconoce el suelo del Backrooms");
        var fixture=level.GetComponentsInChildren<BackroomsFlickeringLight>();bool off=false,on=false;
        double deadline=EditorApplication.timeSinceStartup+11f;while(EditorApplication.timeSinceStartup<deadline)
        {off|=fixture[0].lamp.intensity<.01f;on|=fixture[0].lamp.intensity>.1f;if(off&&on)break;yield return .08f;}
        Check(off&&on,"El parpadeo alterna realmente entre encendido y apagado durante Play");
        var lamp=player.GetComponentInChildren<FlashlightController>();if(lamp==null)lamp=player.GetComponent<FlashlightController>();Check(lamp!=null&&lamp.focoLinterna!=null&&lamp.teclaEncendido==KeyCode.F,"Linterna existente conectada a F");
        Move(player,level.entrance.position+Vector3.right*.6f,level.entrance.position+Vector3.right*5f+Vector3.up*1.4f);yield return .3f;
        lamp.focoLinterna.enabled=false;Capture(camera,"01_Entrada_Sin_Linterna");
        File.WriteAllText("Temp/BackroomsInput.awaiting","F_LINTERNA");deadline=EditorApplication.timeSinceStartup+120f;
        while(!lamp.focoLinterna.enabled&&EditorApplication.timeSinceStartup<deadline)yield return .1f;File.Delete("Temp/BackroomsInput.awaiting");
        Check(lamp.focoLinterna.enabled,"La tecla F real enciende la linterna en el nivel");Capture(camera,"02_Entrada_Con_Linterna");
        bool oldFog=RenderSettings.fog;var oldColor=RenderSettings.fogColor;camera.Render();
        Check(RenderSettings.fog==oldFog&&RenderSettings.fogColor==oldColor&&camera.farClipPlane<=40.1f,"Atmosfera negra local y restauracion del estado exterior tras renderizar");
        var seal=level.orb.GetComponentInParent<BackroomsOrbSeal>();
        Move(player,level.orb.transform.position+new Vector3(-1.3f,-1.05f,0f),level.orb.transform.position);yield return .2f;Invoke(level.orb,"TryCollect");
        Check(!seal.Released&&Amount(inventory,"orbe")==0&&!level.orb.IsCollected,"La orbe no puede recogerse antes de abrir las tres puertas");
        var door0=level.doors[0];Vector3 doorPoint=door0.transform.TransformPoint(door0.interactionPoint);
        Move(player,door0.transform.position+new Vector3(-1.5f,.125f,0f),doorPoint);inventory.TryAdd("llave");yield return .2f;
        Check(!door0.TryUnlock(inventory)&&inventory.Has("llave")&&!door0.IsOpen,"La llave del hospital no abre ni se consume en Backrooms");
        for(int i=0;i<3;i++)
        {
            var key=level.keyLocations[i].GetComponent<CollectibleItem2>();Vector3 target=key.GetComponent<Collider>().bounds.center;
            Move(player,new Vector3(target.x-1.3f,level.transform.position.y+.125f,target.z-.7f),target);yield return .3f;
            int before=Amount(inventory,key.itemId);
            if(i==0)
            {
                Check(CollectibleItem2.HasFocusedPickup,"La llave sobre la mesa tiene alcance y linea de vision para E");Capture(camera,"03_Llave_Carmesi");
                File.WriteAllText("Temp/BackroomsInput.awaiting","E_LLAVE");deadline=EditorApplication.timeSinceStartup+120f;
                while(!key.IsCollected&&EditorApplication.timeSinceStartup<deadline)yield return .1f;File.Delete("Temp/BackroomsInput.awaiting");
            }
            else Invoke(key,"TryCollect");
            Check(Amount(inventory,key.itemId)==before+1&&key.IsCollected,"Llave "+(i+1)+" recogida una vez en inventario");yield return .15f;
        }
        // Unique IDs remain available after the collectible roots have been destroyed.
        string[] ids={"llave_carmesi","llave_cobalto","llave_ambar"};
        for(int i=0;i<3;i++)
        {
            var door=level.doors[i];Vector3 target=door.transform.TransformPoint(door.interactionPoint);
            Move(player,level.entrance.position,target);Check(!door.TryUnlock(inventory),"Puerta "+(i+1)+" rechaza interaccion a distancia");
            Move(player,door.transform.position+new Vector3(-1.4f,.125f,0f),target);yield return .25f;
            Check(Physics.Linecast(door.transform.position+new Vector3(-.6f,1.2f,0f),door.transform.position+new Vector3(.6f,1.2f,0f),1<<9,QueryTriggerInteraction.Ignore),"Puerta "+(i+1)+" cerrada bloquea fisicamente el paso");
            if(i==0)
            {
                Capture(camera,"04_Primera_Puerta_Cerrada");File.WriteAllText("Temp/BackroomsInput.awaiting","E_PUERTA");deadline=EditorApplication.timeSinceStartup+120f;
                while(!door.IsOpen&&EditorApplication.timeSinceStartup<deadline)yield return .1f;File.Delete("Temp/BackroomsInput.awaiting");
            }
            else Check(door.TryUnlock(inventory),"La llave correcta abre la puerta "+(i+1));
            Check(door.IsOpen&&!inventory.Has(ids[i]),"Cerradura "+(i+1)+" consume solo su llave y queda desbloqueada");yield return 1.3f;
            Check(!Physics.Linecast(door.transform.position+new Vector3(-.7f,1.2f,0f),door.transform.position+new Vector3(.7f,1.2f,0f),1<<9,QueryTriggerInteraction.Ignore),"Puerta "+(i+1)+" abierta permite el paso real");
            Check(!door.TryUnlock(inventory),"Puerta "+(i+1)+" no vuelve a gastar una llave");
        }
        Check(seal.Released,"Las tres cerraduras liberan la interaccion normal de la orbe");
        var orb=level.orb;Move(player,orb.transform.position+new Vector3(-1.35f,-1.025f,0f),orb.transform.position);yield return .3f;
        Check(Amount(inventory,"orbe")==0&&!orb.IsCollected&&CollectibleItem2.HasFocusedPickup,"Al final la orbe espera E y no se recoge automaticamente");Capture(camera,"05_Camara_Orbe_Abierta");
        File.WriteAllText("Temp/BackroomsInput.awaiting","E_ORBE");deadline=EditorApplication.timeSinceStartup+120f;
        while(!orb.IsCollected&&EditorApplication.timeSinceStartup<deadline)yield return .1f;File.Delete("Temp/BackroomsInput.awaiting");
        Check(Amount(inventory,"orbe")==1&&orb.IsCollected,"La E real entrega exactamente una orbe al inventario");yield return .2f;
        var portals=Object.FindObjectsByType<PortalTeleport>();Check(portals.Length==27,"Se mantienen 25 portales originales y se agrega el par nuevo");
        var entry=portals.First(p=>p.transform.root.name=="CampLevel"&&p.puertaDestino!=null&&p.puertaDestino.IsChildOf(level.transform));
        var exit=portals.First(p=>p.transform.IsChildOf(level.transform));
        Check(entry.puertaDestino==exit.puertaOrigen&&exit.puertaDestino==entry.puertaOrigen&&entry.scriptPuerta!=null&&exit.scriptPuerta!=null,"Portal campamento / Backrooms conectado en ambos sentidos");
        // Use the actual trigger handler with the player collider; it runs the same teleport/event/reset code.
        entry.scriptPuerta.open=true;exit.scriptPuerta.open=true;
        Move(player,entry.puertaOrigen.position+entry.transform.forward*.06f,entry.puertaOrigen.position+entry.transform.forward*4f+Vector3.up*1.5f);
        typeof(PortalTeleport).GetMethod("OnTriggerEnter",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(entry,new object[]{player.GetComponent<CharacterController>()});yield return .2f;
        Check(level.Contains(player.transform.position),"Cruzar la entrada coloca al jugador dentro del nivel oscuro");
        Move(player,exit.puertaOrigen.position+exit.transform.forward*.06f,exit.puertaOrigen.position+exit.transform.forward*4f+Vector3.up*1.5f);
        typeof(PortalTeleport).GetMethod("OnTriggerEnter",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(exit,new object[]{player.GetComponent<CharacterController>()});yield return .2f;
        Check(!level.Contains(player.transform.position)&&Amount(inventory,"orbe")==1,"El regreso devuelve al campamento y conserva la orbe");
        var engine=Object.FindAnyObjectByType<ShipEngine>();
        for(int i=0;i<4;i++)inventory.TryAdd("orbe");
        for(int i=0;i<5;i++){inventory.EquiparObjeto("orbe");Invoke(engine,"IntentarDepositarOrbe");}
        Check(engine.orbesDepositados==5&&!engine.navePreparada,"Cinco orbes ya no bastan para despegar");
        engine.navePreparada=true;engine.IniciarDespegue();yield return .1f;
        Check(!(bool)typeof(ShipEngine).GetField("despegando",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(engine),"Proteccion del motor impide despegue con solo cinco");engine.navePreparada=false;
        inventory.TryAdd("orbe");inventory.EquiparObjeto("orbe");Invoke(engine,"IntentarDepositarOrbe");
        Check(engine.orbesDepositados==6&&Amount(inventory,"orbe")==0,"La nave acepta y cuenta la sexta orbe");
        Check(errors.Count==0,"Sin errores ni excepciones durante la validacion del nivel");
        report.AppendLine("F y E de primera llave, primera puerta y orbe final: entradas reales. Resto de llaves y puertas: mismo codigo de recogida/desbloqueo. Desplazamientos del test por recolocacion; cada pasillo comprobado geometricamente. Inventario de prueba y transformaciones descartados al salir de Play.");
    }
    static IEnumerator WalkPortals()
    {
        yield return 1.4f;
        foreach(var monster in Object.FindObjectsByType<BackroomsMonsterAI>())monster.enabled=false;
        var level=Object.FindAnyObjectByType<BackroomsLevel>();var inventory=PlayerInventory2.Instance;var player=inventory.gameObject;
        player.GetComponent<PlayerMovement>().enabled=false;foreach(var look in player.GetComponentsInChildren<MouseLook>())look.enabled=false;
        var cc=player.GetComponent<CharacterController>();var camera=player.GetComponentInChildren<Camera>();
        var exit=level.GetComponentsInChildren<PortalTeleport>().Single();var entry=Object.FindObjectsByType<PortalTeleport>().Single(p=>p.puertaOrigen==exit.puertaDestino);
        var portal=entry.puertaOrigen;
        Vector3 start=portal.position+portal.forward*1.8f;
        Move(player,start,portal.position-portal.forward*4f+Vector3.up*1.5f);yield return .2f;
        var support=Physics.RaycastAll(start+Vector3.up*1.5f,Vector3.down,4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>!h.transform.IsChildOf(player.transform)&&!h.transform.IsChildOf(portal)).ToArray();
        Check(support.Length>0,"El acceso del campamento tiene suelo fisico bajo el jugador");
        Check(!Physics.OverlapCapsule(start+Vector3.up*.45f,start+Vector3.up*1.4f,.3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>!c.transform.IsChildOf(player.transform)&&!c.transform.IsChildOf(portal)),"La aproximacion al portal esta libre de muebles y paredes");
        entry.scriptPuerta.OpenDoor();yield return 1.7f;
        Check(entry.scriptPuerta.open&&exit.scriptPuerta.open,"La puerta del portal abre y sincroniza ambos extremos");Capture(camera,"06_Portal_Campamento");
        for(int i=0;i<60&&!level.Contains(player.transform.position);i++){cc.Move(-portal.forward*.085f);yield return .025f;}
        Check(level.Contains(player.transform.position),"El CharacterController cruza fisicamente el trigger del campamento y llega a Backrooms");
        Vector3 arrival=player.transform.position;
        for(int i=0;i<20;i++){cc.Move(exit.puertaOrigen.forward*.1f);yield return .025f;}
        Check(level.Contains(player.transform.position)&&Vector3.Distance(player.transform.position,arrival)>1.5f,"El jugador sale del portal interior sin quedar atrapado en el muro o volver a entrar");
        var flashlight=player.GetComponentInChildren<FlashlightController>();flashlight.focoLinterna.enabled=true;
        Move(player,level.transform.TransformPoint(new Vector3(8f,.125f,8f)),level.transform.TransformPoint(new Vector3(12f,1.5f,12f)));yield return .4f;Capture(camera,"07_Sala_Con_Linterna");
        Check(Mathf.Approximately(flashlight.focoLinterna.intensity,.8f)&&Mathf.Approximately(flashlight.focoLinterna.range,18f),"Ajuste local de linterna conserva texturas e intensidad limitada");
        portal=exit.puertaOrigen;start=portal.position+portal.forward*1.8f;
        Move(player,start,portal.position-portal.forward*4f+Vector3.up*1.5f);yield return .2f;
        for(int i=0;i<60&&level.Contains(player.transform.position);i++){cc.Move(-portal.forward*.085f);yield return .025f;}
        Check(!level.Contains(player.transform.position),"El regreso tambien ocurre caminando mediante CharacterController y trigger real");
        arrival=player.transform.position;
        for(int i=0;i<20;i++){cc.Move(entry.puertaOrigen.forward*.1f);yield return .025f;}
        Check(!level.Contains(player.transform.position)&&Vector3.Distance(player.transform.position,arrival)>1.5f,"El jugador puede alejarse del portal al regresar al campamento");yield return .4f;
        Check(Mathf.Approximately(flashlight.focoLinterna.intensity,2f)&&Mathf.Approximately(flashlight.focoLinterna.range,30f),"La linterna recupera sus valores exteriores al salir");
        Check(level.doors.All(d=>d.hinge.Find("Placa_Color_Frontal")!=null),"Las tres cerraduras muestran la placa de color en la cara de acceso");
        Check(level.GetComponentsInChildren<MonoBehaviour>().All(c=>!(c is PatrollingEnemyAI)&&!(c is CityZombieFlocking)&&!(c is TribalSpearThrowerAI)),"El nivel mantiene sus enemigos separados de los otros mapas");
        Check(errors.Count==0,"Acceso fisico y regreso sin errores de ejecucion");
        report.AppendLine("Desplazamiento de cruce mediante CharacterController.Move con colisiones y triggers reales. Ningun OnTriggerEnter invocado por reflexion en esta prueba. Cambios descartados al salir de Play.");
    }
}
#endif
