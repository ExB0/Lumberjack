using System;
using DG.Tweening;
using Effects;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace GameResources
{
    [MovedFrom("Trees")]
    public class TreeVisual : MonoBehaviour, IResourceVisual
    {
        [Header("Hit Shake")]
        [SerializeField]
        private float _shakeAngle = 8f;
        [SerializeField]
        private float _shakeDuration = 0.15f;

        [Header("Fall")]
        [SerializeField]
        private float _fallAngle = 90f;
        [SerializeField]
        private float _fallDuration = 0.6f;

        [Header("Destroy Delay")]
        [SerializeField]
        private float _destroyDelay = 0.3f;

        private Quaternion _startLocalRotation;
        private Tween _shakeTween;
        private Sequence _fallSequence;
        private ParticleSpawner _hitParticlesSpawner;
        private bool _isDestroying;

        private void Awake()
        {
            _startLocalRotation = transform.localRotation;
            _hitParticlesSpawner = GetComponentInChildren<ParticleSpawner>();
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

            _shakeTween?.Kill();
            transform.localRotation = _startLocalRotation;

            _shakeTween = DOVirtual
                              .Float(0f, 1f, Mathf.Max(0.01f, _shakeDuration),
                                     progress =>
                                     {
                                         float angle =
                                             Mathf.Sin(progress * Mathf.PI * 2f) * _shakeAngle;

                                         transform.localRotation =
                                             _startLocalRotation * Quaternion.Euler(0f, 0f, angle);
                                     })
                              .SetEase(Ease.Linear)
                              .SetRecyclable(false)
                              .OnComplete(() => transform.localRotation = _startLocalRotation);

            if (_hitParticlesSpawner != null)
                _hitParticlesSpawner.Play(transform.position);
        }

        public void PlayDestroy(Action onComplete)
        {
            if (_isDestroying)
                return;

            _isDestroying = true;
            _shakeTween?.Kill();
            _shakeTween = null;

            Vector2 circle = UnityEngine.Random.insideUnitCircle;
            Vector3 direction = new(circle.x, 0f, circle.y);

            if (direction.sqrMagnitude < 0.001f)
                direction = Vector3.forward;

            Vector3 axis = Vector3.Cross(Vector3.up, direction.normalized);
            Quaternion from = transform.localRotation;
            Quaternion to = from * Quaternion.AngleAxis(_fallAngle, axis);

            _fallSequence = DOTween.Sequence();
            _fallSequence.SetRecyclable(false);

            _fallSequence.Append(DOVirtual
                                     .Float(0f, 1f, Mathf.Max(0.01f, _fallDuration),
                                            progress => transform.localRotation =
                                                Quaternion.Slerp(from, to, progress))
                                     .SetEase(Ease.OutBounce));

            _fallSequence.AppendInterval(Mathf.Max(0f, _destroyDelay));
            _fallSequence.OnComplete(() => onComplete?.Invoke());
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
