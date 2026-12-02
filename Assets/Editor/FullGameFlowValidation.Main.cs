#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
using Object=UnityEngine.Object;
public static partial class FullGameFlowValidation
{
    static IEnumerator RunPreparationProbe()
    {
        Note("PROBE_ONLY: entry framing and physical ship interaction position; not a full game completion.");
        yield return Arrival("CampLevel");yield return CrossPortal("Portal13E",true,"BackroomsLevel");
        var ship=Object.FindAnyObjectByType<ShipEngine>();var console=Object.FindAnyObjectByType<ShipConsole>();
        Move(new Vector3(-3.4f,3.6f,4f),ship.transform.position);yield return .5f;
        Check((bool)Field(ship,"jugadorCerca")&&!console.PlayerIsNear,"Punto del motor activa su trigger fisico sin entrar a la consola");
        Move(console.GetComponent<Collider>().bounds.center-Vector3.up*.7f,console.transform.position);yield return .5f;
        Check(console.PlayerIsNear,"Punto de consola activa su trigger fisico");
        Check(errors.Count==0,"Preparacion sin errores de ejecucion");
    }
    static void Set(object target,string name,object value)=>target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(target,value);
    static CollectibleItem2 Item(string region,string id)=>Level(region).GetComponentsInChildren<CollectibleItem2>().First(i=>i.itemId==id&&!i.IsCollected);
    static IEnumerator Arrival(string region)
    {
        var director=Object.FindAnyObjectByType<LevelArrivalCinematics>();double limit=EditorApplication.timeSinceStartup+14f;
        while(!director.IsPlaying&&!director.HasVisited(region)&&EditorApplication.timeSinceStartup<limit)yield return .05f;
        Check(director.IsPlaying&&director.CurrentRegion==region,"Primera llegada presenta el objetivo de "+region);
        Check(Time.timeScale==0f&&UIManager.Instance.GameplayInputBlocked,"La presentacion protege y pausa el mundo en "+region);
        yield return 2f;yield return Screen("Llegada_"+region);
        if(region=="BackroomsLevel")
        {
            var camera=director.PresentationCamera;
            Check(!Physics.RaycastAll(camera.transform.position,camera.transform.forward,.8f,~0,QueryTriggerInteraction.Ignore).Any(hit=>hit.collider.GetComponentInParent<DoorScript.Door>()!=null),"La presentacion de Backrooms no encuadra la hoja del portal a quemarropa");
            Note("BACKROOMS_SHOT camera="+camera.transform.position+" player="+PlayerInventory2.Instance.transform.position+" forward="+camera.transform.forward);
        }
        while(director.IsPlaying&&EditorApplication.timeSinceStartup<limit)yield return .1f;
        Check(!director.IsPlaying&&Time.timeScale==1f&&PlayerInventory2.Instance.GameplayInputAllowed,"Vuelven tiempo, camara e interacciones en "+region);
        Check(Find<AudioListener>().Count(l=>l.enabled)==1,"Un unico AudioListener despues de "+region);
    }
    static IEnumerator CrossPortal(string sourceName,bool firstArrival=false,string region=null)
    {
        var portal=Find<PortalTeleport>().Single(p=>p.puertaOrigen!=null&&p.puertaOrigen.name==sourceName);var root=portal.puertaOrigen;
        Move(root.position+root.forward*1.6f,root.position-root.forward*3f+Vector3.up*1.5f);yield return .2f;
        var arriving=Object.FindAnyObjectByType<LevelArrivalCinematics>();if(arriving.IsPlaying)yield return Arrival(arriving.CurrentRegion);
        if(!portal.scriptPuerta.open)Call(portal.scriptPuerta,"TryToggleFromPlayer");
        Check(portal.scriptPuerta.open,"Requisitos de apertura satisfechos para "+sourceName);yield return 1.15f;
        var inventory=PlayerInventory2.Instance;var cc=inventory.GetComponent<CharacterController>();
        bool crossed=false;Action callback=()=>crossed=true;PortalTeleport.PlayerTeleported+=callback;
        for(int i=0;i<65&&!crossed;i++){cc.Move(-root.forward*.065f);yield return .02f;}
        PortalTeleport.PlayerTeleported-=callback;
        Check(crossed&&Vector3.Distance(inventory.transform.position,portal.puertaDestino.position)<3.5f,"Cruce fisico y destino correcto de "+sourceName+" a "+portal.puertaDestino.name);
        if(firstArrival)yield return Arrival(region);
        else{yield return .3f;Check(!Object.FindAnyObjectByType<LevelArrivalCinematics>().IsPlaying,"Revisitar por "+sourceName+" no repite presentaciones");}
    }
    static IEnumerator Collect(CollectibleItem2 item,string label,bool realKey=false)
    {
        string id=item.itemId;var inv=PlayerInventory2.Instance;int before=inv.mochila.TryGetValue(id,out int n)?n:0;
        Near(item);yield return .3f;
        if(realKey)
        {
            Check(CollectibleItem2.HasFocusedPickup,label+": objeto enfocado para E");Await(label+"_E");double limit=EditorApplication.timeSinceStartup+150f;
            while(item!=null&&!item.IsCollected&&EditorApplication.timeSinceStartup<limit)yield return .1f;ClearAwait();
        }
        else Check(item.TryCollectByProximity(inv,2.4f),label+": recogida valida con alcance y linea de vision");
        Check(inv.mochila.TryGetValue(id,out int after)&&after==before+1,label+": se agrega exactamente una unidad real al inventario");
        yield return .2f;
    }
    private static partial IEnumerator RunMain()
    {
        Note("Preparacion: desplazamientos controlados entre objetivos; cruces por CharacterController, callbacks reales de recogida y varias teclas nativas. Dano incidental aislado durante los desplazamientos; pruebas de combate con dano real. Sin fabricar orbes ni llaves.");
        var inv=PlayerInventory2.Instance;var stats=inv.GetComponent<PlayerStats>();
        var robots=Find<PatrollingEnemyAI>();var zombies=Find<CityZombieFlocking>();var tribes=Find<TribalSpearThrowerAI>();var monster=Object.FindAnyObjectByType<BackroomsMonsterAI>();
        foreach(var robot in robots)robot.cantidadDaño=0f;foreach(var z in zombies)z.attackDamagePercent=0f;monster.damage=0f;
        foreach(var tribe in tribes){tribe.InterruptForStun();tribe.enabled=false;}
        yield return Arrival("CampLevel");
        var director=Object.FindAnyObjectByType<LevelArrivalCinematics>();var ship=Object.FindAnyObjectByType<ShipEngine>();var console=Object.FindAnyObjectByType<ShipConsole>();
        Check(ship.orbesNecesarios==6&&ship.orbesDepositados==0&&!ship.navePreparada,"Nave nueva requiere seis orbes y empieza sin energia");
        foreach(string level in new[]{"CampLevel","HospitalLevel","RocksLevel","DesertLevel","CityLevel","BackroomsLevel"})Check(Level(level).GetComponentsInChildren<CollectibleItem2>().Count(i=>i.itemId=="orbe")==1,"Una unica orbe fisica en "+level);
        yield return Collect(Item("CampLevel","orbe"),"CAMP_ORB",true);
        Check(Orbs()==1,"Primera orbe obtenida en el campamento");
        yield return Collect(Item("CampLevel","pizza"),"Pizza del campamento");stats.currentHealth=50f;stats.UpdateUI();inv.EquiparObjeto("pizza");yield return .35f;Call(inv,"IntentarUsarObjeto");yield return 1f;
        Check(Mathf.Approximately(stats.currentHealth,80f)&&!inv.Has("pizza"),"Consumir pizza cura 30% y consume una unidad");
        yield return Collect(Item("CampLevel","soda"),"Bebida del campamento");inv.EquiparObjeto("soda");yield return .35f;Call(inv,"IntentarUsarObjeto");yield return 1f;
        Check(stats.tieneBuffEnergia&&stats.multiplicadorVelocidad>1f&&!inv.Has("soda"),"Bebida se consume y activa el beneficio de energia y velocidad");stats.Heal(100f);
        yield return CrossPortal("Portal1E",true,"HospitalLevel");
        var keyed=Find<PortalTeleport>().Single(p=>p.puertaOrigen.name=="Portal2E");
        if(keyed.scriptPuerta.requiresItemToOpen){Call(keyed.scriptPuerta,"TryToggleFromPlayer");Check(!keyed.scriptPuerta.open,"La puerta del hospital rechaza abrirse sin su llave");}
        yield return Collect(Item("HospitalLevel","llave"),"Llave hospital");
        yield return Collect(Item("HospitalLevel","orbe"),"Orbe hospital");Check(Orbs()==2,"Segunda orbe obtenida en el hospital");
        yield return CrossPortal("Portal2E",true,"RocksLevel");
        yield return RockCombat();
        yield return Collect(Item("RocksLevel","orbe"),"Orbe estatua rocas");Check(Orbs()==3,"Tercera orbe obtenida en RocksLevel");
        yield return CrossPortal("Portal11E",true,"DesertLevel");
        yield return SpearCombat();
        var desert=Object.FindAnyObjectByType<DesertOrbChase>();var desertOrb=Item("DesertLevel","orbe");Near(desertOrb);yield return .3f;
        Check(!desertOrb.TryCollectByProximity(inv,2.4f)&&desert.IsIntroducing&&Orbs()==3,"El primer intento dispara el escape del desierto sin otorgar la orbe");
        double deadline=EditorApplication.timeSinceStartup+8f;while(!desert.IsRunning&&EditorApplication.timeSinceStartup<deadline)yield return .1f;
        Check(desert.IsRunning&&desert.WaypointCount==10&&desert.Speed>inv.GetComponent<PlayerMovement>().walkSpeed,"La orbe recorre diez waypoints mas rapido que el jugador");
        Vector3 orbBefore=desertOrb.transform.position;yield return .4f;Check(Vector3.Distance(orbBefore,desertOrb.transform.position)>3f,"La orbe se desplaza de forma visible por el circuito");
        // Freeze only the avatar at a real circuit waypoint and wait for the orb to pass.
        var waypoint=((Transform[])Field(desert,"waypoints"))[0];Move(waypoint.position-Vector3.up*.9f,waypoint.position+Vector3.forward);deadline=EditorApplication.timeSinceStartup+45f;
        while(desertOrb!=null&&!desertOrb.IsCollected&&EditorApplication.timeSinceStartup<deadline){desertOrb.TryCollectByProximity(inv,2.4f);yield return .02f;}
        Check(Orbs()==4,"Cuarta orbe atrapada al interceptar fisicamente el circuito del desierto");
        yield return CrossPortal("Portal12E",true,"CityLevel");
        yield return CityCombat();
        var city=Object.FindAnyObjectByType<CityOrbChallenge>();
        for(int attempt=1;attempt<=4;attempt++)
        {
            Near(city.pickup);deadline=EditorApplication.timeSinceStartup+3f;while(city.Captures<attempt&&EditorApplication.timeSinceStartup<deadline)yield return .05f;
            Check(city.Captures==attempt&&city.IsEscaping&&Orbs()==4,"Acercamiento "+attempt+" hace escapar a la orbe sin entregarla");
            Vector3 start=city.OrbPosition;Move(inv.transform.position+Vector3.up*6f,city.OrbPosition);yield return .35f;
            Check(Vector3.Distance(start,city.OrbPosition)>.5f&&city.EnergyWake.emitting&&city.GroundTrace.positionCount>1,"Escape "+attempt+" tiene movimiento continuo, estela y rastro");
            deadline=EditorApplication.timeSinceStartup+50f;while(city.IsEscaping&&EditorApplication.timeSinceStartup<deadline)yield return .1f;
            Check(!city.IsEscaping,"La ruta "+attempt+" llega a una esquina transitable");yield return .6f;
        }
        Check(city.ReadyForFinalPickup&&!city.pickup.ProximityCollectionAllowed,"Quinto encuentro habilita E y evita recogida automatica");
        yield return Collect(city.pickup,"CITY_FINAL_ORB",true);Check(city.Completed&&Orbs()==5,"Quinta orbe obtenida tras cinco encuentros");
        yield return CrossPortal("Portal13E",true,"BackroomsLevel");
        Check(zombies.All(z=>!z.HasPlayerTarget),"Al cruzar el portal la horda vuelve a deambular");
        var maze=Object.FindAnyObjectByType<BackroomsLevel>();var seal=maze.orb.GetComponentInParent<BackroomsOrbSeal>();
        Near(maze.orb);yield return .2f;Call(maze.orb,"TryCollect");Check(!seal.Released&&Orbs()==5&&!maze.orb.IsCollected,"Las tres cerraduras impiden obtener la ultima orbe antes de resolverlas");
        yield return Collect(maze.keyLocations[0].GetComponent<CollectibleItem2>(),"Llave carmesi");
        yield return MonsterDeath();
        Check(Orbs()==5&&inv.Has("llave_carmesi"),"Morir y reaparecer conserva las cinco orbes y la llave real");
        yield return CrossPortal("Portal14S");monster.enabled=false;
        for(int i=1;i<3;i++)yield return Collect(maze.keyLocations[i].GetComponent<CollectibleItem2>(),"Llave laberinto "+(i+1));
        for(int i=0;i<3;i++)
        {
            var door=maze.doors[i];Move(door.transform.position+new Vector3(-1.4f,.125f,0f),door.transform.TransformPoint(door.interactionPoint));yield return .25f;
            Check(door.TryUnlock(inv)&&door.IsOpen&&!inv.Has(door.keyId),"Cerradura "+(i+1)+" consume unicamente su llave de color");
            Check(door.DoorAudio.isPlaying&&door.openingSound!=null,"La puerta "+(i+1)+" reproduce sonido al abrir");yield return 1.3f;
            Check(!Physics.Linecast(door.transform.position+new Vector3(-.7f,1.2f,0f),door.transform.position+new Vector3(.7f,1.2f,0f),1<<9,QueryTriggerInteraction.Ignore),"La puerta "+(i+1)+" abierta libera el paso fisico");
        }
        Check(seal.Released,"Las tres puertas liberan la orbe de Backrooms");yield return Collect(maze.orb,"BACKROOMS_FINAL_ORB",true);Check(Orbs()==6,"Las seis orbes de los seis niveles estan en el inventario");
        yield return CrossPortal("Portal14E");Check(director.PlayedCount==6,"Exactamente seis presentaciones durante toda la partida, sin repeticiones");
        Move(new Vector3(-3.4f,3.6f,4f),ship.transform.position);yield return .4f;inv.EquiparObjeto("orbe");yield return .35f;
        Check((bool)Field(ship,"jugadorCerca")&&!console.PlayerIsNear,"Motor alcanzable fuera del trigger de la consola");
        for(int i=1;i<=6;i++)
        {
            Await("SHIP_DEPOSIT_E_"+i);deadline=EditorApplication.timeSinceStartup+150f;while(ship.orbesDepositados<i&&EditorApplication.timeSinceStartup<deadline)yield return .1f;ClearAwait();
            Check(ship.orbesDepositados==i&&Orbs()==6-i,"Deposito E "+i+" registra y consume una orbe");
            if(i==5){Call(console,"InteractuarConConsola");ship.IniciarDespegue();Check(!ship.navePreparada&&!(bool)Field(ship,"despegando"),"Cinco orbes no permiten preparar ni despegar");}
        }
        Move(console.GetComponent<Collider>().bounds.center-Vector3.up*.7f,console.transform.position);yield return .4f;Check(console.PlayerIsNear,"La consola se alcanza fisicamente");
        Await("SHIP_CONSOLE_E");deadline=EditorApplication.timeSinceStartup+150f;while(!ship.navePreparada&&EditorApplication.timeSinceStartup<deadline)yield return .1f;ClearAwait();
        Check(ship.navePreparada&&!(bool)Field(ship,"despegando"),"Una E en la consola prepara sin iniciar accidentalmente el despegue");
        Move(new Vector3(-3.4f,3.6f,4f),ship.transform.position);yield return .4f;Await("SHIP_LAUNCH_E");deadline=EditorApplication.timeSinceStartup+150f;while(!(bool)Field(ship,"despegando")&&EditorApplication.timeSinceStartup<deadline)yield return .1f;ClearAwait();
        Check((bool)Field(ship,"despegando"),"La E en la nave inicia la secuencia final");yield return .5f;
        Check(PlayerInventory2.Instance==null&&Find<AudioListener>().Count(l=>l.enabled)==1,"Despegue aborda al jugador y usa una sola camara con audio");yield return Screen("Final_Despegue");
        deadline=EditorApplication.timeSinceStartup+12f;while(ship!=null&&!(bool)Field(ship,"mostrarFinal")&&EditorApplication.timeSinceStartup<deadline)yield return .1f;
        Check(ship!=null&&(bool)Field(ship,"mostrarFinal"),"La victoria muestra FIN antes de regresar al menu");yield return Screen("Final_FIN");
        yield return SceneWait("PrincipalMenu",15f);
        Check(Time.timeScale==1f&&Cursor.lockState==CursorLockMode.None&&Cursor.visible,"Regresar al menu restablece tiempo y cursor visible para seguir jugando");
        Check(Find<AudioListener>().Count(l=>l.enabled)==1&&PlayerInventory2.Instance==null,"Menu final sin jugador ni listeners residuales");
        var menu=Object.FindAnyObjectByType<MainMenuController>();menu.AbrirConfiguracion();Check(((GameObject)Field(menu,"panelConfiguracion")).activeSelf,"El menu sigue respondiendo despues de completar la partida");menu.VolverAlMenu();yield return Screen("Final_Regreso_Menu");
    }
}
#endif
