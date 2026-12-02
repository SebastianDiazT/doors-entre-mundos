using UnityEngine;

/// <summary>
/// Progreso mínimo entre niveles (desbloqueo) persistido en PlayerPrefs.
/// </summary>
public static class GameProgress
{
    private const string UnlockedKeyPrefix = "Unlocked_";
    private const string LastReachedKey = "LastReachedLevel";

    public static string LastReachedLevel =>
        PlayerPrefs.GetString(LastReachedKey, SceneNames.Lobby);

    public static bool IsLevelUnlocked(string levelId)
    {
        if (string.IsNullOrEmpty(levelId))
        {
            return false;
        }

        // Disponibles desde el inicio del proyecto.
        if (levelId == SceneNames.PrincipalMenu ||
            levelId == SceneNames.Lobby ||
            levelId == SceneNames.Level01)
        {
            return true;
        }

        return PlayerPrefs.GetInt(UnlockedKeyPrefix + levelId, 0) == 1;
    }

    public static void UnlockLevel(string levelId)
    {
        if (string.IsNullOrEmpty(levelId))
        {
            return;
        }

        PlayerPrefs.SetInt(UnlockedKeyPrefix + levelId, 1);
        PlayerPrefs.Save();
    }

    public static void MarkLevelReached(string levelId)
    {
        if (string.IsNullOrEmpty(levelId))
        {
            return;
        }

        PlayerPrefs.SetString(LastReachedKey, levelId);
        UnlockLevel(levelId);
        PlayerPrefs.Save();
    }
}
