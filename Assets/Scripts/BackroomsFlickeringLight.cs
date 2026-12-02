using UnityEngine;

/// <summary>Two failing fluorescent lamps; deterministic noise never touches global Random.</summary>
public sealed class BackroomsFlickeringLight : MonoBehaviour
{
    public Light lamp;
    public Renderer tube;
    public float intensity=.55f;
    public float phase;
    public bool IsLit {get;private set;}
    MaterialPropertyBlock block;
    static readonly int Emission=Shader.PropertyToID("_EmissionColor");
    void Awake(){block=new MaterialPropertyBlock();}
    void Update()
    {
        float t=Time.time+phase,cycle=Mathf.Repeat(t,9.7f);
        IsLit=cycle<4.4f&&Mathf.PerlinNoise(t*6f,phase)>.32f||cycle>7.4f&&cycle<7.55f;
        if(lamp!=null)lamp.intensity=IsLit?intensity*(.72f+.28f*Mathf.PerlinNoise(t*19f,phase)):0f;
        if(tube!=null){tube.GetPropertyBlock(block);block.SetColor(Emission,IsLit?new Color(.8f,.76f,.53f)*1.3f:Color.black);tube.SetPropertyBlock(block);}
    }
}
