using UnityEngine;
using DG.Tweening;

namespace Controller
{
    public class ThirdPerson : MonoBehaviour
    {
        private const float RollNoiseFrequencyMultiplier = 1.3f;
        private const float RollNoiseCoordinate = 1.7f;
        private const float DirectionThresholdSquared = 0.001f;

        [SerializeField] private Mover _targetPlayer;

        [Header("Настройки камеры")]
        [SerializeField] private float _height = 20;

        [SerializeField] private float _distance = 20;

        [SerializeField] private float _smoothSpeed = 10f;

        [Header("Поворот")]
        [SerializeField] private float _yaw = 0f;

        private Transform _targetTransform;
        private Transform _cameraTransform;
        private Vector3 _shakeOffset;
        private float _shakeRoll;
        private Tween _shakeTween;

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
            {
                return;
            }

            Vector3 basePosition = Vector3.Lerp(
                _cameraTransform.position - _shakeOffset,
                GetTargetPosition(),
                _smoothSpeed * Time.deltaTime);

            _cameraTransform.position = basePosition + _shakeOffset;

            LookAtTarget();

            _cameraTransform.rotation *= Quaternion.Euler(0f, 0f, _shakeRoll);
        }

        private void OnDestroy()
        {
            _shakeTween?.Kill();
        }

        public void Shake(float duration,
                          float positionStrength = 0.3f,
                          float rotationStrength = 5f,
                          int vibrato = 20)
        {
            _shakeTween?.Kill();

            float elapsed = 0f;

            _shakeTween = DOTween
                .To(() => elapsed, x => elapsed = x, duration, duration)
                .OnUpdate(() =>
                {
                    float fade = 1f - Mathf.Clamp01(elapsed / duration);
                    float seed = Time.time * vibrato;

                    _shakeOffset = new Vector3(
                        (Mathf.PerlinNoise(seed, 0f) * 2f - 1f),
                        (Mathf.PerlinNoise(0f, seed) * 2f - 1f),
                        0f) * (positionStrength * fade);

                    _shakeRoll = (Mathf.PerlinNoise(seed * RollNoiseFrequencyMultiplier, RollNoiseCoordinate) * 2f - 1f)
                                 * (rotationStrength * fade);
                })
                .OnComplete(() =>
                {
                    _shakeOffset = Vector3.zero;
                    _shakeRoll = 0f;
                    _shakeTween = null;
                })
                .SetTarget(this);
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

            if (direction.sqrMagnitude > DirectionThresholdSquared)
            {
                _cameraTransform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }
        }
    }
}