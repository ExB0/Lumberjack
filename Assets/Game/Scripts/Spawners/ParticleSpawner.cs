using System.Collections;
using System.Collections.Generic;

using UnityEngine;

namespace Spawners
{
    public class ParticleSpawner : MonoBehaviour
    {
        private const float ParticleCheckInterval = 0.1f;
        private const int MinimumPoolSize = 1;

        private readonly HashSet<ParticleSystem> ActiveParticles = new();

        [Header("Particle")]
        [SerializeField] private ParticleSystem _prefab;

        [Header("Pool")]
        [SerializeField, Min(MinimumPoolSize)] private int _initialSize = 8;
        [SerializeField, Min(MinimumPoolSize)] private int _maxSize = 32;

        private ParticlePool _pool;
        private WaitForSeconds _particleCheckWait;

        private void Awake()
        {
            if (_prefab == null)
            {
                Debug.LogError(
                    "ParticleSpawner: Particle prefab is not assigned.",
                    this);

                enabled = false;
                return;
            }

            int initialSize = Mathf.Max(
                MinimumPoolSize,
                _initialSize);

            int maxSize = Mathf.Max(
                initialSize,
                _maxSize);

            _pool = new ParticlePool(
                _prefab,
                transform,
                initialSize,
                maxSize);

            _particleCheckWait =
                new WaitForSeconds(ParticleCheckInterval);
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            ReturnAllParticles();
        }

        private void OnDestroy()
        {
            StopAllCoroutines();

            _pool?.Clear();
            _pool = null;

            ActiveParticles.Clear();
        }

        public ParticleSystem Play(Vector3 position)
        {
            return Play(
                position,
                Quaternion.identity);
        }

        public ParticleSystem PlayAttached(
            Transform parent,
            Vector3 localPosition)
        {
            if (!CanPlay() || parent == null)
            {
                return null;
            }

            ParticleSystem particle =
                GetParticle();

            if (particle == null)
            {
                return null;
            }

            particle.transform.SetParent(
                parent,
                false);

            particle.transform.localPosition =
                localPosition;

            particle.transform.localRotation =
                Quaternion.identity;

            StartParticle(particle);

            return particle;
        }

        private ParticleSystem Play(
            Vector3 position,
            Quaternion rotation)
        {
            if (!CanPlay())
            {
                return null;
            }

            ParticleSystem particle =
                GetParticle();

            if (particle == null)
            {
                return null;
            }

            particle.transform.SetParent(
                transform,
                false);

            particle.transform.SetPositionAndRotation(
                position,
                rotation);

            StartParticle(particle);

            return particle;
        }

        private ParticleSystem GetParticle()
        {
            ParticleSystem particle =
                _pool.Get();

            if (particle == null)
            {
                return null;
            }

            ActiveParticles.Add(particle);

            return particle;
        }

        private void StartParticle(
            ParticleSystem particle)
        {
            particle.Play(true);

            StartCoroutine(
                ReturnWhenFinishedRoutine(particle));
        }

        private IEnumerator ReturnWhenFinishedRoutine(
            ParticleSystem particle)
        {
            while (particle != null &&
                   particle.gameObject.activeInHierarchy &&
                   particle.IsAlive(true))
            {
                yield return _particleCheckWait;
            }

            if (particle != null)
            {
                ReleaseParticle(particle);
            }
        }

        private void ReleaseParticle(
            ParticleSystem particle)
        {
            if (particle == null ||
                _pool == null ||
                !ActiveParticles.Remove(particle))
            {
                return;
            }

            particle.transform.SetParent(
                transform,
                false);

            _pool.Release(particle);
        }

        private void ReturnAllParticles()
        {
            if (_pool == null)
            {
                ActiveParticles.Clear();
                return;
            }

            foreach (ParticleSystem particle in ActiveParticles)
            {
                if (particle == null)
                {
                    continue;
                }

                particle.transform.SetParent(
                    transform,
                    false);

                _pool.Release(particle);
            }

            ActiveParticles.Clear();
        }

        private bool CanPlay()
        {
            return isActiveAndEnabled &&
                   _pool != null;
        }
    }
}