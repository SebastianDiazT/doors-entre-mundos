using System;
using UnityEngine;

/// <summary>Gameplay hearing is independent of the audio mixer and the listener volume.</summary>
public static class CityNoise
{
    public enum Kind { Running, CarAlarm, ZombieAlert }
    public readonly struct Stimulus
    {
        public readonly Vector3 position;
        public readonly float radius, time;
        public readonly Kind kind;
        public readonly Transform target;
        public Stimulus(Vector3 position, float radius, Kind kind, Transform target = null)
        { this.position = position; this.radius = radius; this.kind = kind; this.target=target; time = Time.time; }
    }
    public static event Action<Stimulus> Emitted;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { Emitted = null; }
    public static void Emit(Vector3 position, float radius, Kind kind, Transform target = null)
    { Emitted?.Invoke(new Stimulus(position, Mathf.Max(0f, radius), kind, target)); }
}
