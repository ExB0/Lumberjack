using UnityEngine;

namespace Butterfly
{
    public class ButterflyFlight : MonoBehaviour
    {
        private const float NoiseSeedRange = 1000f;
        private const float OrbitRadiusFraction = 0.55f;
        private const float MinimumOrbitRadius = 0.1f;
        private const float HorizontalDriftFrequencyX = 0.37f;
        private const float HorizontalDriftFrequencyZ = 0.29f;
        private const float HorizontalDriftAmplitudeFraction = 0.08f;
        private const float MaximumFloatRadiusFraction = 0.22f;
        private const float VerticalBobFrequency = 0.43f;
        private const float VerticalBobAmplitudeFraction = 0.04f;
        private const float MinimumFacingDirectionSquared = 0.000001f;

        [SerializeField] private Transform _zoneCenter;
        [SerializeField] private float _flightRadius = 3f;
        [SerializeField] private float _flightSpeed = 1.5f;
        [SerializeField] private float _verticalLoops = 2f;
        [SerializeField] private float _rotationSpeed = 4f;
        [SerializeField] private float _floatAmplitude = 0.5f;
        [SerializeField] private float _trajectoryChangeSpeed = 0.2f;
        [SerializeField] private Vector3 _modelForwardOffset = Vector3.zero;
        [Range(0.1f, 0.9f)][SerializeField] private float _minRadiusMultiplier = 0.35f;
        [Range(0.1f, 0.9f)][SerializeField] private float _maxRadiusMultiplier = 0.7f;

        private float _phase;
        private float _noiseOffset;
        private float _verticalOffset;

        private Vector3 _previousPosition;
        private bool _initialized;

        private void Start()
        {
            if (_zoneCenter == null)
            {
                _zoneCenter = transform;
            }

            _phase = Random.Range(0f, Mathf.PI * 2f);
            _noiseOffset = Random.Range(0f, NoiseSeedRange);
            _verticalOffset = Random.Range(0f, Mathf.PI * 2f);

            _previousPosition = transform.position;
            _initialized = true;
        }

        private void Update()
        {
            if (!_initialized)
            {
                return;
            }

            MoveButterfly();
            RotateButterfly();
        }

        private void MoveButterfly()
        {
            float radius = _flightRadius * OrbitRadiusFraction;

            _phase += _flightSpeed / Mathf.Max(radius, MinimumOrbitRadius) * Time.deltaTime;

            float noise = Mathf.PerlinNoise(
                _noiseOffset,
                Time.time * _trajectoryChangeSpeed
            );

            float currentRadius = _flightRadius * Mathf.Lerp(
                _minRadiusMultiplier,
                _maxRadiusMultiplier,
                noise
            );

            float angle = _phase;

            float driftX = Mathf.Sin(
                _phase * HorizontalDriftFrequencyX + _verticalOffset
            ) * _flightRadius * HorizontalDriftAmplitudeFraction;

            float driftZ = Mathf.Cos(
                _phase * HorizontalDriftFrequencyZ + _verticalOffset
            ) * _flightRadius * HorizontalDriftAmplitudeFraction;

            float x = Mathf.Cos(angle) * currentRadius + driftX;
            float z = Mathf.Sin(angle) * currentRadius + driftZ;

            float height = Mathf.Sin(
                _phase * _verticalLoops + _verticalOffset
            ) * Mathf.Min(_floatAmplitude, _flightRadius * MaximumFloatRadiusFraction);

            height += Mathf.Sin(_phase * VerticalBobFrequency) * _flightRadius * VerticalBobAmplitudeFraction;

            Vector3 targetPosition = _zoneCenter.position + new Vector3(
                x,
                height,
                z
            );

            transform.position = targetPosition;
        }

        private void RotateButterfly()
        {
            Vector3 direction = transform.position - _previousPosition;

            _previousPosition = transform.position;

            if (direction.sqrMagnitude < MinimumFacingDirectionSquared)
            {
                return;
            }

            Quaternion targetRotation =
                Quaternion.LookRotation(direction.normalized, Vector3.up) *
                Quaternion.Euler(_modelForwardOffset);

            float rotationFactor = 1f - Mathf.Exp(
                -_rotationSpeed * Time.deltaTime
            );

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationFactor
            );
        }

        private void OnDrawGizmosSelected()
        {
            if (_zoneCenter == null)
            {
                return;
            }

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(_zoneCenter.position, _flightRadius);
        }
    }
}
