using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMovement), typeof(CharacterController))]
public sealed class PlayerCityNoise : MonoBehaviour
{
    [Min(1f)] public float runningRadius = 34f;
    [Min(.1f)] public float stepInterval = .4f;
    PlayerMovement movement;
    CharacterController controller;
    float nextStep;
    Vector3 previousPosition;
    void Awake() { movement = GetComponent<PlayerMovement>(); controller = GetComponent<CharacterController>(); }
    void LateUpdate()
    {
        Vector3 displacement = transform.position - previousPosition;
        previousPosition = transform.position;
        displacement.y = 0f;
        // Uses the actual movement state, including stamina, crouching and blocked movement.
        if (movement == null || !movement.isActiveAndEnabled || !movement.IsRunning ||
            !controller.enabled || !controller.isGrounded) return;
        if (displacement.sqrMagnitude < Time.deltaTime * Time.deltaTime || displacement.sqrMagnitude > 25f || Time.time < nextStep) return;
        nextStep = Time.time + stepInterval;
        CityNoise.Emit(transform.position, runningRadius, CityNoise.Kind.Running);
    }
}
