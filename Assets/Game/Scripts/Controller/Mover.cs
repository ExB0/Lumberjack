using System;
using Tutorial;
using UnityEngine;
using UnityEngine.AI;

namespace Controller
{
    [RequireComponent(typeof(NavMeshAgent), typeof(KeyboardInput))]
    public class Mover : MonoBehaviour
    {
        private const float InputDirectionThresholdSquared = 0.0001f;
        private const float GroundNormalThresholdSquared = 0.001f;
        private const float MovementThresholdSquared = 0.001f;

        [Header("References")]
        [SerializeField] private Joystick _joystick;

        [SerializeField, HideInInspector] private bool _isJoystick;

        [Header("Movement")]
        [SerializeField] private float _baseSpeed = 5f;

        [SerializeField] private float _inputThreshold = 0.1f;

        private MoveInputReader _inputReader;
        private MovementCollisionChecker _collisionChecker;
        private NavMeshMovement _movement;
        private MoverAnimation _animation;
        private bool _wasMoving;
        private bool _isMoving;
        private bool _movementBlocked;

        public event Action<bool> MovingChanged;

        public bool IsMoving => _isMoving;
        public bool UsesJoystick => _isJoystick;

        private void Awake()
        {
            NavMeshAgent agent = GetComponent<NavMeshAgent>();
            Animator animator = GetComponentInChildren<Animator>();

            RefreshInputMode();

            _collisionChecker = new MovementCollisionChecker(agent, transform);
            _movement = new NavMeshMovement(agent, transform);
            _animation = new MoverAnimation(animator);
        }

        private void OnEnable()
        {
            RefreshInputMode();
            YG.YG2.onGetSDKData += RefreshInputMode;
        }

        private void Update()
        {
            UpdateMovement();
            PublishMovementChanged();
        }

        private void OnDisable()
        {
            YG.YG2.onGetSDKData -= RefreshInputMode;
            _animation?.Stop();
            _movement?.Stop();
            _isMoving = false;

            if (_wasMoving)
            {
                _wasMoving = false;
                MovingChanged?.Invoke(false);
            }
        }

        public void SetMovementBlocked(bool isBlocked)
        {
            _movementBlocked = isBlocked;

            if (isBlocked)
            {
                _movement?.Stop();
                _animation?.Stop();
                UpdateMovementState(Vector3.zero);
                PublishMovementChanged();
            }
        }

        public void RefreshInputMode()
        {
            _isJoystick = DeviceDetector.IsTouchDevice;
            _inputReader = new MoveInputReader(GetComponent<KeyboardInput>(), _joystick, _isJoystick, _inputThreshold);
        }

        public void FaceDirection(Vector3 worldDirection)
        {
            worldDirection.y = 0f;

            if (worldDirection.sqrMagnitude <= InputDirectionThresholdSquared)
            {
                return;
            }

            _movement.Face(worldDirection.normalized);
        }

        private void UpdateMovement()
        {
            if (_movementBlocked)
            {
                UpdateMovementState(Vector3.zero);
                UpdateAnimation(Vector3.zero, 0f, Time.deltaTime);
                return;
            }

            float deltaTime = Time.deltaTime;
            float expectedMovement = _baseSpeed * deltaTime;
            Vector3 requestedMovement = GetRequestedMovement(expectedMovement);

            Vector3 actualMovement = TryMove(requestedMovement);

            UpdateMovementState(actualMovement);
            UpdateAnimation(actualMovement, expectedMovement, deltaTime);
        }

        private Vector3 GetRequestedMovement(float distance)
        {
            Vector2 input = _inputReader.Read();
            return new Vector3(input.x, 0f, input.y) * distance;
        }

        private Vector3 TryMove(Vector3 requestedMovement)
        {
            _movement.Face(requestedMovement);

            Vector3 forward = _collisionChecker.ClipMovement(requestedMovement, out Vector3 normal);
            Vector3 actual = _movement.Move(forward);

            if (normal == Vector3.zero)
            {
                return actual;
            }

            normal.y = 0f;

            if (normal.sqrMagnitude < GroundNormalThresholdSquared)
            {
                return actual;
            }

            Vector3 slide = Vector3.ProjectOnPlane(requestedMovement, normal);
            Vector3 slideMovement = _collisionChecker.ClipMovement(slide, out _);

            return actual + _movement.Move(slideMovement);
        }

        private void UpdateMovementState(Vector3 actualMovement)
        {
            _isMoving = actualMovement.sqrMagnitude > MovementThresholdSquared;
        }

        private void UpdateAnimation(Vector3 actualMovement, float expectedMovement, float deltaTime)
        {
            float animationSpeed = expectedMovement > 0f
                ? Mathf.Clamp01(actualMovement.magnitude / expectedMovement)
                : 0f;

            _animation.Update(_isMoving, animationSpeed, deltaTime);
        }

        private void PublishMovementChanged()
        {
            if (_isMoving == _wasMoving)
            {
                return;
            }

            _wasMoving = _isMoving;
            MovingChanged?.Invoke(_isMoving);
        }
    }
}
