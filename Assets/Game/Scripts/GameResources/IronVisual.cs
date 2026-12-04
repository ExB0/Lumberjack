using System;
using DG.Tweening;
using Spawners;
using UnityEngine;

namespace GameResources
{
    public sealed class IronVisual : MonoBehaviour, IResourceVisual
    {
        private const float MinimumHitTweenDuration = 0.01f;

        [SerializeField] private float _hitScalePunch = 0.12f;
        [SerializeField] private float _hitDuration = 0.16f;
        [SerializeField] private float _destroyDelay = 0.15f;
        [SerializeField] private GameObject _fracturedPrefab;

        private RockFractureAnimation _fracture;
        private ParticleSpawner _particles;
        private ShardSpawner _shards;
        private Vector3 _position;
        private Quaternion _rotation;
        private Vector3 _scale;
        private Tween _hitTween;
        private Tween _destroyTween;
        private bool _destroying;

        public void PlayHit()
        {
            if (_destroying)
            {
                return;
            }

            _hitTween?.Kill();
            transform.localScale = _scale;
            _hitTween = transform.DOPunchScale(
                Vector3.one * _hitScalePunch,
                Mathf.Max(MinimumHitTweenDuration, _hitDuration)).SetRecyclable(false);
            _particles?.PlayAttached(transform, transform.localPosition);
            _shards?.Play(transform.position);
        }

        public void PlayDestroy(Action onComplete)
        {
            if (_destroying)
            {
                return;
            }

            _destroying = true;
            _hitTween?.Kill();
            _hitTween = null;
            transform.localScale = _scale;
            _destroyTween = _fracture.Play(Mathf.Max(0f, _destroyDelay), onComplete);
        }

        public void ResetToStart()
        {
            StopTweens();
            _fracture?.Reset();
            _destroying = false;
            transform.localPosition = _position;
            transform.localRotation = _rotation;
            transform.localScale = _scale;
        }

        private void Awake()
        {
            _position = transform.localPosition;
            _rotation = transform.localRotation;
            _scale = transform.localScale;
            _fracture = new RockFractureAnimation(transform, _fracturedPrefab);
            _particles = GetComponentInChildren<ParticleSpawner>();
            _shards = GetComponentInChildren<ShardSpawner>();
        }

        private void OnDisable() => StopTweens();

        private void OnDestroy() => StopTweens();

        private void StopTweens()
        {
            _hitTween?.Kill();
            _destroyTween?.Kill();
            _hitTween = null;
            _destroyTween = null;
        }
    }
}