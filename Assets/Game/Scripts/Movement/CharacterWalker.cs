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

        public event Action DestinationReached;

        public void OnCraneActionCompleted()
        {
            MoveTo(_target.position, shouldHammer: true);
        }

        public void OnHammeringCompleted()
        {
            MoveTo(_startPosition, shouldHammer: false);
            _craneController.RemoveFinishedStone();
        }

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
            _craneController.CraneActionCompleted += OnCraneActionCompleted;
            _hammerSequence.HammeringCompleted += OnHammeringCompleted;
        }

        private void OnDisable()
        {
            _craneController.CraneActionCompleted -= OnCraneActionCompleted;
            _hammerSequence.HammeringCompleted -= OnHammeringCompleted;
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

            DestinationReached?.Invoke();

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