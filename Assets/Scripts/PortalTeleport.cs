using System;
using UnityEngine;
using DoorScript;

public class PortalTeleport : MonoBehaviour
{
    public static event Action PlayerTeleported;

    [Header("Conexiones del Portal")]
    public Transform puertaOrigen;   
    public Transform puertaDestino;  
    public Door scriptPuerta;        
    
    private void OnTriggerEnter(Collider other)
    {
        UIManager ui = UIManager.Instance;
        PlayerStats stats = other.GetComponentInParent<PlayerStats>();
        if (Time.timeScale <= 0f || (stats != null && stats.IsDead)
            || (ui != null && (ui.GameplayInputBlocked || ui.IsInventoryOpen))) return;

        if (other.CompareTag("Player") && scriptPuerta != null && scriptPuerta.open
            && puertaOrigen != null && puertaDestino != null)
        {
            // Only the front of the opening accepts entry, regardless of where the player looks.
            // Using the collider centre also works for the tilted portals on the rocks.
            if (Vector3.Dot(other.bounds.center - transform.position, puertaOrigen.forward) <= 0f) return;

            // Buscamos la cámara del jugador
            Camera camaraJugador = other.GetComponentInChildren<Camera>();
            if (camaraJugador == null) camaraJugador = Camera.main;

            if (camaraJugador != null)
            {
                // --- FILTRO DE MIRADA AJUSTADO ---
                Vector3 frentePortal = transform.forward;
                Vector3 miradaJugador = camaraJugador.transform.forward;

                float direccion = Vector3.Dot(frentePortal, miradaJugador);

                // CORRECCIÓN 1: Invertimos el filtro. 
                // Con esto bloqueamos la entrada por la espalda real.
                if (direccion < 0f)
                {
                    return; 
                }
            }

            if (scriptPuerta != null)
            {
                scriptPuerta.ResetearProximidad(); // Llamamos a la nueva función que acabamos de crear
                if (scriptPuerta.otraPuerta != null) scriptPuerta.otraPuerta.ResetearProximidad();
            }

            CollectibleItem2.ClearPlayerInteraction();
            UIManager.Instance?.OcultarInteraccion();
            InventoryPrompt.Hide();

            // --- SI PASA EL FILTRO, SE TELETRANSPORTA ---
            Transform playerTransform = other.transform;

            CharacterController cc = playerTransform.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            // Calcular posición de salida
            Vector3 posicionRelativa = Quaternion.Inverse(puertaOrigen.rotation) * (playerTransform.position - puertaOrigen.position);
            Vector3 posicionGirada = Quaternion.Euler(0, 180, 0) * posicionRelativa;
            playerTransform.position = puertaDestino.position + (puertaDestino.rotation * posicionGirada);

            // CORRECCIÓN 2: Forzar salida mirando al frente real de la puerta destino.
            // Si sales dándole la espalda, le sumamos un giro de 180 grados para que mires hacia afuera del pasillo.
            playerTransform.rotation = puertaDestino.rotation * Quaternion.Euler(0, 0, 0);

            if (cc != null) cc.enabled = true;

            PlayerTeleported?.Invoke();
        }
    }
}
