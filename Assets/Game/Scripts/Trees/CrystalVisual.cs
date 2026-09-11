using DG.Tweening;
using Effects;
using System;
using UnityEngine;

namespace Trees
{
    public class CrystalVisual : MonoBehaviour, IResourceVisual
    {
        [Header("Hit")]
        [SerializeField] private float _hitScalePunch = 0.2f;
        [SerializeField] private float _hitDuration = 0.2f;

        [Header("Destroy")]
        [SerializeField] private float _fadeDuration = 0.5f;

        private Transform _transform;
        private ParticleSpawner _hitParticlesSpawner;

        private void Awake()
        {
            _hitParticlesSpawner = GetComponentInChildren<ParticleSpawner>();
            _transform = transform;

            if (_hitParticlesSpawner == null)
            {
                Debug.LogWarning($"на {name} нет ParticleSpawner");
            }
        }

        public void PlayHit()
        {
            _transform.DOPunchScale(Vector3.one * _hitScalePunch, _hitDuration);

            if (_hitParticlesSpawner != null)
                _hitParticlesSpawner.Play(_transform.position);
        }

        public void PlayDestroy(Action onComplete)
        {
            _transform.DOScale(Vector3.zero, _fadeDuration).SetEase(Ease.InBack)
                .OnComplete(() => onComplete?.Invoke());
        }
    }
}