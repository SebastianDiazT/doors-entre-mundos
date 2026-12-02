#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class CityHordeSetup
{
    const string Request = "Temp/CityHorde.request", Result = "Temp/CityHorde.result.txt";
    const string Root = "Assets/Prefabs/CityLevel/Horde";
    static CityHordeSetup() { EditorApplication.update += Poll; }
    static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Request)) return;
        string action = File.ReadAllText(Request).Trim(); File.Delete(Request);
        try
        {
            if (action == "survey") Survey();
            else if (action == "setup") Setup();
        }
        catch (Exception ex) { File.WriteAllText(Result,ex.ToString()); Debug.LogException(ex); }
    }
    static GameObject City()
    {
        return SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g=>g.name=="CityLevel");
    }
    static Bounds BoundsOf(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(true);
        Bounds b = new Bounds(go.transform.position,Vector3.zero); bool first = true;
        foreach (Renderer r in renderers) { if(first) { b=r.bounds;first=false; } else b.Encapsulate(r.bounds); }
        return b;
    }
    static void Survey()
    {
        StringBuilder sb = new StringBuilder(); var city=City();
        sb.AppendLine("City: "+(city==null?"missing":city.transform.position+" scale="+city.transform.lossyScale+" bounds="+BoundsOf(city)));
        foreach(var camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            sb.AppendLine("Camera "+camera.name+" sees zombies="+((camera.cullingMask&(1<<8))!=0));
        foreach(var movement in Object.FindObjectsByType<PlayerMovement>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            sb.AppendLine("Player "+movement.name+" noise emitter="+(movement.GetComponent<PlayerCityNoise>()!=null));
        if(city!=null) foreach(Transform child in city.transform) sb.AppendLine(child.name+" local="+child.localPosition+" bounds="+BoundsOf(child.gameObject));
        Scene preview=EditorSceneManager.NewPreviewScene();
        try
        {
            foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Imports/Simple Vehicle Pack/Prefabs","Assets/Imports/Zombie/Built-In/Prefabs"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid); if(path.Contains("/Mobile/")) continue;
                var obj=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),preview);
                sb.AppendLine(path+" bounds="+BoundsOf(obj)+" colliders="+obj.GetComponentsInChildren<Collider>(true).Length);
                Object.DestroyImmediate(obj);
            }
            foreach(Object o in AssetDatabase.LoadAllAssetsAtPath("Assets/Imports/Zombie/Animations/ZombieAnimations.fbx"))
                if(o is AnimationClip clip) sb.AppendLine("Animation: "+clip.name+" length="+clip.length+" legacy="+clip.legacy);
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        File.WriteAllText(Result,sb.ToString());
    }
    [MenuItem("Tools/CGVCM/CityLevel/Añadir autos y horda (conservar entorno)")]
    public static void Setup()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Salir de Play antes de configurar.");
        GameObject city=City(); if(city==null) throw new InvalidOperationException("Abrir Level_Main con CityLevel.");
        if(city.transform.Find("08_Autos_con_Alarma")!=null) throw new InvalidOperationException("La ciudad ya tiene autos. Se conservaron sin duplicarlos.");
        Directory.CreateDirectory(Root); Directory.CreateDirectory("Documentation/CityLevel");
        Directory.CreateDirectory("Temp/CityHordeBackups");
        EditorSceneManager.SaveScene(city.scene);
        string stamp=DateTime.Now.ToString("yyyyMMdd_HHmmss");
        File.Copy(city.scene.path,"Temp/CityHordeBackups/Level_Main_before_horde_"+stamp+".unity");
        // Record every existing transform BEFORE adding anything; user decoration is never rebuilt.
        var original=city.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t,t=>JsonUtility.ToJson(new PoseSnapshot(t)));
        var tagManager=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layer=tagManager.FindProperty("layers").GetArrayElementAtIndex(8);
        if(!string.IsNullOrEmpty(layer.stringValue)&&layer.stringValue!="CityZombie") throw new InvalidOperationException("La capa 8 ya esta ocupada.");
        layer.stringValue="CityZombie";tagManager.ApplyModifiedProperties();
        Transform cars=Group(city.transform,"08_Autos_con_Alarma");
        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/AudioClips/alarma-coche-estacionamiento.mp3");
        if(clip==null) throw new FileNotFoundException("No se encontro el sonido de alarma.");
        var player=Object.FindAnyObjectByType<PlayerMovement>();
        int carCount=0;
        string[] models={"Car_1","Car_2","Car_3","Car_4","Taxi","Police_car"};
        foreach(float x in new[]{-79f,-27f,27f,79f}) foreach(float z in new[]{-60f,-44f,44f,60f})
            if(PlaceCar(cars,models[carCount%models.Length],new Vector3(x,0f,z),x<0f?180f:0f,clip,player)) carCount++;
        foreach(float z in new[]{-79f,-27f,27f,79f}) foreach(float x in new[]{-60f,-44f,44f,60f})
            if(PlaceCar(cars,models[carCount%models.Length],new Vector3(x,0f,z),z<0f?90f:270f,clip,player)) carCount++;
        if(PlaceCar(cars,"Bus_1",new Vector3(-79f,0f,11f),180f,clip,player)) carCount++;
        if(PlaceCar(cars,"Bus_2",new Vector3(79f,0f,-11f),0f,clip,player)) carCount++;
        Physics.SyncTransforms();
        Transform navigation=Group(city.transform,"09_Navegacion_de_la_Ciudad");
        var surface=navigation.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects=CollectObjects.Volume;surface.center=new Vector3(0f,3f,0f);surface.size=new Vector3(224f,12f,224f);
        surface.layerMask=1<<3;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        surface.overrideVoxelSize=true;surface.voxelSize=.12f;surface.overrideTileSize=true;surface.tileSize=128;
        surface.BuildNavMesh();
        if(surface.navMeshData==null) throw new InvalidOperationException("No se pudo construir la navegacion.");
        AssetDatabase.CreateAsset(surface.navMeshData,Root+"/CityHordeNavigation.asset");
        var controller=CreateAnimator();
        GameObject zombiePrefab=CreateZombiePrefab(controller,surface.agentTypeID);
        Transform horde=Group(city.transform,"10_Horda_Zombi");
        Vector2[] clusters={new Vector2(-24,-60),new Vector2(24,-56),new Vector2(-60,-24),new Vector2(60,-24),
            new Vector2(-24,56),new Vector2(24,60),new Vector2(-60,24),new Vector2(60,24),
            new Vector2(-76,-44),new Vector2(76,44),new Vector2(-44,76),new Vector2(44,-76)};
        var filter=new NavMeshQueryFilter{agentTypeID=surface.agentTypeID,areaMask=NavMesh.AllAreas};
        int zombieCount=0;
        foreach(Vector2 point in clusters) for(int n=0;n<6;n++)
        {
            Vector3 target=city.transform.TransformPoint(new Vector3(point.x+(n%2==0?-1.1f:1.1f),.15f,point.y+(n/2-1)*2.15f));
            if(!NavMesh.SamplePosition(target,out NavMeshHit hit,3f,filter)||Mathf.Abs(hit.position.y-city.transform.position.y)>.8f) continue;
            if(Physics.CheckCapsule(hit.position+Vector3.up*.45f,hit.position+Vector3.up*1.4f,.36f,1<<3,QueryTriggerInteraction.Ignore)) continue;
            var zombie=(GameObject)PrefabUtility.InstantiatePrefab(zombiePrefab,horde);
            zombie.name="Zombi_"+(++zombieCount).ToString("00"); zombie.transform.position=hit.position+Vector3.up*.035f;
            zombie.transform.localRotation=Quaternion.Euler(0f,(zombieCount*137)%360,0f);
            var ai=zombie.GetComponent<CityZombieFlocking>(); ai.player=player==null?null:player.transform;
            ai.moveSpeed=3.3f+(zombieCount%5)*.12f;
        }
        if(zombieCount<36) throw new InvalidOperationException("No hay suficientes puntos libres para la horda: "+zombieCount);
        CityZombieScatter.Disperse(city);
        if(player!=null && player.GetComponent<PlayerCityNoise>()==null) Undo.AddComponent<PlayerCityNoise>(player.gameObject);
        int preserved=original.Count(pair=>pair.Key!=null&&JsonUtility.ToJson(new PoseSnapshot(pair.Key))==pair.Value);
        if(preserved!=original.Count) throw new InvalidOperationException("Cambio inesperado en un transform existente.");
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(city.scene);EditorSceneManager.SaveScene(city.scene);
        Selection.activeGameObject=horde.gameObject;
        string report="CITY_HORDE_SETUP_COMPLETE\nAutos con alarma: "+carCount+"\nZombis: "+zombieCount+
            "\nTransforms anteriores conservados: "+preserved+"/"+original.Count+"\nNavMesh: "+Root+"/CityHordeNavigation.asset\n";
        File.WriteAllText(Result,report); File.WriteAllText("Documentation/CityLevel/Horda_Configuracion.txt",report); Debug.Log(report);
    }
    [Serializable] class PoseSnapshot
    {
        public Vector3 position,scale; public Quaternion rotation; public bool active;
        public PoseSnapshot(Transform t) {position=t.localPosition;rotation=t.localRotation;scale=t.localScale;active=t.gameObject.activeSelf;}
    }
    static Transform Group(Transform parent,string name)
    {var go=new GameObject(name);Undo.RegisterCreatedObjectUndo(go,"Configurar horda de ciudad");go.transform.SetParent(parent,false);return go.transform;}
    static bool PlaceCar(Transform parent,string model,Vector3 position,float yaw,AudioClip clip,PlayerMovement player)
    {
        var wrapper=new GameObject("Auto_"+model+"_"+(parent.childCount+1).ToString("00"));wrapper.transform.SetParent(parent,false);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Imports/Simple Vehicle Pack/Prefabs/"+model+".prefab");
        if(prefab==null) throw new FileNotFoundException(model);
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(prefab,wrapper.transform);
        Bounds b=BoundsOf(visual);visual.transform.position+=wrapper.transform.position-new Vector3(b.center.x,b.min.y,b.center.z);
        visual.transform.localScale*=2f;b=BoundsOf(visual);
        foreach(MonoBehaviour component in visual.GetComponentsInChildren<MonoBehaviour>(true)) if(component!=null) Object.DestroyImmediate(component);
        foreach(Collider collider in visual.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
        var body=wrapper.AddComponent<BoxCollider>();body.center=wrapper.transform.InverseTransformPoint(b.center);body.size=Vector3.Scale(b.size,new Vector3(.94f,.95f,.95f));
        wrapper.transform.localPosition=position+Vector3.up*.025f;wrapper.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
        Physics.SyncTransforms();
        // Reject parking spots occupied by the user's rearranged environment.
        Vector3 probe=wrapper.transform.TransformPoint(body.center);probe.y=parent.position.y+1f;
        if(Physics.CheckBox(probe,new Vector3(body.size.x*.45f,.35f,body.size.z*.45f),wrapper.transform.rotation,1<<3,QueryTriggerInteraction.Ignore))
        { Object.DestroyImmediate(wrapper); return false; }
        foreach(Transform t in wrapper.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=3;
        var audio=wrapper.AddComponent<AudioSource>();audio.playOnAwake=false;audio.clip=clip;audio.loop=true;audio.spatialBlend=1f;audio.volume=.72f;audio.minDistance=4f;audio.maxDistance=75f;audio.rolloffMode=AudioRolloffMode.Linear;
        var alarm=wrapper.AddComponent<CityCarAlarm>();alarm.alarmClip=clip;alarm.player=player==null?null:player.transform;
        Undo.RegisterCreatedObjectUndo(wrapper,"Colocar auto con alarma");return true;
    }
    static AnimationClip Clip(string name,bool loop)
    {
        string path=Root+"/"+name+".anim";var copy=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(copy!=null)return copy;
        var source=AssetDatabase.LoadAllAssetsAtPath("Assets/Imports/Zombie/Animations/ZombieAnimations.fbx").OfType<AnimationClip>().First(c=>c.name=="ZombieRig|"+name);
        copy=Object.Instantiate(source);copy.name=name;
        var settings=AnimationUtility.GetAnimationClipSettings(copy);settings.loopTime=loop;settings.loopBlend=loop;
        settings.keepOriginalPositionXZ=true;settings.keepOriginalOrientation=true;AnimationUtility.SetAnimationClipSettings(copy,settings);
        AssetDatabase.CreateAsset(copy,path);return copy;
    }
    static AnimatorController CreateAnimator()
    {
        string path=Root+"/CityZombie.controller";var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);if(controller!=null)return controller;
        controller=AnimatorController.CreateAnimatorControllerAtPath(path);controller.AddParameter("Speed",AnimatorControllerParameterType.Float);controller.AddParameter("Attack",AnimatorControllerParameterType.Trigger);
        var sm=controller.layers[0].stateMachine;var locomotion=sm.AddState("Idle_and_Flocking");
        var blend=new BlendTree{name="Locomotion",blendType=BlendTreeType.Simple1D,blendParameter="Speed",useAutomaticThresholds=false};
        AssetDatabase.AddObjectToAsset(blend,controller);blend.AddChild(Clip("Idle",true),0f);blend.AddChild(Clip("WalkFastFWD",true),3.5f);
        locomotion.motion=blend;sm.defaultState=locomotion;
        var attack=sm.AddState("Attack");attack.motion=Clip("Attack1",false);
        var transition=sm.AddAnyStateTransition(attack);transition.hasExitTime=false;transition.duration=.12f;transition.canTransitionToSelf=false;transition.AddCondition(AnimatorConditionMode.If,0f,"Attack");
        var back=attack.AddTransition(locomotion);back.hasExitTime=true;back.exitTime=.95f;back.duration=.18f;return controller;
    }
    static GameObject CreateZombiePrefab(AnimatorController controller,int agentType)
    {
        string path=Root+"/CityZombie.prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
        var go=new GameObject("CityZombie");
        // Reuse the model and bind the original textures to a city-specific Standard material.
        var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Imports/Zombie/Meshes/ZombieMesh.fbx");
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(model,go.transform);
        Bounds b=BoundsOf(visual);float scale=1.8f/Mathf.Max(.01f,b.size.y);visual.transform.localScale*=scale;b=BoundsOf(visual);
        visual.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
        var material=ZombieMaterial();
        foreach(Renderer r in visual.GetComponentsInChildren<Renderer>(true)) {var materials=r.sharedMaterials;for(int i=0;i<materials.Length;i++)materials[i]=material;r.sharedMaterials=materials;}
        var animator=visual.GetComponent<Animator>();if(animator==null)animator=visual.AddComponent<Animator>();
        animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
        Clip("Idle",true).SampleAnimation(visual,0f);
        foreach(Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=8;
        var capsule=go.AddComponent<CapsuleCollider>();capsule.center=new Vector3(0f,.9f,0f);capsule.height=1.8f;capsule.radius=.38f;
        var body=go.AddComponent<Rigidbody>();body.mass=55f;body.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
        body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        var ai=go.AddComponent<CityZombieFlocking>();ai.agentTypeID=agentType;
        var prefab=PrefabUtility.SaveAsPrefabAsset(go,path);Object.DestroyImmediate(go);return prefab;
    }
    static Material ZombieMaterial()
    {
        string path=Root+"/CityZombie.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null){material=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(material,path);}
        material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Imports/Zombie/Textures/ZombieColour.png");
        material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Imports/Zombie/Textures/ZombieNormals.png"));
        material.EnableKeyword("_NORMALMAP");material.SetFloat("_Glossiness",.12f);material.enableInstancing=true;EditorUtility.SetDirty(material);return material;
    }
}
#endif
