using UnityEngine;

/// <summary>
/// Socket de cable numerado para el puzzle del laboratorio.
/// </summary>
public class CableSocket : Interactable
{
    [SerializeField] private int cableId = 1;
    private LabCablePuzzle puzzle;

    public void Configure(LabCablePuzzle owner, int id)
    {
        puzzle = owner;
        cableId = id;
        SetPrompt($"[E] Conectar cable {cableId}");
    }

    protected override void Reset()
    {
        base.Reset();
        SetPrompt("[E] Conectar cable");
    }

    protected override bool OnInteract()
    {
        if (puzzle == null)
        {
            puzzle = GetComponentInParent<LabCablePuzzle>();
        }

        if (puzzle == null)
        {
            return false;
        }

        puzzle.NotifyCablePressed(cableId);
        return true;
    }
}
