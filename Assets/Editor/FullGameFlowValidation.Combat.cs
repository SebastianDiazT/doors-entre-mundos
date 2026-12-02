#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static partial class FullGameFlowValidation
{
    static IEnumerator RockCombat()
    {
        yield return Collect(Item("RocksLevel","roca"),"Roca fisica en RocksLevel");
        var inv=PlayerInventory2.Instance;var robot=Object.FindAnyObjectByType<PatrollingEnemyAI>();var agent=robot.GetComponent<NavMeshAgent>();
        Check(agent.enabled&&agent.isOnNavMesh,"Robot sobre el NavMesh de RocksLevel con los demas niveles cargados");
        robot.InterruptForStun();Vector3 home=agent.nextPosition;
        var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};NavMeshHit target=new NavMeshHit();bool valid=false;
        foreach(var offset in new[]{Vector3.forward*8f,Vector3.right*8f,Vector3.back*8f,Vector3.left*8f})
            if(NavMesh.SamplePosition(home+offset,out target,2f,filter)&&!Physics.Linecast(robot.cabeza.position,target.position+Vector3.up,robot.capaObstaculos,QueryTriggerInteraction.Ignore)){valid=true;break;}
        Check(valid,"Punto de prueba visible y navegable para el robot");Move(target.position,home+Vector3.up);
        robot.cabeza.rotation=Quaternion.LookRotation(inv.transform.position-robot.cabeza.position);Vector3 start=robot.transform.position;yield return 1f;
        Check(robot.estadoActual==PatrollingEnemyAI.EstadoEnemigo.Persiguiendo&&!agent.isStopped&&Vector3.Distance(start,robot.transform.position)>.4f,"El robot detecta y persigue sin quedarse detenido");
        robot.enabled=false;agent.isStopped=true;Move(inv.transform.position,robot.transform.position+Vector3.up*1.05f);inv.EquiparObjeto("roca");yield return .4f;
        var throwing=inv.GetComponent<RockThrowController>();int before=inv.mochila["roca"];Set(throwing,"charge",1.5f);Call(throwing,"DrawTrajectory");
        Check(Mathf.Approximately((float)Field(throwing,"stunSeconds"),10f)&&Mathf.Approximately((float)Field(throwing,"maximumSpeed"),26f),"Roca conserva carga, alcance 26 m/s y aturdimiento de diez segundos");
        Call(throwing,"Launch");double limit=EditorApplication.timeSinceStartup+3f;var stun=robot.GetComponent<EnemyStun>();
        while((stun==null||!stun.IsStunned)&&EditorApplication.timeSinceStartup<limit){stun=robot.GetComponent<EnemyStun>();yield return .02f;}
        Check(stun!=null&&stun.IsStunned&&(!inv.Has("roca")||inv.mochila["roca"]==before-1),"El proyectil real impacta, aturde y consume la roca equipada");
        Vector3 frozen=robot.transform.position;yield return 1f;Check(stun.IsStunned&&Vector3.Distance(frozen,robot.transform.position)<.05f,"El aturdimiento inmoviliza al robot");
        yield return 9.4f;robot.enabled=true;agent.isStopped=false;yield return .8f;
        Check(!stun.IsStunned&&agent.isOnNavMesh,"Termina el aturdimiento y el robot recupera su navegacion");
    }
    static IEnumerator SpearCombat()
    {
        var enemies=Find<TribalSpearThrowerAI>();Check(enemies.Length>1&&enemies.All(ai=>ai.sonidoLanzamiento!=null&&ai.prefabLanza.GetComponent<SpearProjectile>().sonidoImpacto!=null),"Todos los lanceros tienen sonidos de lanzamiento e impacto");
        // Controlled isolated contact uses the real enemy attack coroutine and projectile physics.
        var enemy=enemies.First(ai=>ai.esGuardiaAtalaya);var agent=enemy.GetComponent<NavMeshAgent>();if(agent!=null)agent.enabled=false;
        Vector3 saved=enemy.transform.position;Quaternion rotation=enemy.transform.rotation;Vector3 origin=new Vector3(2000f,100f,2000f);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="TEST_FullFlowSpearFloor";floor.transform.position=origin-Vector3.up*.5f;floor.transform.localScale=new Vector3(24f,1f,24f);
        Move(origin+Vector3.right*7f+Vector3.up*.1f,origin+Vector3.up*1.5f);var stats=PlayerInventory2.Instance.GetComponent<PlayerStats>();stats.Heal(100f);
        enemy.transform.SetPositionAndRotation(origin,Quaternion.Euler(0f,90f,0f));enemy.jugador=PlayerInventory2.Instance.transform;enemy.tiempoApuntado=.6f;enemy.tiempoCongeladoPrevio=.2f;
        enemy.StartCoroutine((IEnumerator)Call(enemy,"RutinaAtaqueLanza"));double limit=EditorApplication.timeSinceStartup+5f;
        while(stats.currentHealth>75f&&EditorApplication.timeSinceStartup<limit)yield return .02f;
        Check(Mathf.Approximately(stats.currentHealth,75f),"Ataque predictivo real lanza un proyectil que causa 25 de dano al jugador");
        Check(Find<AudioSource>().Any(s=>s.name=="Lanza_Lanzamiento"&&s.isPlaying)&&Find<AudioSource>().Any(s=>s.name=="Lanza_Impacto"&&s.isPlaying),"Lanzamiento e impacto reproducen audio 3D durante el combate");
        enemy.InterruptForStun();enemy.transform.SetPositionAndRotation(saved,rotation);Object.Destroy(floor);foreach(var spear in Find<SpearProjectile>())Object.Destroy(spear.gameObject);stats.Heal(100f);
    }
    static IEnumerator CityCombat()
    {
        var inv=PlayerInventory2.Instance;var zombies=Find<CityZombieFlocking>();var cars=Find<CityCarAlarm>();
        Check(zombies.Length>=24&&cars.Length>0&&cars.All(c=>Mathf.Approximately(c.alarmDuration,3f)&&c.activationDistance<=.151f),"Ciudad con zombis dispersos y alarmas de tres segundos a distancia casi de contacto");
        var car=cars[0];var body=car.GetComponent<BoxCollider>();var cc=inv.GetComponent<CharacterController>();var box=body.bounds;Vector3 point=box.center+Vector3.right*(box.extents.x+cc.radius+.55f);point.y=box.min.y;
        int activations=car.ActivationCount;Move(point,box.center);yield return .3f;Check(car.ActivationCount==activations,"Pasar a medio metro de la carroceria no dispara la alarma");
        point.x=box.max.x+cc.radius+.08f;Move(point,box.center);yield return .3f;Check(car.ActivationCount==activations+1&&car.IsRinging&&car.GetComponent<AudioSource>().isPlaying,"Contacto cercano activa realmente la alarma por proximidad");
        Move(point+Vector3.right*4f,box.center);yield return 3.2f;Check(!car.IsRinging&&!car.GetComponent<AudioSource>().isPlaying,"La alarma se detiene tras tres segundos");
        Vector3 origin=Level("CityLevel").transform.position;var z=zombies[0];var rb=z.GetComponent<Rigidbody>();
        Vector3 zp=origin+new Vector3(24f,.08f,-50f);rb.position=zp;rb.rotation=Quaternion.identity;z.transform.SetPositionAndRotation(zp,Quaternion.identity);z.ResetMotion();z.ReturnToWandering();
        Move(zp+Vector3.back*12f,zp+Vector3.up);CityNoise.Emit(inv.transform.position,80f,CityNoise.Kind.Running,inv.transform);yield return .3f;
        Check(z.HasPlayerTarget,"Correr alerta a un zombi aunque el jugador esta detras de su cono visual");
        CityNoise.Emit(zp+Vector3.right*20f,75f,CityNoise.Kind.CarAlarm);yield return .3f;
        Check(z.HasPlayerTarget&&Vector3.Distance(z.LastKnownPosition,inv.transform.position)<.2f,"Una alarma no sustituye al jugador que ya fue detectado");
        z.attackDamagePercent=15f;z.wanderSpeed=0f;var stats=inv.GetComponent<PlayerStats>();stats.Heal(100f);float health=stats.currentHealth;
        zp=origin+new Vector3(24f,.08f,-50f);rb.position=zp;rb.rotation=Quaternion.identity;z.transform.SetPositionAndRotation(zp,Quaternion.identity);z.ResetMotion();Move(zp+Vector3.forward*1.15f,zp+Vector3.up);yield return .1f;
        double limit=EditorApplication.timeSinceStartup+4f;while(stats.currentHealth>=health&&EditorApplication.timeSinceStartup<limit)yield return .02f;
        Check(Mathf.Approximately(stats.currentHealth,health-stats.maxHealth*.15f)&&z.GetComponent<CityZombieAudio>().BitePlayCount>0,"Mordida real quita 15% de vida y reproduce su sonido");z.attackDamagePercent=0f;stats.Heal(100f);
    }
    static IEnumerator MonsterDeath()
    {
        var brain=Object.FindAnyObjectByType<BackroomsMonsterAI>();var bite=brain.GetComponent<BackroomsJumpscare>();var inv=PlayerInventory2.Instance;var stats=inv.GetComponent<PlayerStats>();brain.damage=50f;brain.attackDistance=0f;
        Vector3 point=brain.level.transform.TransformPoint(new Vector3(10.5f,.15f,11.5f));Move(point,point+Vector3.forward*2f+Vector3.up*1.8f);stats.Heal(100f);yield return .6f;
        Check(brain.IsActive&&brain.Agent.isOnNavMesh,"El monstruo se activa y navega dentro del laberinto");
        brain.Agent.Warp(point+Vector3.forward*1.1f);brain.transform.rotation=Quaternion.Euler(0f,180f,0f);brain.attackDistance=1.35f;
        double limit=EditorApplication.timeSinceStartup+5f;while(stats.currentHealth>50f&&EditorApplication.timeSinceStartup<limit)yield return .02f;
        Check(Mathf.Approximately(stats.currentHealth,50f)&&!stats.IsDead,"El primer golpe del monstruo causa exactamente 50 de dano");
        limit=EditorApplication.timeSinceStartup+7f;while(!bite.IsPlaying&&EditorApplication.timeSinceStartup<limit)yield return .02f;
        Check(bite.IsPlaying&&stats.IsDead&&Time.timeScale==0f,"El segundo golpe letal activa el jumpscare y pausa el mundo");double started=EditorApplication.timeSinceStartup;
        yield return .4f;yield return Screen("Backrooms_Jumpscare");yield return .45f;Check(bite.IsPlaying,"La mordida mantiene la animacion durante mas de un segundo");
        while(bite.IsPlaying&&EditorApplication.timeSinceStartup<started+3.5f)yield return .02f;
        Check(!bite.IsPlaying&&EditorApplication.timeSinceStartup-started>=1.8f,"Jumpscare cercano dura al menos dos segundos aproximadamente");yield return .25f;
        var death=Object.FindAnyObjectByType<DeathScreenController>();Check(death.transform.Find("PantallaMuerte").gameObject.activeSelf,"HAS MUERTO aparece despues de la mordida");yield return Screen("Backrooms_HasMuerto");
        var respawn=death.GetComponentsInChildren<Button>().Single(b=>b.GetComponentsInChildren<TMPro.TMP_Text>().Any(t=>t.text=="REAPARECER"));respawn.onClick.Invoke();yield return .6f;
        Check(!stats.IsDead&&stats.currentHealth==stats.maxHealth&&Time.timeScale==1f&&inv.GameplayInputAllowed,"El boton real REAPARECER restaura vida, tiempo y controles");brain.damage=0f;
        Move(inv.transform.position,inv.transform.position+Vector3.forward+Vector3.up);
    }
}
#endif
