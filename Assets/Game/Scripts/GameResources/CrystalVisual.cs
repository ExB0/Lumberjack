using System;
using DG.Tweening;
using Spawners;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;

namespace GameResources
{
    [MovedFrom("Trees")]
    public class CrystalVisual : MonoBehaviour, IResourceVisual
    {
        private const float MinimumHitTweenDuration = 0.01f;

        [Header("Hit")]
        [SerializeField]
        private float _hitScalePunch = 0.2f;
        [SerializeField]
        private float _hitDuration = 0.2f;

        [Header("Destroy")]
        [SerializeField, Min(0f), FormerlySerializedAs("_fadeDuration")]
        private float _destroyDelay = 0.15f;

        [Header("Fracture")]
        [SerializeField] private GameObject _fracturedPrefab;
        private RockFractureAnimation _fracture;

        private ParticleSpawner _hitParticlesSpawner;
        private ShardSpawner _shardSpawner;
        private Vector3 _startScale;
        private Vector3 _startLocalPosition;
        private Quaternion _startLocalRotation;
        private Tween _hitTween;
        private Tween _destroyTween;
        private bool _isDestroying;

        private void Awake()
        {
            _fracture = new RockFractureAnimation(transform, _fracturedPrefab);
            _startScale = transform.localScale;
            _startLocalPosition = transform.localPosition;
            _startLocalRotation = transform.localRotation;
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
            {
                return;
            }

            _hitTween?.Kill();
            transform.localScale = _startScale;

            _hitTween =
                transform.DOPunchScale(Vector3.one * _hitScalePunch, Mathf.Max(MinimumHitTweenDuration, _hitDuration))
                    .SetRecyclable(false);

            if (_hitParticlesSpawner != null)
            {
                _hitParticlesSpawner.PlayAttached(transform, transform.localPosition);
            }

            if (_shardSpawner != null)
            {
                _shardSpawner.Play(transform.position);
            }
        }

        public void PlayDestroy(Action onComplete)
        {
            if (_isDestroying)
            {
                return;
            }

            _isDestroying = true;

            _hitTween?.Kill();
            _hitTween = null;
            transform.localScale = _startScale;

            _destroyTween = _fracture.Play(_destroyDelay, onComplete);
        }

        public void ResetToStart()
        {
            StopTweens();
            _fracture?.Reset();
            _isDestroying = false;
            transform.localPosition = _startLocalPosition;
            transform.localRotation = _startLocalRotation;
            transform.localScale = _startScale;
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
