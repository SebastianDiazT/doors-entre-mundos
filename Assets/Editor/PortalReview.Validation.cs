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
using DoorScript;
using Object=UnityEngine.Object;

public static partial class PortalReview
{
    static IEnumerator audit;static double next;static StringBuilder log;static int passed;
    static readonly List<string> errors=new List<string>();
    static readonly List<Texture2D> thumbnails=new List<Texture2D>();
    [InitializeOnLoadMethod] static void RegisterAudit(){EditorApplication.update+=AuditTick;EditorApplication.playModeStateChanged+=AuditChanged;}
    static partial void StartAudit(){SessionState.SetBool("PortalReview.Sides",false);EditorSceneManager.SaveOpenScenes();SessionState.SetBool("PortalReview.Audit",true);EditorApplication.isPlaying=true;}
    static void AuditChanged(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("PortalReview.Audit",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){log=new StringBuilder("PORTAL_REVIEW_PLAYMODE\n");passed=0;errors.Clear();thumbnails.Clear();Application.logMessageReceived+=LogError;audit=SessionState.GetBool("PortalReview.Sides",false)?RunSideAudit():RunAudit();next=0;}
        if(state==PlayModeStateChange.EnteredEditMode){SessionState.SetBool("PortalReview.Audit",false);Application.logMessageReceived-=LogError;}
    }
    static void LogError(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message);}
    static void AuditTick()
    {
        if(audit==null||!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<next)return;
        try{if(!audit.MoveNext()){FinishAudit();return;}next=EditorApplication.timeSinceStartup+(audit.Current is float delay?delay:0f);}
        catch(Exception error){log.AppendLine("FAIL: "+error);FinishAudit();}
    }
    static void Check(bool value,string message){if(!value)throw new Exception(message);log.AppendLine("PASS "+(++passed)+": "+message);File.WriteAllText("Temp/PortalReview.progress.txt",log.ToString());}
    static void FinishAudit()
    {
        audit=null;Application.logMessageReceived-=LogError;foreach(string error in errors.Distinct())log.AppendLine("RUNTIME_ERROR: "+error);
        log.AppendLine("Passed: "+passed);if(!log.ToString().Contains("FAIL:")&&errors.Count==0)log.AppendLine("PORTAL_REVIEW_PLAYMODE_OK");
        File.WriteAllText(Report+(SessionState.GetBool("PortalReview.Sides",false)?"/Validacion_Cara_Unica.txt":SessionState.GetBool("PortalReview.Frames",false)?"/Validacion_Puerta_Salida.txt":"/Validacion_PlayMode.txt"),log.ToString());SessionState.SetBool("PortalReview.Frames",false);File.WriteAllText(Result,log.ToString());Time.timeScale=1f;EditorApplication.isPlaying=false;
    }
    static Texture2D Capture(RenderTexture rt,string name,int width=640,int height=360)
    {
        var old=RenderTexture.active;var small=RenderTexture.GetTemporary(width,height,0);Graphics.Blit(rt,small);RenderTexture.active=small;
        var texture=new Texture2D(width,height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();
        File.WriteAllBytes(Report+"/Capturas/"+name+".png",texture.EncodeToPNG());RenderTexture.active=old;RenderTexture.ReleaseTemporary(small);return texture;
    }
    static void View(GameObject player,Camera camera,Vector3 eye,Quaternion rotation)
    {
        player.GetComponent<CharacterController>().enabled=false;player.transform.SetPositionAndRotation(eye-Vector3.up*1.6f,Quaternion.Euler(0f,rotation.eulerAngles.y,0f));
        camera.transform.SetPositionAndRotation(eye,rotation);Physics.SyncTransforms();
    }
    static IEnumerator RunAudit()
    {
        yield return 1.5f;
        var portals=Portals();var player=PlayerInventory2.Instance.gameObject;var camera=player.GetComponentInChildren<Camera>();
        player.GetComponent<PlayerMovement>().enabled=false;foreach(var look in player.GetComponentsInChildren<MouseLook>())look.enabled=false;
        foreach(var renderer in player.GetComponentsInChildren<Renderer>())renderer.enabled=false;
        foreach(var ai in Object.FindObjectsByType<TribalSpearThrowerAI>()){ai.InterruptForStun();ai.enabled=false;}
        foreach(var ai in Object.FindObjectsByType<PatrollingEnemyAI>()){ai.StopAllCoroutines();ai.enabled=false;}
        foreach(var zombie in Object.FindObjectsByType<CityZombieFlocking>())zombie.gameObject.SetActive(false);
        var brain=Object.FindAnyObjectByType<BackroomsMonsterAI>();brain.enabled=false;
        var rt=new RenderTexture(640,360,24);camera.targetTexture=rt;camera.aspect=16f/9f;
        foreach(var portal in portals){portal.enabled=false;portal.scriptPuerta.open=true;}
        Check(portals.Length==28,"28 portales del mapa principal, incluido el nuevo par 14E/14S");
        Check(portals.Select(p=>p.puertaOrigen.GetComponentInChildren<Camera>().targetTexture).Distinct().Count()==28,"Cada portal tiene un render target independiente");
        int number=0;
        foreach(var portal in portals)
        {
            number++;var root=portal.puertaOrigen;var view=root.GetComponentInChildren<PortalPerspective>();var surface=view.portalSurface;
            var exitRenderers=portal.puertaDestino.GetComponentsInChildren<Renderer>(true);
            var originalRendering=exitRenderers.Select(renderer=>renderer.forceRenderingOff).ToArray();
            bool observedDestinationRender=false,exitHiddenDuringRender=true,restoredForPlayer=true;
            Camera.CameraCallback observe=renderingCamera=>
            {
                if(renderingCamera==view.portalCamera){observedDestinationRender=true;exitHiddenDuringRender&=exitRenderers.All(renderer=>renderer.forceRenderingOff);}
                if(renderingCamera==camera)for(int i=0;i<exitRenderers.Length;i++)restoredForPlayer&=exitRenderers[i].forceRenderingOff==originalRendering[i];
            };
            Camera.onPreCull+=observe;
            Check(view.portalEntrada==root&&view.portalSalida==portal.puertaDestino&&view.portalCamera==view.GetComponent<Camera>()&&view.playerCamera==camera.transform,root.name+": camara y destino visual coinciden con su teletransporte");
            Check(surface.sharedMaterial.shader.name=="CGVCM/PortalWindow"&&surface.sharedMaterial.mainTexture==view.portalCamera.targetTexture,root.name+": superficie nitida con textura correcta");
            Check(portal.scriptPuerta.otraPuerta==portal.puertaDestino.GetComponentInChildren<Door>(true),root.name+": apertura sincronizada con el destino real");
            Vector3 center=surface.bounds.center;var rotation=Quaternion.LookRotation(-root.forward,root.up);
            View(player,camera,center+root.forward*2f,rotation);int before=view.RenderCount;yield return .3f;
            Check(view.RenderCount>before,root.name+": actualiza la vista al observarlo de frente");
            var arrival=view.destinationViewAnchor!=null?view.destinationViewAnchor:portal.puertaDestino;
            Quaternion through=arrival.rotation*Quaternion.Euler(0f,180f,0f)*Quaternion.Inverse(root.rotation);
            Check(Vector3.Distance(view.portalCamera.transform.position,arrival.position+through*(camera.transform.position-root.position))<.005f&&Quaternion.Angle(view.portalCamera.transform.rotation,through*camera.transform.rotation)<.1f,root.name+": posicion y orientacion de ventana correctas");
            camera.Render();var front=Capture(rt,$"{number:00}_{root.name}_Frente");
            thumbnails.Add(front);
            var destination=Capture(view.portalCamera.targetTexture,$"{number:00}_{root.name}_Destino");
            var colors=destination.GetPixels();float mean=colors.Average(c=>c.grayscale);float variance=colors.Average(c=>(c.grayscale-mean)*(c.grayscale-mean));
            log.AppendLine("IMAGE "+root.name+" -> "+portal.puertaDestino.name+" brightness="+mean.ToString("F5")+" variance="+variance.ToString("F6"));Object.Destroy(destination);
            View(player,camera,center+root.forward*2f+root.right*.7f,Quaternion.LookRotation(-root.forward*2f-root.right*.7f,root.up));
            before=view.RenderCount;yield return .2f;
            Check(view.RenderCount>before&&Mathf.Approximately(view.portalCamera.fieldOfView,camera.fieldOfView),root.name+": se actualiza desde un lateral sin zoom artificial");
            camera.Render();Object.Destroy(Capture(rt,$"{number:00}_{root.name}_Lateral"));
            Camera.onPreCull-=observe;
            Check(observedDestinationRender&&exitHiddenDuringRender,root.name+": marco, hoja y superficie de salida excluidos al renderizar su destino");
            Check(restoredForPlayer&&exitRenderers.Select((renderer,i)=>renderer.forceRenderingOff==originalRendering[i]).All(value=>value),root.name+": puerta real restaurada para la camara del jugador y los otros portales");
        }
        BuildSheets();
        var entry=portals.Single(p=>p.puertaOrigen.name=="Portal14E");var exit=portals.Single(p=>p.puertaOrigen.name=="Portal14S");
        Check(entry.puertaDestino==exit.puertaOrigen&&exit.puertaDestino==entry.puertaOrigen,"Nuevo par 14 conectado en ambos sentidos");
        var level=brain.level;
        Check(level.transform.InverseTransformPoint(entry.puertaOrigen.position).z>40f&&level.transform.InverseTransformPoint(entry.puertaOrigen.position).x>46f,"14E situado en el extremo noreste del laberinto");
        var hidden=Physics.Linecast(new Vector3(0f,1.6f,0f),exit.puertaOrigen.position+Vector3.up*1.1f,out RaycastHit hit,~0,QueryTriggerInteraction.Ignore);
        log.AppendLine("HIDDEN_PORTAL sight blocked="+hidden+" hit="+(hidden?PathOf(hit.transform):"none"));
        View(player,camera,new Vector3(0f,1.6f,2f),Quaternion.LookRotation(new Vector3(7f,.5f,-10f)));yield return .2f;camera.Render();Object.Destroy(Capture(rt,"Campamento_Salida_Oculta"));
        var cc=player.GetComponent<CharacterController>();camera.targetTexture=null;camera.transform.localPosition=new Vector3(0f,1.6f,0f);
        foreach(var p in new[]{entry,exit})
        {
            p.enabled=true;var root=p.puertaOrigen;
            BackroomsValidation.Move(player,root.position+root.forward*1.6f,root.position-root.forward*2f+Vector3.up*1.5f);yield return .2f;
            bool startedInside=level.Contains(player.transform.position);
            for(int step=0;step<65&&level.Contains(player.transform.position)==startedInside;step++){cc.Move(-root.forward*.06f);yield return .02f;}
            Check(level.Contains(player.transform.position)!=startedInside,"Cruce fisico de "+root.name+" con CharacterController");
            Check(Vector3.Distance(player.transform.position,p.puertaDestino.position)<3f,"Salida de "+root.name+" junto al destino correcto");
            for(int step=0;step<10;step++){cc.Move(p.puertaDestino.forward*.08f);yield return .02f;}
            Check(!Physics.OverlapCapsule(player.transform.position+Vector3.up*.5f,player.transform.position+Vector3.up*1.5f,.2f,~0,QueryTriggerInteraction.Ignore).Any(c=>!c.transform.IsChildOf(player.transform)&&!c.transform.IsChildOf(p.puertaDestino)),"Espacio de salida libre en "+p.puertaDestino.name);
            p.enabled=false;
        }
        Check(errors.Count==0,"Sin errores de render ni excepciones durante la revision");
        log.AppendLine("Capturas individuales de frente, lateral y textura de destino de cada portal. Las posiciones de prueba y las puertas abiertas se descartan al salir de Play.");
    }
    static void BuildSheets()
    {
        for(int page=0;page<4;page++)
        {
            int start=page*7,count=Mathf.Min(7,thumbnails.Count-start);if(count<=0)break;
            var sheet=new Texture2D(1280,count*360,TextureFormat.RGB24,false);
            for(int i=0;i<count;i++)
            {
                sheet.SetPixels(0,(count-1-i)*360,640,360,thumbnails[start+i].GetPixels());
                string prefix=$"{start+i+1:00}_";
                string side=Directory.GetFiles(Report+"/Capturas",prefix+"*_Lateral.png").Single();var texture=new Texture2D(2,2);texture.LoadImage(File.ReadAllBytes(side));sheet.SetPixels(640,(count-1-i)*360,640,360,texture.GetPixels());Object.Destroy(texture);
            }
            sheet.Apply();File.WriteAllBytes(Report+$"/Revision_{page+1:00}.png",sheet.EncodeToPNG());Object.Destroy(sheet);
        }
        foreach(var thumbnail in thumbnails)Object.Destroy(thumbnail);thumbnails.Clear();
    }
}
#endif
