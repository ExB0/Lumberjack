using System.Collections;
using Spawners;
using UnityEngine;

namespace Paths
{
    [RequireComponent(typeof(FloorFallController))]
    public class FloorFallParticleSpawner : MonoBehaviour
    {
        private const float MinimumParticleScale = 0.8f;
        private const float MaximumParticleScale = 1.2f;
        private const float ParticleCleanupPadding = 0.1f;

        [SerializeField] private Sprinkler _particlePool;
        [SerializeField]
        [Min(1)]
        private int _particlesPerBurst = 3;
        [SerializeField] private bool _randomizeParticlesPerBurst = false;
        [SerializeField]
        [Min(0f)]
        private float _delayBetweenSpawns = 0.05f;
        [SerializeField] private bool _randomYRotation = true;
        [SerializeField]
        [Min(0.1f)]
        private float _maxLifetimeFallback = 5f;

        private FloorFallController _fallController;
        private WaitForSeconds _delayBetweenSpawnsWait;

        public void SpawnBurst(Segment segment)
        {
            int count = _randomizeParticlesPerBurst ? Random.Range(1, _particlesPerBurst + 1) : _particlesPerBurst;

            if (_delayBetweenSpawns <= 0f)
            {
                for (int i = 0; i < count; i++)
                {
                    SpawnSingle(segment);
                }
            }
            else
            {
                StartCoroutine(SpawnWithDelay(segment, count));
            }
        }

        private void Awake()
        {
            _delayBetweenSpawnsWait = new WaitForSeconds(_delayBetweenSpawns);

            _fallController = GetComponent<FloorFallController>();

            if (_particlePool == null)
            {
                Debug.LogError($"{nameof(FloorFallParticleSpawner)}: не назначен ParticlePool.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_fallController != null)
            {
                _fallController.SegmentLanded += OnSegmentLanded;
            }
        }

        private void OnDisable()
        {
            if (_fallController != null)
            {
                _fallController.SegmentLanded -= OnSegmentLanded;
            }
        }

        private IEnumerator SpawnWithDelay(Segment segment, int count)
        {
            for (int i = 0; i < count; i++)
            {
                SpawnSingle(segment);

                if (i < count - 1)
                {
                    yield return _delayBetweenSpawnsWait;
                }
            }
        }

        private void SpawnSingle(Segment segment)
        {
            ParticleSystem particleSystem = _particlePool.Get();

            particleSystem.transform.position = segment.GetParticleSpawnPoint();

            float yRot = _randomYRotation ? Random.Range(0f, 360f) : 0f;
            particleSystem.transform.rotation = Quaternion.Euler(0f, yRot, 0f);

            float scale = Random.Range(MinimumParticleScale, MaximumParticleScale);
            particleSystem.transform.localScale = Vector3.one * scale;

            particleSystem.Clear(true);
            particleSystem.Play(true);

            StartCoroutine(ReturnAfterLifetime(particleSystem));
        }

        private IEnumerator ReturnAfterLifetime(ParticleSystem particleSystem)
        {
            float lifetime = _maxLifetimeFallback;

            if (particleSystem != null)
            {
                var main = particleSystem.main;
                float duration = main.duration;

                float startLifetime = main.startLifetime.mode == ParticleSystemCurveMode.TwoConstants
                    ? main.startLifetime.constantMax
                    : main.startLifetime.constant;

                lifetime = duration + startLifetime + ParticleCleanupPadding;
            }

            yield return new WaitForSeconds(lifetime);

            if (particleSystem != null)
            {
                particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _particlePool.Release(particleSystem);
            }
        }

        private void OnSegmentLanded(Segment segment)
        {
            if (segment == null)
            {
                return;
            }

            SpawnBurst(segment);
        }
    }
}