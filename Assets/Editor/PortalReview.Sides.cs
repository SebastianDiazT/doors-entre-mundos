#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class PortalReview
{
    static partial void StartSideAudit(){EditorSceneManager.SaveOpenScenes();SessionState.SetBool("PortalReview.Sides",true);SessionState.SetBool("PortalReview.Audit",true);EditorApplication.isPlaying=true;}
    static Color32[] ReadPixels(RenderTexture rt)
    {
        var old=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();var pixels=texture.GetPixels32();Object.Destroy(texture);RenderTexture.active=old;return pixels;
    }
    static float Difference(Color32[] a,Color32[] b)
    {double sum=0;for(int i=0;i<a.Length;i++)sum+=Math.Abs(a[i].r-b[i].r)+Math.Abs(a[i].g-b[i].g)+Math.Abs(a[i].b-b[i].b);return(float)(sum/(a.Length*3d*255d));}
    static IEnumerator RunSideAudit()
    {
        yield return 1.3f;
        var portals=Portals();var player=PlayerInventory2.Instance.gameObject;var camera=player.GetComponentInChildren<Camera>();
        player.GetComponent<PlayerMovement>().enabled=false;foreach(var look in player.GetComponentsInChildren<MouseLook>())look.enabled=false;
        foreach(var renderer in player.GetComponentsInChildren<Renderer>())renderer.enabled=false;
        foreach(var ai in Object.FindObjectsByType<TribalSpearThrowerAI>()){ai.InterruptForStun();ai.enabled=false;}
        foreach(var ai in Object.FindObjectsByType<PatrollingEnemyAI>()){ai.StopAllCoroutines();ai.enabled=false;}
        foreach(var zombie in Object.FindObjectsByType<CityZombieFlocking>())zombie.gameObject.SetActive(false);
        Object.FindAnyObjectByType<BackroomsMonsterAI>().enabled=false;
        foreach(var portal in portals){portal.enabled=false;portal.scriptPuerta.open=true;}
        var rt=new RenderTexture(320,180,24);camera.targetTexture=rt;camera.aspect=16f/9f;
        var marker=new Texture2D(2,2);marker.SetPixels(new[]{Color.green,Color.green,Color.green,Color.green});marker.Apply();
        Check(portals.Length==28,"Se verifican las dos caras de los 28 portales del mapa principal");
        foreach(var portal in portals)
        {
            var root=portal.puertaOrigen;var view=root.GetComponentInChildren<PortalPerspective>();var surface=view.portalSurface;
            var block=new MaterialPropertyBlock();block.SetTexture("_MainTex",marker);surface.SetPropertyBlock(block);
            foreach(int side in new[]{1,-1})
            {
                View(player,camera,surface.bounds.center+root.forward*(side*2f),Quaternion.LookRotation(-root.forward*side,root.up));
                int before=view.RenderCount;yield return .15f;
                Check(side>0?view.RenderCount>before:view.RenderCount==before,root.name+(side>0?": la cara de entrada actualiza su destino":": la cara trasera no renderiza el otro lugar"));
                surface.enabled=true;camera.Render();var withSurface=ReadPixels(rt);surface.enabled=false;camera.Render();var withoutSurface=ReadPixels(rt);surface.enabled=true;
                float difference=Difference(withSurface,withoutSurface);log.AppendLine("SIDE_PIXELS "+root.name+" side="+side+" difference="+difference.ToString("F6"));
                Check(side>0?difference>.002f:difference<.0001f,root.name+(side>0?": la imagen del portal es visible de frente":": por detras se ve exactamente el entorno local, sin imagen ni plano opaco"));
            }
            surface.SetPropertyBlock(null);
        }
        // Capture the real destination and the transparent reverse of the new camp portal.
        var camp=portals.Single(p=>p.puertaOrigen.name=="Portal14S");
        foreach(int side in new[]{1,-1})
        {
            var root=camp.puertaOrigen;var surface=root.GetComponentInChildren<PortalPerspective>().portalSurface;
            View(player,camera,surface.bounds.center+root.forward*(side*1.1f),Quaternion.LookRotation(-root.forward*side,root.up));yield return .2f;camera.Render();Object.Destroy(Capture(rt,side>0?"Portal14S_Cara_Entrada":"Portal14S_Cara_Trasera"));
        }
        camera.targetTexture=null;camera.transform.localPosition=new Vector3(0f,1.6f,0f);
        var cc=player.GetComponent<CharacterController>();camp.enabled=true;var campRoot=camp.puertaOrigen;
        // Reverse entry looking forward would pass the old gaze-only filter. It must stay local.
        BackroomsValidation.Move(player,campRoot.position-campRoot.forward*1.1f,campRoot.position+campRoot.forward*3f+Vector3.up*1.5f);yield return .1f;
        for(int step=0;step<28;step++){cc.Move(campRoot.forward*.06f);yield return .015f;}
        Check(Vector3.Distance(player.transform.position,campRoot.position)<3f,"Atravesar la cara trasera mirando hacia la puerta no teletransporta");
        BackroomsValidation.Move(player,campRoot.position-campRoot.forward*1.1f,campRoot.position-campRoot.forward*3f+Vector3.up*1.5f);yield return .1f;
        for(int step=0;step<28;step++){cc.Move(campRoot.forward*.06f);yield return .015f;}
        Check(Vector3.Distance(player.transform.position,campRoot.position)<3f,"Atravesar desde atras caminando de espaldas tampoco teletransporta");
        int teleports=0;Action onCross=()=>teleports++;PortalTeleport.PlayerTeleported+=onCross;
        BackroomsValidation.Move(player,campRoot.position+campRoot.forward*1.6f,campRoot.position-campRoot.forward*3f+Vector3.up*1.5f);yield return .1f;
        for(int step=0;step<48&&teleports==0;step++){cc.Move(-campRoot.forward*.06f);yield return .015f;}
        PortalTeleport.PlayerTeleported-=onCross;
        Check(teleports==1&&Vector3.Distance(player.transform.position,camp.puertaDestino.position)<3f,"La cara de entrada de 14S sigue permitiendo un cruce normal a Backrooms");
        var backrooms=portals.Single(p=>p.puertaOrigen.name=="Portal14E");camp.enabled=false;backrooms.enabled=true;
        BackroomsValidation.Move(player,backrooms.puertaOrigen.position+backrooms.puertaOrigen.forward*1.6f,backrooms.puertaOrigen.position-backrooms.puertaOrigen.forward*3f+Vector3.up*1.5f);yield return .1f;
        for(int step=0;step<48&&Vector3.Distance(player.transform.position,backrooms.puertaDestino.position)>3f;step++){cc.Move(-backrooms.puertaOrigen.forward*.06f);yield return .015f;}
        Check(Vector3.Distance(player.transform.position,backrooms.puertaDestino.position)<3f,"14E conserva su cruce normal al campamento por su cara de entrada");
        Check(errors.Count==0,"Sin errores ni excepciones durante las pruebas de una sola cara");
        log.AppendLine("Comparacion de pixeles de ambas caras con marcador temporal para los 28 portales. Cruces fisicos traseros, de espaldas y frontales con CharacterController. Ajustes de prueba descartados al detener Play.");
    }
}
#endif
