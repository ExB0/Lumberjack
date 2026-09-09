using DG.Tweening;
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
        [SerializeField] private ParticleSystem _burstParticles;

        Transform _transform;

        private void Awake()
        {
            _transform = transform;
        }

        public void PlayHit()
        {
            _transform.DOPunchScale(Vector3.one * _hitScalePunch, _hitDuration);
        }

        public void PlayDestroy(Action onComplete)
        {
            if (_burstParticles != null)
                _burstParticles.Play();

            Sequence seq = DOTween.Sequence();

            seq.Join(_transform.DOScale(Vector3.zero, _fadeDuration).SetEase(Ease.InBack));

            seq.OnComplete(() => 
            onComplete?.Invoke());
        }
    }
}