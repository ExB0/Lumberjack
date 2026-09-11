using DG.Tweening;
using Effects;
using System;
using UnityEngine;

namespace Trees
{
    public class RockVisual : MonoBehaviour, IResourceVisual
    {
        [Header("Shake")]
        [SerializeField] private float _shakeDuration = 0.1f;
        [SerializeField] private float _shakeStrength = 0.2f;
        [SerializeField] private int _shakeVibrato = 10;

        private ParticleSpawner _hitParticlesSpawner;
        private Transform _transform;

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
            _transform.DOShakePosition(_shakeDuration, _shakeStrength, _shakeVibrato);

            if (_hitParticlesSpawner != null)
                _hitParticlesSpawner.Play(_transform.position);
        }

        public void PlayDestroy(Action onComplete)
        {
            _transform.DOScale(Vector3.zero, 0.3f).SetEase(Ease.InBack)
                .OnComplete(() => onComplete?.Invoke());
        }
    }
}