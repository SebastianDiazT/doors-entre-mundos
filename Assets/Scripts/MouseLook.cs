using UnityEngine;

public class MouseLook : MonoBehaviour
{
    [Header("Configuración")]
    public float mouseSensitivity = 100f;
    public Transform playerBody;

    private float xRotation = 0f;

    void Start()
    {
        mouseSensitivity = GameSettings.MouseSensitivity;

        // Esto oculta el cursor del ratón y lo bloquea en el centro de la pantalla
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // Capturar el movimiento del ratón
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        // Calcular la rotación vertical (mirar arriba/abajo)
        xRotation -= mouseY;
        // Limitar la rotación para no rompernos el cuello (90 grados arriba y abajo)
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        // Aplicar la rotación a la cámara
        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        
        // Rotar el cuerpo del personaje de izquierda a derecha
        playerBody.Rotate(Vector3.up * mouseX);
    }
}
