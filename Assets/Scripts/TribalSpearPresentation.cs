using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Procedural animation for the Generic Charakter rigs shipped with the nature pack.
/// The imported controllers contain no clips and cannot retarget the player's Humanoid clips.
/// Bone directions are solved in character space so both imported variants share the poses.
/// Only the visual skeleton moves: NavMesh, collision and attack timing stay with the AI.
/// </summary>
[DisallowMultipleComponent]
public sealed class TribalSpearPresentation : MonoBehaviour
{
    private sealed class Limb
    {
        public Transform bone;
        public Transform child;
        public Quaternion rest;

        public Limb(Transform bone, Transform child)
        {
            this.bone = bone;
            this.child = child;
            rest = bone.localRotation;
        }
    }

    private readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
    private readonly List<Limb> limbs = new List<Limb>();
    private TribalSpearThrowerAI owner;
    private NavMeshAgent agent;
    private Animator importedAnimator;
    private bool animatorWasEnabled;
    private Limb rightArm, rightForearm, rightWrist, leftArm, leftForearm, leftWrist;
    private Limb rightThigh, rightShin, rightFoot, leftThigh, leftShin, leftFoot;
    private Transform heldSpear;
    private Vector3 spearRotationOffset;
    private Vector3 rightAnkleRest, leftAnkleRest;
    private float aimProgress;
    private float stride;
    private float movement;
    private float releasedAt = -100f;
    private float breathOffset;
    private bool aiming;
    private bool initialized;

    public Vector3 LaunchPosition => heldSpear != null ? heldSpear.position : owner.puntoLanzamiento.position;

    public void Initialize(TribalSpearThrowerAI ai)
    {
        if (initialized) return;
        owner = ai;
        breathOffset = transform.position.x * 0.17f + transform.position.z * 0.43f;
        agent = GetComponent<NavMeshAgent>();
        foreach (Transform bone in GetComponentsInChildren<Transform>(true))
            if (!bones.ContainsKey(bone.name)) bones.Add(bone.name, bone);

        // Bone.018/.019/.020 are right upper arm, forearm and wrist in both actual rigs.
        rightArm = Bind("Bone.018", "Bone.019");
        rightForearm = Bind("Bone.019", "Bone.020");
        rightWrist = Bind("Bone.020", "Bone.021");
        leftArm = Bind("Bone.014", "Bone.015");
        leftForearm = Bind("Bone.015", "Bone.016");
        leftWrist = Bind("Bone.016", "Bone.017");
        rightThigh = Bind("Bone.010", "Bone.011");
        rightShin = Bind("Bone.011", "Bone.012");
        rightFoot = Bind("Bone.012", "Bone.013");
        leftThigh = Bind("Bone.006", "Bone.007");
        leftShin = Bind("Bone.007", "Bone.008");
        leftFoot = Bind("Bone.008", "Bone.009");
        if (rightFoot != null) rightAnkleRest = transform.InverseTransformPoint(rightFoot.bone.position);
        if (leftFoot != null) leftAnkleRest = transform.InverseTransformPoint(leftFoot.bone.position);

        if (rightArm == null || leftArm == null) return;
        importedAnimator = GetComponentInChildren<Animator>();
        if (importedAnimator != null)
        {
            animatorWasEnabled = importedAnimator.enabled;
            importedAnimator.enabled = false;
        }

        if (owner.prefabLanza != null)
        {
            heldSpear = CopyVisual(owner.prefabLanza.transform, transform, true);
            heldSpear.name = "Held spear (visual only)";
            Vector3 scale = transform.lossyScale;
            Vector3 prefabScale = owner.prefabLanza.transform.localScale;
            heldSpear.localScale = new Vector3(prefabScale.x / Mathf.Max(0.001f, Mathf.Abs(scale.x)), prefabScale.y / Mathf.Max(0.001f, Mathf.Abs(scale.y)), prefabScale.z / Mathf.Max(0.001f, Mathf.Abs(scale.z)));
            SpearProjectile projectile = owner.prefabLanza.GetComponent<SpearProjectile>();
            spearRotationOffset = projectile != null ? projectile.rotacionOffset : new Vector3(90f, 0f, 0f);
        }
        initialized = true;
        ApplyPose();
    }

    private Limb Bind(string name, string childName)
    {
        if (!bones.TryGetValue(name, out Transform bone) || !bones.TryGetValue(childName, out Transform child)) return null;
        Limb limb = new Limb(bone, child);
        limbs.Add(limb);
        return limb;
    }

    public void Aim(float progress)
    {
        aiming = true;
        aimProgress = Mathf.Clamp01(progress);
    }

    // Called immediately before Instantiate so the projectile leaves the final hand pose.
    public void PrepareRelease()
    {
        aimProgress = 1f;
        ApplyPose();
    }

    public void Released()
    {
        aiming = false;
        releasedAt = Time.time;
        if (heldSpear != null) heldSpear.gameObject.SetActive(false);
    }

    public void CancelAttack()
    {
        aiming = false;
        releasedAt = -100f;
        aimProgress = 0f;
    }

    private void LateUpdate()
    {
        if (!initialized) return;
        float speed = agent != null && agent.enabled && agent.isOnNavMesh ? agent.velocity.magnitude : 0f;
        movement = Mathf.MoveTowards(movement, Mathf.Clamp01(speed / Mathf.Max(0.1f, owner.velocidadPersecucion)), Time.deltaTime * 5f);
        // Distance-based phase keeps walk/run footfalls tied to actual movement.
        stride += speed * Time.deltaTime * 5.5f;
        ApplyPose();
    }

    private void ApplyPose()
    {
        if (!initialized) return;
        foreach (Limb limb in limbs) limb.bone.localRotation = limb.rest;

        float breath = Mathf.Sin(Time.time * 2.3f + breathOffset) * 0.025f;
        float swing = Mathf.Sin(stride) * movement;
        float recovery = Mathf.Clamp01(1f - (Time.time - releasedAt) / 0.55f);
        float attack = aiming ? Mathf.SmoothStep(0f, 1f, aimProgress / 0.22f) : recovery;
        // The arm accelerates forward during the final part of the existing locked dodge window.
        float thrust = aiming ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 1f, aimProgress)) : 1f;

        Vector3 idleUpper = new Vector3(0.18f, -1f, 0.10f - swing * 0.45f + breath);
        Vector3 windupUpper = new Vector3(0.65f, 0.25f, -0.65f);
        Vector3 releaseUpper = new Vector3(0.12f, 0.08f, 1f);
        Pose(rightArm, Vector3.Lerp(idleUpper, Vector3.Lerp(windupUpper, releaseUpper, thrust), attack));
        Pose(rightForearm, Vector3.Lerp(new Vector3(0f, -1f, 0.28f), Vector3.Lerp(new Vector3(-0.1f, 1f, 0.3f), new Vector3(0f, -0.06f, 1f), thrust), attack));
        Pose(rightWrist, Vector3.Lerp(new Vector3(0f, -0.8f, 0.3f), Vector3.forward, attack));
        Pose(leftArm, Vector3.Lerp(new Vector3(-0.18f, -1f, 0.10f + swing * 0.55f - breath), new Vector3(-0.35f, -0.20f, 0.8f), attack));
        Pose(leftForearm, Vector3.Lerp(new Vector3(0f, -1f, 0.22f), new Vector3(0.1f, -0.3f, 0.8f), attack));
        Pose(leftWrist, new Vector3(0f, -0.7f, 0.3f));

        PoseLeg(rightThigh, rightShin, rightFoot, rightAnkleRest, swing);
        PoseLeg(leftThigh, leftShin, leftFoot, leftAnkleRest, -swing);
        UpdateHeldSpear(attack);
    }

    private void PoseLeg(Limb thigh, Limb shin, Limb foot, Vector3 ankleRest, float phase)
    {
        if (thigh == null || shin == null || foot == null) return;
        Vector3 ankle = ankleRest + new Vector3(0f, movement * 0.015f + Mathf.Max(0f, phase) * 0.09f, phase * 0.18f);
        Vector3 target = transform.TransformPoint(ankle);
        Vector3 hip = thigh.bone.position;
        float upperLength = Vector3.Distance(hip, shin.bone.position);
        float lowerLength = Vector3.Distance(shin.bone.position, foot.bone.position);
        Vector3 delta = target - hip;
        float distance = Mathf.Clamp(delta.magnitude, 0.001f, upperLength + lowerLength - 0.001f);
        Vector3 axis = delta.normalized;
        Vector3 bend = Vector3.ProjectOnPlane(transform.forward, axis).normalized;
        float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
        float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
        Vector3 knee = hip + axis * along + bend * height;
        // Two-bone leg solve keeps the stance close to the ground instead of kicking both feet up.
        Pose(thigh, transform.InverseTransformDirection(knee - hip));
        Pose(shin, transform.InverseTransformDirection(target - shin.bone.position));
        Pose(foot, new Vector3(0f, -0.1f, 1f));
    }

    private void Pose(Limb limb, Vector3 direction)
    {
        if (limb == null) return;
        Vector3 current = limb.child.position - limb.bone.position;
        if (current.sqrMagnitude < 0.000001f) return;
        limb.bone.rotation = Quaternion.FromToRotation(current, transform.TransformDirection(direction)) * limb.bone.rotation;
    }

    private void UpdateHeldSpear(float attack)
    {
        if (heldSpear == null || owner.puntoLanzamiento == null) return;
        bool visible = aiming || Time.time - releasedAt > 0.85f;
        heldSpear.gameObject.SetActive(visible);
        Vector3 carryDirection = transform.TransformDirection(new Vector3(0.12f, 1f, 0.2f));
        Vector3 grip = rightWrist != null ? rightWrist.bone.position : owner.puntoLanzamiento.position;
        Vector3 throwDirection = owner.AimTarget - grip;
        if (throwDirection.sqrMagnitude < 0.01f) throwDirection = transform.forward;
        Vector3 axis = Vector3.Slerp(carryDirection.normalized, throwDirection.normalized, attack);
        heldSpear.rotation = Quaternion.LookRotation(axis) * Quaternion.Euler(spearRotationOffset);
        // The model origin is the butt of the shaft; put the grip 40 cm along it.
        heldSpear.position = grip - axis * 0.4f;
    }

    // Copy meshes only. A held spear must never run projectile code or create colliders.
    private Transform CopyVisual(Transform source, Transform parent, bool root)
    {
        Transform copy = new GameObject(source.name).transform;
        copy.SetParent(parent, false);
        copy.localPosition = root ? Vector3.zero : source.localPosition;
        copy.localRotation = root ? Quaternion.identity : source.localRotation;
        copy.localScale = source.localScale;
        MeshFilter filter = source.GetComponent<MeshFilter>();
        MeshRenderer renderer = source.GetComponent<MeshRenderer>();
        if (filter != null && renderer != null)
        {
            copy.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            MeshRenderer visual = copy.gameObject.AddComponent<MeshRenderer>();
            visual.sharedMaterials = renderer.sharedMaterials;
            visual.shadowCastingMode = renderer.shadowCastingMode;
        }
        foreach (Transform child in source) CopyVisual(child, copy, false);
        return copy;
    }

    private void OnDestroy()
    {
        foreach (Limb limb in limbs)
            if (limb.bone != null) limb.bone.localRotation = limb.rest;
        if (importedAnimator != null) importedAnimator.enabled = animatorWasEnabled;
        if (heldSpear != null) Destroy(heldSpear.gameObject);
    }
}
