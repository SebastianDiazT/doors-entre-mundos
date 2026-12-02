using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Configuración por escena: id del nivel, siguiente escena y victoria.
/// </summary>
[DisallowMultipleComponent]
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Identidad")]
    [SerializeField] private string levelId = SceneNames.Lobby;

    [Header("Flujo")]
    [SerializeField] private string nextSceneName = SceneNames.Level01;
    [SerializeField] private string menuSceneName = SceneNames.PrincipalMenu;
    [SerializeField] private bool unlockNextOnComplete = true;

    private bool completed;

    public string LevelId => levelId;
    public string NextSceneName => nextSceneName;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Hay más de un LevelManager en la escena. Se usará el primero.", this);
            return;
        }

        Instance = this;
        GameSettings.Apply();
        GameProgress.MarkLevelReached(levelId);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void CompleteLevel()
    {
        if (completed)
        {
            return;
        }

        completed = true;

        if (unlockNextOnComplete && !string.IsNullOrEmpty(nextSceneName))
        {
            GameProgress.UnlockLevel(nextSceneName);
        }

        LoadSceneOrMenu(nextSceneName);
    }

    public void ReturnToMenu()
    {
        LoadSceneOrMenu(menuSceneName);
    }

    private void LoadSceneOrMenu(string sceneName)
    {
        string target = string.IsNullOrEmpty(sceneName) ? menuSceneName : sceneName;

        if (string.IsNullOrEmpty(target))
        {
            Debug.LogError("LevelManager no tiene escena de destino configurada.", this);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(target))
        {
            Debug.LogError(
                $"La escena '{target}' no está en Build Settings. " +
                "Añádela en File > Build Settings.",
                this);
            return;
        }

        SceneManager.LoadScene(target);
    }
}
