using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Routes visible flights through streets and the plaza's open exits.</summary>
public static class CityOrbRoutePlanner
{
    public static bool TryBuild(Vector3 start,Vector3 destination,CityZombieTerritory territory,int agentType,float height,LayerMask obstacles,out Vector3[] route)
    {
        route=null;var filter=new NavMeshQueryFilter{agentTypeID=agentType,areaMask=NavMesh.AllAreas};
        if(TryNav(start,destination,filter,height,obstacles,out route))return true;
        if(territory==null)return false;
        float best=float.PositiveInfinity;Vector3[] selected=null;
        foreach(Vector3 local in new[]{new Vector3(0f,0f,24f),new Vector3(0f,0f,-24f),new Vector3(24f,0f,0f),new Vector3(-24f,0f,0f)})
        {
            Vector3 ground=territory.transform.TransformPoint(local);
            if(!NavMesh.SamplePosition(ground,out NavMeshHit entry,3f,filter))continue;
            Vector3 gate=entry.position+Vector3.up*height;
            if(!Clear(start,gate,obstacles))continue;
            Vector3 direction=gate-start;direction.y=0f;
            Vector3 feet=start-Vector3.up*height;
            if(Physics.CapsuleCast(feet+Vector3.up*.55f,feet+Vector3.up*1.4f,.35f,direction.normalized,direction.magnitude,obstacles,QueryTriggerInteraction.Ignore))continue;
            if(!TryNav(gate,destination,filter,height,obstacles,out Vector3[] streets))continue;
            var points=new List<Vector3>{start};points.AddRange(streets);
            float length=0f;for(int i=1;i<points.Count;i++)length+=Vector3.Distance(points[i-1],points[i]);
            if(length<best){best=length;selected=points.ToArray();}
        }
        route=selected;return route!=null;
    }
    static bool TryNav(Vector3 start,Vector3 destination,NavMeshQueryFilter filter,float height,LayerMask obstacles,out Vector3[] result)
    {
        result=null;
        if(!NavMesh.SamplePosition(start-Vector3.up*height,out NavMeshHit from,2f,filter)||
           !NavMesh.SamplePosition(destination-Vector3.up*height,out NavMeshHit to,2f,filter))return false;
        var path=new NavMeshPath();if(!NavMesh.CalculatePath(from.position,to.position,filter,path)||path.status!=NavMeshPathStatus.PathComplete)return false;
        var points=new List<Vector3>{start};
        foreach(Vector3 corner in path.corners)
        {Vector3 point=corner+Vector3.up*height;if(Vector3.Distance(points[points.Count-1],point)>.05f)points.Add(point);}
        if(Vector3.Distance(points[points.Count-1],destination)>.02f)points.Add(destination);
        for(int i=1;i<points.Count;i++)if(!Clear(points[i-1],points[i],obstacles))return false;
        result=points.ToArray();return result.Length>=2;
    }
    public static bool Clear(Vector3 a,Vector3 b,LayerMask obstacles)
    {
        Vector3 delta=b-a;if(delta.sqrMagnitude<.0001f)return true;
        return !Physics.SphereCast(a,.2f,delta.normalized,out RaycastHit hit,delta.magnitude,obstacles,QueryTriggerInteraction.Ignore);
    }
}
