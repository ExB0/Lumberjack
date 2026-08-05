using UnityEngine;

namespace Controller
{
    public class RigidbodyMove : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Rigidbody _rigidbody;
        [SerializeField] private Joystick _joystick;
        // [SerializeField] private Animator _animator;

        [Header("Movement")]
        [SerializeField] private float _baseSpeed = 5f;

        private Vector2 _moveInput;
        private float _speedMultiplier = 1f;

        public float SpeedMultiplier => _speedMultiplier;

        private void Update()
        {
            if (_joystick != null)
            {
                _moveInput = _joystick.Value.normalized;
            }
            else
            {
                _moveInput = Vector2.zero;
            }

            // if (_animator != null)
            // {
            //     _animator.SetBool("Run", _moveInput != Vector2.zero);
            // }
        }

        private void FixedUpdate()
        {
            if (_rigidbody == null)
                return;

            float speed = _baseSpeed * _speedMultiplier;

            Vector3 velocity = new Vector3(_moveInput.x, 0f, _moveInput.y) * speed;
            _rigidbody.velocity = velocity;

            if (velocity.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(velocity);
            }
        }

        public void SetSpeedMultiplier(float multiplier)
        {
            _speedMultiplier = Mathf.Max(0f, multiplier);
        }

        public void ResetSpeedMultiplier()
        {
            _speedMultiplier = 1f;
        }

        private void OnDisable()
        {
            // if (_animator != null)
            // {
            //     _animator.SetBool("Run", false);
            // }

            _moveInput = Vector2.zero;
        }
    }
}