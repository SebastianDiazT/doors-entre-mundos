using UnityEngine;

/// <summary>Wider cinematic depth with the same per-camera atmospheric ownership.</summary>
[RequireComponent(typeof(Camera))]
public sealed class CinematicAtmosphere : RegionalAtmosphere
{
    public static readonly Color HorizonColor=new Color(.43f,.53f,.56f,1f);
    protected override bool IsCinematic => true;
}
