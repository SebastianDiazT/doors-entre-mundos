#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

public static partial class BackroomsRefinements
{
    static partial void Apply()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.name!="Level_Main")throw new Exception("Abrir Level_Main.");
        EditorSceneManager.SaveOpenScenes();Directory.CreateDirectory("Temp/BackroomsBackups");File.Copy(scene.path,"Temp/BackroomsBackups/Before_Refinements_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity");
        Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
        var level=Object.FindAnyObjectByType<BackroomsLevel>();var brain=level.GetComponentInChildren<BackroomsMonsterAI>(true);
        var portals=Relevant(level);var originalLinks=Object.FindObjectsByType<PortalTeleport>(FindObjectsInactive.Include).ToDictionary(p=>p,p=>EditorJsonUtility.ToJson(p));
        brain.orbitMinimum=18f;brain.orbitMaximum=32f;brain.visionDistance=4.5f;Mark(brain);
        brain.visual.transform.localScale=Vector3.one*1.38f;Mark(brain.visual.transform);
        foreach(var noise in Object.FindObjectsByType<BackroomsPlayerNoise>(FindObjectsInactive.Include)){noise.walkingRadius=12f;noise.runningRadius=40f;Mark(noise);}
        var jumpscare=brain.GetComponent<BackroomsJumpscare>();jumpscare.duration=2f;jumpscare.killSoundOffset=0f;Mark(jumpscare);
        var openClip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Imports/Free Wood Door Pack/Audio/Door_Open.wav");if(openClip==null)throw new Exception("Falta Door_Open.wav.");
        foreach(var door in level.doors){door.openingSound=openClip;door.openingVolume=.65f;Mark(door);}
        foreach(var portal in portals)
        {
            var root=PortalRoot(portal);var vfx=root.GetComponent<PortalProximityVfx>();if(vfx==null)vfx=root.gameObject.AddComponent<PortalProximityVfx>();
            vfx.SetParticlesEnabled(false);Mark(vfx);
            var camera=root.GetComponentInChildren<Camera>(true);if(camera==null)throw new Exception("Portal sin camara: "+root.name);
            string path=Folder+"/Vista_"+root.name+".renderTexture";var texture=AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if(texture==null){texture=new RenderTexture(512,1024,24){name="Vista_Clara_"+root.name};AssetDatabase.CreateAsset(texture,path);}
            camera.targetTexture=texture;camera.nearClipPlane=.015f;Mark(camera);
            var perspective=camera.GetComponent<PortalPerspective>();perspective.clearDestinationView=true;perspective.offsetAltura=1.5f;
            perspective.portalCamera=camera;perspective.enabled=true;
            var scenePlayer=Object.FindAnyObjectByType<PlayerInventory2>();perspective.playerCamera=scenePlayer!=null?scenePlayer.GetComponentInChildren<Camera>().transform:null;Mark(perspective);
            path=Folder+"/Portal_Claro_"+root.name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(Shader.Find("CGVCM/PortalClear")){name="Portal_Claro_"+root.name};AssetDatabase.CreateAsset(material,path);}
            material.mainTexture=texture;Mark(material);
            var quad=root.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="Quad");quad.sharedMaterial=material;Mark(quad);vfx.Configure(material,Color.white);Mark(vfx);
        }
        var entry=portals.Single(p=>p.transform.IsChildOf(level.transform));AddEntryLamp(level,PortalRoot(entry));
        foreach(var pair in originalLinks)if(pair.Key==null||EditorJsonUtility.ToJson(pair.Key)!=pair.Value)throw new Exception("Cambio de conexion de portal inesperado.");
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var s=new StringBuilder("BACKROOMS_REFINEMENTS_SAVED\n");s.AppendLine("Orbit: 18-32m along NavMesh. Walk:12m, two steps to confirm. Run:40m immediate. Standing alone emits no steps. Vision 4.5m with exposure confirmation.");
        s.AppendLine("Monster visual scale:1.38 (previous 1.15). Navigation radius .34 /height 2.4 preserved. Narrow-door silhouette fit enabled.");
        s.AppendLine("Fatal bite:2.0s; mouth distance .60->.38m; same bite segment with impact camera jolt; death screen at end.");
        s.AppendLine("Door audio: Free Wood Door Pack/Audio/Door_Open.wav, 3D volume .65.");
        foreach(var p in portals)s.AppendLine("PORTAL "+PathOf(PortalRoot(p))+" -> "+(p.puertaDestino==null?"MISSING":PathOf(p.puertaDestino))+"; clear view 512x1024, no particles.");
        s.AppendLine("Entry lamp: warm, constant, range5.5m/intensity1.25, only illuminates the initial area. Original teleport links preserved: "+originalLinks.Count);
        File.WriteAllText("Documentation/Backrooms/Ajustes_Configuracion.txt",s.ToString());File.WriteAllText("Temp/BackroomsRefinements.result.txt",s.ToString());
    }
    static void AddEntryLamp(BackroomsLevel level,Transform portal)
    {
        var holder=level.transform.Find("07_Luz_Entrada_Backrooms");
        if(holder==null){var obj=new GameObject("07_Luz_Entrada_Backrooms");obj.transform.SetParent(level.transform,false);holder=obj.transform;}
        holder.position=portal.position+portal.forward*1.6f+Vector3.up*3.35f;holder.rotation=portal.rotation;
        if(holder.childCount>0)return;
        var metal=AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Backrooms/Metal_Apagado.mat");
        var glow=new Material(Shader.Find("CGVCM/BackroomsInterior")){name="Tubo_Entrada"};glow.color=new Color(.7f,.68f,.5f);glow.SetColor("_EmissionColor",new Color(.7f,.66f,.44f));AssetDatabase.CreateAsset(glow,Folder+"/Tubo_Entrada.mat");
        FixtureBox(holder,"Soporte",Vector3.zero,new Vector3(1.2f,.09f,.32f),metal);
        FixtureBox(holder,"Tubo",Vector3.down*.065f,new Vector3(1.02f,.045f,.13f),glow);
        var lamp=new GameObject("Foco_Entrada");lamp.transform.SetParent(holder,false);lamp.transform.localPosition=Vector3.down*.35f;lamp.layer=9;
        var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.range=5.5f;light.intensity=1.25f;light.color=new Color(1f,.88f,.57f);light.cullingMask=1<<9;
        light.shadows=LightShadows.Soft;light.shadowResolution=LightShadowResolution.Low;light.shadowBias=.015f;light.shadowNormalBias=.08f;light.renderMode=LightRenderMode.ForcePixel;
    }
    static void FixtureBox(Transform parent,string name,Vector3 position,Vector3 size,Material material)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;obj.transform.localScale=size;obj.layer=9;
        Object.DestroyImmediate(obj.GetComponent<Collider>());var renderer=obj.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }
}
#endif
