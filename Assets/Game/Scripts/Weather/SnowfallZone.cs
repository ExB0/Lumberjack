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
            if (_target != null && _particles != null)
            {
                return;
            }

            Debug.LogError("SnowfallZone requires a target and a Particle System.", this);
            enabled = false;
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
            // Teleports must not leave a distant trail, or carry snow to another island.
            if (_hasPreviousTarget && (position - _previousTarget).sqrMagnitude > TeleportDistance * TeleportDistance)
            {
                _particles.Clear(false);
            }

            _previousTarget = position;
            _hasPreviousTarget = true;
            transform.position = position + Vector3.up * _heightAbovePlayer;

            Vector2 delta = new Vector2(
                (position.x - _biomeCenter.x) / Mathf.Max(1f, _biomeRadii.x),
                (position.z - _biomeCenter.y) / Mathf.Max(1f, _biomeRadii.y));
            float intensity = 1f - Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(1f - _edgeFade, OuterFadeRadius, delta.magnitude));

            var emission = _particles.emission;
            emission.rateOverTime = _emissionRate * intensity;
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
