using System;
using UnityEngine;

/// <summary>
/// Fuente de ruido para distraer al enemigo del sótano.
/// </summary>
public class DistractNoiseSource : Interactable
{
    public event Action OnNoise;

    [SerializeField] private Transform distractPoint;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private float cooldown = 8f;

    private float nextReadyAt;

    public Transform DistractPoint => distractPoint != null ? distractPoint : transform;

    protected override void Reset()
    {
        base.Reset();
        SetPrompt("[E] Hacer ruido");
    }

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.clip = RuntimeAudioFactory.CreateNoiseBurst("distract_noise", 0.45f, 0.45f);
        }
    }

    protected override string GetPrompt()
    {
        if (Time.time < nextReadyAt)
        {
            return "Espera...";
        }

        return "[E] Hacer ruido (distraer)";
    }

    protected override bool OnInteract()
    {
        if (Time.time < nextReadyAt)
        {
            return false;
        }

        nextReadyAt = Time.time + cooldown;
        if (audioSource != null)
        {
            audioSource.Play();
        }

        InventoryPrompt.Show("El ruido atrae algo...");
        OnNoise?.Invoke();
        return true;
    }
}
