using UnityEngine;

/// <summary>
/// Genera clips procedurales cuando el proyecto no tiene WAVs importados.
/// </summary>
public static class RuntimeAudioFactory
{
    public static AudioClip CreateNoiseBurst(string name, float duration, float volume = 0.4f, int sampleRate = 22050)
    {
        int samples = Mathf.CeilToInt(duration * sampleRate);
        float[] data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;
            float envelope = Mathf.Sin(t * Mathf.PI);
            data[i] = (Random.value * 2f - 1f) * volume * envelope;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static AudioClip CreateTone(
        string name,
        float duration,
        float frequency,
        float volume = 0.2f,
        int sampleRate = 22050)
    {
        int samples = Mathf.CeilToInt(duration * sampleRate);
        float[] data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            float envelope = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
            data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * volume * envelope;
            data[i] += Mathf.Sin(2f * Mathf.PI * frequency * 0.5f * t) * volume * 0.35f * envelope;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static AudioClip CreateBreathLoop(string name, float duration = 3.2f, int sampleRate = 22050)
    {
        int samples = Mathf.CeilToInt(duration * sampleRate);
        float[] data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            float phase = t / duration;
            float inhale = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(phase * 2f, 1f));
            float noise = (Random.value * 2f - 1f) * 0.08f * inhale;
            float tone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.03f * inhale;
            data[i] = noise + tone;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
