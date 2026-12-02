using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class RocketLaunchCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 worldOffset = new Vector3(18f, 10f, -18f);
    [SerializeField] private Vector3 lookOffset = new Vector3(0f, 2.5f, 0f);
    [SerializeField, Min(0.01f)] private float followSmooth = 5f;
    [SerializeField, Min(0.01f)] private float lookSmooth = 8f;
    private Vector3 visualCenter;
    private Vector3 Focus => target.TransformPoint(visualCenter);
    private void CacheFocus()
    {
        if(target==null)return;bool found=false;Bounds bounds=default;
        foreach(var renderer in target.GetComponentsInChildren<Renderer>())
        {
            if(renderer is ParticleSystemRenderer||renderer is LineRenderer||renderer is TrailRenderer)continue;
            if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds);
        }
        visualCenter=found?target.InverseTransformPoint(bounds.center):Vector3.zero;
    }

    public void Configure(Transform newTarget)
    {
        target = newTarget;
        CacheFocus();
        SnapToTarget();
    }

    private void OnEnable()
    {
        CacheFocus();
        SnapToTarget();
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        float positionBlend = 1f - Mathf.Exp(-followSmooth * Time.deltaTime);
        float rotationBlend = 1f - Mathf.Exp(-lookSmooth * Time.deltaTime);
        Vector3 desiredPosition = Focus + worldOffset;
        Vector3 lookDirection = Focus + lookOffset - transform.position;

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            positionBlend);

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(lookDirection),
                rotationBlend);
        }
    }

    private void SnapToTarget()
    {
        if (target == null)
        {
            return;
        }

        transform.position = Focus + worldOffset;
        Vector3 lookDirection = Focus + lookOffset - transform.position;
        if (lookDirection.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection);
        }
    }
}
