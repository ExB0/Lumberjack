using UnityEngine;

namespace Controller
{
    public class ThirdPerson : MonoBehaviour
    {
        [SerializeField] private RigidbodyMove _targetPlayer;

        [Header("Настройки камеры")] [SerializeField]
        private float _height = 20;

        [SerializeField] private float _distance = 20;
        [SerializeField] private float _smoothSpeed = 10f;

        [Header("Поворот")] [SerializeField] private float _yaw = 0f;

        private Transform _targetTransform;
        private Transform _cameraTransform;

        private void Awake()
        {
            if (_targetPlayer == null)
            {
                Debug.LogError("ThirdPerson: Target Player не назначен!");
                enabled = false;
                return;
            }

            _cameraTransform = transform;
            _targetTransform = _targetPlayer.transform;
        }

        private void Start()
        {
            _cameraTransform.position = _targetTransform.position + GetOffset();

            LookAtTarget();
        }

        private void LateUpdate()
        {
            if (_targetTransform == null)
                return;

            _cameraTransform.position = Vector3.Lerp(_cameraTransform.position, GetTargetPosition(),
                _smoothSpeed * Time.deltaTime);

            LookAtTarget();
        }

        private Vector3 GetTargetPosition()
        {
            return _targetTransform.position + GetOffset();
        }

        private Vector3 GetOffset()
        {
            return Quaternion.Euler(0f, _yaw, 0f) * new Vector3(0f, _height, -_distance);
        }

        private void LookAtTarget()
        {
            Vector3 direction = _targetTransform.position - _cameraTransform.position;

            if (direction.sqrMagnitude > 0.001f)
            {
                _cameraTransform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }
        }
    }
}