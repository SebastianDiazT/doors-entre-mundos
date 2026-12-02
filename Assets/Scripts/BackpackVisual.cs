using UnityEngine;

/// <summary>
/// Mochila visual en la espalda del personaje.
/// </summary>
[DisallowMultipleComponent]
public class BackpackVisual : MonoBehaviour
{
    [SerializeField] private Vector3 localPosition = new Vector3(0f, 1.05f, -0.28f);
    [SerializeField] private Vector3 localScale = new Vector3(0.38f, 0.48f, 0.22f);
    [SerializeField] private Color backpackColor = new Color(0.22f, 0.16f, 0.12f);

    private Transform backpack;

    private void Awake()
    {
        EnsureVisual();
    }

    public void EnsureVisual()
    {
        if (backpack != null)
        {
            return;
        }

        Transform existing = transform.Find("Backpack");
        if (existing != null)
        {
            backpack = existing;
            return;
        }

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Backpack";
        Object.Destroy(go.GetComponent<Collider>());

        backpack = go.transform;
        backpack.SetParent(transform, false);
        backpack.localPosition = localPosition;
        backpack.localRotation = Quaternion.identity;
        backpack.localScale = localScale;

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = backpackColor;
            mat.SetFloat("_Glossiness", 0.2f);
            renderer.sharedMaterial = mat;
        }

        // Tapa / solapa sencilla.
        GameObject flap = GameObject.CreatePrimitive(PrimitiveType.Cube);
        flap.name = "Flap";
        Object.Destroy(flap.GetComponent<Collider>());
        flap.transform.SetParent(backpack, false);
        flap.transform.localPosition = new Vector3(0f, 0.42f, 0.05f);
        flap.transform.localScale = new Vector3(1.05f, 0.22f, 0.7f);
        MeshRenderer flapRenderer = flap.GetComponent<MeshRenderer>();
        if (flapRenderer != null)
        {
            flapRenderer.sharedMaterial = renderer != null ? renderer.sharedMaterial : null;
        }
    }
}
