#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using DoorScript;
using Object=UnityEngine.Object;

public static partial class PortalReview
{
    static partial void Apply()
    {
        var scene=SceneManager.GetActiveScene();if(scene.name!="Level_Main")throw new Exception("Abrir Level_Main fuera de Play.");
        EditorSceneManager.SaveOpenScenes();Directory.CreateDirectory("Temp/PortalReviewBackups");
        File.Copy(scene.path,"Temp/PortalReviewBackups/Before_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity");
        Directory.CreateDirectory(Folder);Directory.CreateDirectory(Report+"/Capturas");AssetDatabase.Refresh();
        var oldLinks=Portals().ToDictionary(p=>p,p=>p.puertaDestino);
        AddPair();
        var report=new StringBuilder("PORTAL_REVIEW_CONFIGURED\n");
        var player=Object.FindAnyObjectByType<PlayerInventory2>().GetComponentInChildren<Camera>();
        foreach(var portal in Portals())
        {
            var root=portal.puertaOrigen;var destination=portal.puertaDestino;
            if(root==null||destination==null)throw new Exception("Portal sin enlace: "+portal.name);
            var camera=root.GetComponentInChildren<Camera>(true);var surface=root.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="Quad");
            var view=camera.GetComponent<PortalPerspective>();if(view==null)view=camera.gameObject.AddComponent<PortalPerspective>();
            if(view.portalSalida!=destination)report.AppendLine("FIX_VIEW_DESTINATION "+root.name+": "+PathOf(view.portalSalida)+" -> "+PathOf(destination));
            view.playerCamera=player.transform;view.portalEntrada=root;view.portalSalida=destination;view.portalCamera=camera;view.portalSurface=surface;
            var rocks=scene.GetRootGameObjects().First(g=>g.name=="RocksLevel").transform;
            if(destination.IsChildOf(rocks))
            {
                Vector3 direction=Vector3.ProjectOnPlane(BoundsOf(rocks.gameObject).center-destination.position,Vector3.up).normalized;
                if(direction.sqrMagnitude<.5f)direction=Vector3.forward;
                string anchorName="Vista_Llegada_"+root.name;var anchor=destination.Find(anchorName);
                if(anchor==null){anchor=new GameObject(anchorName).transform;anchor.SetParent(destination,false);}
                anchor.SetPositionAndRotation(destination.position+direction*2f+Vector3.up*.15f,Quaternion.LookRotation(direction,Vector3.up)*Quaternion.Euler(15f,0f,0f));
                view.destinationViewAnchor=anchor;Mark(anchor);
                report.AppendLine("UPRIGHT_ARRIVAL_VIEW "+root.name+" at "+destination.name+" (terrain portal pose retained)");
            }
            view.clearDestinationView=true;view.enabled=true;view.distanciaMaximaRender=65f;view.cuadrosPorSegundoCerca=30f;Mark(view);
            string path=Folder+"/Vista_"+root.name+".renderTexture";var rt=AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if(rt==null){rt=new RenderTexture(1024,768,24){name="Vista_"+root.name,antiAliasing=1,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};AssetDatabase.CreateAsset(rt,path);}
            camera.targetTexture=rt;camera.nearClipPlane=.03f;camera.depth=-2f;camera.enabled=false;camera.useOcclusionCulling=false;camera.allowHDR=false;camera.allowMSAA=false;Mark(camera);
            if(camera.GetComponent<RegionalAtmosphere>()==null)camera.gameObject.AddComponent<RegionalAtmosphere>();
            path=Folder+"/Ventana_"+root.name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(Shader.Find("CGVCM/PortalWindow")){name="Ventana_"+root.name};AssetDatabase.CreateAsset(material,path);}
            material.mainTexture=rt;Mark(material);surface.sharedMaterial=material;surface.shadowCastingMode=ShadowCastingMode.Off;surface.receiveShadows=false;Mark(surface);
            var vfx=root.GetComponent<PortalProximityVfx>();if(vfx!=null){vfx.Configure(material,Color.white);Mark(vfx);}
            var targetDoor=destination.GetComponentInChildren<Door>(true);
            if(portal.scriptPuerta.otraPuerta!=targetDoor){report.AppendLine("FIX_DOOR_SYNC "+root.name+" -> "+destination.name);portal.scriptPuerta.otraPuerta=targetDoor;Mark(portal.scriptPuerta);}
            report.AppendLine(root.name+" -> "+PathOf(destination)+" | independent RT 1024x768 | mapped viewpoint + clipped destination plane | "+root.position.ToString("F3"));
        }
        foreach(var pair in oldLinks)if(pair.Key.puertaDestino!=pair.Value)throw new Exception("Se cambio una conexion anterior.");
        var exitLamp=Object.FindObjectsByType<Light>(FindObjectsInactive.Include).FirstOrDefault(light=>light.name=="Luz_Tenue_Salida");
        if(exitLamp!=null){exitLamp.intensity=1.15f;exitLamp.range=5f;Mark(exitLamp);}
        report.AppendLine("Previous teleport destinations preserved: "+oldLinks.Count+". Total portals: "+Portals().Length);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        File.WriteAllText(Report+"/Configuracion.txt",report.ToString());File.WriteAllText(Result,report.ToString());
    }
    static void AddPair()
    {
        if(Portals().Any(p=>p.puertaOrigen.name=="Portal14E"||p.puertaOrigen.name=="Portal14S"))return;
        var maze=Object.FindAnyObjectByType<BackroomsLevel>();var camp=SceneManager.GetActiveScene().GetRootGameObjects().First(g=>g.name=="CampLevel").transform;
        var holder=new GameObject("08_Salida_Oculta_Campamento").transform;holder.SetParent(maze.transform,false);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Portal.prefab");
        var entry=(GameObject)PrefabUtility.InstantiatePrefab(prefab,holder);entry.name="Portal14E";
        entry.transform.localPosition=new Vector3(48f,.125f,41.25f);entry.transform.localRotation=Quaternion.Euler(0f,180f,0f);
        foreach(var t in entry.GetComponentsInChildren<Transform>(true))t.gameObject.layer=9;
        var exit=(GameObject)PrefabUtility.InstantiatePrefab(prefab,camp.Find("Portals"));exit.name="Portal14S";
        exit.transform.SetPositionAndRotation(new Vector3(9.3f,.025f,-11.2f),Quaternion.identity);
        var a=entry.GetComponentInChildren<PortalTeleport>(true);var b=exit.GetComponentInChildren<PortalTeleport>(true);
        a.puertaOrigen=entry.transform;a.puertaDestino=exit.transform;a.scriptPuerta=entry.GetComponentInChildren<Door>(true);
        b.puertaOrigen=exit.transform;b.puertaDestino=entry.transform;b.scriptPuerta=exit.GetComponentInChildren<Door>(true);
        a.scriptPuerta.otraPuerta=b.scriptPuerta;b.scriptPuerta.otraPuerta=a.scriptPuerta;
        foreach(var p in new[]{a,b})
        {
            p.scriptPuerta.ConfigureKeyRequirement("",false,false);Mark(p);Mark(p.scriptPuerta);Mark(p.puertaOrigen);
            var vfx=p.puertaOrigen.gameObject.AddComponent<PortalProximityVfx>();vfx.SetParticlesEnabled(false);Mark(vfx);
        }
        // A restrained lamp makes the newly reachable corner readable through the camp portal.
        var lamp=new GameObject("Luz_Tenue_Salida");lamp.transform.SetParent(holder,false);lamp.transform.localPosition=new Vector3(48f,3.25f,39.8f);lamp.layer=9;
        var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.intensity=.45f;light.range=4f;light.color=new Color(1f,.85f,.5f);light.cullingMask=1<<9;light.renderMode=LightRenderMode.ForcePixel;
        var fixture=GameObject.CreatePrimitive(PrimitiveType.Cube);fixture.name="Foco_Salida";fixture.transform.SetParent(lamp.transform,false);fixture.transform.localPosition=Vector3.up*.5f;fixture.transform.localScale=new Vector3(.45f,.06f,.13f);fixture.layer=9;
        Object.DestroyImmediate(fixture.GetComponent<Collider>());fixture.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Backrooms/Refinements/Tubo_Entrada.mat");
        Physics.SyncTransforms();
    }
}
#endif
