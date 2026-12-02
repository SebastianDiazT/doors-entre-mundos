using UnityEngine;

/// <summary>Independent one-shot sources let impacts finish even when the spear is removed.</summary>
public static class SpearAudio
{
    public static void Play(AudioClip clip, Vector3 position, float volume, string name)
    {
        if (clip == null) return;
        var sound = new GameObject(name);
        sound.transform.position = position;
        var source = sound.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = clip;
        source.volume = Mathf.Clamp01(volume);
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 2f;
        source.maxDistance = 36f;
        source.dopplerLevel = 0f;
        source.Play();
        Object.Destroy(sound, clip.length + 0.1f);
    }
}
