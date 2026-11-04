using DG.Tweening;
using System;
using UnityEngine;

namespace Animations
{
    public class AppearEffectAnimator : MonoBehaviour
    {
        private const float MinimumDuration = 0.01f;

        [Header("Scale Animation")]
        [SerializeField] private Vector3 _targetScale = Vector3.one;
        [SerializeField, Min(MinimumDuration)] private float _scaleDuration = 0.5f;
        [SerializeField] private Ease _scaleEase = Ease.OutBack;

        [Header("Rotation Animation")]
        [SerializeField] private float _rotationAngle = 360f;
        [SerializeField, Min(MinimumDuration)] private float _rotationDuration = 0.5f;
        [SerializeField] private Ease _rotationEase = Ease.OutQuad;

        [Header("Jump Animation")]
        [SerializeField, Min(0f)] private float _jumpHeight = 2f;
        [SerializeField, Min(MinimumDuration)] private float _jumpDuration = 0.3f;
        [SerializeField, Min(MinimumDuration)] private float _fallDuration = 0.1f;
        [SerializeField] private Ease _jumpEase = Ease.OutQuad;
        [SerializeField] private Ease _fallEase = Ease.InQuad;

        [Header("Initial State")]
        [SerializeField] private Vector3 _initialScale = Vector3.zero;
        [SerializeField] private Vector3 _initialRotation = Vector3.zero;
        [SerializeField] private float _verticalOffset = 1f;

        private Sequence _currentSequence;
        private float _startPositionY;
        private Quaternion _placementRotation = Quaternion.identity;
        private Quaternion _prefabRotation;

        public Quaternion PrefabRotation => _prefabRotation;

        private void Awake()
        {
            _prefabRotation = transform.localRotation;
        }

        public void Play(Vector3 position, Quaternion rotation, Action onComplete)
        {
            StopAnimation();
            ResetToInitialState();

            // Вычисляем итоговый поворот с учетом поворота префаба
            _placementRotation = rotation * _prefabRotation;
            transform.rotation = _placementRotation * Quaternion.Euler(_initialRotation);

            // Позиция с учетом поднятия (offset)
            Vector3 startPosition = position;
            startPosition.y += _verticalOffset;

            transform.position = startPosition;
            _startPositionY = startPosition.y;

            _currentSequence = DOTween.Sequence();

            float jumpUpTargetY = _startPositionY + _jumpHeight;

            _currentSequence
                .Join(CreateScaleTween())
                .Join(CreateRotationTween())
                .Join(CreateMoveYTween(jumpUpTargetY, _jumpDuration, _jumpEase))
                .Append(CreateMoveYTween(_startPositionY, _fallDuration, _fallEase))
                .SetRecyclable(false)
                .OnComplete(() =>
                {
                    onComplete?.Invoke();
                });
        }

        public void StopAnimation()
        {
            if (_currentSequence != null)
            {
                _currentSequence.Kill();
                _currentSequence = null;
            }
        }

        public void ResetToInitialState()
        {
            transform.localScale = _initialScale;
            transform.localRotation = Quaternion.Euler(_initialRotation);
        }

        private Tween CreateMoveYTween(float targetPositionY, float duration, Ease ease)
        {
            float safeDuration = Mathf.Max(MinimumDuration, duration);
            return transform.DOMoveY(targetPositionY, safeDuration).SetEase(ease);
        }

        private Tween CreateScaleTween()
        {
            float duration = Mathf.Max(MinimumDuration, _scaleDuration);
            return transform.DOScale(_targetScale, duration).SetEase(_scaleEase);
        }

        private Tween CreateRotationTween()
        {
            float duration = Mathf.Max(MinimumDuration, _rotationDuration);

            return DOVirtual.Float(0f, 1f, duration, t =>
            {
                Quaternion spin = Quaternion.Euler(0f, _rotationAngle * t, 0f);
                Quaternion initial = Quaternion.Slerp(Quaternion.Euler(_initialRotation), Quaternion.identity, t);
                transform.rotation = _placementRotation * spin * initial;
            }).SetEase(_rotationEase);
        }
    }
}