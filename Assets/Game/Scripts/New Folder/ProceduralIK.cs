
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class ProceduralIK : MonoBehaviour
{
    [Header("Targets")]
    public Transform rightHandTarget;
    public Transform leftHandTarget;
    public Transform bodyTarget;

    [Header("Right Hand")]
    [Range(0f, 1f)]
    public float rightPositionWeight = 1f;
    [Range(0f, 1f)]
    public float rightRotationWeight = 0f;

    [Header("Left Hand")]
    [Range(0f, 1f)]
    public float leftPositionWeight = 1f;
    [Range(0f, 1f)]
    public float leftRotationWeight = 0f;

    [Header("Elbows")]
    public Transform rightElbowHint;
    public Transform leftElbowHint;

    [Range(0f, 1f)]
    public float rightElbowWeight = 0f;
    [Range(0f, 1f)]
    public float leftElbowWeight = 0f;

    [Header("Body")]
    [Range(0f, 1f)]
    public float bodyWeight = 0.5f;

    [Range(0f, 1f)]
    public float bodyClampWeight = 0.5f;

    [Header("Head")]
    [Range(0f, 1f)]
    public float headWeight = 0f;

    private Animator animator;

    private void Awake()
    {
        animator = GetComponent<Animator>();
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

        ApplyBody();
    }

    private void ApplyHand(
        AvatarIKGoal hand,
        Transform target,
        float positionWeight,
        float rotationWeight)
    {
        float weight = target != null ? 1f : 0f;

        animator.SetIKPositionWeight(hand, positionWeight * weight);
        animator.SetIKRotationWeight(hand, rotationWeight * weight);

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
        float finalWeight = target != null ? weight : 0f;

        animator.SetIKHintPositionWeight(hint, finalWeight);

        if (target == null)
            return;

        animator.SetIKHintPosition(hint, target.position);
    }

    private void ApplyBody()
    {
        if (bodyTarget == null)
        {
            animator.SetLookAtWeight(0f);
            return;
        }

        animator.SetLookAtWeight(
            bodyWeight,
            0f,
            headWeight,
            0f,
            bodyClampWeight
        );

        animator.SetLookAtPosition(bodyTarget.position);
    }
}
