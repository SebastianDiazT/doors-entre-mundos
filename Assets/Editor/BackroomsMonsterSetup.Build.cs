#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Unity.AI.Navigation;
using Object=UnityEngine.Object;

public static partial class BackroomsMonsterSetup
{
    static AudioClip Clip(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/AudioClips/"+name+".mp3");
    static void Mark(Object obj){EditorUtility.SetDirty(obj);if(PrefabUtility.IsPartOfPrefabInstance(obj))PrefabUtility.RecordPrefabInstancePropertyModifications(obj);}
    [MenuItem("Tools/CGVCM/Backrooms/Añadir monstruo y audio (una vez)")]
    public static void Build()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var level=Object.FindAnyObjectByType<BackroomsLevel>();if(scene.name!="Level_Main"||level==null)throw new Exception("Abrir Level_Main con Backrooms.");
        if(level.GetComponentInChildren<BackroomsMonsterAI>(true)!=null)throw new Exception("El monstruo ya existe; no se reemplaza la ambientacion.");
        EditorSceneManager.SaveOpenScenes();Directory.CreateDirectory("Temp/BackroomsBackups");File.Copy(scene.path,"Temp/BackroomsBackups/Before_Monster_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity");
        Directory.CreateDirectory(Output);AssetDatabase.Refresh();
        var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);var layer=tags.FindProperty("layers").GetArrayElementAtIndex(10);
        if(!string.IsNullOrEmpty(layer.stringValue)&&layer.stringValue!="MonsterCinematic")throw new Exception("Layer 10 ocupado.");layer.stringValue="MonsterCinematic";tags.ApplyModifiedPropertiesWithoutUndo();
        foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))if(light.type==LightType.Directional){light.cullingMask&=~(1<<10);Mark(light);}
        var group=new GameObject("06_Monstruo_Mutante");group.transform.SetParent(level.transform,false);
        var root=new GameObject("MonsterMutant7_Backrooms");root.transform.SetParent(group.transform,false);root.transform.localPosition=new Vector3(8f,.2f,32f);root.layer=9;
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Import+"Prefab/Base mesh MonsterMutant7 skin1.prefab"),root.transform);visual.name="Visual_Monstruo";
        visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.identity;visual.transform.localScale=Vector3.one*1.15f;
        var material=new Material(Shader.Find("CGVCM/BackroomsInterior")){name="MonsterMutant7_Interior"};
        var source=AssetDatabase.LoadAssetAtPath<Material>(Import+"Materials/Mat_MonsterMutant7_Skin1.mat");
        material.mainTexture=source.mainTexture;material.SetTexture("_BumpMap",source.GetTexture("_BumpMap"));material.SetFloat("_BumpScale",.7f);material.color=new Color(.8f,.85f,.79f);AssetDatabase.CreateAsset(material,Output+"/Monster_Interior.mat");
        foreach(var t in visual.GetComponentsInChildren<Transform>(true))t.gameObject.layer=9;
        foreach(var renderer in visual.GetComponentsInChildren<Renderer>(true)){renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>material).ToArray();renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;Mark(renderer);}
        foreach(var collider in visual.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        var animator=visual.GetComponentInChildren<Animator>();animator.runtimeAnimatorController=CreateController();animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;Mark(animator);
        var capsule=root.AddComponent<CapsuleCollider>();capsule.radius=.34f;capsule.height=2.32f;capsule.center=Vector3.up*1.16f;
        var body=root.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
        var agent=root.AddComponent<NavMeshAgent>();agent.enabled=false;agent.radius=.34f;agent.height=2.4f;agent.speed=1.65f;agent.acceleration=14f;agent.angularSpeed=280f;agent.stoppingDistance=.55f;agent.autoBraking=true;
        agent.obstacleAvoidanceType=ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        var ignored=root.AddComponent<NavMeshModifier>();ignored.ignoreFromBuild=true;
        root.AddComponent<EnemyStun>();var audio=root.AddComponent<BackroomsMonsterAudio>();
        audio.wandering=Clip("monster_deambulando_lento");audio.detected=Clip("monster_findsyou");audio.near=Clip("monster_near");audio.nearAlternative=Clip("monster_near2");audio.pursuit=Clip("monster_persiguiendo");audio.running=Clip("monster_running");audio.killPlayer=Clip("monster_kill_player");
        root.AddComponent<BackroomsJumpscare>();var brain=root.AddComponent<BackroomsMonsterAI>();brain.level=level;brain.visual=visual;brain.animator=animator;
        brain.head=visual.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Character1_Head");
        var soundscape=group.AddComponent<BackroomsSoundscape>();soundscape.level=level;soundscape.ambience=Clip("horror_ambiente");
        foreach(var door in level.doors)
        {
            var modifier=door.hinge.GetComponent<NavMeshModifier>();if(modifier==null)modifier=door.hinge.gameObject.AddComponent<NavMeshModifier>();modifier.ignoreFromBuild=true;
            var leaf=door.hinge.GetComponentInChildren<BoxCollider>();var obstacle=leaf.gameObject.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;
            obstacle.center=leaf.center;obstacle.size=leaf.size;obstacle.carving=true;obstacle.carveOnlyStationary=true;obstacle.carvingTimeToStationary=.15f;
        }
        var query=NavMesh.CreateSettings();
        var navSettings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0]);
        var agents=navSettings.FindProperty("m_Settings");var names=navSettings.FindProperty("m_SettingNames");
        for(int i=0;i<agents.arraySize;i++)if(agents.GetArrayElementAtIndex(i).FindPropertyRelative("agentTypeID").intValue==query.agentTypeID)
        {
            var setting=agents.GetArrayElementAtIndex(i);setting.FindPropertyRelative("agentRadius").floatValue=.34f;setting.FindPropertyRelative("agentHeight").floatValue=2.4f;
            setting.FindPropertyRelative("agentClimb").floatValue=.3f;setting.FindPropertyRelative("agentSlope").floatValue=45f;
            if(names.arraySize<agents.arraySize)names.arraySize=agents.arraySize;names.GetArrayElementAtIndex(i).stringValue="BackroomsMonster";
        }
        navSettings.ApplyModifiedPropertiesWithoutUndo();query=NavMesh.GetSettingsByID(query.agentTypeID);
        agent.agentTypeID=query.agentTypeID;
        var surface=level.gameObject.AddComponent<NavMeshSurface>();surface.agentTypeID=query.agentTypeID;surface.collectObjects=CollectObjects.Children;surface.layerMask=1<<9;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        surface.overrideVoxelSize=true;surface.voxelSize=.08f;surface.overrideTileSize=true;surface.tileSize=128;
        // Bake the open passage, then let runtime obstacles carve the closed doors.
        var doorObstacles=level.doors.SelectMany(d=>d.hinge.GetComponentsInChildren<NavMeshObstacle>(true)).ToArray();
        var doorColliders=level.doors.SelectMany(d=>d.hinge.GetComponentsInChildren<Collider>(true)).ToDictionary(c=>c,c=>c.enabled);
        foreach(var obstacle in doorObstacles)obstacle.enabled=false;foreach(var item in doorColliders)item.Key.enabled=false;Physics.SyncTransforms();surface.BuildNavMesh();
        if(surface.navMeshData==null)throw new Exception("No se genero NavMesh de Backrooms.");AssetDatabase.CreateAsset(surface.navMeshData,Output+"/NavMesh_BackroomsMonster.asset");Mark(surface);
        foreach(var item in doorColliders)item.Key.enabled=item.Value;foreach(var obstacle in doorObstacles)obstacle.enabled=true;
        Physics.SyncTransforms();var filter=new NavMeshQueryFilter{agentTypeID=query.agentTypeID,areaMask=NavMesh.AllAreas};var points=new List<Vector3>();
        for(int y=0;y<level.rows;y++)for(int x=0;x<level.columns;x++)if(NavMesh.SamplePosition(level.transform.TransformPoint(new Vector3(x*4f,.15f,y*4f)),out var hit,.7f,filter))points.Add(hit.position);
        if(points.Count<135)throw new Exception("NavMesh incompleto: "+points.Count+" /143 celdas");brain.patrolPoints=points.ToArray();root.transform.position=points[0];
        var player=Object.FindAnyObjectByType<PlayerInventory2>();if(player!=null&&player.GetComponent<BackroomsPlayerNoise>()==null)player.gameObject.AddComponent<BackroomsPlayerNoise>();
        foreach(var name in new[]{"monster_deambulando_lento","monster_findsyou","monster_near","monster_near2","monster_persiguiendo","monster_running","monster_kill_player"})
        {
            var importer=AssetImporter.GetAtPath("Assets/Resources/AudioClips/"+name+".mp3") as AudioImporter;if(importer!=null){importer.forceToMono=true;importer.SaveAndReimport();}
        }
        foreach(var obj in new Object[]{brain,audio,soundscape,agent,level})Mark(obj);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var report=new StringBuilder("BACKROOMS_MONSTER_INSTALLED\n");report.AppendLine("Navigation cells: "+points.Count+" /143, dedicated agent type "+query.agentTypeID+", radius .34m, height 2.4m. Other NavMeshes unchanged.");
        report.AppendLine("Wander speed 1.65m/s; orbit path distance 8-19m; chase 4.8m/s. Hearing walk 24m, run 40m, crouch silent. Sight 5.5m, 96 degrees, crouched 3m.");
        report.AppendLine("Attacks: 50 health points, .58s windup, >2.1s between damage events. Lethal hit: first-person bite 1.85s, then existing death screen.");
        foreach(var clip in new[]{audio.wandering,audio.detected,audio.near,audio.nearAlternative,audio.pursuit,audio.running,audio.killPlayer,soundscape.ambience})report.AppendLine("AUDIO "+clip.name+" "+clip.length.ToString("F3")+" seconds");
        File.WriteAllText("Documentation/Backrooms/Monstruo_Configuracion.txt",report.ToString());File.WriteAllText("Temp/BackroomsMonster.result.txt",report.ToString());
    }
    static RuntimeAnimatorController CreateController()
    {
        var controller=AnimatorController.CreateAnimatorControllerAtPath(Output+"/Monster_Backrooms.controller");
        var stateMachine=controller.layers[0].stateMachine;
        var names=new[]{"Idle","Walk","Run","Attack","Bite"};var sources=new[]{"idle1","walk2","run1","attack1","attack5"};
        for(int i=0;i<names.Length;i++)
        {
            var source=AssetDatabase.LoadAllAssetsAtPath(Import+"Animations/MutantMonster2@"+sources[i]+".fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
            var clip=Object.Instantiate(source);clip.name=names[i];AnimationUtility.SetAnimationEvents(clip,Array.Empty<AnimationEvent>());
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=i<3;settings.loopBlend=i<3;AnimationUtility.SetAnimationClipSettings(clip,settings);AssetDatabase.CreateAsset(clip,Output+"/"+names[i]+".anim");
            var state=stateMachine.AddState(names[i]);state.motion=clip;if(i==0)stateMachine.defaultState=state;if(i==3)state.speed=1.65f;
        }
        return controller;
    }
    static void DiagnoseNavigation()
    {
        var level=Object.FindAnyObjectByType<BackroomsLevel>();var agent=level.GetComponentInChildren<NavMeshAgent>();
        var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=NavMesh.AllAreas};var s=new StringBuilder("DOOR_NAV_DIAGNOSTIC\n");
        foreach(var gate in level.doors)
        {
            Vector3 p=gate.transform.position;var path=new NavMeshPath();
            bool a=NavMesh.SamplePosition(p+new Vector3(-1f,.15f,0),out var ah,.5f,filter),b=NavMesh.SamplePosition(p+new Vector3(1f,.15f,0),out var bh,.5f,filter);
            if(a&&b)NavMesh.CalculatePath(ah.position,bh.position,filter,path);
            s.AppendLine(gate.name+" samples="+a+","+b+" positions="+ah.position+","+bh.position+" path="+path.status+" corners="+string.Join(";",path.corners.Select(c=>c.ToString("F2"))));
            for(int z=-4;z<=4;z++)
            {string row="";for(int x=-6;x<=6;x++)row+=NavMesh.SamplePosition(p+new Vector3(x*.25f,.15f,z*.25f),out var h,.1f,filter)?"o":"#";s.AppendLine(row);}
            Quaternion rotation=gate.hinge.localRotation;gate.hinge.localRotation=Quaternion.Euler(0f,100f,0f);Physics.SyncTransforms();
            for(float height=1.8f;height<2.6f;height+=.2f)
            {
                string row="";for(int x=-6;x<=6;x++)
                {
                    Vector3 basePoint=p+new Vector3(x*.25f,.15f,0f);
                    var hits=Physics.OverlapCapsule(basePoint+Vector3.up*.35f,basePoint+Vector3.up*(height-.35f),.34f,1<<9,QueryTriggerInteraction.Ignore);
                    row+=hits.Length==0?"o":"#";
                    if(x==0&&hits.Length>0)s.AppendLine("BLOCK_HEIGHT "+height+" colliders="+string.Join(",",hits.Select(c=>c.name)));
                }
                s.AppendLine("PHYSICAL "+height+" "+row);
            }
            gate.hinge.localRotation=rotation;Physics.SyncTransforms();
        }
        File.WriteAllText("Temp/BackroomsMonster.navigation.txt",s.ToString());
    }
    static void RebakeNavigation()
    {
        var level=Object.FindAnyObjectByType<BackroomsLevel>();var surface=level.GetComponent<NavMeshSurface>();
        var obstacles=level.doors.SelectMany(d=>d.hinge.GetComponentsInChildren<NavMeshObstacle>(true)).ToArray();
        var colliders=level.doors.SelectMany(d=>d.hinge.GetComponentsInChildren<Collider>(true)).ToDictionary(c=>c,c=>c.enabled);
        var s=new StringBuilder("CLEAN_BACKROOMS_NAV_BAKE\n");
        foreach(var obstacle in obstacles)obstacle.enabled=false;foreach(var item in colliders)item.Key.enabled=false;Physics.SyncTransforms();
        var sources=typeof(NavMeshSurface).GetMethod("CollectSources",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(surface,null) as List<NavMeshBuildSource>;
        s.AppendLine("Collected sources="+sources.Count);foreach(var source in sources)if(source.component!=null&&(source.component.name.Contains("Door")||source.component.name.Contains("Padlock")))s.AppendLine("DOOR_SOURCE "+source.component.name+" "+source.shape);
        surface.BuildNavMesh();var data=surface.navMeshData;AssetDatabase.CreateAsset(data,Output+"/NavMesh_Clean_"+DateTime.Now.ToString("HHmmss")+".asset");
        var filter=new NavMeshQueryFilter{agentTypeID=surface.agentTypeID,areaMask=NavMesh.AllAreas};
        foreach(var door in level.doors)
        {
            var p=door.transform.position;NavMesh.SamplePosition(p+new Vector3(-1f,.15f,0),out var a,.5f,filter);NavMesh.SamplePosition(p+new Vector3(1f,.15f,0),out var b,.5f,filter);
            var path=new NavMeshPath();NavMesh.CalculatePath(a.position,b.position,filter,path);s.AppendLine("CLEAN_ROUTE "+door.name+" "+path.status);
        }
        foreach(var item in colliders)item.Key.enabled=item.Value;foreach(var obstacle in obstacles)obstacle.enabled=true;Physics.SyncTransforms();
        Mark(surface);AssetDatabase.SaveAssets();EditorSceneManager.SaveOpenScenes();File.WriteAllText("Temp/BackroomsMonster.rebake.txt",s.ToString());
    }
}
#endif
