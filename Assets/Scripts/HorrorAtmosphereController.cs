using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Centro de atmósfera del nivel: proximidad a portales, silencio y dimensión actual.
/// </summary>
[DefaultExecutionOrder(-80)]
public class HorrorAtmosphereController : MonoBehaviour
{
    public static HorrorAtmosphereController Instance { get; private set; }

    [Header("Portales")]
    [SerializeField] private float portalInfluenceRadius = 7f;

    [Header("Dimensiones")]
    [SerializeField] private float dimensionSplitX = 0f;

    private readonly List<Transform> portals = new List<Transform>();
    private Transform player;

    public float PortalProximity { get; private set; }
    public bool InSilenceZone { get; private set; }
    public bool InParallelDimension { get; private set; }
    public Transform NearestPortal { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        EnsurePlayer();
        if (player == null)
        {
            PortalProximity = 0f;
            return;
        }

        InParallelDimension = player.position.x > dimensionSplitX;
        UpdatePortalProximity();
    }

    public void RegisterPortal(Transform portal)
    {
        if (portal != null && !portals.Contains(portal))
        {
            portals.Add(portal);
        }
    }

    public void SetSilence(bool active)
    {
        InSilenceZone = active;
    }

    private void EnsurePlayer()
    {
        if (player != null)
        {
            return;
        }

        GameObject tagged = null;
        try
        {
            tagged = GameObject.FindGameObjectWithTag("Player");
        }
        catch (UnityException)
        {
        }

        if (tagged != null)
        {
            player = tagged.transform;
            return;
        }

        PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null)
        {
            player = movement.transform;
        }
    }

    private void UpdatePortalProximity()
    {
        float best = 0f;
        Transform nearest = null;

        for (int i = 0; i < portals.Count; i++)
        {
            Transform portal = portals[i];
            if (portal == null)
            {
                continue;
            }

            float distance = Vector3.Distance(player.position, portal.position);
            float influence = 1f - Mathf.Clamp01(distance / portalInfluenceRadius);
            influence *= influence;

            if (influence > best)
            {
                best = influence;
                nearest = portal;
            }
        }

        PortalProximity = best;
        NearestPortal = nearest;
    }
}
