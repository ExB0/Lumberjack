using UnityEngine;

namespace IK
{
    [RequireComponent(typeof(Animator))]
    public class ProceduralIK : MonoBehaviour
    {
        [SerializeField] private Transform _rightHandTarget;
        [SerializeField] private Transform _leftHandTarget;
        [SerializeField][Range(0f, 1f)] private float _rightPositionWeight = 1f;
        [SerializeField][Range(0f, 1f)] private float _rightRotationWeight = 0f;
        [SerializeField][Range(0f, 1f)] private float _leftPositionWeight = 1f;
        [SerializeField][Range(0f, 1f)] private float _leftRotationWeight = 0f;
        [SerializeField] private Transform _headTarget;
        [SerializeField][Range(0f, 1f)] private float _headWeight = 1f;
        [SerializeField][Range(0f, 1f)] private float _bodyWeight = 0f;
        [SerializeField][Range(0f, 1f)] private float _headWeightBone = 1f;
        [SerializeField][Range(0f, 1f)] private float _eyesWeight = 1f;
        [SerializeField][Range(0f, 1f)] private float _clampWeight = 1f;

        private Animator _animator;

        public Transform RightHandTarget => 
            _rightHandTarget;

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

            ApplyHand(AvatarIKGoal.RightHand, _rightHandTarget, _rightPositionWeight, _rightRotationWeight);
            ApplyHand(AvatarIKGoal.LeftHand, _leftHandTarget, _leftPositionWeight, _leftRotationWeight);

            ApplyHead(_headTarget);
        }

        public void SetRightHandPositionWeight(float weight)
        {
            _rightPositionWeight = Mathf.Clamp01(weight);
        }

        public void SetRightHandTarget(Transform rightHandTarget)
        {
            _rightHandTarget = rightHandTarget;
        }

        private void ApplyHead(Transform target)
        {
            if (target == null)
            {
                _animator.SetLookAtWeight(0f);
                return;
            }

            _animator.SetLookAtPosition(target.position);
            _animator.SetLookAtWeight(_headWeight, _bodyWeight, _headWeightBone, _eyesWeight, _clampWeight);
        }

        private void ApplyHand(AvatarIKGoal hand, Transform target, float positionWeight, float rotationWeight)
        {
            float weight = target != null ? 1f : 0f;

            _animator.SetIKPositionWeight(hand, positionWeight * weight);
            _animator.SetIKRotationWeight(hand, rotationWeight * weight);

            if (target == null)
            {
                return;
            }

            _animator.SetIKPosition(hand, target.position);
            _animator.SetIKRotation(hand, target.rotation);
        }
    }
}