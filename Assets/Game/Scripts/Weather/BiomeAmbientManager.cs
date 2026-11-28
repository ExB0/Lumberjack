using System;
using System.Collections.Generic;
using UnityEngine;

namespace Weather
{
    [DisallowMultipleComponent]
    public sealed class BiomeAmbientManager : MonoBehaviour
    {
        private const float GustAngularSpeed = 0.55f;
        private const float MinimumGustMultiplier = 0.15f;
        private const float GustSharpness = 2f;
        private const float IntensityChangePerSecond = 2f;

        private const float IntensityEpsilon = 0.01f;

        [Header("References")]
        [SerializeField] private Transform _target;
        [Header("Settings")]
        [SerializeField] private bool _gusts = true;
        [SerializeField] private float _teleportThreshold = 35f;
        [Tooltip("Радиус плавного затухания частиц за пределами коллайдера")]
        [SerializeField] private float _fadeDistance = 10f;

        private BiomeType _currentBiomeType = BiomeType.None;
        private List<BiomeAmbientData> _biomes;
        private Vector3 _previousPosition;
        private float[] _currentIntensities;
        private bool _hasPreviousPosition;
        private bool _isForced;

        public event Action<BiomeType> OnBiomeChanged;

        private void Awake()
        {
            _biomes = new List<BiomeAmbientData>();

            if (_target == null)
            {
                Debug.LogError("BiomeAmbientManager requires a target (Player).", this);
                enabled = false;
                return;
            }

            BiomeAmbientData[] foundBiomes = GetComponentsInChildren<BiomeAmbientData>(true);
            _biomes.AddRange(foundBiomes);

            if (_biomes.Count == 0)
            {
                Debug.LogWarning("Не найдено ни одного объекта с компонентом BiomeAmbientData!");
            }

            _currentIntensities = new float[_biomes.Count];
            ClearAll();
        }

        private void OnEnable() =>
            ClearAll();

        private void OnDisable() =>
            ClearAll();

        public void ForceBiome(BiomeType type)
        {
            _isForced = true;
            SetBiome(type);
        }

        private void SetBiome(BiomeType newType)
        {
            if (_currentBiomeType == newType)
            {
                return;
            }

            _currentBiomeType = newType;

            OnBiomeChanged?.Invoke(_currentBiomeType);
        }

        private void ClearAll()
        {
            _hasPreviousPosition = false;
            _currentBiomeType = BiomeType.None;
            _isForced = false;

            ResetIntensities();

            foreach (var biome in _biomes)
            {
                ForEachLayer(biome, layer =>
                {
                    layer.Particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                });
            }
        }

        private void ResetIntensities()
        {
            if (_currentIntensities == null)
            {
                return;
            }

            for (int i = 0; i < _currentIntensities.Length; i++)
            {
                _currentIntensities[i] = 0f;
            }
        }

        private void LateUpdate()
        {
            if (!_target || _biomes.Count == 0)
            {
                return;
            }

            Vector3 position = _target.position;

            if (IsTeleport(position))
            {
                ClearAll();
            }

            _previousPosition = position;
            _hasPreviousPosition = true;

            float gust = CalculateGust();

            if (!_isForced)
            {
                SetBiome(FindDominantBiome(position));
            }

            UpdateBiomes(position, gust);
        }

        private bool IsTeleport(Vector3 position)
        {
            return _hasPreviousPosition && (position - _previousPosition).sqrMagnitude > _teleportThreshold * _teleportThreshold;
        }

        private float CalculateGust()
        {
            if (!_gusts)
            {
                return 1f;
            }

            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * GustAngularSpeed);

            return Mathf.Lerp(MinimumGustMultiplier, 1f, Mathf.Pow(wave, GustSharpness));
        }
        private BiomeType FindDominantBiome(Vector3 position)
        {
            BiomeType bestBiome = BiomeType.None;
            float minDistance = float.MaxValue;

            for (int i = 0; i < _biomes.Count; i++)
            {
                var biome = _biomes[i];

                if (CalculateIntensity(position, biome.ZoneCollider) <= IntensityEpsilon)
                {
                    continue;
                }

                float dist = Vector3.Distance(position, biome.ZoneCollider.bounds.center);

                if (dist < minDistance)
                {
                    minDistance = dist;
                    bestBiome = biome.Type;
                }
            }

            return bestBiome;
        }

        private void UpdateBiomes(Vector3 position, float gust)
        {
            for (int i = 0; i < _biomes.Count; i++)
            {
                var biome = _biomes[i];

                float targetIntensity = (_isForced && biome.Type != _currentBiomeType)
                    ? 0f
                    : CalculateIntensity(position, biome.ZoneCollider);

                _currentIntensities[i] = Mathf.MoveTowards(_currentIntensities[i], targetIntensity, Time.deltaTime * IntensityChangePerSecond);

                ApplyToBiome(biome, _currentIntensities[i], gust, position);
            }
        }

        private void ApplyToBiome(BiomeAmbientData biome, float intensity, float gust, Vector3 basePosition)
        {
            Vector3 particlePosition = basePosition + new Vector3(0f, biome.HeightOffset, 0f);

            ForEachLayer(biome, layer =>
            {
                layer.SetPositionParticleSystem(particlePosition);
                var emission = layer.Particle.emission;
                emission.rateOverTime = layer.Rate * intensity * gust;

                UpdatePlaybackState(layer.Particle, intensity);
            });
        }

        private static void UpdatePlaybackState(ParticleSystem particles, float intensity)
        {
            bool shouldPlay = intensity > IntensityEpsilon;

            if (shouldPlay && !particles.isPlaying)
            {
                particles.Play(false);
            }
            else if (!shouldPlay && particles.isPlaying)
            {
                particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private static void ForEachLayer(BiomeAmbientData biome, Action<Layer> action)
        {
            if (biome.Layers == null || action == null)
            {
                return;
            }

            foreach (var layer in biome.Layers)
            {
                if (!layer.Particle)
                {
                    continue;
                }

                action(layer);
            }
        }

        private float CalculateIntensity(Vector3 position, Collider col)
        {
            if (col == null)
            {
                return 0f;
            }

            Vector3 closestPoint = col.ClosestPoint(position);
            float distance = Vector3.Distance(position, closestPoint);

            return 1f - Mathf.Clamp01(distance / _fadeDistance);
        }
    }

    public enum BiomeType
    {
        None = 0,
        Tropical = 1,
        Snowy = 2,
        Desert = 3,
        Forest = 4,
        AmberCove = 5
    }
}