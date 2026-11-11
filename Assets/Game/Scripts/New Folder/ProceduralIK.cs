
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class ProceduralIK : MonoBehaviour
{
    [Header("Targets")]
    public Transform rightHandTarget;
    public Transform leftHandTarget;

    [Header("Right Hand")]
    [Range(0f, 21f)]
    public float rightPositionWeight = 1f;

    [Range(0f, 1f)]
    public float rightRotationWeight = 0f;

    [Header("Left Hand")]
    [Range(0f, 1f)]
    public float leftPositionWeight = 0f;

    [Range(0f, 1f)]
    public float leftRotationWeight = 0f;

    [Header("Elbows")]
    public Transform rightElbowHint;
    public Transform leftElbowHint;

    [Range(0f, 1f)]
    public float rightElbowWeight = 0f;

    [Range(0f, 1f)]
    public float leftElbowWeight = 0f;

    [Header("Body Lean")]
    public bool enableBodyLean = true;

    [Range(0f, 1f)]
    public float bodyLeanWeight = 1f;

    [Range(0f, 45f)]
    public float maxForwardLean = 20f;

    [Range(0f, 45f)]
    public float maxSideLean = 15f;

    [Min(0.1f)]
    public float forwardSensitivity = 1.5f;

    [Min(0.1f)]
    public float sideSensitivity = 1.2f;

    [Min(0.01f)]
    public float bodySmoothTime = 0.2f;

    [Header("Body Stretch")]
    [Tooltip("Смещение грудной клетки вперёд")]
    [Range(0f, 0.5f)]
    public float forwardStretch = 0.15f;

    [Tooltip("Смещение грудной клетки в сторону")]
    [Range(0f, 0.5f)]
    public float sideStretch = 0.12f;

    [Tooltip("Смещение грудной клетки вверх или вниз")]
    [Range(-0.3f, 0.3f)]
    public float verticalStretch = 0f;

    [Header("Spine Distribution")]
    [Range(0f, 1f)]
    public float spineWeight = 0.2f;

    [Range(0f, 1f)]
    public float chestWeight = 0.35f;

    [Range(0f, 1f)]
    public float upperChestWeight = 0.45f;

    [Header("Shoulder")]
    [Range(0f, 1f)]
    public float shoulderWeight = 0.5f;

    [Range(0f, 30f)]
    public float shoulderRotation = 10f;

    private Animator animator;

    private Transform spine;
    private Transform chest;
    private Transform upperChest;
    private Transform rightShoulder;

    private float currentForwardLean;
    private float currentSideLean;

    private float forwardVelocity;
    private float sideVelocity;

    private Vector3 currentChestOffset;
    private Vector3 chestOffsetVelocity;

    private Quaternion spineBaseRotation;
    private Quaternion chestBaseRotation;
    private Quaternion upperChestBaseRotation;
    private Quaternion shoulderBaseRotation;

    private Vector3 chestBasePosition;

    private void Awake()
    {
        animator = GetComponent<Animator>();

        spine = animator.GetBoneTransform(HumanBodyBones.Spine);
        chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        upperChest = animator.GetBoneTransform(HumanBodyBones.UpperChest);

        rightShoulder = animator.GetBoneTransform(
            HumanBodyBones.RightShoulder
        );

        if (spine != null)
            spineBaseRotation = spine.localRotation;

        if (chest != null)
        {
            chestBaseRotation = chest.localRotation;
            chestBasePosition = chest.localPosition;
        }

        if (upperChest != null)
            upperChestBaseRotation = upperChest.localRotation;

        if (rightShoulder != null)
            shoulderBaseRotation = rightShoulder.localRotation;
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (animator == null)
            return;

        ApplyHand(
            AvatarIKGoal.RightHand,
            rightHandTarget,
            rightPositionWeight,
            rightRotationWeight
        );

        ApplyHand(
            AvatarIKGoal.LeftHand,
            leftHandTarget,
            leftPositionWeight,
            leftRotationWeight
        );

        ApplyElbow(
            AvatarIKHint.RightElbow,
            rightElbowHint,
            rightElbowWeight
        );

        ApplyElbow(
            AvatarIKHint.LeftElbow,
            leftElbowHint,
            leftElbowWeight
        );

        ApplyBodyLean();
    }

    private void ApplyHand(
        AvatarIKGoal hand,
        Transform target,
        float positionWeight,
        float rotationWeight)
    {
        float position = target != null ? positionWeight : 0f;
        float rotation = target != null ? rotationWeight : 0f;

        animator.SetIKPositionWeight(hand, position);
        animator.SetIKRotationWeight(hand, rotation);

        if (target == null)
            return;

        animator.SetIKPosition(hand, target.position);
        animator.SetIKRotation(hand, target.rotation);
    }

    private void ApplyElbow(
        AvatarIKHint hint,
        Transform target,
        float weight)
    {
        animator.SetIKHintPositionWeight(
            hint,
            target != null ? weight : 0f
        );

        if (target == null)
            return;

        animator.SetIKHintPosition(hint, target.position);
    }

    private void ApplyBodyLean()
    {
        float targetForward = 0f;
        float targetSide = 0f;

        Vector3 targetOffset = Vector3.zero;

        if (enableBodyLean &&
            rightHandTarget != null &&
            bodyLeanWeight > 0f)
        {
            Transform reference = chest != null
                ? chest
                : spine != null
                    ? spine
                    : transform;

            Vector3 targetLocal = transform.InverseTransformPoint(
                rightHandTarget.position
            );

            Vector3 referenceLocal = transform.InverseTransformPoint(
                reference.position
            );

            Vector3 offset = targetLocal - referenceLocal;

            float forwardAmount = Mathf.Clamp(
                offset.z / forwardSensitivity,
                -1f,
                1f
            );

            float sideAmount = Mathf.Clamp(
                offset.x / sideSensitivity,
                -1f,
                1f
            );

            targetForward = forwardAmount * maxForwardLean;
            targetSide = -sideAmount * maxSideLean;

            targetOffset = new Vector3(
                sideAmount * sideStretch,
                forwardAmount * verticalStretch,
                forwardAmount * forwardStretch
            );
        }

        targetForward *= bodyLeanWeight;
        targetSide *= bodyLeanWeight;
        targetOffset *= bodyLeanWeight;

        currentForwardLean = Mathf.SmoothDamp(
            currentForwardLean,
            targetForward,
            ref forwardVelocity,
            bodySmoothTime
        );

        currentSideLean = Mathf.SmoothDamp(
            currentSideLean,
            targetSide,
            ref sideVelocity,
            bodySmoothTime
        );

        currentChestOffset = Vector3.SmoothDamp(
            currentChestOffset,
            targetOffset,
            ref chestOffsetVelocity,
            bodySmoothTime
        );

        ApplySpineRotation();
        ApplyChestStretch();
        ApplyShoulder();
    }

    private void ApplySpineRotation()
    {
        ApplyBoneRotation(
            HumanBodyBones.Spine,
            spineBaseRotation,
            currentForwardLean,
            currentSideLean,
            spineWeight
        );

        ApplyBoneRotation(
            HumanBodyBones.Chest,
            chestBaseRotation,
            currentForwardLean,
            currentSideLean,
            chestWeight
        );

        ApplyBoneRotation(
            HumanBodyBones.UpperChest,
            upperChestBaseRotation,
            currentForwardLean,
            currentSideLean,
            upperChestWeight
        );
    }

    private void ApplyBoneRotation(
        HumanBodyBones bone,
        Quaternion baseRotation,
        float forward,
        float side,
        float weight)
    {
        if (weight <= 0f || animator.GetBoneTransform(bone) == null)
            return;

        Quaternion offset = Quaternion.Euler(
            forward * weight,
            0f,
            side * weight
        );

        animator.SetBoneLocalRotation(
            bone,
            baseRotation * offset
        );
    }

    private void ApplyChestStretch()
    {
        if (chest == null)
            return;

        Vector3 offset = new Vector3(
            currentChestOffset.x,
            currentChestOffset.y,
            currentChestOffset.z
        );

        chest.localPosition = chestBasePosition + offset;
    }

    private void ApplyShoulder()
    {
        if (rightShoulder == null)
            return;

        float targetWeight = rightHandTarget != null
            ? shoulderWeight * bodyLeanWeight
            : 0f;

        Quaternion offset = Quaternion.Euler(
            0f,
            0f,
            -shoulderRotation * targetWeight
        );

        animator.SetBoneLocalRotation(
            HumanBodyBones.RightShoulder,
            shoulderBaseRotation * offset
        );
    }
}
