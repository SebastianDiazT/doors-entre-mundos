using UnityEngine;

/// <summary>
/// Punto único para los ajustes sencillos que deben sobrevivir al cambio de escena.
/// </summary>
public static class GameSettings
{
    public const string MasterVolumeKey = "MasterVolume";
    public const string MouseSensitivityKey = "MouseSensitivity";
    public const string FullscreenKey = "Fullscreen";

    public const float DefaultMasterVolume = 1f;
    public const float DefaultMouseSensitivity = 100f;

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(MasterVolumeKey, DefaultMasterVolume);
        set
        {
            float clampedValue = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterVolumeKey, clampedValue);
            AudioListener.volume = clampedValue;
        }
    }

    public static float MouseSensitivity
    {
        get => PlayerPrefs.GetFloat(MouseSensitivityKey, DefaultMouseSensitivity);
        set => PlayerPrefs.SetFloat(MouseSensitivityKey, Mathf.Clamp(value, 20f, 300f));
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        set
        {
            PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
            Screen.fullScreen = value;
        }
    }

    public static void Apply()
    {
        AudioListener.volume = MasterVolume;
        Screen.fullScreen = Fullscreen;
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }
}
