#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static partial class LevelArrivalSetup
{
    static partial void Apply()
    {
        var scene=SceneManager.GetActiveScene();if(scene.name!=SceneNames.LevelMain)throw new Exception("Abrir Level_Main fuera de Play.");
        EditorSceneManager.SaveOpenScenes();Directory.CreateDirectory("Temp/LevelArrivalBackups");File.Copy(scene.path,"Temp/LevelArrivalBackups/Before_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity");
        Directory.CreateDirectory(Report+"/Capturas");Physics.SyncTransforms();
        var entries=new List<LevelArrivalCinematics.Entry>();var report=new StringBuilder("LEVEL_ARRIVAL_CINEMATICS_CONFIGURED\n");
        entries.Add(Make("CampLevel","EL CAMPAMENTO",4f,1.8f,1.4f,.4f,new Vector3(0,0,-1),8.4f,Vector3.zero,
            "Ese brillo… un orbe de energía. La nave necesita seis para despegar.",
            "Lo recogeré con E. Los portales deben llevarme a las demás fuentes."));entries[0].fromPlayer=true;
        entries.Add(Make("HospitalLevel","EL HOSPITAL",4f,1.5f,1.2f,.6f,Vector3.right,8.3f,Vector3.zero,
            "Hay otra fuente de energía entre las salas del hospital.",
            "Tendré que explorar y revisar las puertas cerradas para llegar al orbe."));
        entries.Add(Make("RocksLevel","EL SANTUARIO DE ROCA",26f,5.2f,4f,2f,new Vector3(1,0,-1),8.6f,Vector3.down*6f,
            "El orbe está ahí arriba, sobre la estatua.",
            "Tendré que completar el parkour usando los portales y evitar al guardián."));
        entries.Add(Make("DesertLevel","LA VILLA DEL DESIERTO",20f,5.2f,5f,1.8f,new Vector3(-1,0,1),8.4f,Vector3.down*2.5f,
            "El orbe está en lo alto de la villa.",
            "Debo ser rápido, esquivar las lanzas y anticiparme si intenta escapar."));
        entries.Add(Make("CityLevel","LA CIUDAD ABANDONADA",19f,4.2f,6f,1.5f,new Vector3(-1,0,1),8f,Vector3.zero,
            "Este orbe tiene más energía… parece inestable.",
            "Podría huir varias veces. Seguiré su estela sin hacer ruido."));
        entries.Add(new LevelArrivalCinematics.Entry{regionName="BackroomsLevel",title="LAS BACKROOMS",entranceOnly=true,seconds=7.2f,wideFov=57f,closeFov=52f,thoughts=new[]{
            "Apenas se ve nada… necesito la linterna. [F]",
            "Será mejor avanzar agachado, escuchar y no perder la orientación."}});
        var director=Object.FindAnyObjectByType<LevelArrivalCinematics>();
        if(director==null){var root=new GameObject("Presentaciones_Primera_Llegada");director=root.AddComponent<LevelArrivalCinematics>();}
        director.entries=entries.ToArray();EditorUtility.SetDirty(director);
        foreach(var hint in Object.FindObjectsByType<FirstEnergyOrbHint>()){hint.enabled=false;EditorUtility.SetDirty(hint);PrefabUtility.RecordPrefabInstancePropertyModifications(hint);}
        foreach(var entry in entries)
        {
            report.AppendLine(entry.regionName+" | "+entry.seconds+"s | "+(entry.entranceOnly?"arrival-relative corridor only; no objective references":"focus="+entry.focus.position+" wide="+entry.widePosition+" close="+entry.closePosition));
            foreach(string thought in entry.thoughts)report.AppendLine("  "+thought);
        }
        report.AppendLine("Once per region per run. Space/Enter/Escape skips. World paused, damage blocked for current player, camera/audio/input restored. Main scene only, not additive landing backdrop.");
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Report+"/Configuracion.txt",report.ToString());File.WriteAllText(Result,report.ToString());
    }
    static LevelArrivalCinematics.Entry Make(string region,string title,float wide,float close,float high,float low,Vector3 preferred,float seconds,Vector3 lookOffset,params string[] thoughts)
    {
        var root=SceneManager.GetActiveScene().GetRootGameObjects().First(g=>g.name==region);
        var pickup=root.GetComponentsInChildren<CollectibleItem2>(true).Single(item=>item.itemId=="orbe");Vector3 focus=pickup.transform.position;
        var profile=Object.FindAnyObjectByType<WorldRegionEnvironment>().regions.Single(r=>r.name==region);
        foreach(float scale in new[]{1f,.85f,.65f,.5f,.35f})
        foreach(float turn in new[]{0f,45f,-45f,90f,-90f,135f,-135f,180f})
        {
            Vector3 direction=Quaternion.Euler(0f,turn,0f)*preferred.normalized;
            Vector3 start=focus+direction*(wide*scale)+Vector3.up*(high*scale);
            Vector3 end=focus+direction*(close*Mathf.Max(scale,.65f))+Vector3.up*(low*Mathf.Max(scale,.65f));
            if(Vector3.Distance(start,end)<.35f||!LevelArrivalCinematics.ClearPath(start,end,null,pickup.transform))continue;
            bool valid=true;
            for(int i=0;i<=12;i++)
            {
                Vector3 point=Vector3.Lerp(start,end,i/12f);
                var flat=new Vector3(point.x,profile.bounds.center.y,point.z);var bounds=profile.bounds;bounds.Expand(4f);
                if(!bounds.Contains(flat)||Physics.OverlapSphere(point,.16f,~0,QueryTriggerInteraction.Ignore).Length>0||!LevelArrivalCinematics.ClearPath(focus,point,null,pickup.transform)){valid=false;break;}
            }
            if(valid)return new LevelArrivalCinematics.Entry{regionName=region,title=title,focus=pickup.transform,widePosition=start,closePosition=end,wideLookOffset=lookOffset*scale,seconds=seconds,thoughts=thoughts};
        }
        throw new Exception("No se encontro un encuadre y recorrido libres para "+region);
    }
}
#endif
