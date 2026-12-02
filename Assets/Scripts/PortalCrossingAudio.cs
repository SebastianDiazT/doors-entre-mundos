using System.Collections;
using UnityEngine;

/// <summary>
/// Distorsión breve al cruzar un portal.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class PortalCrossingAudio : MonoBehaviour
{
    [SerializeField] private float effectDuration = 1.4f;

    private AudioSource source;
    private AudioLowPassFilter lowPass;
    private AudioDistortionFilter distortion;
    private AudioChorusFilter chorus;
    private Coroutine routine;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = 0.1f;

        lowPass = gameObject.AddComponent<AudioLowPassFilter>();
        lowPass.cutoffFrequency = 22000f;

        distortion = gameObject.AddComponent<AudioDistortionFilter>();
        distortion.distortionLevel = 0f;

        chorus = gameObject.AddComponent<AudioChorusFilter>();
        chorus.dryMix = 1f;
        chorus.wetMix1 = 0f;
        chorus.wetMix2 = 0f;
        chorus.wetMix3 = 0f;

        PortalTeleport.PlayerTeleported += OnTeleported;
    }

    private void OnDestroy()
    {
        PortalTeleport.PlayerTeleported -= OnTeleported;
    }

    private void OnTeleported()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
        }

        routine = StartCoroutine(PlayDistortion());
    }

    private IEnumerator PlayDistortion()
    {
        source.clip = RuntimeAudioFactory.CreateTone("PortalWhoosh", effectDuration, 70f, 0.25f);
        source.Play();

        float t = 0f;
        while (t < effectDuration)
        {
            t += Time.unscaledDeltaTime;
            float n = 1f - Mathf.Clamp01(t / effectDuration);
            lowPass.cutoffFrequency = Mathf.Lerp(600f, 18000f, 1f - n);
            distortion.distortionLevel = n * 0.75f;
            chorus.wetMix1 = n * 0.45f;
            chorus.wetMix2 = n * 0.25f;
            yield return null;
        }

        lowPass.cutoffFrequency = 22000f;
        distortion.distortionLevel = 0f;
        chorus.wetMix1 = 0f;
        chorus.wetMix2 = 0f;
        routine = null;
    }
}
