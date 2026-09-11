using System;
using DG.Tweening;
using Effects;
using UnityEngine;

namespace Trees
{
    public class TreeVisual : MonoBehaviour, IResourceVisual
    {
        [Header("Hit Shake")]
        [SerializeField] private float _shakeAngle = 8f;
        [SerializeField] private float _shakeDuration = 0.15f;

        [Header("Fall")]
        [SerializeField] private float _fallAngle = 90f;
        [SerializeField] private float _fallDuration = 0.6f;

        [Header("Destroy Delay")]
        [SerializeField] private float _destroyDelay = 0.3f;

        private Quaternion _startLocalRotation;
        private Transform _transform;
        private Tween _shakeTween;
        private Tween _fallTween;
        private ParticleSpawner _hitParticlesSpawner;

        private void Awake()
        {
            _hitParticlesSpawner = GetComponentInChildren<ParticleSpawner>();

            if (_hitParticlesSpawner == null)
            {
                Debug.LogWarning($"на {name} нет ParticleSpawner");
            }

            _transform = transform;

            _startLocalRotation = _transform.localRotation;
        }

        private void OnDestroy()
        {
            _shakeTween?.Kill();
            _fallTween?.Kill();
        }

        public void PlayHit()
        {
            if (_fallTween != null && _fallTween.IsActive())
                return;

            _shakeTween?.Kill();
            _shakeTween = CreateShakeTween();
            _shakeTween.Play();

            if (_hitParticlesSpawner != null)
                _hitParticlesSpawner.Play(_transform.position);
        }

        public void PlayDestroy(Action onComplete)
        {
            if (_fallTween != null && _fallTween.IsActive())
                return;

            _shakeTween?.Kill();
            _shakeTween = null;

            _fallTween = CreateFallTween(onComplete);
            _fallTween.Play();
        }

        private Tween CreateShakeTween()
        {
            return CreateTween(_shakeDuration, Ease.Linear, progress =>
            _transform.localRotation = _startLocalRotation * Quaternion.Euler(0f, 0f, GetAngele(progress)), () =>
             SetLocalRotation(_startLocalRotation));
        }

        private float GetAngele(float progress)
        {
            return Mathf.Sin(progress * Mathf.PI * 2f) * _shakeAngle;
        }

        private Tween CreateFallTween(Action onComplete)
        {
            Vector3 direction = GetRandomHorizontalDirection();
            Vector3 axis = Vector3.Cross(Vector3.up, direction).normalized;
            Quaternion fromRotation = _transform.localRotation;
            Quaternion toRotation = fromRotation * Quaternion.AngleAxis(_fallAngle, axis);

            return CreateTween(_fallDuration, Ease.OutBounce, progress =>
            _transform.localRotation = Quaternion.Slerp(fromRotation, toRotation, progress), () =>
            FinalizeFall(toRotation, onComplete));
        }

        private void FinalizeFall(Quaternion toRotation, Action onComplete)
        {
            SetLocalRotation(toRotation);

            if (_destroyDelay > 0f)
            {
                DOVirtual.DelayedCall(_destroyDelay, () =>
               onComplete?.Invoke());
            }
            else
            {
                onComplete?.Invoke();
            }
        }

        private void SetLocalRotation(Quaternion localRotation)
        {
            _transform.localRotation = localRotation;
            _fallTween = null;
        }

        private Tween CreateTween(float duration, Ease ease, Action<float> onUpdate, Action onComplete)
        {
            return DOTween.To(() => 0f, value => onUpdate(value), 1f, duration)
                .SetEase(ease)
                .OnComplete(() => onComplete?.Invoke());
        }

        private Vector3 GetRandomHorizontalDirection()
        {
            Vector3 dir = UnityEngine.Random.insideUnitSphere;
            dir.y = 0f;

            if (dir.sqrMagnitude < 0.01f)
                dir = Vector3.forward;

            dir.Normalize();

            return dir;
        }
    }
}