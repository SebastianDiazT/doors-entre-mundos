using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Scene-owned visual for the tutorial goal. All generated geometry is cosmetic;
/// the LevelExit collider remains the only completion trigger.
/// </summary>
[DisallowMultipleComponent]
public sealed class ExitBeaconPresentation : MonoBehaviour
{
    private readonly List<Material> ownedMaterials = new List<Material>();
    private Transform visualRoot;
    private Material lightMaterial;
    private Light beaconLight;
    private MeshRenderer placeholder;
    private bool placeholderWasEnabled;
    private DynamicShadowWobble oldWobble;
    private bool wobbleWasEnabled;
    private Color oldLightColor;
    private float oldLightIntensity;
    private LightShadows oldShadows;

    private void Start()
    {
        Collider goal = GetComponent<Collider>();
        if (goal == null) return;

        // The old decorative light moved the trigger itself. Keep the goal still
        // while the new light strips provide a slow, purely visual pulse.
        oldWobble = GetComponent<DynamicShadowWobble>();
        if (oldWobble != null)
        {
            wobbleWasEnabled = oldWobble.enabled;
            oldWobble.enabled = false;
        }

        placeholder = GetComponent<MeshRenderer>();
        if (placeholder != null)
        {
            placeholderWasEnabled = placeholder.enabled;
            placeholder.enabled = false;
        }

        Bounds bounds = goal.bounds;
        Quaternion facing = FacingNearestPortal(bounds.center);
        visualRoot = new GameObject("Salida_Iluminada").transform;
        // Keep a world-scale visual in the same scene. Parenting a rotated frame
        // to the non-uniformly scaled trigger would shear its doorway and text.
        SceneManager.MoveGameObjectToScene(visualRoot.gameObject, gameObject.scene);
        visualRoot.SetPositionAndRotation(
            new Vector3(bounds.center.x, bounds.min.y + .06f, bounds.center.z),
            facing);

        Material frame = CreateMaterial(new Color(.035f, .08f, .11f), false);
        lightMaterial = CreateMaterial(new Color(.14f, .82f, .95f), true);
        // Project the trigger footprint onto the new doorway's horizontal axis,
        // so turning it toward an arrival portal does not shrink its opening.
        Vector3 right = facing * Vector3.right;
        float footprintWidth = Mathf.Abs(right.x) * bounds.size.x + Mathf.Abs(right.z) * bounds.size.z;
        float width = Mathf.Max(1.65f, footprintWidth + .35f);
        float height = Mathf.Max(2.45f, bounds.size.y + .2f);

        AddBlock("Marco_Izquierdo", new Vector3(-width * .5f, height * .5f, 0f), new Vector3(.16f, height, .3f), frame);
        AddBlock("Marco_Derecho", new Vector3(width * .5f, height * .5f, 0f), new Vector3(.16f, height, .3f), frame);
        AddBlock("Dintel", new Vector3(0f, height, 0f), new Vector3(width + .16f, .38f, .32f), frame);
        AddBlock("Umbral", new Vector3(0f, .015f, 0f), new Vector3(width + .16f, .06f, .65f), frame);
        AddBlock("Luz_Izquierda", new Vector3(-width * .5f, height * .46f, -.17f), new Vector3(.055f, height * .82f, .025f), lightMaterial);
        AddBlock("Luz_Derecha", new Vector3(width * .5f, height * .46f, -.17f), new Vector3(.055f, height * .82f, .025f), lightMaterial);
        AddBlock("Luz_Umbral", new Vector3(0f, .055f, -.25f), new Vector3(width - .15f, .025f, .08f), lightMaterial);
        // Matching strips and labels on both sides remain readable after turning.
        AddBlock("Luz_Trasera_Izquierda", new Vector3(-width * .5f, height * .46f, .17f), new Vector3(.055f, height * .82f, .025f), lightMaterial);
        AddBlock("Luz_Trasera_Derecha", new Vector3(width * .5f, height * .46f, .17f), new Vector3(.055f, height * .82f, .025f), lightMaterial);
        AddLabel(new Vector3(0f, height, -.18f), Quaternion.identity, width);
        AddLabel(new Vector3(0f, height, .18f), Quaternion.Euler(0f, 180f, 0f), width);

        beaconLight = GetComponent<Light>();
        if (beaconLight != null)
        {
            oldLightColor = beaconLight.color;
            oldLightIntensity = beaconLight.intensity;
            oldShadows = beaconLight.shadows;
            beaconLight.color = new Color(.22f, .76f, 1f);
            beaconLight.shadows = LightShadows.None;
        }
    }

    private Quaternion FacingNearestPortal(Vector3 goalCenter)
    {
        Vector3 direction = Vector3.zero;
        float nearestDistance = float.PositiveInfinity;
        foreach (PortalTeleport portal in FindObjectsByType<PortalTeleport>(FindObjectsSortMode.None))
        {
            if (!portal.isActiveAndEnabled || portal.gameObject.scene != gameObject.scene) continue;
            Vector3 candidate = portal.transform.position - goalCenter;
            candidate.y = 0f;
            float distance = candidate.sqrMagnitude;
            if (distance < .0001f || distance >= nearestDistance) continue;
            nearestDistance = distance;
            direction = candidate;
        }

        return direction.sqrMagnitude > .0001f
            ? Quaternion.LookRotation(direction, Vector3.up)
            : Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
    }

    private void Update()
    {
        float pulse = 1.1f + Mathf.Sin(Time.time * 1.65f) * .12f;
        if (lightMaterial != null)
            lightMaterial.SetColor("_EmissionColor", new Color(.14f, .82f, .95f) * pulse);
        if (beaconLight != null) beaconLight.intensity = pulse;
    }

    private Material CreateMaterial(Color color, bool emissive)
    {
        Material material = new Material(Shader.Find("Standard"));
        material.color = color;
        material.SetFloat("_Glossiness", .25f);
        if (emissive)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color);
        }
        ownedMaterials.Add(material);
        return material;
    }

    private void AddBlock(string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
        piece.name = name;
        piece.transform.SetParent(visualRoot, false);
        piece.transform.localPosition = position;
        piece.transform.localScale = scale;
        Collider collider = piece.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        MeshRenderer renderer = piece.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private void AddLabel(Vector3 position, Quaternion rotation, float width)
    {
        TextMeshPro label = new GameObject("Rotulo_SALIDA").AddComponent<TextMeshPro>();
        label.transform.SetParent(visualRoot, false);
        label.transform.localPosition = position;
        label.transform.localRotation = rotation;
        label.rectTransform.sizeDelta = new Vector2(width - .15f, .3f);
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = 2.15f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(.75f, .97f, 1f);
        label.text = "SALIDA";
        label.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    private void OnDestroy()
    {
        if (placeholder != null) placeholder.enabled = placeholderWasEnabled;
        if (oldWobble != null) oldWobble.enabled = wobbleWasEnabled;
        if (beaconLight != null)
        {
            beaconLight.color = oldLightColor;
            beaconLight.intensity = oldLightIntensity;
            beaconLight.shadows = oldShadows;
        }
        if (visualRoot != null) Destroy(visualRoot.gameObject);
        foreach (Material material in ownedMaterials)
            if (material != null) Destroy(material);
    }
}
