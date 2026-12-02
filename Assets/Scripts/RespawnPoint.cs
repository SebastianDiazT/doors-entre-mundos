using UnityEngine;

/// <summary>Ubícalo junto a la tienda para definir el punto de reaparición.</summary>
[DisallowMultipleComponent]
public class RespawnPoint : MonoBehaviour
{
    public static RespawnPoint Active { get; private set; }

    private void Awake() => Active = this;

    private void OnDestroy()
    {
        if (Active == this) Active = null;
    }
}
