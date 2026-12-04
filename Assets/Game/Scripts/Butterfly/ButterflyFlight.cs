using UnityEngine;

namespace Butterfly
{
    public class ButterflyFlight : MonoBehaviour
    {
        private const float Max = 2;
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

        private static float RandomAngle()
        {
            return Random.Range(0f, Mathf.PI * Max);
        }

        private static bool TryGetFacingDirection(Vector3 delta, out Vector3 facing)
        {
            if (delta.sqrMagnitude < MinimumFacingDirectionSquared)
            {
                facing = Vector3.zero;
                return false;
            }

            facing = delta.normalized;
            return true;
        }

        private void Start()
        {
            if (_zoneCenter == null)
            {
                _zoneCenter = transform;
            }

            InitializeRandomState();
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

        private void OnDrawGizmosSelected()
        {
            if (_zoneCenter == null)
            {
                return;
            }

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(_zoneCenter.position, _flightRadius);
        }

        private void InitializeRandomState()
        {
            _phase = RandomAngle();
            _verticalOffset = RandomAngle();
            _noiseOffset = Random.Range(0f, NoiseSeedRange);
        }

        private void MoveButterfly()
        {
            AdvancePhase();

            float currentRadius = CalculateCurrentRadius();

            Vector3 offset = new(
                (Mathf.Cos(_phase) * currentRadius) + CalculateHorizontalDriftX(),
                CalculateHeight(),
                (Mathf.Sin(_phase) * currentRadius) + CalculateHorizontalDriftZ());

            transform.position = _zoneCenter.position + offset;
        }

        private void AdvancePhase()
        {
            float orbitRadius = _flightRadius * OrbitRadiusFraction;
            float angularSpeed = _flightSpeed / Mathf.Max(orbitRadius, MinimumOrbitRadius);

            _phase += angularSpeed * Time.deltaTime;
        }

        private float CalculateCurrentRadius()
        {
            float noise = Mathf.PerlinNoise(_noiseOffset, Time.time * _trajectoryChangeSpeed);

            return _flightRadius * Mathf.Lerp(_minRadiusMultiplier, _maxRadiusMultiplier, noise);
        }

        private float CalculateHorizontalDriftX()
        {
            return SinWave(HorizontalDriftFrequencyX, _verticalOffset, HorizontalDriftAmplitudeFraction);
        }

        private float CalculateHorizontalDriftZ()
        {
            return CosWave(HorizontalDriftFrequencyZ, _verticalOffset, HorizontalDriftAmplitudeFraction);
        }

        private float CalculateHeight()
        {
            return CalculateLoopHeight() + CalculateVerticalBob();
        }

        private float CalculateLoopHeight()
        {
            float amplitude = Mathf.Min(_floatAmplitude, _flightRadius * MaximumFloatRadiusFraction);

            return Mathf.Sin((_phase * _verticalLoops) + _verticalOffset) * amplitude;
        }

        private float CalculateVerticalBob()
        {
            return SinWave(VerticalBobFrequency, 0f, VerticalBobAmplitudeFraction);
        }

        private void RotateButterfly()
        {
            Vector3 delta = transform.position - _previousPosition;
            _previousPosition = transform.position;

            if (!TryGetFacingDirection(delta, out Vector3 facing))
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(facing, Vector3.up)
                * Quaternion.Euler(_modelForwardOffset);

            float t = 1f - Mathf.Exp(-_rotationSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, t);
        }

        private float SinWave(float frequency, float phaseOffset, float amplitudeFraction)
        {
            return Mathf.Sin((_phase * frequency) + phaseOffset) * _flightRadius * amplitudeFraction;
        }

        private float CosWave(float frequency, float phaseOffset, float amplitudeFraction)
        {
            return Mathf.Cos((_phase * frequency) + phaseOffset) * _flightRadius * amplitudeFraction;
        }
    }
}