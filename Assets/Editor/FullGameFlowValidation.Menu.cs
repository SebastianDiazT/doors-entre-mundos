#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static partial class FullGameFlowValidation
{
    private static partial IEnumerator RunMenuAndTutorial()
    {
        yield return 1f;
        Check(SceneManager.GetActiveScene().name==SceneNames.PrincipalMenu,"La prueba empieza desde PrincipalMenu");
        foreach(var build in EditorBuildSettings.scenes.Where(scene=>scene.enabled))Check(File.Exists(build.path),"Escena de build presente: "+build.path);
        var menu=Object.FindAnyObjectByType<MainMenuController>();Check(menu!=null&&((GameObject)Field(menu,"panelMenuPrincipal")).activeSelf,"Menu principal visible y controlador disponible");
        Check(Find<AudioListener>().Count(l=>l.enabled)==1,"Menu con un unico AudioListener");
        var screen=Screen("01_Menu_Principal");while(screen.MoveNext())yield return screen.Current;
        menu.AbrirConfiguracion();Check(((GameObject)Field(menu,"panelConfiguracion")).activeSelf&&!((GameObject)Field(menu,"panelMenuPrincipal")).activeSelf,"Configuracion abre y oculta el panel anterior");
        float volume=GameSettings.MasterVolume,sensitivity=GameSettings.MouseSensitivity;
        menu.EstablecerVolumen(.67f);menu.EstablecerSensibilidad(125f);Check(Mathf.Approximately(AudioListener.volume,.67f)&&Mathf.Approximately(GameSettings.MouseSensitivity,125f),"Volumen y sensibilidad responden a sus controles");menu.EstablecerVolumen(volume);menu.EstablecerSensibilidad(sensitivity);menu.VolverAlMenu();
        int color=CharacterAppearance.SelectedColorIndex;menu.AbrirPersonalizar();menu.SeleccionarColor((color+1)%CharacterAppearance.ColorCount);yield return .4f;
        Check(((GameObject)Field(menu,"panelPersonalizar")).activeSelf&&CharacterAppearance.SelectedColorIndex==(color+1)%CharacterAppearance.ColorCount,"Personalizacion aplica el color seleccionado");menu.SeleccionarColor(color);menu.VolverAlMenu();
        menu.AbrirCreditos();Check(((GameObject)Field(menu,"panelCreditos")).activeSelf,"Creditos disponibles");menu.VolverAlMenu();menu.AbrirSalir();Check(((GameObject)Field(menu,"panelSalir")).activeSelf,"Confirmacion de salida disponible sin cerrar Unity");menu.VolverAlMenu();
        var start=Find<Button>().Where(b=>b.gameObject.activeInHierarchy&&b.interactable).Single(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentMethodName(i)=="IniciarJuego"));
        Check(start!=null,"Un unico boton Jugar visible y enlazado");start.onClick.Invoke();
        var wait=SceneWait("Level_Tutorial");while(wait.MoveNext())yield return wait.Current;
        var tutorial=Object.FindAnyObjectByType<Level01Tutorial>();var inventory=PlayerInventory2.Instance;
        Check(tutorial!=null&&inventory!=null&&inventory.GameplayInputAllowed,"Tutorial inicializa jugador, HUD e inventario");
        Check(LevelManager.Instance.NextSceneName==SceneNames.IntroLanding,"La salida del tutorial esta enlazada al aterrizaje");
        yield return 5.2f;Await("TUTORIAL_MOVE_WASD");double deadline=EditorApplication.timeSinceStartup+150f;
        while(Field(tutorial,"currentStep").ToString()=="Move"&&EditorApplication.timeSinceStartup<deadline)yield return .1f;ClearAwait();
        Check(Field(tutorial,"currentStep").ToString()=="Look","WASD real avanza el paso de movimiento");
        yield return 5.2f;Await("TUTORIAL_LOOK_MOUSE");deadline=EditorApplication.timeSinceStartup+150f;
        while(Field(tutorial,"currentStep").ToString()=="Look"&&EditorApplication.timeSinceStartup<deadline)yield return .1f;ClearAwait();
        Check(Field(tutorial,"currentStep").ToString()=="Pickup","Movimiento real del mouse avanza el paso de mirada");
        var core=Find<CollectibleItem2>().First(p=>p.itemId=="portal_core"||p.itemId=="orbe");Near(core);yield return .3f;
        Check(CollectibleItem2.HasFocusedPickup,"El nucleo del tutorial puede enfocarse y muestra la interaccion");Await("TUTORIAL_PICKUP_E");deadline=EditorApplication.timeSinceStartup+150f;
        while(core!=null&&!core.IsCollected&&EditorApplication.timeSinceStartup<deadline)yield return .1f;ClearAwait();
        Check(inventory.Has("orbe")||inventory.Has("portal_core"),"La E real recoge el nucleo");Check(Field(tutorial,"currentStep").ToString()=="InventoryKey","La recogida real actualiza el tutorial");
        yield return 5.2f;Await("TUTORIAL_INVENTORY_Q_OPEN");deadline=EditorApplication.timeSinceStartup+150f;
        while(!UIManager.Instance.IsInventoryOpen&&EditorApplication.timeSinceStartup<deadline)yield return .1f;ClearAwait();
        yield return .25f;
        Check(UIManager.Instance.IsInventoryOpen&&Time.timeScale==0f,"Q real abre la mochila y pausa la simulacion");
        Check(Field(tutorial,"currentStep").ToString()=="OpenDoor","Q real avanza el tutorial a la puerta");screen=Screen("02_Tutorial_Mochila");while(screen.MoveNext())yield return screen.Current;
        Await("TUTORIAL_INVENTORY_Q_CLOSE");deadline=EditorApplication.timeSinceStartup+150f;while(UIManager.Instance.IsInventoryOpen&&EditorApplication.timeSinceStartup<deadline)yield return .1f;ClearAwait();Check(Time.timeScale==1f,"Cerrar mochila devuelve el tiempo normal");
        var portal=Find<PortalTeleport>().First(p=>!p.scriptPuerta.requiresItemToOpen);var root=portal.puertaOrigen;
        Move(root.position+root.forward*1.1f,root.position+Vector3.up*1.3f);yield return .3f;
        Await("TUTORIAL_OPEN_DOOR_E");deadline=EditorApplication.timeSinceStartup+150f;while(!portal.scriptPuerta.open&&EditorApplication.timeSinceStartup<deadline)yield return .1f;ClearAwait();
        Check(portal.scriptPuerta.open&&portal.scriptPuerta.otraPuerta.open,"E real abre el portal y sincroniza su salida");yield return 1.1f;
        var cc=inventory.GetComponent<CharacterController>();bool crossed=false;Action crossing=()=>crossed=true;PortalTeleport.PlayerTeleported+=crossing;
        for(int i=0;i<65&&!crossed;i++){cc.Move(-root.forward*.065f);yield return .02f;}
        PortalTeleport.PlayerTeleported-=crossing;
        Check(crossed&&Vector3.Distance(inventory.transform.position,portal.puertaDestino.position)<3f,"El personaje cruza fisicamente el portal del tutorial");
        Check(Field(tutorial,"currentStep").ToString()=="KeyedDoor"||Field(tutorial,"currentStep").ToString()=="ReachExit","El cruce real actualiza el tutorial");
        foreach(var door in Find<DoorScript.Door>().Where(d=>d.requiresItemToOpen))Check(!string.IsNullOrWhiteSpace(door.requiredItemId),"Requisito de llave de tutorial valido: "+door.requiredItemId);
        screen=Screen("03_Tutorial_Portal");while(screen.MoveNext())yield return screen.Current;yield return 5.3f;
        var exit=Object.FindAnyObjectByType<LevelExit>();var bounds=exit.GetComponent<Collider>().bounds;
        Move(bounds.center+Vector3.back*2f-Vector3.up*.5f,bounds.center);yield return .1f;
        for(int i=0;i<45&&SceneManager.GetActiveScene().name=="Level_Tutorial";i++){cc.Move(Vector3.forward*.1f);yield return .02f;}
        wait=SceneWait(SceneNames.IntroLanding);while(wait.MoveNext())yield return wait.Current;
        Check(Object.FindAnyObjectByType<LandingIntroController>()!=null,"La salida fisica inicia el aterrizaje");
        yield return 3f;Check(Find<AudioListener>().Count(l=>l.enabled)==1,"Aterrizaje sin AudioListeners duplicados");
        var landscape=SceneManager.GetSceneByName(SceneNames.LevelMain);Check(landscape.IsValid()&&landscape.isLoaded&&SceneManager.GetActiveScene().name==SceneNames.IntroLanding,"La introduccion usa una copia aditiva del paisaje");
        Check(!Object.FindAnyObjectByType<LevelArrivalCinematics>().IsPlaying,"Las presentaciones de objetivos no interfieren con el aterrizaje");
        screen=Screen("04_Aterrizaje");while(screen.MoveNext())yield return screen.Current;
        wait=SceneWait(SceneNames.LevelMain,40f);while(wait.MoveNext())yield return wait.Current;
        Check(Orbs()==0&&Find<CollectibleItem2>().Count(p=>p.itemId=="orbe")==6,"La partida principal empieza limpia con seis orbes fisicas");
    }
}
#endif
