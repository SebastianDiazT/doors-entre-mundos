#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Editor-only authoring of CityLevel. No gameplay or portal behaviour is installed.</summary>
[InitializeOnLoad]
public static class CityLevelBuilder
{
    const string Request = "Temp/CityLevel.request";
    const string Output = "Temp/CityLevel.result.txt";
    const string AssetRoot = "Assets/Prefabs/CityLevel";
    const string MainScene = "Assets/Scenes/Level_Main.unity";
    const string PreviewScene = "Assets/Scenes/CityLevel.unity";
    static readonly Vector3 CityPosition = new Vector3(380f, 0f, -1600f);
    const string Russian = "Assets/Imports/russian_buildings/prefabs/buildings_low/";
    const string Abandoned = "Assets/Imports/Abandoned buildings/Prefab/abandoned_buildings/";
    const string Modular = "Assets/Imports/Building Assets/";
    const string Playground = "Assets/Imports/PlaygroundApocalypse/Prefabs/";
    static readonly Dictionary<string, Material> converted = new Dictionary<string, Material>();
    static Material asphalt, pavement, concrete, yellow, white, soil, steel, rust, weeds;
    static Transform root, streets, buildings, park, ruins, details, perimeter, anchors;
    static System.Random random;
    static readonly string[] Imports = { "Assets/Imports/Abandoned buildings", "Assets/Imports/Building Assets",
        "Assets/Imports/PlaygroundApocalypse", "Assets/Imports/russian_buildings" };
    static bool busy;

    static CityLevelBuilder() { EditorApplication.update += Poll; }
    static void Poll()
    {
        if (busy || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Request)) return;
        busy = true;
        string action = File.ReadAllText(Request).Trim();
        File.Delete(Request);
        try
        {
            if (action == "survey") Survey();
            else if (action == "build") Build();
            else if (action == "capture") Capture();
        }
        catch (Exception error) { File.WriteAllText(Output, error.ToString()); Debug.LogException(error); }
        finally { busy = false; }
    }

    static Bounds BoundsOf(GameObject obj)
    {
        bool found = false; Bounds b = new Bounds(obj.transform.position, Vector3.zero);
        foreach (Renderer r in obj.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (!found) { b = r.bounds; found = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    [MenuItem("Tools/CGVCM/CityLevel/Inspeccionar modelos")]
    public static void Survey()
    {
        Scene previous = SceneManager.GetActiveScene();
        Scene preview = EditorSceneManager.NewPreviewScene();
        var report = new StringBuilder();
        try
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", Imports))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
                Bounds b = BoundsOf(obj);
                report.AppendLine(path + " | size=" + b.size.ToString("F2") + " min=" + b.min.ToString("F2")
                    + " center=" + b.center.ToString("F2") + " colliders=" + obj.GetComponentsInChildren<Collider>(true).Length);
                Object.DestroyImmediate(obj);
            }
            File.WriteAllText("Temp/CityLevel.survey.txt", report.ToString());
            File.WriteAllText(Output, "SURVEY_COMPLETE");
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); if (previous.IsValid()) SceneManager.SetActiveScene(previous); }
    }

    [MenuItem("Tools/CGVCM/CityLevel/Construir ambientacion")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Salir de Play antes de construir.");
        Scene previous = SceneManager.GetActiveScene();
        bool wasDirty = previous.isDirty;
        if (wasDirty) throw new InvalidOperationException("La escena tiene cambios sin guardar. Se preservaron sin modificar.");
        Directory.CreateDirectory(AssetRoot + "/Materials");
        Directory.CreateDirectory("Documentation/CityLevel");
        Directory.CreateDirectory("Temp/CityLevelBackups");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        if (File.Exists(MainScene)) File.Copy(MainScene, "Temp/CityLevelBackups/Level_Main_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity");
        Scene work = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(work);
        try
        {
            random = new System.Random(20261128);
            converted.Clear();
            asphalt = Material("Asfalto_envejecido", new Color(.63f,.64f,.62f), Modular+"Materials/asphalt.mat", 28f);
            pavement = Material("Hormigon_de_aceras", new Color(.45f,.46f,.43f));
            concrete = Material("Hormigon_perimetral", new Color(.30f,.32f,.30f));
            yellow = Material("Pintura_amarilla_gastada", new Color(.51f,.43f,.23f));
            white = Material("Pintura_blanca_gastada", new Color(.57f,.58f,.53f));
            soil = Material("Jardines_abandonados", new Color(.37f,.36f,.27f), "Assets/Imports/PlaygroundApocalypse/Ground/M_Ground_Gravel.mat", 5f);
            steel = Material("Metal_oscuro", new Color(.11f,.14f,.14f));
            rust = Material("Metal_oxidado", new Color(.33f,.18f,.10f));
            weeds = Material("Vegetacion_seca", new Color(.29f,.31f,.16f));
            root = new GameObject("CityLevel").transform;
            streets=Group("01_Suelo_Calles_y_Aceras");
            buildings=Group("02_Bloques_de_Edificios");
            park=Group("03_Parque_Abandonado");
            ruins=Group("04_Ruinas_y_Talleres");
            details=Group("05_Mobiliario_y_Desgaste");
            perimeter=Group("06_Limites_del_Barrio");
            anchors=Group("07_Referencias_de_Entrada_y_Salida");
            GroundAndStreets(); ApartmentBlocks(); CentralPark(); RuinsAndWorkshops(); StreetDetails(); Boundary();
            Anchor("Entrada_Portal_Reservada", new Vector3(0f,.15f,-97f), 0f);
            Anchor("Salida_Portal_Reservada", new Vector3(0f,.15f,97f), 180f);
            Anchor("Referencia_Plaza_Central", new Vector3(0f,.15f,0f), 0f);
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = 3; // Same static ground/environment layer as the other worlds.
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic);
            }
            AssetDatabase.SaveAssets();
            string prefabPath=AssetRoot+"/CityLevel.prefab";
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, prefabPath);
            PreviewLighting(work);
            EditorSceneManager.SaveScene(work, PreviewScene);
            Physics.SyncTransforms();
            string validation = Validate(root.gameObject);
            CaptureViews(root.gameObject, work);
            EditorSceneManager.CloseScene(work, true);
            SceneManager.SetActiveScene(previous);
            Scene main = SceneManager.GetSceneByPath(MainScene);
            bool opened = !main.IsValid() || !main.isLoaded;
            if (opened) main = EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Additive);
            GameObject existing = null;
            foreach (GameObject go in main.GetRootGameObjects()) if (go.name == "CityLevel") existing = go;
            if (existing == null)
            {
                existing=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), main);
                existing.transform.position=CityPosition;
                Undo.RegisterCreatedObjectUndo(existing,"Añadir ambientación CityLevel");
            }
            EditorSceneManager.MarkSceneDirty(main);
            EditorSceneManager.SaveScene(main);
            if (opened) EditorSceneManager.CloseScene(main,true);
            else { Selection.activeGameObject=existing; if(SceneView.lastActiveSceneView!=null) SceneView.lastActiveSceneView.Frame(new Bounds(CityPosition+Vector3.up*8f,new Vector3(200f,40f,200f)),false); }
            SceneManager.SetActiveScene(previous);
            AssetDatabase.SaveAssets();
            File.WriteAllText("Documentation/CityLevel/Validacion.txt", validation);
            File.WriteAllText(Output,"CITY_BUILD_COMPLETE\n"+validation);
            Debug.Log("CityLevel: ambientación construida e integrada en Level_Main.\n"+validation);
        }
        finally
        {
            if (work.IsValid() && work.isLoaded) EditorSceneManager.CloseScene(work,true);
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        }
    }

    static Transform Group(string name) { var go=new GameObject(name); go.transform.SetParent(root,false); return go.transform; }
    static void Anchor(string name,Vector3 position,float yaw) { var go=new GameObject(name);go.transform.SetParent(anchors,false);go.transform.localPosition=position;go.transform.localRotation=Quaternion.Euler(0f,yaw,0f); }

    static Material Material(string name,Color color,string source=null,float tiling=1f)
    {
        string path=AssetRoot+"/Materials/"+name+".mat";
        Material material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null) { material=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(material,path); }
        material.shader=Shader.Find("Standard");
        if(source!=null)
        {
            Material original=AssetDatabase.LoadAssetAtPath<Material>(source);
            if(original!=null)
            {
                Texture tex=original.HasProperty("_MainTex")?original.GetTexture("_MainTex"):null;
                if(tex==null&&original.HasProperty("_BaseMap")) tex=original.GetTexture("_BaseMap");
                material.mainTexture=tex;
            }
        }
        material.color=color;material.mainTextureScale=Vector2.one*tiling;
        material.SetFloat("_Glossiness",.08f); material.SetFloat("_Metallic",0f);material.enableInstancing=true;
        EditorUtility.SetDirty(material);return material;
    }

    static GameObject Box(string name,Transform parent,Vector3 position,Vector3 size,Material material,bool solid=true)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);
        go.transform.localPosition=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
        if(!solid) { Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; }
        return go;
    }

    static GameObject Place(string path,string name,Transform parent,float x,float z,float yaw=0f,float scale=1f)
    {
        GameObject prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(prefab==null) throw new FileNotFoundException(path);
        var wrapper=new GameObject(name);wrapper.transform.SetParent(parent,false);
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,wrapper.transform);
        // Several old packs store enormous modelling-scene offsets in their root transforms.
        Bounds b=BoundsOf(obj);obj.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
        wrapper.transform.localScale=Vector3.one*scale;
        wrapper.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
        wrapper.transform.localPosition=new Vector3(x,0f,z);
        foreach(MonoBehaviour component in obj.GetComponentsInChildren<MonoBehaviour>(true)) if(component!=null) Object.DestroyImmediate(component);
        foreach(Animator animator in obj.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(animator);
        foreach(AudioSource audio in obj.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(audio);
        foreach(Light light in obj.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(light);
        foreach(Rigidbody body in obj.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
        foreach(Renderer renderer in obj.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials=renderer.sharedMaterials;
            for(int i=0;i<materials.Length;i++)
            {
                Material original=materials[i];if(original==null)continue;
                if(original.shader==null || original.shader.name.Contains("InternalErrorShader") || original.shader.name.StartsWith("Universal"))
                {
                    string key=AssetDatabase.GetAssetPath(original);
                    if(!converted.TryGetValue(key,out Material replacement))
                    {
                        replacement=Material("Import_"+original.name.Replace("/","_")+"_"+AssetDatabase.AssetPathToGUID(key).Substring(0,8),Color.white,key);
                        converted[key]=replacement;
                    }
                    materials[i]=replacement;
                }
            }
            renderer.sharedMaterials=materials;
        }
        return wrapper;
    }

    static void GroundAndStreets()
    {
        Box("Suelo_continuo_del_barrio",streets,new Vector3(0f,-.3f,0f),new Vector3(224f,.6f,224f),asphalt);
        // Inner and outer loops, connected by four straight avenues.
        foreach(float coordinate in new[]{-76f,-24f,24f,76f})
        {
            float width=Mathf.Abs(coordinate)>50f?12f:10f;
            foreach(float side in new[]{-1f,1f})
            {
                Box("Acera_longitudinal",streets,new Vector3(coordinate+side*(width*.5f+1.25f),.075f,0f),new Vector3(2.5f,.15f,162f),pavement);
                Box("Acera_transversal",streets,new Vector3(0f,.075f,coordinate+side*(width*.5f+1.25f)),new Vector3(162f,.15f,2.5f),pavement);
            }
            for(float t=-70f;t<=70f;t+=8f)
            {
                if(Mathf.Abs(Mathf.Abs(t)-24f)<8f||Mathf.Abs(t)<8f)continue;
                Box("Linea_de_calzada",streets,new Vector3(coordinate,.012f,t),new Vector3(.12f,.018f,3f),yellow,false);
                Box("Linea_de_calzada",streets,new Vector3(t,.012f,coordinate),new Vector3(3f,.018f,.12f),yellow,false);
            }
        }
        // Remove kerb steps from the four main crossings with shallow raised ramps.
        foreach(float axis in new[]{-1f,1f})
        {
            Box("Paso_nivelado_N_S",streets,new Vector3(0f,.08f,axis*29.9f),new Vector3(12f,.16f,5f),pavement);
            Box("Paso_nivelado_E_O",streets,new Vector3(axis*29.9f,.08f,0f),new Vector3(5f,.16f,12f),pavement);
            for(int i=-3;i<=3;i++)
            {
                Box("Paso_peatonal",streets,new Vector3(i*1.35f,.018f,axis*24f),new Vector3(.65f,.02f,8f),white,false);
                Box("Paso_peatonal",streets,new Vector3(axis*24f,.018f,i*1.35f),new Vector3(8f,.02f,.65f),white,false);
            }
        }
        // Cosmetic joints and cracks have no physics to snag the player.
        for(int i=0;i<70;i++)
        {
            float x=(float)(random.NextDouble()*150-75),z=(float)(random.NextDouble()*150-75);
            var crack=Box("Grieta_de_asfalto",details,new Vector3(x,.009f,z),new Vector3(.035f,.01f,1f+(float)random.NextDouble()*2f),steel,false);
            crack.transform.localRotation=Quaternion.Euler(0f,random.Next(180),0f);
        }
    }

    static void ApartmentBlocks()
    {
        int index=0;
        foreach(int xSign in new[]{-1,1}) foreach(int zSign in new[]{-1,1})
        {
            string first=(xSign==-1&&zSign==-1)?Modular+"Building.prefab":Russian+(index%2==0?"rus_build_5et_03_low.prefab":"rus_build_4et_01_low.prefab");
            Place(first,"Bloque_"+(++index)+"_Fachada",buildings,xSign*49.5f,zSign*42f,first.StartsWith(Modular)?90f:(zSign>0?180f:0f),first.StartsWith(Modular)?1f:.84f);
            Place(Russian+(xSign==1&&zSign==1?"rus_build_9et_01_low.prefab":"rus_build_5et_02_low.prefab"),
                "Bloque_"+index+"_Trasero",buildings,xSign*49.5f,zSign*60f,zSign>0?0f:180f,.84f);
        }
        foreach(int side in new[]{-1,1})
        {
            Place(Russian+"rus_build_9et_02_low.prefab","Residencial_perimetral_A",buildings,side*96f,-40f,side>0?-90f:90f,1f);
            Place(Russian+"rus_build_5et_01_low.prefab","Residencial_perimetral_B",buildings,side*96f,40f,side>0?-90f:90f,1f);
            Place(Russian+"rus_build_4et_01_low.prefab","Residencial_norte",buildings,side*44f,96f,180f,1f);
            Place(Russian+"rus_build_9et_03_low.prefab","Residencial_sur",buildings,side*44f,-96f,0f,.9f);
        }
    }

    static void CentralPark()
    {
        Box("Plaza_peatonal",park,new Vector3(0f,.035f,0f),new Vector3(37f,.07f,37f),pavement);
        foreach(float x in new[]{-10f,10f}) foreach(float z in new[]{-10f,10f})
            Box("Parterre_de_grava",park,new Vector3(x,.085f,z),new Vector3(11.5f,.10f,11.5f),soil);
        Place(Playground+"SM_Swingset.prefab","Columpios_oxidados",park,-11f,-10f,90f,2f);
        Place(Playground+"Slide.prefab","Tobogan_abandonado",park,-8f,-14f,90f,1f);
        Place(Playground+"SM_Seesaw.prefab","Subibaja",park,-14f,-7f,45f,1.65f);
        Place(Playground+"SM_Roundabout.prefab","Carrusel",park,10f,-10f,0f,1.25f);
        Place(Playground+"SM_Sandbox.prefab","Arenero_vacio",park,14f,-14f,0f,2.3f);
        foreach(float side in new[]{-1f,1f}) foreach(float t in new[]{-13f,-9.5f,9.5f,13f})
        {
            Place(Playground+"fence_SM_Fence_a.prefab","Valla_del_parque",park,t,side*18f,0f,1f);
            Place(Playground+"fence_SM_Fence_a.prefab","Valla_del_parque",park,side*18f,t,90f,1f);
        }
        foreach(float side in new[]{-1f,1f}) foreach(float t in new[]{-11f,11f})
        {
            Place(Playground+"SM_Benchstreet.prefab","Banco_abandonado",park,t,side*16f,side>0?180f:0f,1.35f);
            Place(Playground+"SM_TrashCan.prefab","Papelera_del_parque",park,t+2.2f,side*16f,0f,1f);
        }
        // A dry memorial and a derelict half-court distinguish the two north corners.
        Box("Base_del_monumento",park,new Vector3(10f,.4f,10f),new Vector3(3f,.8f,3f),concrete);
        Box("Monolito_del_barrio",park,new Vector3(10f,2.1f,10f),new Vector3(1.1f,2.6f,1.1f),rust);
        Sign("PLAZA DEL BARRIO\nSECTOR 04",park,new Vector3(10f,2.8f,9.4f),0f,.13f);
        Box("Cancha_vacia",park,new Vector3(-10f,.15f,10f),new Vector3(10.5f,.025f,11f),asphalt,false);
        Box("Poste_de_canasta",park,new Vector3(-10f,1.7f,14f),new Vector3(.12f,3.4f,.12f),rust);
        Box("Tablero_de_canasta",park,new Vector3(-10f,3.15f,13.8f),new Vector3(1.8f,1f,.14f),white);
        foreach(Vector2 p in new[]{new Vector2(-16,15),new Vector2(16,16),new Vector2(-16,-16),new Vector2(16,-16)}) DeadTree(park,p.x,p.y);
        Sign("PARQUE CENTRAL",park,new Vector3(-4f,2.5f,-18f),0f,.18f);
    }

    static void RuinsAndWorkshops()
    {
        Place(Abandoned+"house_ruined.prefab","Vivienda_derrumbada",ruins,-53f,-11f,15f,1.3f);
        Place(Abandoned+"house_aband.prefab","Vivienda_desalojada",ruins,-52f,11f,180f,1.3f);
        Place(Abandoned+"house_roof.prefab","Tejado_desalojado",ruins,-52f,11f,180f,1.3f);
        Place(Abandoned+"stove_burned.prefab","Horno_quemado",ruins,-62f,-12f,0f,1f);
        foreach(float x in new[]{47f,60f}) foreach(float z in new[]{-12f,12f})
            Place(Modular+"Garage.prefab","Taller_abandonado",ruins,x,z,z>0?180f:0f,1.2f);
        Sign("TALLERES\nSIN SERVICIO",ruins,new Vector3(59f,3.5f,-7.6f),180f,.18f);
        Sign("ZONA EVACUADA",ruins,new Vector3(-43.5f,1.8f,-11f),-90f,.14f);
    }

    static void StreetDetails()
    {
        int lamp=0;
        foreach(float coordinate in new[]{-83f,-31.2f,31.2f,83f}) foreach(float t in new[]{-58f,-12f,12f,58f})
        {
            var post=Place(Playground+"SM_Street_lamp_mid.prefab","Farola_oxidada",details,coordinate,t,coordinate>0?90f:-90f,1.8f);
            if((lamp++%3)==0)
            {
                var l=new GameObject("Luz_local_de_farola").AddComponent<Light>();l.transform.SetParent(details,false);
                l.transform.localPosition=new Vector3(coordinate,5.5f,t);l.type=LightType.Point;l.range=13f;l.intensity=1.1f;
                l.color=new Color(1f,.75f,.46f);l.shadows=LightShadows.None;
            }
            Place(Playground+"SM_Benchstreet.prefab","Banco_de_acera",details,coordinate,t+3f,coordinate>0?90f:-90f,1.25f);
            Place(Playground+"SM_TrashBag.prefab","Bolsas_de_basura",details,coordinate,t+4.5f,random.Next(360),1.3f);
        }
        foreach(float side in new[]{-1f,1f}) foreach(float x in new[]{-56f,-9f,56f})
            Place(Abandoned+"pole_wood.prefab","Poste_electrico",details,x,side*84f,0f,1f);
        foreach(float sign in new[]{-1f,1f})
        {
            for(int i=0;i<4;i++)
                Box("Barrera_de_hormigon",details,new Vector3(sign*(7f+i*2.5f),.6f,-87f),new Vector3(2f,1.2f,.7f),concrete);
            Sign("CUARENTENA\nACCESO RESTRINGIDO",details,new Vector3(sign*6f,2.4f,-87f),180f,.14f);
        }
        foreach(Vector2 corner in new[]{new Vector2(-34,-34),new Vector2(-34,34),new Vector2(34,-34),new Vector2(34,34),new Vector2(-64,-18),new Vector2(64,18)})
        {
            for(int i=0;i<8;i++)
            {
                var brick=Box("Cascote",details,new Vector3(corner.x+(float)random.NextDouble()*2f,.12f,corner.y+(float)random.NextDouble()*2f),new Vector3(.3f,.16f,.18f),i%2==0?rust:concrete,false);
                brick.transform.localRotation=Quaternion.Euler(0f,random.Next(180),random.Next(-12,12));
            }
            Place(Playground+"SM_TrashCan.prefab","Contenedor_oxidado",details,corner.x-1f,corner.y,0f,1.2f);
        }
        Mesh grass=GrassMesh();
        for(int i=0;i<65;i++)
        {
            float side=i%2==0?-1f:1f;
            float x=side*(i%3==0?18.3f:32f),z=(float)random.NextDouble()*142f-71f;
            if(Mathf.Abs(z)<5f)continue;
            var go=new GameObject("Hierba_entre_grietas");go.transform.SetParent(details,false);go.transform.localPosition=new Vector3(x,.12f,z);
            go.transform.localRotation=Quaternion.Euler(0f,random.Next(360),0f);go.AddComponent<MeshFilter>().sharedMesh=grass;
            go.AddComponent<MeshRenderer>().sharedMaterial=weeds;
        }
    }

    static void Boundary()
    {
        foreach(float side in new[]{-1f,1f})
        {
            Box("Muro_perimetral",perimeter,new Vector3(side*111f,2.25f,0f),new Vector3(1f,4.5f,223f),concrete);
            Box("Muro_perimetral",perimeter,new Vector3(0f,2.25f,side*111f),new Vector3(221f,4.5f,1f),concrete);
            for(float z=-105;z<=105;z+=7f) Box("Contrafuerte",perimeter,new Vector3(side*110.3f,2.5f,z),new Vector3(.8f,5f,.6f),pavement);
        }
    }

    static void Sign(string text,Transform parent,Vector3 position,float yaw,float characterSize)
    {
        var go=new GameObject("Rotulo_"+text.Split('\n')[0]);go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
        TextMesh mesh=go.AddComponent<TextMesh>();mesh.text=text;mesh.anchor=TextAnchor.MiddleCenter;mesh.alignment=TextAlignment.Center;
        mesh.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");mesh.fontSize=48;mesh.characterSize=characterSize;
        mesh.color=new Color(.73f,.72f,.60f);go.GetComponent<MeshRenderer>().sharedMaterial=mesh.font.material;
        go.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        float width=1f;foreach(string line in text.Split('\n'))width=Mathf.Max(width,line.Length*characterSize*2.2f);
        float height=Mathf.Max(.7f,text.Split('\n').Length*characterSize*3.4f);
        Box("Chapa_del_rotulo",go.transform,new Vector3(0f,0f,.09f),new Vector3(width+.3f,height+.2f,.1f),steel);
        Box("Soporte_del_rotulo",parent,new Vector3(position.x,position.y*.5f,position.z+.12f),new Vector3(.07f,position.y,.07f),rust);
    }

    static void DeadTree(Transform parent,float x,float z)
    {
        Box("Tronco_seco",parent,new Vector3(x,1.8f,z),new Vector3(.23f,3.6f,.23f),rust);
        for(int i=0;i<4;i++)
        {
            var branch=Box("Rama_seca",parent,new Vector3(x,2.5f+i*.28f,z),new Vector3(.09f,1.5f,.09f),rust,false);
            branch.transform.localRotation=Quaternion.Euler(i%2==0?35f:-40f,i*90f,40f);
        }
    }

    static Mesh GrassMesh()
    {
        string path=AssetRoot+"/HierbaSeca.asset";Mesh m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(m!=null)
        {
            var normals=new Vector3[m.vertexCount];for(int i=0;i<normals.Length;i++)normals[i]=Vector3.up;
            m.normals=normals;EditorUtility.SetDirty(m);return m;
        }
        var vertices=new List<Vector3>();var triangles=new List<int>();
        for(int i=0;i<12;i++)
        {
            Vector3 origin=new Vector3((float)random.NextDouble()*1.6f-.8f,0f,(float)random.NextDouble()*1.6f-.8f);int k=vertices.Count;
            vertices.Add(origin+Vector3.left*.06f);vertices.Add(origin+Vector3.right*.06f);vertices.Add(origin+new Vector3(.1f,.2f+(float)random.NextDouble()*.35f,0f));
            triangles.AddRange(new[]{k,k+2,k+1,k,k+1,k+2});
        }
        m=new Mesh{name="Hierba seca"};m.SetVertices(vertices);m.SetTriangles(triangles,0);
        var initialNormals=new Vector3[vertices.Count];for(int i=0;i<initialNormals.Length;i++)initialNormals[i]=Vector3.up;
        m.normals=initialNormals;m.RecalculateBounds();AssetDatabase.CreateAsset(m,path);return m;
    }

    static void PreviewLighting(Scene scene)
    {
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=85f;RenderSettings.fogEndDistance=260f;RenderSettings.fogColor=new Color(.38f,.44f,.46f);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.42f,.48f,.52f);RenderSettings.ambientEquatorColor=new Color(.30f,.32f,.30f);RenderSettings.ambientGroundColor=new Color(.19f,.18f,.16f);
        var sun=new GameObject("Luz_de_previsualizacion_solo_esta_escena").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.05f;sun.color=new Color(.95f,.90f,.80f);sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(48f,-32f,0f);RenderSettings.sun=sun;
        var camera=new GameObject("Vista_previa_sin_jugador").AddComponent<Camera>();camera.tag="MainCamera";camera.transform.position=new Vector3(0f,2.2f,-68f);camera.transform.LookAt(new Vector3(0f,2f,0f));camera.farClipPlane=350f;camera.fieldOfView=68f;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;
    }

    static string Validate(GameObject city)
    {
        // PhysX scenes are shared while authoring additive scenes. Move this disposable
        // preview copy away from the other worlds for a real controller traversal check.
        Vector3 previous=city.transform.position;
        city.transform.position=new Vector3(5000f,0f,-5000f);Physics.SyncTransforms();
        try { return ValidateGeometry(city); }
        finally { city.transform.position=previous;Physics.SyncTransforms(); }
    }

    static string ValidateGeometry(GameObject city)
    {
        int missing=0,invalidMaterials=0;
        foreach(Transform t in city.GetComponentsInChildren<Transform>(true))missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
        foreach(Renderer r in city.GetComponentsInChildren<Renderer>(true)) foreach(Material m in r.sharedMaterials)
            if(m==null||m.shader==null||m.shader.name.Contains("InternalErrorShader"))invalidMaterials++;
        var report=new StringBuilder();report.AppendLine("Ambientacion estatica; sin scripts de juego, enemigos, orbes ni portales.");
        report.AppendLine("Renderers: "+city.GetComponentsInChildren<Renderer>(true).Length+"; colliders: "+city.GetComponentsInChildren<Collider>(true).Length);
        report.AppendLine("Scripts faltantes: "+missing+"; materiales invalidos: "+invalidMaterials);
        int blocked=0,total=0;
        var segments=new List<Vector3[]>();
        foreach(float a in new[]{-76f,-24f,24f,76f})
        {
            segments.Add(new[]{new Vector3(a,0f,-76f),new Vector3(a,0f,76f)});
            segments.Add(new[]{new Vector3(-76f,0f,a),new Vector3(76f,0f,a)});
        }
        segments.Add(new[]{new Vector3(0f,0f,-100f),new Vector3(0f,0f,100f)});
        segments.Add(new[]{new Vector3(-76f,0f,0f),new Vector3(76f,0f,0f)});
        foreach(Vector3[] segment in segments)
        {
            bool hit=false;int steps=Mathf.CeilToInt(Vector3.Distance(segment[0],segment[1]));
            for(int i=0;i<=steps;i++)
            {
                Vector3 point=city.transform.TransformPoint(Vector3.Lerp(segment[0],segment[1],i/(float)steps));
                foreach(Collider col in Physics.OverlapCapsule(point+Vector3.up*.65f,point+Vector3.up*1.45f,.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    if(col.transform.IsChildOf(city.transform)){hit=true; report.AppendLine("Paso obstruido: "+point+" por "+col.name);break;}
                if(hit)break;
            }
            if(hit)blocked++;total++;
        }
        report.AppendLine("Corredores principales libres: "+(total-blocked)+"/"+total+" (capsula de diametro 0.8 m).");
        int walked=0;
        var walker=new GameObject("Comprobacion_temporal_de_circulacion");walker.transform.SetParent(city.transform,false);
        var controller=walker.AddComponent<CharacterController>();controller.height=1.8f;controller.radius=.4f;controller.center=Vector3.up*.9f;controller.stepOffset=.3f;controller.skinWidth=.035f;
        try
        {
            foreach(Vector3[] segment in segments)
            {
                controller.enabled=false;walker.transform.position=city.transform.TransformPoint(segment[0]+Vector3.up*.15f);controller.enabled=true;Physics.SyncTransforms();
                Vector3 destination=city.transform.TransformPoint(segment[1]);int steps=Mathf.CeilToInt(Vector3.Distance(segment[0],segment[1])*2f)+10;
                for(int i=0;i<steps;i++)
                {
                    Vector3 delta=destination-walker.transform.position;delta.y=0f;if(delta.magnitude<.25f)break;
                    controller.Move(Vector3.ClampMagnitude(delta,.5f)+Vector3.down*.25f);
                }
                Vector3 error=destination-walker.transform.position;error.y=0f;
                if(error.magnitude<.3f && walker.transform.position.y>city.transform.position.y-.5f)walked++;
                else report.AppendLine("Recorrido de controlador incompleto: "+segment[0]+" a "+segment[1]+"; error="+error.magnitude);
            }
        }
        finally{Object.DestroyImmediate(walker);}
        report.AppendLine("Recorridos con CharacterController: "+walked+"/"+total+"; altura 1.8 m; radio 0.4 m; escalon 0.3 m (validacion geometrica en editor).");
        report.AppendLine("Componentes de juego instalados: "+city.GetComponentsInChildren<MonoBehaviour>(true).Length+"; Rigidbody: "+city.GetComponentsInChildren<Rigidbody>(true).Length);
        if(missing>0||invalidMaterials>0||blocked>0||walked<total)report.AppendLine("REQUIERE_REVISION");else report.AppendLine("CITY_VALIDATION_OK");
        return report.ToString();
    }

    static void CaptureViews(GameObject city,Scene scene)
    {
        Directory.CreateDirectory("Documentation/CityLevel");
        // Additive editing scenes share the render world. Isolate this capture by layer,
        // then restore every authored layer before leaving the preview scene.
        var layers=new Dictionary<GameObject,int>();
        foreach(GameObject sceneRoot in scene.GetRootGameObjects())foreach(Transform t in sceneRoot.GetComponentsInChildren<Transform>(true))
        { layers[t.gameObject]=t.gameObject.layer;t.gameObject.layer=30; }
        var camera=new GameObject("Camara_temporal_de_captura").AddComponent<Camera>();SceneManager.MoveGameObjectToScene(camera.gameObject,scene);
        camera.enabled=false;camera.scene=scene;camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;camera.farClipPlane=500f;camera.fieldOfView=65f;
        Vector3[] positions={new Vector3(140f,120f,-155f),new Vector3(0f,1.8f,-65f),new Vector3(24f,2.3f,-18f),new Vector3(-65f,2f,-8f)};
        Vector3[] targets={new Vector3(0f,0f,0f),new Vector3(0f,3f,5f),new Vector3(-6f,2f,8f),new Vector3(-43f,2f,15f)};
        string[] names={"CityLevel_Overview","CityLevel_Calle","CityLevel_Parque","CityLevel_Ruinas"};
        var texture=new RenderTexture(1920,1080,24);camera.targetTexture=texture;
        try
        {
            for(int i=0;i<positions.Length;i++)
            {
                RenderSettings.fogStartDistance=i==0?180f:85f;RenderSettings.fogEndDistance=i==0?500f:260f;
                camera.transform.position=city.transform.TransformPoint(positions[i]);camera.transform.LookAt(city.transform.TransformPoint(targets[i]));camera.Render();
                RenderTexture previous=RenderTexture.active;RenderTexture.active=texture;
                var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();RenderTexture.active=previous;
                File.WriteAllBytes("Documentation/CityLevel/"+names[i]+".png",image.EncodeToPNG());Object.DestroyImmediate(image);
            }
        }
        finally
        {
            foreach(var entry in layers)if(entry.Key!=null)entry.Key.layer=entry.Value;
            camera.targetTexture=null;texture.Release();Object.DestroyImmediate(texture);Object.DestroyImmediate(camera.gameObject);
        }
    }
    [MenuItem("Tools/CGVCM/CityLevel/Capturar vistas")]
    public static void Capture()
    {
        var scene=SceneManager.GetSceneByPath(PreviewScene);bool opened=!scene.IsValid()||!scene.isLoaded;Scene previous=SceneManager.GetActiveScene();
        if(opened)scene=EditorSceneManager.OpenScene(PreviewScene,OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        foreach(GameObject go in scene.GetRootGameObjects()) if(go.name=="CityLevel") { Physics.SyncTransforms();File.WriteAllText(Output,Validate(go));CaptureViews(go,scene); }
        if(opened)EditorSceneManager.CloseScene(scene,true);if(previous.IsValid())SceneManager.SetActiveScene(previous);
    }
}
#endif
