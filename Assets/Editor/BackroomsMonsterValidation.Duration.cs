#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class BackroomsMonsterValidation
{
    static IEnumerator BiteDurationRun()
    {
        yield return 1.2f;
        var brain=Object.FindAnyObjectByType<BackroomsMonsterAI>();var bite=brain.GetComponent<BackroomsJumpscare>();
        var inventory=PlayerInventory2.Instance;var player=inventory.gameObject;var stats=player.GetComponent<PlayerStats>();var camera=player.GetComponentInChildren<Camera>();
        player.GetComponent<PlayerMovement>().enabled=false;foreach(var look in player.GetComponentsInChildren<MouseLook>())look.enabled=false;
        Check(Mathf.Approximately(bite.duration,2f),"La escena guardada configura dos segundos de mordida");
        brain.attackDistance=0f;
        Vector3 point=brain.level.transform.TransformPoint(new Vector3(10.5f,.15f,11.5f));Move(player,point,point+Vector3.forward*2f+Vector3.up*1.8f);yield return .5f;
        Check(brain.IsActive&&brain.Agent.isOnNavMesh,"El monstruo se activa con normalidad");
        brain.Agent.Warp(point+Vector3.forward*1.1f);brain.transform.rotation=Quaternion.Euler(0f,180f,0f);brain.attackDistance=1.35f;stats.currentHealth=50f;stats.UpdateUI();inventory.TryAdd("orbe");
        int mask=camera.cullingMask;float fov=camera.fieldOfView;Vector3 localPosition=camera.transform.localPosition;
        double deadline=EditorApplication.timeSinceStartup+5f;while(!bite.IsPlaying&&EditorApplication.timeSinceStartup<deadline)yield return .02f;
        Check(bite.IsPlaying&&stats.IsDead&&stats.currentHealth==0f,"El golpe letal real inicia la escena de muerte");
        double started=EditorApplication.timeSinceStartup;
        Check(Time.timeScale==0f&&camera.cullingMask==(1<<10),"Se conservan el fondo aislado y el mundo detenido");
        yield return .25f;Capture(camera,"13_Mordida_2s_Inicio");
        yield return .85f;
        Check(bite.IsPlaying,"La mordida sigue activa despues del primer segundo");
        var animator=bite.PresentedHead.GetComponentInParent<Animator>();var state=animator.GetCurrentAnimatorStateInfo(0);
        Check(state.IsName("Bite")&&state.normalizedTime>.1f&&state.normalizedTime<.85f,"El monstruo continua moviendose en el mismo segmento de mordida");
        Check(Vector3.Distance(bite.PresentedHead.position,camera.transform.position)<.85f,"Se mantiene el encuadre cercano de la boca");
        Quaternion before=camera.transform.rotation;Capture(camera,"14_Mordida_2s_Cerca");yield return .13f;
        Check(Quaternion.Angle(before,camera.transform.rotation)>1f,"Las sacudidas bruscas de camara siguen activas");
        while(bite.IsPlaying&&EditorApplication.timeSinceStartup<started+3f)yield return .02f;
        double elapsed=EditorApplication.timeSinceStartup-started;report.AppendLine("Observed duration seconds: "+elapsed.ToString("F3"));
        Check(!bite.IsPlaying&&elapsed>=1.8f&&elapsed<2.6f,"La presentacion dura aproximadamente dos segundos reales");
        var death=Object.FindAnyObjectByType<DeathScreenController>();
        Check(stats.IsDead&&death!=null&&death.transform.Find("PantallaMuerte").gameObject.activeSelf,"HAS MUERTO aparece al terminar la mordida");
        Check(camera.cullingMask==mask&&Mathf.Approximately(camera.fieldOfView,fov)&&Vector3.Distance(camera.transform.localPosition,localPosition)<.001f,"Camara y encuadre de juego restaurados");
        Invoke(death,"Respawn");yield return .5f;
        Check(!stats.IsDead&&Time.timeScale==1f&&!UIManager.Instance.GameplayInputBlocked&&inventory.Has("orbe"),"Reaparicion normal, controles y orbe conservados");
        Check(errors.Count==0,"Sin errores ni excepciones durante la prueba de duracion");
        report.AppendLine("Ataque, animacion y reaparicion ejecutados en Play Mode. Recolocacion de prueba e inventario temporal descartados al detener Play.");
    }
}
#endif
