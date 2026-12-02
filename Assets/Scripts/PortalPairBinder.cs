using DoorScript;
using UnityEngine;

/// <summary>
/// Conecta un par de puertas-portal: Door sync, teletransporte, cámaras, material warp y VFX.
/// </summary>
public static class PortalPairBinder
{
    public static void Bind(
        GameObject doorA,
        GameObject doorB,
        RenderTexture renderTextureA,
        RenderTexture renderTextureB,
        Color tintA,
        Color tintB)
    {
        if (doorA == null || doorB == null)
        {
            Debug.LogError("PortalPairBinder: faltan puertas.");
            return;
        }

        Door scriptA = doorA.GetComponentInChildren<Door>(true);
        Door scriptB = doorB.GetComponentInChildren<Door>(true);

        if (scriptA == null || scriptB == null)
        {
            Debug.LogError("PortalPairBinder: no se encontró Door en alguna puerta.");
            return;
        }

        scriptA.otraPuerta = scriptB;
        scriptB.otraPuerta = scriptA;

        PortalTeleport teleportA = doorA.GetComponentInChildren<PortalTeleport>(true);
        PortalTeleport teleportB = doorB.GetComponentInChildren<PortalTeleport>(true);

        if (teleportA == null || teleportB == null)
        {
            Debug.LogError("PortalPairBinder: no se encontró PortalTeleport.");
            return;
        }

        Transform rootA = doorA.transform;
        Transform rootB = doorB.transform;

        teleportA.puertaOrigen = rootA;
        teleportA.puertaDestino = rootB;
        teleportA.scriptPuerta = scriptA;

        teleportB.puertaOrigen = rootB;
        teleportB.puertaDestino = rootA;
        teleportB.scriptPuerta = scriptB;

        Material materialA = CreateWarpMaterial(renderTextureA, tintA);
        Material materialB = CreateWarpMaterial(renderTextureB, tintB);

        ApplyPortalSurface(doorA, materialA, renderTextureA, rootA, rootB, tintA);
        ApplyPortalSurface(doorB, materialB, renderTextureB, rootB, rootA, tintB);

        if (HorrorAtmosphereController.Instance != null)
        {
            HorrorAtmosphereController.Instance.RegisterPortal(rootA);
            HorrorAtmosphereController.Instance.RegisterPortal(rootB);
        }
    }

    private static Material CreateWarpMaterial(RenderTexture renderTexture, Color tint)
    {
        Shader shader = Shader.Find("CGVCM/PortalWarp");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Texture");
        }

        Material material = new Material(shader);
        if (renderTexture != null)
        {
            material.mainTexture = renderTexture;
            if (material.HasProperty("_MainTex"))
            {
                material.SetTexture("_MainTex", renderTexture);
            }
        }

        if (material.HasProperty("_Tint"))
        {
            material.SetColor("_Tint", tint);
        }

        return material;
    }

    private static void ApplyPortalSurface(
        GameObject doorRoot,
        Material portalMaterial,
        RenderTexture renderTexture,
        Transform portalDoor1,
        Transform portalDoor2,
        Color particleColor)
    {
        Transform quad = FindChildRecursive(doorRoot.transform, "Quad");
        if (quad != null && portalMaterial != null)
        {
            MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = portalMaterial;
            }
        }

        Camera portalCamera = doorRoot.GetComponentInChildren<Camera>(true);
        if (portalCamera != null)
        {
            if (renderTexture != null)
            {
                portalCamera.targetTexture = renderTexture;
            }

            portalCamera.nearClipPlane = 0.01f;
            portalCamera.depth = -1;

            PortalPerspective perspective = portalCamera.GetComponent<PortalPerspective>();
            if (perspective == null)
            {
                perspective = portalCamera.gameObject.AddComponent<PortalPerspective>();
            }

            perspective.playerCamera = null;
            perspective.portalEntrada = portalDoor1;
            perspective.portalSalida = portalDoor2;
        }

        PortalProximityVfx vfx = doorRoot.GetComponent<PortalProximityVfx>();
        if (vfx == null)
        {
            vfx = doorRoot.AddComponent<PortalProximityVfx>();
        }

        vfx.Configure(portalMaterial, particleColor);
    }

    private static Transform FindChildRecursive(Transform parent, string name)
    {
        if (parent.name == name)
        {
            return parent;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindChildRecursive(parent.GetChild(i), name);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }
}
