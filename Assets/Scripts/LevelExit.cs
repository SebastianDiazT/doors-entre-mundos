using UnityEngine;

/// <summary>
/// Trigger de meta: al entrar el Player completa el nivel o vuelve al menú.
/// </summary>
[RequireComponent(typeof(Collider))]
public class LevelExit : MonoBehaviour
{
    public enum ExitAction
    {
        CompleteLevel,
        ReturnToMenu
    }

    [SerializeField] private ExitAction action = ExitAction.CompleteLevel;

    private void Start()
    {
        // The tutorial owns a simple trigger mesh. Give that goal a readable
        // doorway without altering its collider or the level completion flow.
        if (FindAnyObjectByType<Level01Tutorial>() != null &&
            GetComponent<ExitBeaconPresentation>() == null)
        {
            gameObject.AddComponent<ExitBeaconPresentation>();
        }
    }

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        Level01Tutorial tutorial = FindAnyObjectByType<Level01Tutorial>();
        if (tutorial != null)
        {
            tutorial.NotifyReachedExit();
        }

        if (LevelManager.Instance == null)
        {
            Debug.LogWarning("LevelExit necesita un LevelManager en la escena.", this);
            return;
        }

        if (action == ExitAction.ReturnToMenu)
        {
            LevelManager.Instance.ReturnToMenu();
        }
        else
        {
            LevelManager.Instance.CompleteLevel();
        }
    }
}
