using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.AI;

namespace Movement
{
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(NavMeshAgent))]
    public class CharacterMover : MonoBehaviour
    {
        private const float InitialNavMeshSearchRadius = 5f;
        private const float FacingDirectionThresholdSquared = 0.01f;
        private const float RecoveryNavMeshSearchRadius = 2f;

        private const string _walkStateName = "HumanF@Walk01_Forward";
        private const string _idleStateName = "HumanM@Idle01";
        private const float _arrivalThreshold = 0.1f;
        private const float _durationAnimationMixing = 0.2f;

        [Header("Настройки поворота")]
        [SerializeField] private float _rotationDuration = 0.3f;

        private Animator _animator;
        private NavMeshAgent _agent;
        private bool _isWalking;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _agent = GetComponent<NavMeshAgent>();

            _agent.updateRotation = false;
        }

        public void WarpToNavMesh()
        {
            _agent.enabled = false;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, InitialNavMeshSearchRadius, NavMesh.AllAreas))
            {
                transform.position = hit.position;
            }
            _agent.enabled = true;
        }

        public IEnumerator MoveTo(Vector3 targetPosition)
        {
            if (!TrySetOnNavMesh())
            {
                yield break;
            }

            Vector3 direction = targetPosition - transform.position;
            direction.y = 0;

            if (direction.sqrMagnitude > FacingDirectionThresholdSquared)
            {
                yield return RotateTo(Quaternion.LookRotation(direction));
            }

            BeginWalking(targetPosition);
            yield return WaitForDestinationReached();
            StopWalking();
        }

        public IEnumerator RotateTo(Quaternion targetRotation)
        {
            transform.DOKill(); 
            yield return transform.DORotateQuaternion(targetRotation, _rotationDuration)
                .SetEase(Ease.InOutQuad)
                .WaitForCompletion();
        }

        public void StopMovement()
        {
            transform.DOKill();
            if (_isWalking) StopWalking();
        }

        private bool TrySetOnNavMesh()
        {
            if (_agent.isOnNavMesh) return true;

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, RecoveryNavMeshSearchRadius, NavMesh.AllAreas))
            {
                _agent.Warp(hit.position);
                return true;
            }
            return false;
        }

        private void BeginWalking(Vector3 targetPosition)
        {
            _isWalking = true;
            _agent.isStopped = false;
            _agent.SetDestination(targetPosition);
            _animator.CrossFade(_walkStateName, _durationAnimationMixing);
        }

        private IEnumerator WaitForDestinationReached()
        {
            yield return new WaitUntil(() =>
                !_agent.pathPending &&
                _agent.remainingDistance <= _agent.stoppingDistance + _arrivalThreshold);
        }

        private void StopWalking()
        {
            if (!_isWalking)
            {
                return;
            }

            _isWalking = false;
            _agent.isStopped = true;
            _agent.ResetPath();
            _animator.CrossFade(_idleStateName, _durationAnimationMixing);
        }
    }
}