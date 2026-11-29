using UnityEngine;

namespace Weather
{
    /// <summary>Small world-space snowfall volume following the player inside one biome.</summary>
    [DisallowMultipleComponent]
    public sealed class SnowfallZone : MonoBehaviour
    {
        private const float TeleportDistance = 35f;
        private const float OuterFadeRadius = 1.05f;

        [SerializeField] private Transform _target;
        [SerializeField] private ParticleSystem _particles;
        [SerializeField] private Vector2 _biomeCenter = new Vector2(-44f, 53f);
        [SerializeField] private Vector2 _biomeRadii = new Vector2(36f, 34f);
        [SerializeField, Min(0f)] private float _emissionRate = 48f;
        [SerializeField, Min(1f)] private float _heightAbovePlayer = 12f;
        [SerializeField, Range(0.1f, 0.5f)] private float _edgeFade = 0.25f;

        private Vector3 _previousTarget;
        private bool _hasPreviousTarget;

        private void Awake()
        {
            if (_target == null && _particles == null)
            {
                Debug.LogError("SnowfallZone requires a target and a Particle System.", this);
                enabled = false;

                return;
            }
        }

        private void OnEnable()
        {
            _hasPreviousTarget = false;

            if (_particles == null)
            {
                return;
            }

            var emission = _particles.emission;

            emission.rateOverTime = 0f;

            _particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void LateUpdate()
        {
            if (_target == null || _particles == null)
            {
                return;
            }

            Vector3 position = _target.position;

            UpdateTargetTracking(position);
            UpdateTransform(position);
            UpdateEmission(position);
        }

        private void UpdateTargetTracking(Vector3 position)
        {
            if (_hasPreviousTarget &&
                (position - _previousTarget).sqrMagnitude > TeleportDistance * TeleportDistance)
            {
                _particles.Clear(false);
            }

            _previousTarget = position;
            _hasPreviousTarget = true;
        }

        private void UpdateTransform(Vector3 position)
        {
            transform.position = position + Vector3.up * _heightAbovePlayer;
        }

        private void UpdateEmission(Vector3 position)
        {
            float intensity = CalculateIntensity(position);

            var emission = _particles.emission;
            emission.rateOverTime = _emissionRate * intensity;

            UpdateParticlePlayback(intensity);
        }

        private float CalculateIntensity(Vector3 position)
        {
            Vector2 delta = new Vector2(
                (position.x - _biomeCenter.x) / Mathf.Max(1f, _biomeRadii.x),
                (position.z - _biomeCenter.y) / Mathf.Max(1f, _biomeRadii.y));

            return 1f - Mathf.SmoothStep(
                0f,
                1f,
                Mathf.InverseLerp(1f - _edgeFade, OuterFadeRadius, delta.magnitude));
        }

        private void UpdateParticlePlayback(float intensity)
        {
            if (intensity > 0f)
            {
                if (!_particles.isPlaying)
                {
                    _particles.Play(false);
                }
            }
            else if (_particles.IsAlive(false))
            {
                _particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void OnDisable()
        {
            _hasPreviousTarget = false;

            if (_particles != null)
            {
                _particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}