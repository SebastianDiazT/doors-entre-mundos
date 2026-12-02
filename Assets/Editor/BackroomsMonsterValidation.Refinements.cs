#if UNITY_EDITOR
using System;
using System.Linq;
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

public static partial class BackroomsMonsterValidation
{
    static IEnumerator RefinementsRun()
    {
        yield return 1.4f;
        var brain=Object.FindAnyObjectByType<BackroomsMonsterAI>();var level=brain.level;var player=PlayerInventory2.Instance.gameObject;var camera=player.GetComponentInChildren<Camera>();var movement=player.GetComponent<PlayerMovement>();
        brain.enabled=false;movement.enabled=false;foreach(var look in player.GetComponentsInChildren<MouseLook>())look.enabled=false;
        foreach(var zombie in Object.FindObjectsByType<CityZombieFlocking>())zombie.gameObject.SetActive(false);
        var entry=Object.FindObjectsByType<PortalTeleport>().Single(p=>p.puertaOrigen!=null&&p.puertaOrigen.name=="Portal13E");
        var exit=Object.FindObjectsByType<PortalTeleport>().Single(p=>p.puertaOrigen!=null&&p.puertaOrigen.name=="Portal13S");
        Check(entry.puertaDestino==exit.puertaOrigen&&exit.puertaDestino==entry.puertaOrigen,"13E en ciudad y 13S en Backrooms conservan su conexion bidireccional");
        Check(level.transform.Find("07_Luz_Entrada_Backrooms")!=null&&level.transform.Find("07_Luz_Entrada_Backrooms").GetComponentInChildren<Light>().intensity>1f,"Lampara estable al inicio, situada despues del portal");
        if(!entry.scriptPuerta.open)entry.scriptPuerta.OpenDoor();yield return 1.2f;
        foreach(var portal in new[]{entry,exit})
        {
            var root=portal.puertaOrigen;var perspective=root.GetComponentInChildren<PortalPerspective>();var vfx=root.GetComponent<PortalProximityVfx>();
            Check(!vfx.ParticlesEnabled&&!root.GetComponentsInChildren<ParticleSystem>(true).Any(s=>s.gameObject.activeInHierarchy&&s.isPlaying),root.name+" no genera particulas");
            var renderer=root.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="Quad");
            Check(renderer.sharedMaterial.shader.name=="CGVCM/PortalClear"&&perspective.clearDestinationView,root.name+" presenta la vista sin deformacion ni desenfoque");
            Check(perspective.portalCamera.targetTexture.width==512&&perspective.portalCamera.targetTexture.height==1024,root.name+" tiene textura independiente de 512x1024");
            var position=root.position+root.forward*2.6f;Move(player,position,root.position+Vector3.up*1.35f);yield return .55f;
            var cached=perspective.playerCamera!=null?perspective.playerCamera.GetComponent<Camera>():null;
            report.AppendLine("PORTAL_DEBUG "+root.name+" script="+perspective.enabled+" active="+perspective.gameObject.activeInHierarchy+" selfCamera="+(perspective.portalCamera==perspective.GetComponent<Camera>())+" view="+(cached==null?"NULL":cached.name+" enabled="+cached.enabled+" pos="+cached.transform.position)+" actual="+camera.transform.position+" source="+perspective.portalEntrada.position+" count="+perspective.RenderCount);
            Check(perspective.RenderCount>0,root.name+" actualiza realmente su camara cuando se observa");
            Capture(camera,"11_Vista_"+root.name);Capture(perspective.portalCamera,"12_Destino_"+root.name);
            float brightness=PortalBrightness(perspective.portalCamera.targetTexture);report.AppendLine("PORTAL_BRIGHTNESS "+root.name+" "+brightness);
            Check(brightness>.008f,root.name+" muestra un destino iluminado y reconocible");
        }
        // Walk through both existing triggers, including the narrow landing clearance.
        var cc=player.GetComponent<CharacterController>();
        foreach(var portal in new[]{entry,exit})
        {
            var root=portal.puertaOrigen;bool wasInside=portal==exit;
            Move(player,root.position+root.forward*1.8f,root.position-root.forward*3f+Vector3.up*1.4f);yield return .2f;
            for(int i=0;i<65&&level.Contains(player.transform.position)==wasInside;i++){cc.Move(-root.forward*.085f);yield return .025f;}
            Check(level.Contains(player.transform.position)!=wasInside,"El jugador cruza fisicamente "+root.name+" despues de los ajustes visuales");
            for(int i=0;i<15;i++){cc.Move(portal.puertaDestino.forward*.1f);yield return .02f;}
        }
        Move(player,new Vector3(0f,.15f,0f),Vector3.forward*3f+Vector3.up);brain.enabled=true;yield return .3f;
        Move(player,level.entrance.position+Vector3.right*.6f,level.entrance.position+Vector3.right*4f+Vector3.up);yield return .45f;
        Check(Mathf.Approximately(brain.orbitMinimum,18f)&&Mathf.Approximately(brain.orbitMaximum,32f),"La zona de deambular se amplio a 18-32m de camino");
        var hidden=brain.patrolPoints.First(p=>{float distance=brain.PathDistance(player.transform.position,p);return distance>24f&&distance<32f;});brain.Agent.Warp(hidden);
        var noise=player.GetComponent<BackroomsPlayerNoise>();int steps=noise.EmittedSteps;
        cc.height=.8f;cc.center=Vector3.up*.4f;movement.enabled=true;yield return .8f;
        Check(!movement.IsMoving&&!movement.IsCrouching&&cc.height>1.7f,"El jugador se levanta sin pulsar movimiento");
        Check(noise.EmittedSteps==steps&&brain.CurrentState!=BackroomsMonsterAI.State.Chase,"Levantarse sin desplazarse no produce pasos ni activa persecucion");
        for(int i=0;i<4;i++){cc.Move(Vector3.right*.01f);yield return .05f;}
        Check(noise.EmittedSteps==steps,"Los pequeños reajustes fisicos estando quieto tampoco producen pasos");movement.enabled=false;
        brain.Agent.Warp(hidden);yield return .1f;
        report.AppendLine("NOISE_DISTANCE "+brain.PathDistance(brain.transform.position,player.transform.position));
        Check(!brain.HearNoise(player.transform.position,noise.walkingRadius,"pasos"),"Caminar no se oye desde la nueva distancia de deambular");
        Check(brain.HearNoise(player.transform.position,noise.runningRadius,"carrera")&&brain.CurrentState==BackroomsMonsterAI.State.Chase,"Correr sigue alertando inmediatamente desde esa misma distancia");
        Check(Mathf.Approximately(noise.walkingRadius,12f)&&Mathf.Approximately(noise.runningRadius,40f),"Caminata reducida a 12m y carrera conservada en 40m");
        Check(brain.visual.transform.localScale.y>1.35f&&Mathf.Approximately(brain.Agent.radius,.34f)&&Mathf.Approximately(brain.Agent.height,2.4f),"Monstruo un 20 por ciento mas grande, con dimensiones de navegacion compatibles");
        Move(player,new Vector3(0f,.15f,0f),Vector3.forward*3f+Vector3.up);yield return .8f;
        var regression=Run();while(regression.MoveNext())yield return regression.Current;
    }
    static float PortalBrightness(RenderTexture rt)
    {
        var old=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(64,64,TextureFormat.RGB24,false);
        texture.ReadPixels(new Rect((rt.width-64)/2,(rt.height-64)/2,64,64),0,0);texture.Apply();float result=texture.GetPixels().Average(c=>(c.r+c.g+c.b)/3f);
        RenderTexture.active=old;Object.Destroy(texture);return result;
    }
    static IEnumerator TraverseAllDoors(BackroomsMonsterAI brain,GameObject player,PlayerInventory2 inventory)
    {
        var level=brain.level;brain.attackDistance=0f;
        foreach(var door in level.doors)
        {
            if(!door.IsOpen)
            {
                inventory.TryAdd(door.keyId);Move(player,door.transform.position+new Vector3(-1.4f,.125f,0),door.transform.TransformPoint(door.interactionPoint));yield return .2f;
                Check(door.TryUnlock(inventory),"Se abre "+door.keyName+" para comprobar el paso del monstruo grande");yield return .05f;
                Check(door.DoorAudio.isPlaying,"La apertura de "+door.keyName+" tambien tiene sonido");yield return 1.5f;
            }
            Vector3 after=door.transform.position+new Vector3(1.4f,.15f,0f);Move(player,after,door.transform.position+Vector3.up*1.5f);yield return .15f;
            brain.Agent.Warp(door.transform.position+new Vector3(-1.2f,.15f,0f));
            Check(brain.HearNoise(player.transform.position,40f,"carrera"),"El monstruo localiza al jugador al otro lado de "+door.keyName);
            double deadline=EditorApplication.timeSinceStartup+4f;float minimumScale=2f;
            while(brain.transform.position.x<door.transform.position.x+.55f&&EditorApplication.timeSinceStartup<deadline)
            {minimumScale=Mathf.Min(minimumScale,brain.visual.transform.localScale.y);yield return .03f;}
            Check(brain.transform.position.x>door.transform.position.x+.5f&&brain.Agent.isOnNavMesh,"El monstruo cruza realmente "+door.keyName+" sin atascarse");
            Check(minimumScale<1.3f,"La silueta se adapta al marco de "+door.keyName);yield return .15f;
        }
    }
}
#endif
