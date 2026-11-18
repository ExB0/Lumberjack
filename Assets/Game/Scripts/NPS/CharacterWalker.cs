using System;
using System.Collections;
using Animations;
using UnityEngine;

namespace Movement
{
    [RequireComponent(typeof(CharacterMover))]
    public class CharacterWalker : MonoBehaviour
    {
        [SerializeField] private CraneController _craneController;
        [SerializeField] private Transform _target;

        private CharacterMover _mover;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private Coroutine _movementCoroutine;
        private HammerSequence _hammerSequence;

        public event Action OnDestinationReached;

        private void Awake()
        {
            _mover = GetComponent<CharacterMover>();
            _hammerSequence = GetComponent<HammerSequence>();

            _mover.WarpToNavMesh();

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
            MoveTo(_startPosition, shouldHammer: false);
            _craneController.RemoveFinishedStone();
        }

        private void MoveTo(Vector3 destination, bool shouldHammer)
        {
            StopCurrentMovement();
            _movementCoroutine = StartCoroutine(MovementRoutine(destination, shouldHammer));
        }

        private IEnumerator MovementRoutine(Vector3 targetPosition, bool shouldHammer)
        {
            yield return _mover.MoveTo(targetPosition);

            if (shouldHammer)
            {
                _hammerSequence.StartHammering();
            }

            OnDestinationReached?.Invoke();

            yield return _mover.RotateTo(_startRotation);

            _movementCoroutine = null;
        }

        private void StopCurrentMovement()
        {
            if (_movementCoroutine != null)
            {
                StopCoroutine(_movementCoroutine);
                _movementCoroutine = null;
            }

            _mover.StopMovement();
        }
    }
}