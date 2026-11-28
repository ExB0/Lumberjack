using System;
using UnityEngine;

namespace Weather
{
    [DisallowMultipleComponent]
    public sealed class BiomeAmbientParticles : MonoBehaviour
    {
        [Serializable]
        private struct Layer
        {
            public ParticleSystem particles;
            [Min(0f)] public float rate;
        }

        [SerializeField] private Transform _target;
        [SerializeField] private Vector2 _center;
        [SerializeField] private Vector2 _radii = new Vector2(30f, 30f);
        [SerializeField, Range(0.1f, 0.5f)] private float _edgeFade = 0.3f;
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

        private void OnEnable() { Clear(); }
        private void OnDisable() { Clear(); }

        private void Clear()
        {
            _hasPreviousPosition = false;
            if (_layers == null)
            {
                return;
            }
            foreach (var layer in _layers)
            {
                if (!layer.particles)
                {
                    continue;
                }
                var emission = layer.particles.emission;
                emission.rateOverTime = 0f;
                layer.particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void LateUpdate()
        {
            if (!_target || _layers == null)
            {
                return;
            }
            Vector3 position = _target.position;
            if (_hasPreviousPosition && (position - _previousPosition).sqrMagnitude > 35f * 35f)
            {
                Clear();
            }
            _previousPosition = position;
            _hasPreviousPosition = true;
            transform.position = position;

            Vector2 delta = new Vector2((position.x - _center.x) / Mathf.Max(1f, _radii.x),
                (position.z - _center.y) / Mathf.Max(1f, _radii.y));
            float intensity = 1f - Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(1f - _edgeFade, 1f, delta.magnitude));
            // Slow emission pulses; particles already in flight keep moving naturally.
            float gust = _gusts ? Mathf.Lerp(0.15f, 1f, Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.time * 0.55f), 2f)) : 1f;
            foreach (var layer in _layers)
            {
                if (!layer.particles)
                {
                    continue;
                }
                var emission = layer.particles.emission;
                emission.rateOverTime = layer.rate * intensity * gust;
                if (intensity > 0f && !layer.particles.isPlaying)
                {
                    layer.particles.Play(false);
                }
                else if (intensity <= 0f && layer.particles.IsAlive(false))
                    layer.particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
