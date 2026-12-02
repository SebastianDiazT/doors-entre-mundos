#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class FinalGameWorldBuilder
{
    const string Generated="Assets/Generated/Finalizacion";
    static StringBuilder distribution;
    static readonly Dictionary<string,List<Vector3>> occupied=new Dictionary<string,List<Vector3>>();
    static readonly string[] levelNames={"CampLevel","HospitalLevel","RocksLevel","DesertLevel","CityLevel"};
    static Bounds BoundsOf(GameObject root)
    {
        var renderers=root.GetComponentsInChildren<Renderer>(true).Where(r=>!(r is ParticleSystemRenderer)&&!(r is LineRenderer)&&!(r is TrailRenderer)).ToArray();
        Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);return bounds;
    }
    static GameObject Level(Scene scene,string name)=>scene.GetRootGameObjects().First(g=>g.name==name);
    static Transform Group(Transform parent,string name)
    {var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;return obj.transform;}
    static void SaveChange(UnityEngine.Object obj)
    {EditorUtility.SetDirty(obj);if(PrefabUtility.IsPartOfPrefabInstance(obj))PrefabUtility.RecordPrefabInstancePropertyModifications(obj);}
    public static void Apply()
    {
        var scene=SceneManager.GetActiveScene();if(scene.name!="Level_Main")throw new Exception("Abrir Level_Main antes de aplicar");
        if(scene.GetRootGameObjects().Any(g=>g.name=="Mundo_Visual_Final"))throw new Exception("La configuracion final ya existe; no se duplica");
        EditorSceneManager.SaveScene(scene);Directory.CreateDirectory("Temp/FinalGameBackups");
        File.Copy(scene.path,"Temp/FinalGameBackups/Level_Main_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity");
        var transforms=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t,t=>t.localPosition.ToString("R")+t.localRotation.ToString("R")+t.localScale.ToString("R"));
        var portals=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PortalTeleport>(true)).ToDictionary(p=>p,p=>EditorJsonUtility.ToJson(p));
        var exceptions=new HashSet<Transform>();
        Directory.CreateDirectory(Generated);AssetDatabase.Refresh();
        var root=new GameObject("Mundo_Visual_Final");var ignore=root.AddComponent<Unity.AI.Navigation.NavMeshModifier>();ignore.ignoreFromBuild=true;
        var environment=root.AddComponent<WorldRegionEnvironment>();environment.skyShader=Shader.Find("CGVCM/RegionalSky");
        if(environment.skyShader==null)throw new Exception("Importar el shader de cielo antes de aplicar");
        var regions=new List<WorldRegionEnvironment.Region>();
        Color[] horizons={new Color(.43f,.53f,.56f),new Color(.07f,.085f,.10f),new Color(.42f,.46f,.48f),new Color(.69f,.59f,.43f),new Color(.43f,.46f,.47f)};
        Color[] zeniths={new Color(.16f,.32f,.49f),new Color(.025f,.035f,.055f),new Color(.19f,.29f,.39f),new Color(.32f,.40f,.46f),new Color(.20f,.28f,.34f)};
        Color[] groundColors={new Color(.27f,.31f,.19f),new Color(.22f,.24f,.25f),new Color(.32f,.34f,.33f),new Color(.61f,.48f,.29f),new Color(.28f,.29f,.27f)};
        for(int i=0;i<levelNames.Length;i++)
        {
            var level=Level(scene,levelNames[i]);Bounds bounds=BoundsOf(level);
            regions.Add(new WorldRegionEnvironment.Region{name=level.name,bounds=bounds,horizon=horizons[i],zenith=zeniths[i],fogStart=i==1?8f:i==3?48f:55f,fogEnd=i==0?90f:i==1?32f:i==3?120f:135f,farClip=i==0?100f:i==1?55f:160f});
            float floor=i==0?-1f:i==1?-.15f:i==2?-2f:i==3?-.25f:-.6f;
            AddMesh(root.transform,"Horizonte_"+level.name,Horizon(bounds,floor,i==3?8f:i==2?12f:5f,groundColors[i]),groundColors[i]);
            if(i==4)AddCitySilhouettes(root.transform,bounds);
        }
        environment.regions=regions.ToArray();AddMesh(root.transform,"Superficie_del_Planeta",Planet(),Color.white);
        var camp=Level(scene,"CampLevel");var campGroup=Group(camp.transform,"Recursos_Campamento");
        distribution=new StringBuilder("Zona;Item;Objeto;X;Y;Z\n");occupied.Clear();
        foreach(var level in levelNames)occupied[level]=new List<Vector3>();
        var campOrb=NewPickup(campGroup,"orbe","Orbe_Campamento_Visible",new Vector3(.4f,1.2f,3.6f),false);
        campOrb.GetComponentInChildren<CollectibleItem2>().description="Una de las seis fuentes de energia necesarias para reactivar la nave.";
        campOrb.AddComponent<FirstEnergyOrbHint>().orb=campOrb.GetComponentInChildren<CollectibleItem2>().transform;
        var glow=campOrb.AddComponent<Light>();glow.type=LightType.Point;glow.color=new Color(.25f,.85f,1f);glow.range=4f;glow.intensity=1.2f;glow.shadows=LightShadows.None;glow.renderMode=LightRenderMode.ForceVertex;
        // A small supply box gives both food items a clear place inside the existing tent.
        var crate=GameObject.CreatePrimitive(PrimitiveType.Cube);crate.name="Caja_de_provisiones";crate.transform.position=new Vector3(8.2f,.28f,-2.4f);crate.transform.localScale=new Vector3(1.65f,.56f,.8f);crate.transform.SetParent(campGroup,true);
        var crateMaterial=new Material(Shader.Find("Standard")){color=new Color(.30f,.23f,.15f)};AssetDatabase.CreateAsset(crateMaterial,Generated+"/Caja_Provisiones.mat");crate.GetComponent<Renderer>().sharedMaterial=crateMaterial;
        var soda=scene.GetRootGameObjects().First(g=>g.name=="EnergySoda");var pizza=scene.GetRootGameObjects().First(g=>g.name=="PizzaHeal");
        foreach(var item in new[]{soda,pizza})foreach(var t in item.GetComponentsInChildren<Transform>(true))exceptions.Add(t);
        soda.transform.SetParent(campGroup,true);pizza.transform.SetParent(campGroup,true);pizza.transform.localScale*=.65f;
        Place(soda,new Vector3(8.72f,.56f,-2.4f));Place(pizza,new Vector3(7.85f,.56f,-2.4f));ConfigurePickup(soda);ConfigurePickup(pizza);Record("CampLevel",soda);Record("CampLevel",pizza);
        var originalRocks=scene.GetRootGameObjects().Where(g=>g.name.StartsWith("Collectible_Rock")).OrderBy(g=>g.name).ToArray();
        Vector3[] campRocks={new Vector3(2.2f,0f,7.95f),new Vector3(13f,0f,6f),new Vector3(0f,0f,-12f),new Vector3(18f,0f,-8f)};
        for(int i=0;i<originalRocks.Length;i++)
        {
            foreach(var t in originalRocks[i].GetComponentsInChildren<Transform>(true))exceptions.Add(t);
            originalRocks[i].transform.SetParent(campGroup,true);Place(originalRocks[i],Ground(camp,campRocks[i%campRocks.Length]));ConfigurePickup(originalRocks[i]);Record("CampLevel",originalRocks[i]);
        }
        var rocks=Level(scene,"RocksLevel");var rockGroup=Group(rocks.transform,"Recursos_Rocas");
        Scatter(rocks,rockGroup,"roca",8,new Vector3(-45f,-1f,418f),144);
        int platformCount=0;
        foreach(var portal in rocks.GetComponentsInChildren<PortalTeleport>().OrderBy(p=>p.name))
        {
            if(platformCount>=4)break;if(portal.puertaOrigen==null||portal.puertaOrigen.position.y<10f)continue;
            if(TryNearDoor(rocks,portal.puertaOrigen,out Vector3 point)&&occupied["RocksLevel"].All(p=>Vector3.Distance(p,point)>4f))
            {NewPickup(rockGroup,"roca","Roca_Parkour_"+(++platformCount),point,true);}
        }
        if(platformCount<4)Scatter(rocks,rockGroup,"roca",4-platformCount,new Vector3(-45f,-1f,418f),917);
        var hospital=Level(scene,"HospitalLevel");var hospitalGroup=Group(hospital.transform,"Recursos_Hospital");
        NewPickup(hospitalGroup,"soda","Bebida_Hospital",Ground(hospital,new Vector3(-187.3f,0f,2.6f)),true);
        var desert=Level(scene,"DesertLevel");var desertGroup=Group(desert.transform,"Recursos_Desierto");
        var patrol=desert.GetComponentsInChildren<TribalSpearThrowerAI>().First(t=>!t.esGuardiaAtalaya);
        Scatter(desert,desertGroup,"pizza",3,patrol.transform.position,320);Scatter(desert,desertGroup,"roca",14,patrol.transform.position,423);
        var city=Level(scene,"CityLevel");var cityGroup=Group(city.transform,"Recursos_Ciudad");
        Scatter(city,cityGroup,"pizza",8,city.transform.TransformPoint(new Vector3(24f,.1f,-50f)),541);
        Scatter(city,cityGroup,"soda",8,city.transform.TransformPoint(new Vector3(24f,.1f,-50f)),542);
        Scatter(city,cityGroup,"roca",1,city.transform.TransformPoint(new Vector3(24f,.1f,-50f)),543);
        var ship=Object.FindAnyObjectByType<ShipEngine>();ship.orbesNecesarios=6;SaveChange(ship);
        var launch=Object.FindObjectsByType<RocketLaunchCamera>(FindObjectsInactive.Include,FindObjectsSortMode.None).First();exceptions.Add(launch.transform);
        var serialized=new SerializedObject(launch);serialized.FindProperty("worldOffset").vector3Value=new Vector3(15f,7f,-18f);serialized.ApplyModifiedProperties();
        if(launch.GetComponent<CinematicAtmosphere>()==null)launch.gameObject.AddComponent<CinematicAtmosphere>();
        var textures=Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.targetTexture!=null).Select(c=>c.targetTexture).Distinct().ToArray();
        foreach(var texture in textures)if(texture.width>768){texture.Release();float ratio=texture.height/(float)texture.width;texture.width=768;texture.height=Mathf.RoundToInt(768f*ratio);EditorUtility.SetDirty(texture);}
        int kept=transforms.Count(pair=>exceptions.Contains(pair.Key)||pair.Key!=null&&pair.Value==pair.Key.localPosition.ToString("R")+pair.Key.localRotation.ToString("R")+pair.Key.localScale.ToString("R"));
        int keptPortals=portals.Count(pair=>pair.Key!=null&&EditorJsonUtility.ToJson(pair.Key)==pair.Value);
        if(kept!=transforms.Count||keptPortals!=portals.Count)throw new Exception("Cambio inesperado en decoracion o portales: "+kept+"/"+transforms.Count+" portals="+keptPortals);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        File.WriteAllText("Documentation/Finalizacion/Distribucion_Items.csv",distribution.ToString());
        File.WriteAllText("Temp/FinalGame.result.txt","FINAL_WORLD_CONFIGURED\nTransforms conservados (excepto recursos recolocados y camara final): "+kept+"/"+transforms.Count+"\nPortales conservados: "+keptPortals+"/"+portals.Count+"\n");
    }
    static string Prefab(string item)=>"Assets/Prefabs/Inventory/"+(item=="orbe"?"Orbe":item=="roca"?"CollectibleSmallRock":item=="pizza"?"PizzaHeal":"EnergySoda")+".prefab";
    static GameObject NewPickup(Transform parent,string item,string name,Vector3 point,bool onSurface)
    {
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab(item)),parent.gameObject.scene);
        obj.name=name;obj.transform.SetParent(parent,true);if(onSurface)Place(obj,point);else
        {var center=obj.GetComponentInChildren<CollectibleItem2>().GetComponent<Collider>().bounds.center;obj.transform.position+=point-center;}
        ConfigurePickup(obj);string zone=levelNames.First(n=>parent.IsChildOf(Level(parent.gameObject.scene,n).transform));Record(zone,obj);return obj;
    }
    static void ConfigurePickup(GameObject obj)
    {
        var pickup=obj.GetComponentInChildren<CollectibleItem2>();var serialized=new SerializedObject(pickup);serialized.FindProperty("pickupRoot").objectReferenceValue=obj;serialized.FindProperty("requirePressE").boolValue=true;serialized.ApplyModifiedProperties();
        SaveChange(pickup);
    }
    static void Place(GameObject obj,Vector3 surface)
    {Bounds bounds=BoundsOf(obj);obj.transform.position+=surface-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)+Vector3.up*.07f;}
    static void Record(string zone,GameObject obj)
    {
        Physics.SyncTransforms();
        var pickup=obj.GetComponentInChildren<CollectibleItem2>();Vector3 p=pickup.GetComponent<Collider>().bounds.center;occupied[zone].Add(p);
        distribution.AppendLine(zone+";"+pickup.itemId+";"+obj.name+";"+p.x.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+";"+p.y.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+";"+p.z.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
    }
    static Vector3 Ground(GameObject level,Vector3 near)
    {
        var hits=Physics.RaycastAll(near+Vector3.up*2f,Vector3.down,6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance);
        foreach(var hit in hits)if(hit.normal.y>.65f&&hit.collider.transform.IsChildOf(level.transform))return hit.point;
        throw new Exception("No se encontro suelo en "+level.name+" cerca de "+near);
    }
    static bool TryNearDoor(GameObject level,Transform door,out Vector3 point)
    {
        foreach(var offset in new[]{door.right*1.4f+door.forward*1.5f,-door.right*1.4f+door.forward*1.5f,door.forward*2.3f,-door.forward*2.3f})
        {
            var hits=Physics.RaycastAll(door.position+offset+Vector3.up*1.2f,Vector3.down,3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance);
            foreach(var hit in hits)if(hit.normal.y>.75f&&hit.collider.transform.IsChildOf(level.transform)&&!Physics.CheckCapsule(hit.point+Vector3.up*.4f,hit.point+Vector3.up*1.4f,.3f,1<<3,QueryTriggerInteraction.Ignore))
            {point=hit.point;return true;}
        }
        point=Vector3.zero;return false;
    }
    static void Scatter(GameObject level,Transform parent,string item,int count,Vector3 anchor,int seed)
    {
        var bounds=BoundsOf(level);var random=new System.Random(seed);var filter=new NavMeshQueryFilter{agentTypeID=0,areaMask=NavMesh.AllAreas};
        if(!NavMesh.SamplePosition(anchor,out NavMeshHit start,3f,filter))throw new Exception("Falta ancla navegable: "+level.name);
        var path=new NavMeshPath();int placed=0;
        for(int attempt=0;attempt<3000&&placed<count;attempt++)
        {
            var candidate=new Vector3(Mathf.Lerp(bounds.min.x+4f,bounds.max.x-4f,(float)random.NextDouble()),start.position.y,Mathf.Lerp(bounds.min.z+4f,bounds.max.z-4f,(float)random.NextDouble()));
            if(!NavMesh.SamplePosition(candidate,out NavMeshHit point,2f,filter)||Mathf.Abs(point.position.y-start.position.y)>1.5f||
                !NavMesh.CalculatePath(start.position,point.position,filter,path)||path.status!=NavMeshPathStatus.PathComplete||occupied[level.name].Any(p=>Vector3.Distance(p,point.position)<6f)||
                Physics.CheckSphere(point.position+Vector3.up*.65f,.45f,1<<3,QueryTriggerInteraction.Ignore))continue;
            NewPickup(parent,item,item+"_"+(++placed),point.position,true);
        }
        if(placed!=count)throw new Exception("No se pudieron distribuir "+count+" "+item+" en "+level.name+"; colocados="+placed);
    }
    static void AddMesh(Transform parent,string name,Mesh mesh,Color color)
    {
        mesh.name=name;AssetDatabase.CreateAsset(mesh,Generated+"/"+name+".asset");
        var material=new Material(Shader.Find("CGVCM/HorizonTerrain")){name=name};material.color=Color.white;AssetDatabase.CreateAsset(material,Generated+"/"+name+".mat");
        var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(parent,false);obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=obj.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;obj.isStatic=true;
    }
    static Mesh Planet()
    {
        const int n=65;var vertices=new Vector3[n*n];var colors=new Color[n*n];var triangles=new int[(n-1)*(n-1)*6];int t=0;
        for(int z=0;z<n;z++)for(int x=0;x<n;x++)
        {
            float px=Mathf.Lerp(-2500f,2500f,x/(float)(n-1)),pz=Mathf.Lerp(-2500f,2500f,z/(float)(n-1));float radius=px*px+pz*pz;
            vertices[z*n+x]=new Vector3(px,-6f-radius/120000f+(Mathf.PerlinNoise(px*.004f+13f,pz*.004f+27f)-.5f)*2f,pz);
            colors[z*n+x]=new Color(.28f,.30f,.21f)*Mathf.Lerp(.75f,1.15f,Mathf.PerlinNoise(px*.012f,pz*.012f));
            if(x<n-1&&z<n-1){int a=z*n+x;triangles[t++]=a;triangles[t++]=a+n;triangles[t++]=a+1;triangles[t++]=a+1;triangles[t++]=a+n;triangles[t++]=a+n+1;}
        }
        return FinishMesh(vertices,triangles,colors);
    }
    static Mesh Horizon(Bounds bounds,float floor,float height,Color color)
    {
        const int segments=96,rings=7;var vertices=new Vector3[segments*rings];var colors=new Color[vertices.Length];var triangles=new int[segments*(rings-1)*6];int t=0;
        for(int r=0;r<rings;r++)for(int s=0;s<segments;s++)
        {
            float p=r/(float)(rings-1),angle=s*2f*Mathf.PI/segments,dx=Mathf.Cos(angle),dz=Mathf.Sin(angle);
            float radius=1f/Mathf.Max(Mathf.Abs(dx)/(bounds.extents.x+1f),Mathf.Abs(dz)/(bounds.extents.z+1f))+p*95f;
            float x=bounds.center.x+dx*radius,z=bounds.center.z+dz*radius;
            float noise=Mathf.PerlinNoise(x*.025f+31f,z*.025f+49f);vertices[r*segments+s]=new Vector3(x,floor-p*.75f+p*p*height*noise*noise,z);
            colors[r*segments+s]=color*Mathf.Lerp(.7f,1.15f,noise);
            if(r<rings-1){int a=r*segments+s,b=r*segments+(s+1)%segments,c=a+segments,d=b+segments;triangles[t++]=a;triangles[t++]=b;triangles[t++]=c;triangles[t++]=b;triangles[t++]=d;triangles[t++]=c;}
        }
        return FinishMesh(vertices,triangles,colors);
    }
    static Mesh FinishMesh(Vector3[] vertices,int[] triangles,Color[] colors)
    {var mesh=new Mesh();mesh.vertices=vertices;mesh.triangles=triangles;mesh.colors=colors;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;}
    static void AddCitySilhouettes(Transform parent,Bounds bounds)
    {
        var combines=new List<CombineInstance>();var random=new System.Random(765);
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);var source=cube.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(cube);
        foreach(int side in new[]{-1,1})for(int i=0;i<8;i++)
        {
            float offset=-100f+i*28f,height=12f+(float)random.NextDouble()*25f;
            foreach(bool horizontal in new[]{false,true})
            {
                Vector3 p=horizontal?new Vector3(bounds.center.x+offset,height*.5f,bounds.center.z+side*(bounds.extents.z+32f)):new Vector3(bounds.center.x+side*(bounds.extents.x+32f),height*.5f,bounds.center.z+offset);
                combines.Add(new CombineInstance{mesh=source,transform=Matrix4x4.TRS(p,Quaternion.identity,new Vector3(13f,height,10f))});
            }
        }
        var mesh=new Mesh();mesh.CombineMeshes(combines.ToArray());mesh.colors=Enumerable.Repeat(new Color(.30f,.32f,.33f),mesh.vertexCount).ToArray();AddMesh(parent,"Siluetas_Ciudad_Lejana",mesh,Color.gray);
    }
}
#endif
