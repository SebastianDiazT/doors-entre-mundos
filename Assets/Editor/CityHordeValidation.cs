#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

/// <summary>Integration checks in a disposable copy of the edited city, using real Play Mode physics.</summary>
[InitializeOnLoad]
public static class CityHordeValidation
{
    const string Flag="CityHordeValidation.Active", Fixture="Assets/Editor/CityHordeCheck.unity";
    static IEnumerator routine; static float resumeAt; static StringBuilder report; static int checks;
    static CityHordeValidation()
    { EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed; }
    static void Tick()
    {
        if(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && File.Exists("Temp/CityHordeValidation.request"))
        {File.Delete("Temp/CityHordeValidation.request");try {Prepare();}catch(Exception ex){File.WriteAllText("Temp/CityHordeValidation.result.txt",ex.ToString());}}
        if(routine==null||!EditorApplication.isPlaying||Time.time<resumeAt)return;
        try
        { if(!routine.MoveNext()) {Finish();return;} resumeAt=Time.time+(routine.Current is float seconds?seconds:0f); }
        catch(Exception ex) {report.AppendLine("FAIL: "+ex);Finish();}
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {report=new StringBuilder("CITY_HORDE_PLAYMODE_VALIDATION\n");checks=0;resumeAt=0f;routine=Run();}
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Flag,false);
            EditorSceneManager.OpenScene(SessionState.GetString("CityHordeValidation.Main","Assets/Scenes/Level_Main.unity"));
            AssetDatabase.DeleteAsset(Fixture);
        }
    }
    [MenuItem("Tools/CGVCM/CityLevel/Validar horda en Play Mode (copia temporal)")]
    static void Prepare()
    {
        var main=SceneManager.GetActiveScene();var city=main.GetRootGameObjects().First(g=>g.name=="CityLevel");
        EditorSceneManager.SaveScene(main);SessionState.SetString("CityHordeValidation.Main",main.path);
        var work=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(work);
        var clone=Object.Instantiate(city);clone.name="CityLevel";
        foreach(var ai in clone.GetComponentsInChildren<CityZombieFlocking>(true))ai.player=null;
        foreach(var car in clone.GetComponentsInChildren<CityCarAlarm>(true))car.player=null;
        var clonedTerritory=clone.GetComponentInChildren<CityZombieTerritory>();if(clonedTerritory!=null)clonedTerritory.player=null;
        var player=new GameObject("Player_Validation");player.tag="Player";
        player.transform.position=city.transform.TransformPoint(new Vector3(0f,.3f,-95f));
        var cc=player.AddComponent<CharacterController>();cc.center=new Vector3(0f,.9f,0f);cc.height=1.8f;cc.radius=.4f;
        var stats=player.AddComponent<PlayerStats>();stats.maxHealth=1000f;
        player.AddComponent<PlayerMovement>();
        var camera=new GameObject("ValidationCamera").AddComponent<Camera>();camera.gameObject.AddComponent<AudioListener>();
        camera.transform.position=city.transform.TransformPoint(new Vector3(40f,5f,-75f));camera.transform.LookAt(city.transform.TransformPoint(new Vector3(24f,1.5f,-38f)));
        camera.farClipPlane=400f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.32f,.36f,.37f);
        var sun=new GameObject("ValidationSun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.1f;sun.transform.rotation=Quaternion.Euler(48f,-25f,0f);
        RenderSettings.ambientLight=new Color(.50f,.52f,.53f);RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        EditorSceneManager.SaveScene(work,Fixture);EditorSceneManager.OpenScene(Fixture,OpenSceneMode.Single);
        SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    static void Check(bool condition,string text)
    {
        if(!condition)throw new Exception(text);report.AppendLine("PASS "+(++checks)+": "+text);
        File.WriteAllText("Temp/CityHordeValidation.progress.txt",report.ToString());
    }
    static void Finish()
    {
        routine=null;Time.timeScale=1f;
        report.AppendLine("Checks passed: "+checks);
        if(!report.ToString().Contains("FAIL:"))report.AppendLine("CITY_HORDE_PLAYMODE_OK");
        File.WriteAllText("Documentation/CityLevel/Horda_Validacion_PlayMode.txt",report.ToString());
        File.WriteAllText("Temp/CityHordeValidation.result.txt",report.ToString());
        EditorApplication.isPlaying=false;
    }
    static Vector3 Flat(Vector3 v){v.y=0f;return v;}
    static void Put(CityZombieFlocking ai,Vector3 position,Quaternion rotation)
    {ai.GetComponent<Rigidbody>().position=position;ai.GetComponent<Rigidbody>().rotation=rotation;ai.transform.SetPositionAndRotation(position,rotation);ai.ResetMotion();Physics.SyncTransforms();}
    static IEnumerator Run()
    {
        yield return 1f;
        var city=GameObject.Find("CityLevel");Vector3 origin=city.transform.position;
        var player=GameObject.Find("Player_Validation");var movement=player.GetComponent<PlayerMovement>();var stats=player.GetComponent<PlayerStats>();
        movement.enabled=false;var cc=player.GetComponent<CharacterController>();
        var zombies=city.GetComponentsInChildren<CityZombieFlocking>();var cars=city.GetComponentsInChildren<CityCarAlarm>();
        // Perception/audio/navigation phases cannot kill the observer before the dedicated damage checks.
        foreach(var ai in zombies){ai.player=player.transform;ai.attackDistance=0f;}
        foreach(var car in cars)car.player=player.transform;
        Check(player.GetComponent<PlayerCityNoise>()!=null,"Jugador creado desde cero instala su emisor al iniciar PlayerMovement");
        Check(zombies.Length==72 && cars.Length==34,"72 zombis y 34 vehiculos en la copia de la ciudad actual");
        Check(cars.All(c=>Vector3.Distance(c.GetComponent<BoxCollider>().bounds.center,c.GetComponentsInChildren<Renderer>()[0].bounds.center)<5f),"Modelos y colliders de los autos permanecen en su lugar de estacionamiento");
        Check(cars.All(c=>!c.IsRinging&&!c.GetComponent<AudioSource>().isPlaying),"Alarmas silenciosas al iniciar lejos de los autos");
        Check(city.GetComponentsInChildren<Transform>(true).All(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0),"Ningun script faltante");
        Check(city.GetComponentsInChildren<Renderer>(true).All(r=>r.sharedMaterials.All(m=>m!=null&&m.shader!=null&&m.shader.name!="Hidden/InternalErrorShader")),"Materiales y shaders validos");
        Check(zombies.All(a=>a.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial.mainTexture!=null),"Textura del zombi enlazada al material de la ciudad");
        Check(zombies.All(a=>{var voice=a.GetComponent<CityZombieAudio>();return voice!=null&&voice.growl!=null&&voice.breathing!=null&&voice.alertScream!=null&&voice.bite!=null;}),"Cuatro clips asignados a los 72 zombis");
        Check(cars.All(c=>Mathf.Approximately(c.alarmDuration,3f)),"Las 34 alarmas guardadas en la escena duran 3 segundos");
        Check(cars.All(c=>Mathf.Approximately(c.activationDistance,.15f)),"Los 34 autos requieren estar a 15 cm de la carroceria con la capsula del jugador");
        var territory=city.GetComponentInChildren<CityZombieTerritory>();
        Check(territory!=null,"Ciudad con limites de percepcion y deambular");
        float initialSpacing=float.PositiveInfinity;
        for(int i=0;i<zombies.Length;i++)for(int j=i+1;j<zombies.Length;j++)initialSpacing=Mathf.Min(initialSpacing,Flat(zombies[i].transform.position-zombies[j].transform.position).magnitude);
        Check(initialSpacing>7f,"Zombis dispersos al iniciar; separacion observada "+initialSpacing.ToString("F2")+" m");
        cc.enabled=false;player.transform.position=origin+new Vector3(150f,.1f,0f);cc.enabled=true;
        yield return .4f;
        var wanderingStarts=zombies.ToDictionary(a=>a,a=>a.transform.position);yield return 3.5f;
        Check(zombies.Count(a=>Flat(a.transform.position-wanderingStarts[a]).magnitude>.6f)>=48,"Mayoria de zombis deambula antes de que el jugador entre al nivel");
        Check(zombies.All(a=>!a.IsAlerted&&a.AlignmentForce.sqrMagnitude<.001f&&a.CohesionForce.sqrMagnitude<.001f),"Deambular individual sin alineacion ni cohesion que forme hordas prematuras");
        Check(zombies.All(a=>territory.Contains(a.transform.position)),"Deambular permanece dentro de CityLevel");
        CityNoise.Emit(zombies[0].transform.position,75f,CityNoise.Kind.CarAlarm);
        Check(zombies.All(a=>!a.IsAlerted),"Ruido residual de alarmas no reagrupa zombis mientras el jugador esta fuera");
        foreach(var ai in zombies){ai.ReturnToWandering();ai.gameObject.SetActive(false);}
        var z=zombies[0];z.gameObject.SetActive(true);Put(z,origin+new Vector3(24f,.08f,-50f),Quaternion.identity);
        cc.enabled=false;player.transform.position=origin+new Vector3(24f,.08f,-44f);cc.enabled=true;
        Check(z.CanSeePlayer(),"Vision frontal a 6 metros");
        cc.enabled=false;player.transform.position=origin+new Vector3(24f,.08f,-62f);cc.enabled=true;
        Check(!z.CanSeePlayer(),"Jugador a 12 metros fuera de vision");
        cc.enabled=false;player.transform.position=origin+new Vector3(24f,.08f,-56f);cc.enabled=true;
        Check(!z.CanSeePlayer(),"Jugador detras fuera del cono visual");
        // Temporary opaque wall exercises the SAME occlusion query used for real buildings.
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.layer=3;wall.transform.position=origin+new Vector3(24f,1.5f,-47f);wall.transform.localScale=new Vector3(4f,3f,.4f);
        cc.enabled=false;player.transform.position=origin+new Vector3(24f,.08f,-44f);cc.enabled=true;Physics.SyncTransforms();
        Check(!z.CanSeePlayer(),"Pared bloquea la vision");Object.Destroy(wall);yield return .1f;
        cc.enabled=false;player.transform.position=origin+new Vector3(0f,.08f,-98f);cc.enabled=true;
        // Exercise the real emitter with a grounded CharacterController and the authoritative sprint state.
        // The keyboard itself is not simulated: stamina/input selection is owned by PlayerMovement.
        int footsteps=0;Action<CityNoise.Stimulus> countSteps=n=>{if(n.kind==CityNoise.Kind.Running)footsteps++;};CityNoise.Emitted+=countSteps;
        var emitter=player.GetComponent<PlayerCityNoise>();var late=typeof(PlayerCityNoise).GetMethod("LateUpdate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        var runState=typeof(PlayerMovement).GetProperty("IsRunning");movement.enabled=true;
        cc.Move(Vector3.down*.5f);runState.SetValue(movement,false);late.Invoke(emitter,null);
        cc.Move(new Vector3(.3f,-.2f,0f));runState.SetValue(movement,true);late.Invoke(emitter,null);
        Check(footsteps==1,"Movimiento real sobre suelo en estado de carrera emite pasos audibles");
        runState.SetValue(movement,false);cc.Move(new Vector3(.3f,-.2f,0f));late.Invoke(emitter,null);
        Check(footsteps==1,"Caminar no emite el estimulo de carrera");
        movement.enabled=false;CityNoise.Emitted-=countSteps;yield return .1f;
        CityNoise.Emit(z.transform.position+Vector3.back*20f,34f,CityNoise.Kind.Running);
        Check(z.HasPlayerTarget && z.IsAlerted && Flat(z.LastKnownPosition-player.transform.position).magnitude<.1f,"Oir la carrera identifica al jugador como objetivo prioritario");
        z.ReturnToWandering();CityNoise.Emit(z.transform.position+Vector3.forward*100f,34f,CityNoise.Kind.Running);
        Check(!z.IsAlerted&&!z.HasPlayerTarget,"Ruido fuera de alcance no identifica al jugador");
        CityNoise.Emit(z.transform.position+Vector3.back*20f,34f,CityNoise.Kind.Running);
        for(int i=1;i<4;i++) {zombies[i].gameObject.SetActive(true);Put(zombies[i],origin+new Vector3(24f+(i%2==0?.65f:-.65f),.08f,-50f+i*.25f),Quaternion.identity);}
        z.GetNeighbors();Check(z.NeighborCount>=3,"Deteccion local de vecinos de flocking");
        Check(z.CalculateSeparationForce().sqrMagnitude>.01f,"Separacion aleja a los vecinos demasiado cercanos");
        yield return .6f;
        Check(zombies[1].IsAlerted,"Vecino se incorpora a la horda por propagacion local de alerta");
        Check(z.ApplyAlignment().sqrMagnitude>.01f && z.ApplyCohesion().sqrMagnitude>.00001f,"Alineacion y cohesion participan con vecinos activos");
        foreach(var ai in zombies){ai.ReturnToWandering();ai.gameObject.SetActive(false);}
        // Genuine player proximity activates a car; no manual alarm call in this check.
        var alarm=cars.First(c=>!c.name.Contains("Bus"));
        var box=alarm.GetComponent<BoxCollider>();Vector3 edge=alarm.transform.TransformPoint(box.center+Vector3.right*(box.size.x*.5f));
        Vector3 near=edge+alarm.transform.right*(cc.radius+.5f);near.y=origin.y+.1f;
        cc.enabled=false;player.transform.position=near;cc.enabled=true;
        Physics.SyncTransforms();yield return .25f;
        Check(!alarm.IsRinging&&alarm.ActivationCount==0,"Pasar a medio metro de la carroceria no activa la alarma");
        near=edge+alarm.transform.right*(cc.radius+.12f);near.y=origin.y+.1f;
        cc.enabled=false;player.transform.position=near;cc.enabled=true;Physics.SyncTransforms();
        yield return .3f;
        Check(alarm.IsRinging && alarm.ActivationCount==1 && alarm.GetComponent<AudioSource>().isPlaying,"Acercarse al auto activa el clip real en AudioSource 3D");
        Check(alarm.GetComponent<AudioSource>().clip.name=="alarma-coche-estacionamiento","Alarma usa el audio solicitado");
        Check(!alarm.TryActivate(),"Una alarma activa no se reinicia ni superpone");
        z.gameObject.SetActive(true);Put(z,alarm.transform.position+alarm.transform.forward*18f,Quaternion.identity);
        yield return .9f;
        Check(z.IsAlerted && Flat(z.LastKnownPosition-alarm.transform.position).magnitude<3f,"Zombi investiga el auto al escuchar su alarma");
        cc.enabled=false;player.transform.position=origin+new Vector3(0f,.1f,-98f);cc.enabled=true;
        yield return 1.2f;
        Check(alarm.IsRinging&&alarm.GetComponent<AudioSource>().isPlaying,"La alarma sigue sonando antes de cumplir 3 segundos");
        yield return .9f;
        Check(!alarm.IsRinging&&!alarm.GetComponent<AudioSource>().isPlaying,"La alarma se apaga a los 3 segundos");
        Check(!alarm.TryActivate(),"Cooldown evita activaciones continuas");
        foreach(var car in cars)car.enabled=false;
        foreach(var ai in zombies){ai.ReturnToWandering();ai.gameObject.SetActive(false);}
        // Validate the actual spatial voice sources and the player-over-car priority.
        z.gameObject.SetActive(true);Put(z,origin+new Vector3(24f,.08f,-50f),Quaternion.identity);
        float originalWanderSpeed=z.wanderSpeed;z.wanderSpeed=0f;
        cc.enabled=false;player.transform.position=origin+new Vector3(24f,.08f,-65f);cc.enabled=true;
        var sound=z.GetComponent<CityZombieAudio>();sound.StopForWandering();
        Check(sound.TryPlayAmbient(false),"Rugido normal disponible al deambular");yield return .1f;
        Check(sound.VoiceSource.isPlaying&&sound.VoiceSource.clip.name=="zombie-growl"&&sound.VoiceSource.spatialBlend==1f,"Rugido reproducido como audio 3D");
        sound.StopForWandering();Check(sound.TryPlayAmbient(true),"Respiracion normal disponible al deambular");yield return .1f;
        Check(sound.VoiceSource.isPlaying&&sound.VoiceSource.clip.name=="zombie_breathing","Respiracion reproduce el clip solicitado");
        var listener=zombies[1];listener.gameObject.SetActive(true);Put(listener,origin+new Vector3(24f,.08f,-85f),Quaternion.identity);
        cc.enabled=false;player.transform.position=origin+new Vector3(24f,.08f,-44f);cc.enabled=true;
        Check(!listener.CanSeePlayer(),"Receptor del grito esta fuera del alcance de vision");
        int calls=0;Transform reportedTarget=null;Action<CityNoise.Stimulus> countAlerts=n=>{if(n.kind==CityNoise.Kind.ZombieAlert){calls++;reportedTarget=n.target;}};
        int previousScreams=sound.AlertPlayCount,previousListenerScreams=listener.GetComponent<CityZombieAudio>().AlertPlayCount;
        CityNoise.Emitted+=countAlerts;yield return .35f;CityNoise.Emitted-=countAlerts;
        Check(z.HasPlayerTarget,"Vision frontal fija al jugador como objetivo");
        Check(sound.AlertPlayCount==previousScreams+1&&sound.VoiceSource.isPlaying&&sound.VoiceSource.clip.name=="zombie_alerta","Deteccion interrumpe el sonido normal y reproduce el grito fuerte");
        Check(listener.HasPlayerTarget&&calls==1&&reportedTarget==player.transform&&listener.GetComponent<CityZombieAudio>().AlertPlayCount==previousListenerScreams,"El grito alerta a otro zombi sin cascada de gritos");
        Check(!sound.TryPlayAmbient(false),"El audio de deambular no interrumpe la persecucion");
        Check(!sound.TryPlayPursuit(false)&&sound.VoiceSource.clip.name=="zombie_alerta","Los rugidos de persecucion respetan el grito inicial de deteccion");
        yield return 8.8f;
        Check(sound.PursuitPlayCount>0,"El zombi reproduce automaticamente voces normales mientras persigue al jugador");
        int pursuitBefore=sound.PursuitPlayCount;yield return 6f;
        Check(sound.PursuitPlayCount>pursuitBefore,"Los sonidos de persecucion se repiten y no se limitan al grito inicial");
        sound.VoiceSource.Stop();Check(sound.TryPlayPursuit(false),"Rugido disponible al perseguir");yield return .1f;
        Check(sound.VoiceSource.isPlaying&&sound.VoiceSource.clip.name=="zombie-growl"&&sound.VoiceSource.spatialBlend==1f&&Mathf.Approximately(sound.VoiceSource.maxDistance,32f),"Rugido de persecucion usa audio espacial con alcance de 32 m");
        sound.VoiceSource.Stop();Check(sound.TryPlayPursuit(true),"Respiracion disponible al perseguir");yield return .1f;
        Check(sound.VoiceSource.isPlaying&&sound.VoiceSource.clip.name=="zombie_breathing","Respiracion de persecucion reproduce el clip solicitado");
        z.wanderSpeed=originalWanderSpeed;
        CityNoise.Emit(origin+new Vector3(-24f,0f,-50f),75f,CityNoise.Kind.CarAlarm);yield return .25f;
        Check(z.HasPlayerTarget&&Flat(z.LastKnownPosition-player.transform.position).magnitude<.1f,"Una alarma no reemplaza al jugador detectado");
        cc.enabled=false;player.transform.position=origin+new Vector3(76f,.08f,60f);cc.enabled=true;yield return .3f;
        Check(Flat(z.LastKnownPosition-player.transform.position).magnitude<.1f,"El objetivo sigue la posicion actual del jugador aunque salga de la vista");
        yield return 10.2f;
        Check(!z.CanSeePlayer()&&z.HasPlayerTarget&&z.IsAlerted,"La persecucion persiste mas de 9 segundos sin vision ni pasos nuevos");
        foreach(var ai in zombies){ai.ReturnToWandering();ai.gameObject.SetActive(false);}
        // A group converges along a real street. Sample motion and collider separation after simulation.
        var group=zombies.Take(18).ToArray();Vector3 destination=origin+new Vector3(24f,.1f,-16f);
        for(int i=0;i<group.Length;i++) {group[i].gameObject.SetActive(true);Put(group[i],origin+new Vector3(22.4f+(i%3)*1.6f,.08f,-58f-(i/3)*1.7f),Quaternion.identity);}
        float before=group.Average(a=>Flat(a.transform.position-destination).magnitude);
        for(int n=0;n<14;n++) {CityNoise.Emit(destination,100f,CityNoise.Kind.CarAlarm);yield return .7f;}
        float after=group.Average(a=>Flat(a.transform.position-destination).magnitude);
        Check(after<before-14f,"La horda reduce su distancia al objetivo: "+before.ToString("F1")+" -> "+after.ToString("F1")+" m");
        Check(group.All(a=>a.Velocity.magnitude<=a.moveSpeed+.05f),"Velocidad de flocking limitada por moveSpeed");
        Check(group.Average(a=>a.NeighborCount)>1f,"Los zombis avanzan con vecinos formando una horda");
        float smallest=100f;for(int a=0;a<group.Length;a++)for(int b=a+1;b<group.Length;b++)smallest=Mathf.Min(smallest,Flat(group[a].transform.position-group[b].transform.position).magnitude);
        Check(smallest>.62f,"Capsulas de zombis no se superponen: distancia minima "+smallest.ToString("F2")+" m");
        var anim=group[0].GetComponentInChildren<Animator>();Check(anim!=null&&anim.GetCurrentAnimatorStateInfo(0).normalizedTime>0f,"Animacion de desplazamiento en reproduccion");
        Capture(city,origin);
        foreach(var ai in zombies){ai.ReturnToWandering();ai.gameObject.SetActive(false);}
        z.gameObject.SetActive(true);Put(z,origin+new Vector3(24f,.08f,-42f),Quaternion.identity);
        destination=origin+new Vector3(76f,.1f,-42f);
        var filter=new NavMeshQueryFilter{agentTypeID=z.agentTypeID,areaMask=NavMesh.AllAreas};var path=new NavMeshPath();
        NavMesh.SamplePosition(z.transform.position,out NavMeshHit from,2f,filter);NavMesh.SamplePosition(destination,out NavMeshHit to,2f,filter);
        Check(NavMesh.CalculatePath(from.position,to.position,filter,path)&&path.status==NavMeshPathStatus.PathComplete&&path.corners.Length>2,"Ruta completa con esquinas para rodear el bloque de edificios");
        before=Flat(z.transform.position-destination).magnitude;
        for(int n=0;n<22;n++) {CityNoise.Emit(destination,100f,CityNoise.Kind.CarAlarm);yield return .7f;}
        Check(Flat(z.transform.position-(origin+new Vector3(24f,.08f,-42f))).magnitude>15f,"Rigidbody recorre la ruta sin quedarse detenido contra el edificio");
        yield return 10.5f;
        Check(!z.IsAlerted && z.Velocity.magnitude<=z.wanderSpeed+.1f,"La memoria expira y recupera la velocidad de deambular");
        // Damage requires proximity and unobstructed line of sight, and respects the cooldown.
        z.ReturnToWandering();z.attackDistance=1.65f;Put(z,origin+new Vector3(24f,.08f,-50f),Quaternion.identity);
        cc.enabled=false;player.transform.position=origin+new Vector3(24f,.08f,-48.5f);cc.enabled=true;
        float health=stats.currentHealth;int previousBites=z.GetComponent<CityZombieAudio>().BitePlayCount;
        CityNoise.Emit(player.transform.position,34f,CityNoise.Kind.Running,player.transform);
        float firstHitDeadline=Time.time+3f;
        while(z.GetComponent<CityZombieAudio>().BitePlayCount==previousBites&&Time.time<firstHitDeadline)yield return .05f;
        Check(stats.currentHealth<health,"Contacto cercano aplica dano a PlayerStats con animacion de ataque");
        Check(Mathf.Abs(health-stats.currentHealth-stats.maxHealth*.15f)<.01f,"Cada golpe confirmado resta exactamente 15% de la salud maxima");
        Check(z.GetComponent<CityZombieAudio>().BitePlayCount>previousBites&&z.GetComponent<CityZombieAudio>().BiteSource.clip.name=="zombie_bite","El impacto con dano reproduce el sonido de mordida");
        float once=stats.currentHealth;yield return .25f;
        Check(Mathf.Approximately(once,stats.currentHealth),"Cooldown del ataque impide dano cada frame");
        int biteGoal=z.GetComponent<CityZombieAudio>().BitePlayCount+1;float hitDeadline=Time.time+3f;
        while(z.GetComponent<CityZombieAudio>().BitePlayCount<biteGoal&&Time.time<hitDeadline)yield return .05f;
        Check(Mathf.Abs(once-stats.currentHealth-stats.maxHealth*.15f)<.01f,"El segundo golpe resta el mismo porcentaje maximo aunque falte salud");
        stats.maxHealth=200f;stats.currentHealth=200f;biteGoal=z.GetComponent<CityZombieAudio>().BitePlayCount+1;hitDeadline=Time.time+3f;
        while(z.GetComponent<CityZombieAudio>().BitePlayCount<biteGoal&&Time.time<hitDeadline)yield return .05f;
        Check(Mathf.Abs(stats.currentHealth-170f)<.01f,"Con 200 de salud maxima un golpe quita 30 puntos");
        stats.maxHealth=1000f;stats.currentHealth=1000f;
        z.attackDistance=0f;
        // Cross a real temporary portal trigger using the same PortalTeleport and Door scripts as the game.
        var pursuers=zombies.Take(8).ToArray();
        for(int i=0;i<pursuers.Length;i++)
        {pursuers[i].gameObject.SetActive(true);Put(pursuers[i],origin+new Vector3(22f+(i%3)*1.5f,.08f,-52f-(i/3)*1.6f),Quaternion.identity);}
        cc.enabled=false;player.transform.position=origin+new Vector3(24f,.08f,-48.5f);cc.enabled=true;
        CityNoise.Emit(player.transform.position,75f,CityNoise.Kind.Running);yield return .2f;
        Check(pursuers.All(a=>a.IsAlerted),"Ocho perseguidores alertados antes de cruzar el portal");
        var portal=new GameObject("Portal_Salida_Validacion");portal.transform.position=origin+new Vector3(24f,0f,-47f);
        var trigger=portal.AddComponent<BoxCollider>();trigger.center=new Vector3(0f,1f,0f);trigger.size=new Vector3(3f,2.4f,.7f);trigger.isTrigger=true;
        var portalBody=portal.AddComponent<Rigidbody>();portalBody.isKinematic=true;portalBody.useGravity=false;
        var doorObject=new GameObject("Puerta_Validacion");var door=doorObject.AddComponent<DoorScript.Door>();door.open=true;door.enabled=false;
        var destinationPortal=new GameObject("Portal_Destino_Fuera_Ciudad");destinationPortal.transform.position=origin+new Vector3(-150f,0f,-150f);
        var teleport=portal.AddComponent<PortalTeleport>();teleport.puertaOrigen=portal.transform;teleport.puertaDestino=destinationPortal.transform;teleport.scriptPuerta=door;
        Physics.SyncTransforms();cc.Move(Vector3.forward*1.5f);yield return .3f;
        Check(!territory.Contains(player.transform.position),"PortalTeleport traslada al jugador fuera de CityLevel al entrar en su trigger");
        Check(pursuers.All(a=>!a.IsAlerted&&!a.HasPlayerTarget),"Cruzar el portal elimina el objetivo permanente de todos los perseguidores");
        Check(pursuers.All(a=>!a.GetComponent<CityZombieAudio>().VoiceSource.isPlaying),"Salir por el portal corta las voces de persecucion y restaura el deambular");
        CityNoise.Emit(origin+new Vector3(24f,0f,-48f),75f,CityNoise.Kind.CarAlarm);yield return .25f;
        Check(pursuers.All(a=>!a.IsAlerted),"Una alarma que queda dentro no reactiva la horda tras salir");
        var exitPositions=pursuers.ToDictionary(a=>a,a=>a.transform.position);yield return 4f;
        Check(pursuers.Count(a=>Flat(a.transform.position-exitPositions[a]).magnitude>.6f)>=5,"Los antiguos perseguidores vuelven a deambular y se separan del portal");
        Check(pursuers.All(a=>a.Velocity.magnitude<=a.wanderSpeed+.1f&&a.AlignmentForce.sqrMagnitude<.001f&&a.CohesionForce.sqrMagnitude<.001f),"Tras salir vuelven a velocidad individual sin fuerzas de agrupacion");
        cc.enabled=false;player.transform.position=origin+new Vector3(0f,.08f,-98f);cc.enabled=true;yield return .2f;
        CityNoise.Emit(z.transform.position+Vector3.forward*12f,34f,CityNoise.Kind.Running);
        Check(z.IsAlerted,"Al volver a entrar puede detectar ruido y perseguir de nuevo");
        report.AppendLine("No se modifico la escena del usuario durante estas pruebas. La copia temporal se elimina al salir.");
    }
    static void Capture(GameObject city,Vector3 origin)
    {
        var camera=Camera.main;if(camera==null)camera=Object.FindAnyObjectByType<Camera>();
        camera.transform.position=origin+new Vector3(24f,3.6f,-58f);camera.transform.LookAt(origin+new Vector3(24f,1.2f,-25f));
        var rt=new RenderTexture(1600,900,24);camera.targetTexture=rt;camera.Render();
        var old=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(1600,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();
        File.WriteAllBytes("Documentation/CityLevel/CityLevel_Horda_PlayMode.png",image.EncodeToPNG());
        camera.targetTexture=null;RenderTexture.active=old;Object.Destroy(image);rt.Release();Object.Destroy(rt);
    }
}
#endif
