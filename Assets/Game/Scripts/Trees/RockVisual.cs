using DG.Tweening;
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

        [Header("Destroy")]
        [SerializeField] private ParticleSystem _destroyParticles;

        private Transform _transform;

        private void Awake()
        {
            _transform = transform;

            _destroyParticles = Instantiate(_destroyParticles, transform, transform);
        }

        public void PlayHit()
        {
            _transform.DOShakePosition(_shakeDuration, _shakeStrength, _shakeVibrato);
        }

        public void PlayDestroy(Action onComplete)
        {
            if (_destroyParticles != null)
                _destroyParticles.Play();

            _transform.DOScale(Vector3.zero, 0.3f).SetEase(Ease.InBack)
                .OnComplete(() => 
                onComplete?.Invoke());
        }
    }
}