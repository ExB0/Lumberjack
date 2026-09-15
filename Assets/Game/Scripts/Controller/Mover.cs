using System;
using UnityEngine;

namespace Controller
{
    [RequireComponent(typeof(Rigidbody), typeof(KeyboardInput))]
    public class Mover : MonoBehaviour
    {
        private const string Run = nameof(Run);

        [Header("References")]
        [SerializeField] private Joystick _joystick;
        [SerializeField] private bool _isJoystick;

        [Header("Movement")]
        [SerializeField] private float _baseSpeed = 5f;
        [SerializeField] private float _inputThreshold = 0.1f;

        private Rigidbody _rigidbody;
        private Animator _animator;
        private Transform _visualRoot;
        private Vector2 _moveInput;
        private float _speedMultiplier = 1f;
        private KeyboardInput _keyboardInput;
        private bool _wasMoving;

        public event Action<bool> MovingChanged;

        public bool IsMoving => 
            _moveInput.sqrMagnitude > 0.01f;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _keyboardInput = GetComponent<KeyboardInput>();
            _animator = GetComponentInChildren<Animator>();
            _visualRoot = transform;
        }

        private void Update()
        {
            _moveInput = ReadMoveInput();
            UpdateAnimator();

            bool isMoving = IsMoving;

            if (isMoving != _wasMoving)
            {
                _wasMoving = isMoving;
                MovingChanged?.Invoke(isMoving);
            }
        }

        private void FixedUpdate()
        {
            if (_rigidbody == null) 
                return;

            _rigidbody.velocity = GetVelocity();

            if (_rigidbody.velocity.sqrMagnitude > 0.001f)
            {
                GetRotationTarget().rotation = Quaternion.LookRotation(_rigidbody.velocity);
            }
        }

        private void OnDisable()
        {
            if (_animator != null)
                _animator.SetBool(Run, false);

            _moveInput = Vector2.zero;

            if (_wasMoving)
            {
                _wasMoving = false;
                MovingChanged?.Invoke(false);
            }
        }

        public void SetSpeedMultiplier(float multiplier) =>
           _speedMultiplier = Mathf.Max(0f, multiplier);

        public void ResetSpeedMultiplier() =>
            _speedMultiplier = 1f;

        private Vector2 ReadMoveInput()
        {
            Vector2 input = _isJoystick ? _joystick.Value : _keyboardInput.GetMoveInput();

            if (input.magnitude < _inputThreshold)
                return Vector2.zero;

            return input.normalized;
        }

        private void UpdateAnimator()
        {
            if (_animator == null)
                return;

            _animator.SetBool(Run, IsMoving);
        }

        private float GetSpeed()
        {
            return _baseSpeed * _speedMultiplier;
        }

        private Vector3 GetVelocity()
        {
            return new Vector3(_moveInput.x, 0f, _moveInput.y) * GetSpeed();
        }

        private Transform GetRotationTarget()
        {
            return _visualRoot != null ? _visualRoot : transform;
        }
    }
}