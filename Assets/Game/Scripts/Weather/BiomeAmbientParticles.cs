using System;
using UnityEngine;

namespace Weather
{
    [DisallowMultipleComponent]
    public sealed class BiomeAmbientParticles : MonoBehaviour
    {
        private const float TeleportDistance = 35f;
        private const float MinimumGustMultiplier = 0.15f;
        private const float GustAngularSpeed = 0.55f;
        private const float GustSharpness = 2f;

        [SerializeField] private Transform _target;
        [SerializeField] private Vector2 _center;
        [SerializeField] private Vector2 _radii = new Vector2(30f, 30f);
        [SerializeField]
        [Range(0.1f, 0.5f)]
        private float _edgeFade = 0.3f;
        [SerializeField] private Layer[] _layers;
        [SerializeField] private bool _gusts;

        private Vector3 _previousPosition;
        private bool _hasPreviousPosition;

        private void Awake()
        {
            if (_target == null || _layers == null || _layers.Length == 0)
            {
                Debug.LogError("Biome ambience requires a target and particle layers.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            Clear();
        }

        private void OnDisable()
        {
            Clear();
        }

        private void LateUpdate()
        {
            if (!_target || _layers == null)
            {
                return;
            }

            Vector3 position = _target.position;
            if (_hasPreviousPosition
                && (position - _previousPosition).sqrMagnitude > TeleportDistance * TeleportDistance)
            {
                Clear();
            }

            _previousPosition = position;
            _hasPreviousPosition = true;
            transform.position = position;

            Vector2 delta = new Vector2(
                (position.x - _center.x) / Mathf.Max(1f, _radii.x),
                (position.z - _center.y) / Mathf.Max(1f, _radii.y));
            float intensity = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f - _edgeFade, 1f, delta.magnitude));

            // Slow emission pulses; _particles already in flight keep moving naturally.
            float gust = _gusts
                ? Mathf.Lerp(
                    MinimumGustMultiplier,
                    1f,
                    Mathf.Pow(0.5f + (0.5f * Mathf.Sin(Time.time * GustAngularSpeed)), GustSharpness))
                : 1f;
            foreach (var layer in _layers)
            {
                if (!layer.Particles)
                {
                    continue;
                }

                var emission = layer.Particles.emission;
                emission.rateOverTime = layer.Rate * intensity * gust;
                if (intensity > 0f && !layer.Particles.isPlaying)
                {
                    layer.Particles.Play(false);
                }
                else if (intensity <= 0f && layer.Particles.IsAlive(false))
                {
                    layer.Particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        private void Clear()
        {
            _hasPreviousPosition = false;
            if (_layers == null)
            {
                return;
            }

            foreach (var layer in _layers)
            {
                if (!layer.Particles)
                {
                    continue;
                }

                var emission = layer.Particles.emission;
                emission.rateOverTime = 0f;
                layer.Particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        [Serializable]
        private struct Layer
        {
            [SerializeField] private ParticleSystem _particles;
            [SerializeField]
            [Min(0f)] private float _rate;

            public ParticleSystem Particles => _particles;

            public float Rate => _rate;
        }
    }
}