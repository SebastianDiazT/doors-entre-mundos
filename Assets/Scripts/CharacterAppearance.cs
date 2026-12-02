using UnityEngine;

/// <summary>
/// Aplica al personaje el color elegido por el jugador sin modificar
/// los materiales compartidos del proyecto.
/// </summary>
[DisallowMultipleComponent]
public class CharacterAppearance : MonoBehaviour
{
    private const string SelectedColorKey = "CharacterColorIndex";

    private static readonly Color[] Palette =
    {
        new Color32(255, 158, 227, 255), // Rosa original
        new Color32(45, 125, 210, 255),  // Azul
        new Color32(209, 73, 91, 255),   // Rojo
        new Color32(82, 183, 136, 255),  // Verde
        new Color32(244, 211, 94, 255),  // Amarillo
        new Color32(217, 217, 217, 255), // Blanco
    };

    private static readonly int ColorProperty = Shader.PropertyToID("_Color");
    private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");

    private Renderer[] renderers;
    private MaterialPropertyBlock propertyBlock;

    public static int ColorCount => Palette.Length;

    public static int SelectedColorIndex
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(SelectedColorKey, 0), 0, Palette.Length - 1);
        private set => PlayerPrefs.SetInt(SelectedColorKey, Mathf.Clamp(value, 0, Palette.Length - 1));
    }

    private void Awake()
    {
        CacheRenderers();
        ApplySelectedColor();
    }

    public static Color GetColor(int index)
    {
        return Palette[Mathf.Clamp(index, 0, Palette.Length - 1)];
    }

    public static void SelectColor(int index)
    {
        SelectedColorIndex = index;
        PlayerPrefs.Save();
    }

    public void ApplySelectedColor()
    {
        ApplyColor(GetColor(SelectedColorIndex));
    }

    private void ApplyColor(Color color)
    {
        CacheRenderers();

        foreach (Renderer characterRenderer in renderers)
        {
            if (characterRenderer == null)
            {
                continue;
            }

            characterRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(ColorProperty, color);
            propertyBlock.SetColor(BaseColorProperty, color);
            characterRenderer.SetPropertyBlock(propertyBlock);
        }
    }

    private void CacheRenderers()
    {
        if (renderers == null || renderers.Length == 0)
        {
            renderers = GetComponentsInChildren<Renderer>(true);
        }

        propertyBlock ??= new MaterialPropertyBlock();
    }
}
