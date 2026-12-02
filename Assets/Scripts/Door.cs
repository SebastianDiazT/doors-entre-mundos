using UnityEngine;

namespace DoorScript
{
    [RequireComponent(typeof(AudioSource))]
    public class Door : MonoBehaviour
    {
        [Header("Sincronización")]
        public Door otraPuerta;

        [Header("Configuración Visual")]
        [Tooltip("Activa esto en la puerta de salida para que gire en la dirección opuesta.")]
        public bool invertirRotacion = false; // <-- NUEVA VARIABLE

        [Header("Estado")]
        public bool open;
        public float smooth = 1.0f;
        float DoorOpenAngle = 100.0f;
        float DoorCloseAngle = 0.0f;
        public AudioSource asource;
        public AudioClip openDoor, closeDoor, audioClip, lockedDoor;

        [Header("Requisito de mochila")]
        [Tooltip("Si está vacío, la puerta se abre sin objeto.")]
        public string requiredItemId = "";

        [Tooltip("Si es true, hace falta el objeto para abrir.")]
        public bool requiresItemToOpen = false;

        [Tooltip("Si es true, el objeto se gasta al abrir.")]
        public bool consumeItemOnOpen = false;

        private bool _playerEstaCerca;
        private PlayerStats nearbyPlayer;
        private string visiblePrompt;

        void Start()
        {
            asource = GetComponent<AudioSource>();
        }

        void Update()
        {
            if (_playerEstaCerca && CanInteract() && !CollectibleItem2.HasFocusedPickup)
            {
                RefreshPrompt();
                if (Input.GetKeyDown(KeyCode.E)) TryToggleFromPlayer();
            }
            else if (visiblePrompt != null)
            {
                UIManager.Instance?.OcultarInteraccion(this);
                visiblePrompt = null;
            }

            if (open)
            {
                // Verificamos si esta puerta debe abrirse al revés
                float anguloFinal = invertirRotacion ? -DoorOpenAngle : DoorOpenAngle;
                
                var target = Quaternion.Euler(0, anguloFinal, 0);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, target, Time.deltaTime * 5 * smooth);
            }
            else
            {
                var target1 = Quaternion.Euler(0, DoorCloseAngle, 0);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, target1, Time.deltaTime * 5 * smooth);
            }
        }

        private void TryToggleFromPlayer()
        {
            // Cerrar siempre se permite.
            if (open)
            {
                OpenDoor(true);
                return;
            }

            if (requiresItemToOpen && !string.IsNullOrWhiteSpace(requiredItemId))
            {
                if (!HasItemInBackpack(requiredItemId))
                {
                    InventoryPrompt.Show("Necesitas un objeto en la mochila para abrir el portal");
                    if (asource != null && lockedDoor != null) asource.PlayOneShot(lockedDoor);
                    return;
                }

                if (consumeItemOnOpen && !TryConsumeFromBackpack(requiredItemId))
                {
                    InventoryPrompt.Show("No se pudo usar el objeto");
                    return;
                }
            }

            OpenDoor(true);
            Level01Tutorial tutorial = FindAnyObjectByType<Level01Tutorial>();
            if (tutorial != null)
            {
                tutorial.NotifyDoorOpened();
            }
        }

        public void OpenDoor(bool esOrigen = true)
        {
            open = !open;
            RefreshPrompt();
            if (asource != null)
            {
                asource.clip = open ? openDoor : closeDoor;
                asource.Play();
            }

            if (esOrigen && otraPuerta != null)
            {
                otraPuerta.OpenDoor(false);
            }
        }

        public void ResetearProximidad()
        {
            _playerEstaCerca = false;
            nearbyPlayer = null;
            visiblePrompt = null;
            UIManager.Instance?.OcultarInteraccion(this);
            InventoryPrompt.Hide();
        }

        public void ConfigureKeyRequirement(string itemId, bool required = true, bool consume = false)
        {
            requiredItemId = itemId;
            requiresItemToOpen = required;
            consumeItemOnOpen = consume;
            RefreshPrompt();
        }

        private static bool HasItemInBackpack(string itemId)
        {
            if (PlayerInventory2.Instance != null)
            {
                return PlayerInventory2.Instance.Has(itemId);
            }
            return PlayerInventory.Instance != null && PlayerInventory.Instance.Has(itemId);
        }

        private static bool TryConsumeFromBackpack(string itemId)
        {
            if (PlayerInventory2.Instance != null)
            {
                return PlayerInventory2.Instance.TryConsume(itemId);
            }

            return PlayerInventory.Instance != null && PlayerInventory.Instance.TryConsume(itemId);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }
            _playerEstaCerca = true;
            nearbyPlayer = other.GetComponentInParent<PlayerStats>();
            RefreshPrompt();
            if (!open && requiresItemToOpen && !string.IsNullOrWhiteSpace(requiredItemId)
                && !HasItemInBackpack(requiredItemId))
            {
                FindAnyObjectByType<Level01Tutorial>()?.NotifyDoorRequiresItem(requiredItemId);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }

            ResetearProximidad();
        }

        private bool CanInteract()
        {
            UIManager ui = UIManager.Instance;
            return Time.timeScale > 0f && (nearbyPlayer == null || !nearbyPlayer.IsDead)
                && (ui == null || (!ui.GameplayInputBlocked && !ui.IsInventoryOpen));
        }

        private void RefreshPrompt()
        {
            if (!_playerEstaCerca || !CanInteract()) return;
            string message = open ? "[E] Cerrar puerta" : "[E] Abrir puerta";
            if (!open && requiresItemToOpen && !string.IsNullOrWhiteSpace(requiredItemId)
                && !HasItemInBackpack(requiredItemId))
            {
                string requirement = requiredItemId == "orbe" ? "un orbe" : requiredItemId == "llave" ? "una llave" : requiredItemId.Replace("_", " ");
                message = $"Puerta bloqueada · Necesitas {requirement} en la mochila";
            }
            if (message == visiblePrompt) return;
            visiblePrompt = message;
            UIManager.Instance?.MostrarInteraccion(message, this);
        }

        private void OnDisable()
        {
            ResetearProximidad();
        }
    }
}
