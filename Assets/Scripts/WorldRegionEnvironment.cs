using UnityEngine;

/// <summary>Presentation volumes; never enable/disable a level's simulation or colliders.</summary>
public sealed class WorldRegionEnvironment : MonoBehaviour
{
    [System.Serializable]
    public class Region
    {
        public string name;
        public Bounds bounds;
        public Color horizon,zenith;
        public float fogStart=55f,fogEnd=130f,farClip=155f;
        public bool interior;
    }
    public Region[] regions=new Region[0];
    public Shader skyShader;
    public static WorldRegionEnvironment Instance {get;private set;}
    void OnEnable(){Instance=this;}
    void OnDisable(){if(Instance==this)Instance=null;}
    public Region RegionAt(Vector3 position)
    {
        Region nearest=null;float best=float.PositiveInfinity;
        foreach(var region in regions)
        {
            var flat=new Vector3(position.x,region.bounds.center.y,position.z);
            float distance=region.bounds.SqrDistance(flat);
            if(distance<best){best=distance;nearest=region;}
        }
        return nearest;
    }
    public void ShowLandingSiteOnly()
    {
        // Called only on the disposable intro landscape or after the mission has enabled departure.
        foreach(var root in gameObject.scene.GetRootGameObjects())
            if(root.name=="HospitalLevel"||root.name=="RocksLevel"||root.name=="DesertLevel"||root.name=="CityLevel"||root.name=="BackroomsLevel"||root.name=="Enemy")root.SetActive(false);
        foreach(Transform child in transform)
            if(child.name.StartsWith("Horizonte_")&&child.name!="Horizonte_CampLevel"||child.name=="Siluetas_Ciudad_Lejana")child.gameObject.SetActive(false);
    }
}
