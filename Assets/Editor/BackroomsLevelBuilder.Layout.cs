#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using DoorScript;
using Object=UnityEngine.Object;

public static partial class BackroomsLevelBuilder
{
    const int Width=13,Height=11,InteriorLayer=9;
    const float Cell=4f,FloorY=.125f;
    static Transform mazeRoot,architecture,props,lighting,objectives;
    static BackroomsLevel layout;
    static readonly Dictionary<Material,Material> converted=new Dictionary<Material,Material>();
    static Material metal,red,blue,amber,tube;
    static readonly Vector2Int[] directions={Vector2Int.right,Vector2Int.up,Vector2Int.left,Vector2Int.down};
    static readonly string[] keyIds={"llave_carmesi","llave_cobalto","llave_ambar"};
    static readonly string[] keyNames={"Llave carmesí","Llave cobalto","Llave ámbar"};
    static readonly Color[] keyColors={new Color(.72f,.07f,.055f),new Color(.055f,.24f,.8f),new Color(.9f,.53f,.055f)};
    static Transform Group(Transform parent,string name)
    {var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;}
    static void Mark(Object obj){EditorUtility.SetDirty(obj);if(PrefabUtility.IsPartOfPrefabInstance(obj))PrefabUtility.RecordPrefabInstancePropertyModifications(obj);}
    [MenuItem("Tools/CGVCM/Backrooms/Crear nivel (una sola vez)")]
    public static void BuildLevel()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.name!="Level_Main"||EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Abrir Level_Main fuera de Play.");
        if(scene.GetRootGameObjects().Any(g=>g.name=="BackroomsLevel"))throw new InvalidOperationException("El nivel ya existe. Se conserva el trabajo de ambientación sin reconstruirlo.");
        EditorSceneManager.SaveOpenScenes();Directory.CreateDirectory("Temp/BackroomsBackups");
        File.Copy(scene.path,"Temp/BackroomsBackups/Before_Backrooms_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity");
        var portalSnapshot=Object.FindObjectsByType<PortalTeleport>(FindObjectsSortMode.None).ToDictionary(p=>p,p=>EditorJsonUtility.ToJson(p));
        Directory.CreateDirectory(Output);Directory.CreateDirectory(ReportDir+"/Capturas");AssetDatabase.Refresh();
        ConfigureLayer();converted.Clear();
        metal=Plain("Metal_Apagado",new Color(.22f,.24f,.23f));
        red=Plain("Carmesi",keyColors[0]);blue=Plain("Cobalto",keyColors[1]);amber=Plain("Ambar",keyColors[2]);
        tube=Plain("Tubo_Fluorescente",new Color(.4f,.38f,.27f));
        mazeRoot=Group(null,"BackroomsLevel");mazeRoot.position=new Vector3(900f,-25f,-2400f);
        layout=mazeRoot.gameObject.AddComponent<BackroomsLevel>();layout.columns=Width;layout.rows=Height;layout.cellSize=Cell;
        layout.localBounds=new Bounds(new Vector3(32f,2f,20f),new Vector3(73f,8f,48f));
        architecture=Group(mazeRoot,"01_Arquitectura_Laberinto");props=Group(mazeRoot,"02_Mobiliario_y_Referencias");
        lighting=Group(mazeRoot,"03_Dos_Luces_Averiadas");objectives=Group(mazeRoot,"04_Tres_Llaves_y_Camara_Sellada");
        layout.passages=GenerateMaze();
        BuildArchitecture();BuildLandmarks();BuildObjectives();BuildLamps();
        var anchors=Group(mazeRoot,"05_Entrada_y_Portal");layout.entrance=Group(anchors,"Entrada_Jugador");layout.entrance.localPosition=new Vector3(0f,FloorY,20f);layout.entrance.localRotation=Quaternion.Euler(0f,90f,0f);
        AddRegion();ConnectNewPortals(anchors,scene);
        foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if(!light.transform.IsChildOf(mazeRoot)&&light.GetComponentInParent<PlayerInventory2>()==null){light.cullingMask&=~(1<<InteriorLayer);Mark(light);}
        var player=Object.FindAnyObjectByType<PlayerInventory2>();
        if(player!=null)
        {
            var movement=player.GetComponent<PlayerMovement>();movement.groundMask|=1<<InteriorLayer;Mark(movement);
            foreach(int i in Enumerable.Range(0,3))player.modelosVisuales.Add(new VisualObjeto{id=keyIds[i],prefabModelo=AssetDatabase.LoadAssetAtPath<GameObject>(Output+"/Llave_"+i+"_Mano.prefab")});Mark(player);
        }
        foreach(var ship in Object.FindObjectsByType<ShipEngine>(FindObjectsSortMode.None)){ship.orbesNecesarios=6;Mark(ship);}
        foreach(var pickup in Object.FindObjectsByType<CollectibleItem2>(FindObjectsSortMode.None))
            if(pickup.itemId=="orbe"){pickup.description="Una de las seis fuentes de energía necesarias para reactivar la nave.";Mark(pickup);}
        foreach(var pair in portalSnapshot)if(pair.Key==null||EditorJsonUtility.ToJson(pair.Key)!=pair.Value)throw new Exception("Cambió una conexión original de portal.");
        Mark(layout);Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        // Editable environment prefab, with its exit intentionally excluded from standalone duplication.
        PrefabUtility.SaveAsPrefabAsset(mazeRoot.gameObject,Output+"/BackroomsLevel.prefab");
        WriteMap();WriteSummary(portalSnapshot.Count);
        Selection.activeGameObject=mazeRoot.gameObject;SceneView.lastActiveSceneView?.Frame(new Bounds(mazeRoot.position+new Vector3(24f,0f,20f),new Vector3(55f,8f,46f)),false);
        File.WriteAllText("Temp/Backrooms.result.txt","BACKROOMS_BUILT\n"+File.ReadAllText(ReportDir+"/Configuracion.txt"));
    }
    static void ConfigureLayer()
    {
        var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layer=tags.FindProperty("layers").GetArrayElementAtIndex(InteriorLayer);
        if(!string.IsNullOrEmpty(layer.stringValue)&&layer.stringValue!="Backrooms")throw new Exception("Layer 9 ocupado.");
        layer.stringValue="Backrooms";tags.ApplyModifiedPropertiesWithoutUndo();
    }
    static Material Plain(string name,Color color)
    {
        var material=new Material(Shader.Find("CGVCM/BackroomsInterior")){name=name};material.color=color;
        material.enableInstancing=true;AssetDatabase.CreateAsset(material,Output+"/"+name+".mat");return material;
    }
    static Material Convert(Material source)
    {
        if(source==null)return metal;if(converted.TryGetValue(source,out var result))return result;
        result=new Material(Shader.Find("CGVCM/BackroomsInterior")){name=source.name+"_Interior"};
        // The import's shader is missing in BRP. Read the saved texture properties without modifying the import.
        var serialized=new SerializedObject(source);var tex=serialized.FindProperty("m_SavedProperties.m_TexEnvs");
        for(int i=0;i<tex.arraySize;i++)
        {
            var element=tex.GetArrayElementAtIndex(i);string key=element.FindPropertyRelative("first").stringValue;
            var value=element.FindPropertyRelative("second");string target=key=="_ColorTexture"?"_MainTex":key=="_Normal"?"_BumpMap":null;
            if(target==null)continue;result.SetTexture(target,value.FindPropertyRelative("m_Texture").objectReferenceValue as Texture);
            result.SetTextureScale(target,value.FindPropertyRelative("m_Scale").vector2Value);result.SetTextureOffset(target,value.FindPropertyRelative("m_Offset").vector2Value);
        }
        result.SetFloat("_BumpScale",.55f);result.enableInstancing=true;converted[source]=result;
        AssetDatabase.CreateAsset(result,Output+"/"+result.name+".mat");return result;
    }
    static GameObject Module(string path,Transform parent,Vector3 pos,float yaw=0f)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Source+"prefab/"+path+".prefab");if(source==null)throw new FileNotFoundException(path);
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(source,parent);obj.transform.localPosition=pos;obj.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
        foreach(var t in obj.GetComponentsInChildren<Transform>(true)){t.gameObject.layer=InteriorLayer;t.gameObject.isStatic=true;}
        foreach(var r in obj.GetComponentsInChildren<Renderer>(true))
        {r.sharedMaterials=r.sharedMaterials.Select(Convert).ToArray();r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;Mark(r);}
        return obj;
    }
    static GameObject Box(Transform parent,string name,Vector3 pos,Vector3 scale,Material material,bool solid=true)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(parent,false);obj.transform.localPosition=pos;obj.transform.localScale=scale;
        obj.layer=InteriorLayer;obj.isStatic=true;var r=obj.GetComponent<MeshRenderer>();r.sharedMaterial=material;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        if(!solid)Object.DestroyImmediate(obj.GetComponent<Collider>());return obj;
    }
    static int Index(int x,int y)=>y*Width+x;
    static int[] GenerateMaze()
    {
        var cells=new int[Width*Height];var visited=new bool[cells.Length];var stack=new Stack<Vector2Int>();var random=new System.Random(20261130);
        var current=new Vector2Int(0,5);visited[Index(0,5)]=true;stack.Push(current);
        while(stack.Count>0)
        {
            current=stack.Peek();var choices=Enumerable.Range(0,4).Where(d=>Inside(current+directions[d])&&!visited[Index((current+directions[d]).x,(current+directions[d]).y)]).ToArray();
            if(choices.Length==0){stack.Pop();continue;}int dir=choices[random.Next(choices.Length)];var next=current+directions[dir];
            Join(cells,current,dir);visited[Index(next.x,next.y)]=true;stack.Push(next);
        }
        foreach(var corner in new[]{new Vector2Int(2,2),new Vector2Int(7,7),new Vector2Int(9,2)})
            for(int x=corner.x;x<corner.x+2;x++)for(int y=corner.y;y<corner.y+2;y++)
            {if(x<corner.x+1)Join(cells,new Vector2Int(x,y),0);if(y<corner.y+1)Join(cells,new Vector2Int(x,y),1);}
        // A few alternative connections reduce forced backtracking, retaining many dead ends.
        for(int n=0;n<5;n++){var p=new Vector2Int(random.Next(1,Width-1),random.Next(1,Height-1));Join(cells,p,random.Next(2));}
        return cells;
    }
    static bool Inside(Vector2Int p)=>p.x>=0&&p.y>=0&&p.x<Width&&p.y<Height;
    static void Join(int[] cells,Vector2Int p,int d)
    {var next=p+directions[d];if(!Inside(next))return;cells[Index(p.x,p.y)]|=1<<d;cells[Index(next.x,next.y)]|=1<<((d+2)%4);}
    static void BuildArchitecture()
    {
        for(int y=0;y<Height;y++)for(int x=0;x<Width;x++)
        {
            var cell=Group(architecture,$"Modulo_{x:00}_{y:00}");cell.localPosition=new Vector3(x*Cell,0f,y*Cell);
            Module("Tiles/Tiles_01_Fill",cell,Vector3.zero);
            int bits=layout.passages[Index(x,y)];
            if((bits&1)==0&&!(x==Width-1&&y==5))Module("Walls/Wall",cell,new Vector3(2f,0f,0f),90f);
            if((bits&2)==0)Module("Walls/Wall",cell,new Vector3(0f,0f,2f));
            if(x==0)Module("Walls/Wall",cell,new Vector3(-2f,0f,0f),90f);
            if(y==0)Module("Walls/Wall",cell,new Vector3(0f,0f,-2f));
        }
        for(int i=0;i<4;i++)
        {
            float x=52f+i*4f;Module("Tiles/Tiles_01_Fill",architecture,new Vector3(x,0f,20f));
            Module("Walls/Wall",architecture,new Vector3(x,0f,18f));Module("Walls/Wall",architecture,new Vector3(x,0f,22f));
        }
        Module("Walls/Wall",architecture,new Vector3(66f,0f,20f),90f);
        // Solid thin shells seal tile seams and prevent flashlight/sun leaks from outside.
        Box(architecture,"Cubierta_Opaca",new Vector3(32f,4.05f,20f),new Vector3(69f,.3f,45f),metal);
        Box(architecture,"Base_Cerrada",new Vector3(32f,-.18f,20f),new Vector3(69f,.3f,45f),metal);
    }
    static GameObject GroundedProp(string name,Vector3 point,float yaw=0f)
    {
        var obj=Module("Props/"+name,props,point,yaw);var bounds=BoundsOf(obj);obj.transform.position+=Vector3.up*(mazeRoot.position.y+FloorY-bounds.min.y);return obj;
    }
    static void BuildLandmarks()
    {
        foreach(var p in new[]{new Vector3(8.9f,0,8.9f),new Vector3(29f,0,29f),new Vector3(37f,0,9f)})
        {
            GroundedProp("Props_Table2",p);GroundedProp("Props_Chair",p+new Vector3(1.1f,0,.6f),110f);
        }
        foreach(var p in new[]{new Vector3(2.9f,0,33f),new Vector3(18.8f,0,5f),new Vector3(46.8f,0,29f),new Vector3(26.8f,0,37f)})
            GroundedProp("Props_Locker",p,90f);
        foreach(var p in new[]{new Vector3(6.7f,0,16.8f),new Vector3(22.6f,0,32.8f),new Vector3(42.8f,0,12.8f)})
            GroundedProp("Props_TrashCan",p);
        // Sparse cues, with no glowing route or collectible counters.
        for(int i=0;i<3;i++)
        {
            var color=i==0?red:i==1?blue:amber;
            Box(props,"Marca_de_Sector_"+i,new Vector3(8f+i*16f,.58f,1.78f),new Vector3(.9f,.13f,.035f),color,false);
        }
    }
    static int[] Distances(int source)
    {
        var distances=Enumerable.Repeat(-1,Width*Height).ToArray();var queue=new Queue<int>();distances[source]=0;queue.Enqueue(source);
        while(queue.Count>0)
        {
            int i=queue.Dequeue();var p=new Vector2Int(i%Width,i/Width);
            for(int d=0;d<4;d++)if((layout.passages[i]&(1<<d))!=0)
            {var n=p+directions[d];int j=Index(n.x,n.y);if(distances[j]>=0)continue;distances[j]=distances[i]+1;queue.Enqueue(j);}
        }
        return distances;
    }
    static void BuildObjectives()
    {
        int start=Index(0,5);var distances=Distances(start);var chosen=new List<int>();var keyAnchors=new List<Transform>();
        for(int k=0;k<3;k++)
        {
            int sector=k;var candidates=Enumerable.Range(0,Width*Height).Where(i=>i!=start&&!chosen.Contains(i)&&distances[i]>=12&&
                (sector==0?i%Width<=4&&i/Width>=6:sector==1?i%Width>=5&&i/Width<=4:i%Width>=9&&i/Width>=7)).ToArray();
            int best=candidates.OrderByDescending(i=>distances[i]+((layout.passages[i]&(layout.passages[i]-1))==0?14:0)+chosen.Sum(c=>Distances(c)[i]/2)).First();chosen.Add(best);
            var pos=new Vector3((best%Width)*Cell,0f,(best/Width)*Cell);
            var table=GroundedProp("Props_Table1",pos+new Vector3(1.05f,0f,1f));table.name="Mesa_"+keyNames[k];
            var pickup=MakeKey(k,table.transform.position+Vector3.up*(BoundsOf(table).max.y-table.transform.position.y+.2f));keyAnchors.Add(pickup.transform);
        }
        layout.keyLocations=keyAnchors.ToArray();layout.doors=new BackroomsLockedDoor[3];
        for(int k=0;k<3;k++)
        {
            var gate=Group(objectives,"Puerta_"+(k+1)+"_"+keyNames[k]);gate.localPosition=new Vector3(52f+k*4f,0f,20f);gate.localRotation=Quaternion.Euler(0f,90f,0f);
            Module("Walls/WallDoor_A",gate,Vector3.zero);
            var door=gate.gameObject.AddComponent<BackroomsLockedDoor>();door.keyId=keyIds[k];door.keyName=keyNames[k];door.previousDoor=k==0?null:layout.doors[k-1];
            door.hinge=Group(gate,"Bisagra");door.hinge.localPosition=new Vector3(-.586f,0f,.175f);
            var leaf=Module("Walls/Wall_DoorSnapper",gate,Vector3.zero);leaf.transform.SetParent(door.hinge,true);
            MakeSolidDoorLeaf(leaf);
            foreach(var t in leaf.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;
            var color=k==0?red:k==1?blue:amber;
            var plate=Box(door.hinge,"Placa_Color",new Vector3(.59f,1.42f,.065f),new Vector3(.26f,.33f,.025f),color,false);plate.isStatic=false;
            var padlock=Module("Props/Props_Padlock",door.hinge,new Vector3(.98f,.98f,.075f));padlock.transform.localScale=Vector3.one*2f;
            foreach(var t in padlock.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;
            layout.doors[k]=door;
        }
        var orbSource=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Inventory/Orbe.prefab");
        var orb=(GameObject)PrefabUtility.InstantiatePrefab(orbSource,objectives);orb.name="Orbe_Energia_Backrooms";orb.transform.localPosition=new Vector3(64f,1.15f,20f);
        var seal=orb.AddComponent<BackroomsOrbSeal>();seal.doors=layout.doors;
        layout.orb=orb.GetComponentInChildren<CollectibleItem2>();layout.orb.displayName="Orbe de energía";layout.orb.bobHeight=.065f;
        var so=new SerializedObject(layout.orb);so.FindProperty("pickupRoot").objectReferenceValue=orb;so.FindProperty("requirePressE").boolValue=true;so.ApplyModifiedPropertiesWithoutUndo();
        foreach(var l in orb.GetComponentsInChildren<Light>(true))l.enabled=false;
        Box(objectives,"Pedestal_Orbe",new Vector3(64f,.36f,20f),new Vector3(.8f,.48f,.8f),metal);
    }
    static CollectibleItem2 MakeKey(int index,Vector3 position)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Inventory/CollectibleKey.prefab");
        var key=(GameObject)PrefabUtility.InstantiatePrefab(source,objectives);key.name=keyNames[index];key.transform.position=position;
        foreach(var l in key.GetComponentsInChildren<Light>(true))l.enabled=false;
        var bounds=BoundsOf(key);key.transform.localScale*=.4f/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
        bounds=BoundsOf(key);key.transform.position+=position-bounds.center;
        foreach(var t in key.GetComponentsInChildren<Transform>(true))t.gameObject.layer=InteriorLayer;
        var tint=index==0?red:index==1?blue:amber;
        foreach(var renderer in key.GetComponentsInChildren<Renderer>(true))
        {renderer.sharedMaterials=renderer.sharedMaterials.Select(_=>tint).ToArray();renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;Mark(renderer);}
        var pickup=key.GetComponentInChildren<CollectibleItem2>();pickup.itemId=keyIds[index];pickup.displayName=keyNames[index];
        pickup.description="La etiqueta coincide con una de las cerraduras de la cámara sellada.";pickup.bobHeight=.025f;pickup.spinSpeed=24f;
        var so=new SerializedObject(pickup);so.FindProperty("pickupRoot").objectReferenceValue=key;so.FindProperty("requirePressE").boolValue=true;so.ApplyModifiedPropertiesWithoutUndo();Mark(pickup);
        // Hand models are plain visuals; no live pickup behaviours, lights, or physics.
        var hand=Object.Instantiate(key);hand.name="Llave_"+index+"_Mano";
        foreach(var c in hand.GetComponentsInChildren<CollectibleItem2>(true))Object.DestroyImmediate(c);
        foreach(var c in hand.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
        foreach(var c in hand.GetComponentsInChildren<Light>(true))Object.DestroyImmediate(c);
        foreach(var t in hand.GetComponentsInChildren<Transform>(true))t.gameObject.layer=InteriorLayer;
        PrefabUtility.SaveAsPrefabAsset(hand,Output+"/Llave_"+index+"_Mano.prefab");Object.DestroyImmediate(hand);
        return pickup;
    }
    static void BuildLamps()
    {
        foreach(int i in Enumerable.Range(0,2))
        {
            var fixture=Group(lighting,"Fluorescente_Parpadeante_"+(i+1));fixture.localPosition=i==0?new Vector3(8f,3.52f,12f):new Vector3(40f,3.52f,32f);
            Box(fixture,"Soporte",Vector3.zero,new Vector3(1.4f,.1f,.32f),metal,false);
            var lightTube=Box(fixture,"Tubo",new Vector3(0f,-.07f,0f),new Vector3(1.16f,.05f,.16f),tube,false);
            var go=Group(fixture,"Luz");go.localPosition=Vector3.down*.2f;go.gameObject.layer=InteriorLayer;
            var lamp=go.gameObject.AddComponent<Light>();lamp.type=LightType.Point;lamp.range=5.2f;lamp.intensity=.55f;lamp.color=new Color(1f,.89f,.57f);
            lamp.shadows=LightShadows.Soft;lamp.shadowBias=.015f;lamp.shadowNormalBias=.08f;lamp.shadowResolution=LightShadowResolution.Low;lamp.renderMode=LightRenderMode.ForcePixel;lamp.cullingMask=1<<InteriorLayer;
            var flicker=fixture.gameObject.AddComponent<BackroomsFlickeringLight>();flicker.lamp=lamp;flicker.tube=lightTube.GetComponent<Renderer>();flicker.phase=i*4.13f+.37f;
        }
        foreach(var p in new[]{new Vector3(0f,3.56f,20f),new Vector3(20f,3.56f,28f),new Vector3(32f,3.56f,8f),new Vector3(48f,3.56f,20f)})
            Box(lighting,"Luminaria_Sin_Corriente",p,new Vector3(1.4f,.09f,.32f),metal,false);
    }
    static void AddRegion()
    {
        var env=Object.FindAnyObjectByType<WorldRegionEnvironment>();if(env==null)throw new Exception("Falta el sistema de atmósfera regional.");
        env.regions=env.regions.Concat(new[]{new WorldRegionEnvironment.Region{name="BackroomsLevel",bounds=new Bounds(mazeRoot.TransformPoint(layout.localBounds.center),layout.localBounds.size),horizon=Color.black,zenith=Color.black,fogStart=14f,fogEnd=29f,farClip=40f,interior=true}}).ToArray();Mark(env);
    }
    static void ConnectNewPortals(Transform anchors,Scene scene)
    {
        var camp=scene.GetRootGameObjects().First(g=>g.name=="CampLevel").transform;
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Portal.prefab");
        var outside=(GameObject)PrefabUtility.InstantiatePrefab(prefab,camp);outside.name="Portal_Backrooms_Entrada";outside.transform.position=new Vector3(13f,.125f,9f);outside.transform.rotation=Quaternion.Euler(0f,180f,0f);
        var inside=(GameObject)PrefabUtility.InstantiatePrefab(prefab,anchors);inside.name="Portal_Backrooms_Regreso";inside.transform.localPosition=new Vector3(-.7f,FloorY,20f);inside.transform.localRotation=Quaternion.Euler(0f,90f,0f);
        // Unique render targets prevent the new pair from overwriting any existing portal view.
        var rtA=new RenderTexture(512,768,24){name="Backrooms_Vista_Interior"};var rtB=new RenderTexture(512,768,24){name="Backrooms_Vista_Campamento"};
        AssetDatabase.CreateAsset(rtA,Output+"/Vista_Interior.renderTexture");AssetDatabase.CreateAsset(rtB,Output+"/Vista_Campamento.renderTexture");
        PortalPairBinder.Bind(outside,inside,rtA,rtB,new Color(.52f,.45f,.16f),new Color(.38f,.5f,.55f));
        foreach(var portal in new[]{outside,inside})
        {
            var door=portal.GetComponentInChildren<Door>(true);door.ConfigureKeyRequirement("",false,false);
            var quad=portal.transform.GetComponentsInChildren<Renderer>(true).First(r=>r.name=="Quad");
            var material=quad.sharedMaterial;AssetDatabase.CreateAsset(material,Output+"/"+portal.name+".mat");
            foreach(var c in portal.GetComponentsInChildren<Component>(true))if(c is MonoBehaviour||c is Camera||c is Renderer)Mark(c);
            var camera=portal.GetComponentInChildren<Camera>(true);if(camera.GetComponent<RegionalAtmosphere>()==null)camera.gameObject.AddComponent<RegionalAtmosphere>();
        }
        // A shallow recess accommodates the return portal without opening the exterior shell.
        Box(props,"Zocalo_Entrada",new Vector3(-1.2f,.17f,20f),new Vector3(1.4f,.09f,2f),metal);
    }
    static void WriteSummary(int oldPortals)
    {
        var s=new StringBuilder("BACKROOMS_LEVEL_CONFIGURATION\n");s.AppendLine("Root: BackroomsLevel @ "+mazeRoot.position);
        s.AppendLine("Maze: 13 x 11 cells, 4m each; 52 x 44m plus 16m vault passage. Solid floor, ceiling and boundaries.");
        s.AppendLine("Entry: "+layout.entrance.position+" | Camp portal: (13, .125, 9)");
        s.AppendLine("Lights: 2 flickering fixtures, range 5.2m, max intensity .55. No ambient lighting in interior materials. Sun excluded from Backrooms layer.");
        s.AppendLine("Flashlight: existing F binding; intensity capped .8 and range 18m only inside, previous values restored outside. Ground mask includes Backrooms.");
        for(int i=0;i<3;i++)s.AppendLine(keyIds[i]+" @ "+layout.keyLocations[i].position+" -> gate "+(i+1)+" @ "+layout.doors[i].transform.position);
        s.AppendLine("Each unique key is consumed once. Gates stay open. Orb requires E and all three unlocked gates. Hospital key is not accepted.");
        s.AppendLine("Mission: 6 orbs. Existing orbs and enemy behaviours preserved. MonsterMutant7 has NOT been placed or configured.");
        s.AppendLine("Original portal serializations preserved: "+oldPortals+". New linked pair added; no original connections changed.");
        File.WriteAllText(ReportDir+"/Configuracion.txt",s.ToString());
    }
    static void Polish()
    {
        layout=Object.FindAnyObjectByType<BackroomsLevel>();if(layout==null)throw new Exception("Falta el nivel.");mazeRoot=layout.transform;
        foreach(var door in layout.doors)
        {
            var leaf=door.hinge.GetComponentsInChildren<Transform>().First(t=>t.name=="Wall_DoorSnapper");MakeSolidDoorLeaf(leaf.gameObject);
            if(door.hinge.Find("Placa_Color_Frontal")==null)
            {
                var material=door.hinge.Find("Placa_Color").GetComponent<Renderer>().sharedMaterial;
                var plate=Box(door.hinge,"Placa_Color_Frontal",new Vector3(.59f,1.42f,-.12f),new Vector3(.26f,.33f,.025f),material,false);plate.isStatic=false;
            }
        }
        var exit=mazeRoot.GetComponentsInChildren<PortalTeleport>(true).Single();exit.puertaOrigen.localPosition=new Vector3(-.7f,FloorY,20f);Mark(exit.puertaOrigen);
        exit.puertaDestino.rotation=Quaternion.Euler(0f,180f,0f);Mark(exit.puertaDestino);
        // Move only the three key desks, leaving cell centres free for future pursuit/navigation.
        foreach(var table in mazeRoot.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Mesa_Llave")))
        {
            Vector3 p=table.localPosition;var pickup=layout.keyLocations.First(t=>Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(table.position.x,table.position.z))<1f);
            var target=new Vector3(Mathf.Round(p.x/4f)*4f+1.05f,p.y,Mathf.Round(p.z/4f)*4f+1f);var delta=target-p;
            table.localPosition=target;pickup.position+=mazeRoot.TransformVector(delta);Mark(table);Mark(pickup);
        }
        var flashlight=Object.FindAnyObjectByType<FlashlightController>();if(flashlight!=null&&flashlight.focoLinterna!=null)
        {flashlight.focoLinterna.renderMode=LightRenderMode.ForcePixel;flashlight.focoLinterna.cullingMask|=1<<InteriorLayer;Mark(flashlight.focoLinterna);}
        for(int i=0;i<3;i++)
        {
            string path=Output+"/Llave_"+i+"_Mano.prefab";var root=PrefabUtility.LoadPrefabContents(path);
            foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=InteriorLayer;PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
        }
        Physics.SyncTransforms();WriteMap();WriteSummary(25);Mark(layout);AssetDatabase.SaveAssets();EditorSceneManager.SaveOpenScenes();
        PrefabUtility.SaveAsPrefabAsset(mazeRoot.gameObject,Output+"/BackroomsLevel.prefab");
        File.WriteAllText("Temp/Backrooms.result.txt","BACKROOMS_POLISHED_AND_SAVED");
    }
    static void MakeSolidDoorLeaf(GameObject leaf)
    {
        foreach(var collider in leaf.GetComponentsInChildren<Collider>())if(!(collider is BoxCollider)){collider.enabled=false;Mark(collider);}
        var filter=leaf.GetComponentInChildren<MeshFilter>();var bounds=filter.sharedMesh.bounds;
        var box=filter.GetComponent<BoxCollider>();if(box==null)box=filter.gameObject.AddComponent<BoxCollider>();
        box.center=bounds.center;box.size=new Vector3(bounds.size.x,bounds.size.y,Mathf.Max(bounds.size.z,.14f));box.enabled=true;box.isTrigger=false;Mark(box);
    }
    static void WriteMap()
    {
        const float scale=10f,pad=35f;var s=new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='800' height='550' viewBox='0 0 800 550'><rect width='800' height='550' fill='#191a18'/><g stroke='#cec198' stroke-width='3' fill='none'>");
        Action<float,float,float,float> line=(x1,y1,x2,y2)=>s.AppendLine($"<path d='M{pad+x1*scale},{pad+(42-y1)*scale} L{pad+x2*scale},{pad+(42-y2)*scale}'/>");
        for(int y=0;y<Height;y++)for(int x=0;x<Width;x++)
        {
            int bits=layout.passages[Index(x,y)];if((bits&1)==0&&!(x==Width-1&&y==5))line(x*4+2,y*4-2,x*4+2,y*4+2);
            if((bits&2)==0)line(x*4-2,y*4+2,x*4+2,y*4+2);if(x==0)line(-2,y*4-2,-2,y*4+2);if(y==0)line(x*4-2,-2,x*4+2,-2);
        }
        line(50,18,66,18);line(50,22,66,22);line(66,18,66,22);s.AppendLine("</g>");
        for(int i=0;i<3;i++)
        {
            var p=mazeRoot.InverseTransformPoint(layout.keyLocations[i].position);string color=i==0?"#ee4433":i==1?"#4488ff":"#f2b544";
            s.AppendLine($"<circle cx='{pad+p.x*scale}' cy='{pad+(42-p.z)*scale}' r='6' fill='{color}'/><path stroke='{color}' stroke-width='5' d='M{pad+(52+i*4)*scale},{pad+200}v40'/>");
        }
        s.AppendLine("<g fill='#c9c6ad' font-family='sans-serif' font-size='13'><text x='16' y='520'>Backrooms · plano de edición · tres llaves / tres puertas · sin mapa durante la partida</text></g></svg>");
        File.WriteAllText(ReportDir+"/Plano_Laberinto.svg",s.ToString());
    }
}
#endif
