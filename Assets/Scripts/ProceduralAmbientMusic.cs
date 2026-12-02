using UnityEngine;

/// <summary>
/// Drone ambiental generativo que se densifica cerca de portales y muda en la dimensión paralela.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class ProceduralAmbientMusic : MonoBehaviour
{
    [SerializeField] private float baseVolume = 0.12f;
    [SerializeField] private float portalVolumeBoost = 0.18f;

    private AudioSource source;
    private double phaseA;
    private double phaseB;
    private double phaseC;
    private float currentVolume;
    private double sampleRate;
    private readonly object synthLock = new object();

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = true;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
        sampleRate = AudioSettings.outputSampleRate;
        source.clip = AudioClip.Create("AmbientDummy", 1024, 1, (int)sampleRate, false);
        source.Play();
        currentVolume = baseVolume;
    }

    private void Update()
    {
        HorrorAtmosphereController atmosphere = HorrorAtmosphereController.Instance;
        float target = baseVolume;

        if (atmosphere != null)
        {
            if (atmosphere.InSilenceZone)
            {
                target = 0f;
            }
            else
            {
                target = baseVolume + atmosphere.PortalProximity * portalVolumeBoost;
                if (atmosphere.InParallelDimension)
                {
                    target *= 1.15f;
                }
            }
        }

        currentVolume = Mathf.MoveTowards(currentVolume, target, Time.deltaTime * 0.35f);
        source.volume = currentVolume;
    }

    private void OnAudioFilterRead(float[] data, int channels)
    {
        HorrorAtmosphereController atmosphere = HorrorAtmosphereController.Instance;
        float proximity = atmosphere != null ? atmosphere.PortalProximity : 0f;
        bool parallel = atmosphere != null && atmosphere.InParallelDimension;
        bool silence = atmosphere != null && atmosphere.InSilenceZone;

        double sr = sampleRate > 0 ? sampleRate : 48000.0;
        double freqA = parallel ? 46.0 : 55.0;
        double freqB = parallel ? 69.0 : 82.5;
        double freqC = parallel ? 103.0 + proximity * 40.0 : 110.0 + proximity * 20.0;

        lock (synthLock)
        {
            for (int i = 0; i < data.Length; i += channels)
            {
                if (silence)
                {
                    for (int c = 0; c < channels; c++)
                    {
                        data[i + c] = 0f;
                    }

                    continue;
                }

                phaseA += freqA * 2.0 * System.Math.PI / sr;
                phaseB += freqB * 2.0 * System.Math.PI / sr;
                phaseC += freqC * 2.0 * System.Math.PI / sr;

                float sample =
                    (float)System.Math.Sin(phaseA) * 0.35f +
                    (float)System.Math.Sin(phaseB) * 0.25f +
                    (float)System.Math.Sin(phaseC) * (0.12f + proximity * 0.2f);

                // Distorsión suave cerca del portal.
                sample = Mathf.Clamp(sample * (1f + proximity * 0.8f), -1f, 1f);
                sample = Mathf.Tan(sample * 0.7f) * 0.45f;

                for (int c = 0; c < channels; c++)
                {
                    data[i + c] += sample * 0.35f;
                }
            }
        }
    }
}
