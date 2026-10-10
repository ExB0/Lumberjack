using System;
using DG.Tweening;
using Spawners;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace GameResources
{
    [MovedFrom("Trees")]
    public class CrystalVisual : MonoBehaviour, IResourceVisual
    {
        [Header("Hit")]
        [SerializeField]
        private float _hitScalePunch = 0.2f;
        [SerializeField]
        private float _hitDuration = 0.2f;

        [Header("Destroy")]
        [SerializeField]
        private float _fadeDuration = 0.5f;

        private ParticleSpawner _hitParticlesSpawner;
        private ShardSpawner _shardSpawner;
        private Vector3 _startScale;
        private Tween _hitTween;
        private Tween _destroyTween;
        private bool _isDestroying;

        private void Awake()
        {
            _startScale = transform.localScale;
            _hitParticlesSpawner = GetComponentInChildren<ParticleSpawner>();
            _shardSpawner = GetComponentInChildren<ShardSpawner>();
        }

        private void OnDisable()
        {
            StopTweens();
        }

        private void OnDestroy()
        {
            StopTweens();
        }

        public void PlayHit()
        {
            if (_isDestroying)
                return;

            _hitTween?.Kill();
            transform.localScale = _startScale;

            _hitTween =
                transform.DOPunchScale(Vector3.one * _hitScalePunch, Mathf.Max(0.01f, _hitDuration))
                    .SetRecyclable(false);

            if (_hitParticlesSpawner != null)
                _hitParticlesSpawner.PlayAttached(transform, transform.localPosition);

            if (_shardSpawner != null)
                _shardSpawner.Play(transform.position);
        }

        public void PlayDestroy(Action onComplete)
        {
            if (_isDestroying)
                return;

            _isDestroying = true;
            //_shardSpawner?.Play(transform.position);
            _hitTween?.Kill();
            _hitTween = null;
            transform.localScale = _startScale;

            _destroyTween = transform.DOScale(Vector3.zero, Mathf.Max(0.01f, _fadeDuration))
                                .SetEase(Ease.InBack)
                                .SetRecyclable(false)
                                .OnComplete(() => onComplete?.Invoke());
        }

        private void StopTweens()
        {
            _hitTween?.Kill();
            _destroyTween?.Kill();
            _hitTween = null;
            _destroyTween = null;
        }
    }
}
