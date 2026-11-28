using UnityEngine;

namespace IK
{
    [RequireComponent(typeof(Animator))]
    public class ProceduralIKLegs : MonoBehaviour
    {
        [Header("Targets")]
        [SerializeField] private Transform _rightFootTarget;
        [SerializeField] private Transform _leftFootTarget;

        [Header("Right Foot")]
        [SerializeField][Range(0f, 1f)] private float _rightPositionWeight = 1f;
        [SerializeField][Range(0f, 1f)] private float _rightRotationWeight = 0f;

        [Header("Left Foot")]
        [SerializeField][Range(0f, 1f)] private float _leftPositionWeight = 1f;
        [SerializeField][Range(0f, 1f)] private float _leftRotationWeight = 0f;

        private Animator _animator;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_animator == null)
            {
                return;
            }

            ApplyFoot(AvatarIKGoal.RightFoot, _rightFootTarget, _rightPositionWeight, _rightRotationWeight);
            ApplyFoot(AvatarIKGoal.LeftFoot, _leftFootTarget, _leftPositionWeight, _leftRotationWeight);
        }

        public void SetRightFootPositionWeight(float weight)
        {
            _rightPositionWeight = Mathf.Clamp01(weight);
        }

        public void SetRightFootRotationWeight(float weight)
        {
            _rightRotationWeight = Mathf.Clamp01(weight);
        }

        public void SetLeftFootPositionWeight(float weight)
        {
            _leftPositionWeight = Mathf.Clamp01(weight);
        }

        public void SetLeftFootRotationWeight(float weight)
        {
            _leftRotationWeight = Mathf.Clamp01(weight);
        }

        private void ApplyFoot(AvatarIKGoal foot, Transform target, float positionWeight, float rotationWeight)
        {
            float weight = target != null ? 1f : 0f;

            _animator.SetIKPositionWeight(foot, positionWeight * weight);
            _animator.SetIKRotationWeight(foot, rotationWeight * weight);

            if (target == null)
            {
                return;
            }

            _animator.SetIKPosition(foot, target.position);
            _animator.SetIKRotation(foot, target.rotation);
        }
    }
}
