using Unity.VisualScripting;
using UnityEngine;

namespace Controller
{
    [RequireComponent(typeof(Rigidbody))]
    public class RigidbodyMove : MonoBehaviour
    {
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

        public float SpeedMultiplier => _speedMultiplier;
        public bool IsMoving => _moveInput.sqrMagnitude > 0.01f;
        public Animator Animator => _animator;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _keyboardInput = GetComponent<KeyboardInput>();
            _animator = GetComponentInChildren<Animator>();
            _visualRoot = transform;
        }

        private void Update()
        {
            Vector2 input = Vector2.zero;

            if (_isJoystick)
            {
                input = _joystick.Value;
            }
            else
            {
                input = _keyboardInput.GetMoveInput();
            }

            // Обработка порога и нормализация
            if (input.magnitude < _inputThreshold)
                _moveInput = Vector2.zero;
            else
                _moveInput = input.normalized;

            if (_animator != null)
                _animator.SetBool("Run", IsMoving);
        }

        private void FixedUpdate()
        {
            if (_rigidbody == null) return;

            float speed = _baseSpeed * _speedMultiplier;
            Vector3 velocity = new Vector3(_moveInput.x, 0f, _moveInput.y) * speed;
            _rigidbody.velocity = velocity;

            if (velocity.sqrMagnitude > 0.001f)
            {
                Transform rotationTarget = _visualRoot != null ? _visualRoot : transform;
                rotationTarget.rotation = Quaternion.LookRotation(velocity);
            }
        }

        public void SetSpeedMultiplier(float multiplier) => _speedMultiplier = Mathf.Max(0f, multiplier);
        public void ResetSpeedMultiplier() => _speedMultiplier = 1f;

        private void OnDisable()
        {
            if (_animator != null)
                _animator.SetBool("Run", false);
            _moveInput = Vector2.zero;
        }
    }
}