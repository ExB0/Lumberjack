using System;
using UnityEngine;
using DG.Tweening;
using Spawners;

namespace GameResources
{
    public class TreeVisual : MonoBehaviour, IResourceVisual
    {
        private const float SnowEmissionInterval = 0.25f;
        private const int SnowParticlesPerHit = 10;

        private const float MinimumTweenDuration = 0.01f;
        private const float MinimumDirectionSquaredMagnitude = 0.001f;
        private const float FullCircleRadians = Mathf.PI * 2f;

        [Header("Hit Shake")]
        [SerializeField, Min(0f)] private float _shakeAngle = 8f;
        [SerializeField, Min(MinimumTweenDuration)] private float _shakeDuration = 0.15f;

        [Header("Fall")]
        [SerializeField, Min(0f)] private float _fallAngle = 90f;
        [SerializeField, Min(MinimumTweenDuration)] private float _fallDuration = 0.6f;

        [Header("Destroy")]
        [SerializeField, Min(0f)] private float _destroyDelay = 0.3f;
        [SerializeField] GameObject _destroyedVisual;

        [SerializeField] private Vector3 _hitLocalPosition = new Vector3(0f, 3f, 0f);

        [Header("Optional Snow")]
        [SerializeField] private ParticleSpawner _snowParticles;
        [SerializeField] private Vector3 _snowLocalPosition = new Vector3(0f, 3.7f, 0f);
        private float _nextSnowTime;

        private Quaternion _startLocalRotation;
        private Vector3 _startLocalPosition;
        private Vector3 _startLocalScale;
        private Tween _shakeTween;
        private Sequence _fallSequence;
        private ParticleSpawner _hitParticleSpawner;
        private ShardSpawner _shardSpawner;
        private bool _isDestroying;

        private void Awake()
        {
            _startLocalRotation = transform.localRotation;
            _startLocalPosition = transform.localPosition;
            _startLocalScale = transform.localScale;

            _hitParticleSpawner =
                GetComponentInChildren<ParticleSpawner>();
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

            PlaySnow(false);
            StopShakeTween();

            transform.localRotation = _startLocalRotation;

            float duration = Mathf.Max(
                MinimumTweenDuration,
                _shakeDuration);

            _shakeTween = DOVirtual
                .Float(
                    0f,
                    1f,
                    duration,
                    UpdateHitRotation)
                .SetEase(Ease.Linear)
                .SetRecyclable(false)
                .OnComplete(CompleteHitAnimation);

            Vector3 localPosition = _hitLocalPosition;

            if (_hitParticleSpawner != null)
            {
                _hitParticleSpawner.PlayAttached(transform, localPosition);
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
            PlaySnow(true);

            StopShakeTween();

            Quaternion startRotation =
                transform.localRotation;

            Vector3 fallAxis =
                GetRandomFallAxis();

            Quaternion targetRotation =
                startRotation *
                Quaternion.AngleAxis(
                    _fallAngle,
                    fallAxis);

            float fallDuration = Mathf.Max(
                MinimumTweenDuration,
                _fallDuration);

            float destroyDelay =
                Mathf.Max(0f, _destroyDelay);
            _destroyedVisual.SetActive(false);
            _fallSequence = DOTween.Sequence();

            _fallSequence
                .Append(
                    DOVirtual
                        .Float(
                            0f,
                            1f,
                            fallDuration,
                            progress =>
                                UpdateFallRotation(
                                    startRotation,
                                    targetRotation,
                                    progress))
                        .SetEase(Ease.OutBounce))
                .AppendInterval(destroyDelay)
                .SetRecyclable(false)
                .OnComplete(() =>
                    CompleteDestroyAnimation(onComplete));
        }

        public void ResetToStart()
        {
            StopTweens();
            _destroyedVisual.SetActive(true);
            _isDestroying = false;
            _nextSnowTime = 0f;
            transform.localPosition = _startLocalPosition;
            transform.localRotation = _startLocalRotation;
            transform.localScale = _startLocalScale;
        }

        private void PlaySnow(bool falling)
        {
            if (_snowParticles == null || (!falling && Time.time < _nextSnowTime))
            {
                return;
            }
            
            // Bound overlapping bursts; ordinary trees have no snow spawner.
            _nextSnowTime = Time.time + SnowEmissionInterval;
            ParticleSystem particles = _snowParticles.Play(
                transform.TransformPoint(_snowLocalPosition));
            if (falling && particles != null)
            {
                particles.Emit(SnowParticlesPerHit);
            }
        }

        private void UpdateHitRotation(float progress)
        {
            float angle =
                Mathf.Sin(
                    progress * FullCircleRadians) *
                _shakeAngle;

            transform.localRotation =
                _startLocalRotation *
                Quaternion.Euler(
                    0f,
                    0f,
                    angle);
        }

        private void UpdateFallRotation(
            Quaternion startRotation,
            Quaternion targetRotation,
            float progress)
        {
            transform.localRotation =
                Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    progress);
        }

        private void CompleteHitAnimation()
        {
            _shakeTween = null;

            transform.localRotation =
                _startLocalRotation;
        }

        private void CompleteDestroyAnimation(
            Action onComplete)
        {
            _fallSequence = null;

            onComplete?.Invoke();
        }

        private Vector3 GetRandomFallAxis()
        {
            Vector2 randomCircle =
                UnityEngine.Random.insideUnitCircle;

            Vector3 direction = new Vector3(
                randomCircle.x,
                0f,
                randomCircle.y);

            if (direction.sqrMagnitude <
                MinimumDirectionSquaredMagnitude)
            {
                direction = Vector3.forward;
            }

            return Vector3.Cross(
                Vector3.up,
                direction.normalized);
        }

        private void StopShakeTween()
        {
            _shakeTween?.Kill();

            _shakeTween = null;
        }

        private void StopTweens()
        {
            _shakeTween?.Kill();
            _fallSequence?.Kill();

            _shakeTween = null;
            _fallSequence = null;
        }
    }
}
