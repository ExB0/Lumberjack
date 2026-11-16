using System;
using System.Collections;
using Animations;
using DG.Tweening;
using UnityEngine;
using UnityEngine.AI;

namespace Movement
{
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(NavMeshAgent))]
    public class CharacterWalker : MonoBehaviour
    {
        private const string _walkStateName = "HumanF@Walk01_Forward";
        private const string _idleStateName = "HumanM@Idle01";
        private const float _arrivalThreshold = 0.1f;
        private const float _durationAnimationMixing = 0.2f;

        [Header("Настройки поворота")]
        [SerializeField] private float _rotationDuration = 0.3f;
        [SerializeField] private CraneController _craneController;
        [SerializeField] private Transform _target;

        private Animator _animator;
        private NavMeshAgent _agent;
        private bool _isWalking;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private Coroutine _movementCoroutine;
        private HammerSequence _hammerSequence;

        public event Action OnDestinationReached;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _agent = GetComponent<NavMeshAgent>();
            _hammerSequence = GetComponent<HammerSequence>();

            _agent.updateRotation = false;

            SpawnOnNavMesh();

            _startPosition = transform.position;
            _startRotation = transform.rotation;
        }

        private void OnEnable()
        {
            _craneController.OnCraneActionCompleted += StartWalkingToTarget;
            _hammerSequence.StopHammered += ReturnToStartPosition;
        }

        private void OnDisable()
        {
            _craneController.OnCraneActionCompleted -= StartWalkingToTarget;
            _hammerSequence.StopHammered -= ReturnToStartPosition;
        }

        public void StartWalkingToTarget()
        {
            MoveTo(_target.position, shouldHammer: true);
        }

        public void ReturnToStartPosition()
        {
            Debug.Log("[Walker] Возврат на стартовую позицию...");
            MoveTo(_startPosition, shouldHammer: false);
            _craneController.RemoveFinishedStone();
        }

        private void MoveTo(Vector3 destination, bool shouldHammer)
        {
            if (!TrySetOnNavMesh())
                return;

            StopCurrentMovement();
            _movementCoroutine = StartCoroutine(MovementRoutine(destination, shouldHammer));
        }

        private IEnumerator MovementRoutine(Vector3 targetPosition, bool shouldHammer)
        {
            Vector3 direction = targetPosition - transform.position;
            direction.y = 0;

            if (direction.sqrMagnitude > 0.01f)
            {
                yield return RotateToRoutine(Quaternion.LookRotation(direction));
            }

            BeginWalking(targetPosition);

            yield return WaitForDestinationReached();

            StopWalking(shouldHammer);

            yield return RotateToRoutine(_startRotation);

            _movementCoroutine = null;
        }

        private bool TrySetOnNavMesh()
        {
            if (_agent.isOnNavMesh) return true;

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                _agent.Warp(hit.position);
                return true;
            }

            return false;
        }

        private void StopCurrentMovement()
        {
            if (_movementCoroutine != null)
            {
                StopCoroutine(_movementCoroutine);
                _movementCoroutine = null;
            }

            transform.DOKill();
        }

        private IEnumerator RotateToRoutine(Quaternion targetRotation)
        {
            transform.DOKill();

            yield return transform.DORotateQuaternion(targetRotation, _rotationDuration)
                .SetEase(Ease.InOutQuad)
                .WaitForCompletion();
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

        private void StopWalking(bool shouldHammer)
        {
            if (!_isWalking) return;

            _isWalking = false;
            _agent.isStopped = true;
            _agent.ResetPath();
            _animator.CrossFade(_idleStateName, _durationAnimationMixing);

            if (shouldHammer)
            {
                _hammerSequence.StartHammering();
            }

            OnDestinationReached?.Invoke();
        }

        private void SpawnOnNavMesh()
        {
            _agent.enabled = false;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                transform.position = hit.position;
            }
            _agent.enabled = true;
        }
    }
}