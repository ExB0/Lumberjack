using System;
using DG.Tweening;
using Spawners;
using UnityEngine;

namespace GameResources
{
    public class RockVisual : MonoBehaviour, IResourceVisual
    {
        private const float MinimumShakeDuration = 0.01f;
        private const float PostFracturePause = 0.2f;

        [Header("Shake")]
        [SerializeField] private float _shakeDuration = 0.1f;
        [SerializeField] private float _shakeStrength = 0.2f;
        [SerializeField] private int _shakeVibrato = 10;

        [Header("Fracture")]
        [SerializeField] private GameObject _fracturedPrefab;
        private RockFractureAnimation _fracture;

        private ParticleSpawner _hitParticlesSpawner;
        private ShardSpawner _shardSpawner;
        private Vector3 _startLocalPosition;
        private Quaternion _startLocalRotation;
        private Vector3 _startLocalScale;
        private Tween _hitTween;
        private Tween _destroyTween;
        private bool _isDestroying;

        private void Awake()
        {
            _fracture = new RockFractureAnimation(transform, _fracturedPrefab);
            _startLocalPosition = transform.localPosition;
            _startLocalRotation = transform.localRotation;
            _startLocalScale = transform.localScale;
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
            transform.localPosition = _startLocalPosition;

            _hitTween = transform
                            .DOShakePosition(Mathf.Max(MinimumShakeDuration, _shakeDuration), _shakeStrength,
                                             Mathf.Max(1, _shakeVibrato))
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
            transform.localPosition = _startLocalPosition;

            _destroyTween = _fracture.Play(PostFracturePause, onComplete);
        }

        public void ResetToStart()
        {
            StopTweens();
            _fracture?.Reset();
            _isDestroying = false;
            transform.localPosition = _startLocalPosition;
            transform.localRotation = _startLocalRotation;
            transform.localScale = _startLocalScale;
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
