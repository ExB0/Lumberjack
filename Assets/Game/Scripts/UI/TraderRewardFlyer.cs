using System;
using DG.Tweening;
using UnityEngine;

namespace UI
{
    [RequireComponent(typeof(RectTransform))]
    public class TraderRewardFlyer : MonoBehaviour
    {
        [SerializeField] private float _duration = 0.6f;
        [SerializeField] private float _arcHeight = 100f;
        [SerializeField] private Ease _ease = Ease.InOutQuad;
        [SerializeField] private float _startScale = 0.6f;
        [SerializeField] private float _endScale = 0.9f;

        private RectTransform _rectTransform;
        private Sequence _sequence;

        public RectTransform RectTransform => _rectTransform;

        public void Play(Vector2 startPosition, Vector2 targetPosition, Action onComplete)
        {
            _sequence?.Kill();

            PrepareStartState(startPosition);

            Vector2 middlePosition = GetMiddlePosition(startPosition, targetPosition);

            _sequence = DOTween.Sequence();

            _sequence.Join(CreatePositionTween(startPosition, middlePosition, targetPosition));

            _sequence.Join(CreateScaleTween());

            _sequence.OnComplete(() => onComplete?.Invoke());
        }

        private static float QuadraticBezierWeightStart(float progress)
        {
            float inverse = 1f - progress;

            return inverse * inverse;
        }

        private static float QuadraticBezierWeightMiddle(float progress)
        {
            float inverse = 1f - progress;

            return 2f * inverse * progress;
        }

        private static float QuadraticBezierWeightTarget(float progress)
        {
            return progress * progress;
        }

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        private void OnDisable()
        {
            _sequence?.Kill();
            _sequence = null;
        }

        private void PrepareStartState(Vector2 startPosition)
        {
            _rectTransform.anchoredPosition = startPosition;
            _rectTransform.localScale = Vector3.one * _startScale;
        }

        private Tween CreateScaleTween()
        {
            Tween tween = _rectTransform.DOScale(Vector3.one * _endScale, _duration);
            tween.SetEase(_ease);

            return tween;
        }

        private Tween CreatePositionTween(Vector2 startPosition, Vector2 middlePosition, Vector2 targetPosition)
        {
            Tween tween = DOVirtual.Float(
                0f,
                1f,
                _duration,
                progress =>
                _rectTransform.anchoredPosition = EvaluateQuadraticBezier(
                    startPosition,
                    middlePosition,
                    targetPosition,
                    progress));

            tween.SetEase(_ease);

            return tween;
        }

        private Vector2 GetMiddlePosition(Vector2 startPosition, Vector2 targetPosition)
        {
            Vector2 direction = targetPosition - startPosition;

            return Vector2.Lerp(startPosition, targetPosition, 0.5f) + (GetPerpendicular(direction) * _arcHeight);
        }

        private Vector2 GetPerpendicular(Vector2 direction)
        {
            return new Vector2(-direction.y, direction.x).normalized;
        }

        private Vector2 EvaluateQuadraticBezier(
            Vector2 startPosition,
            Vector2 middlePosition,
            Vector2 targetPosition,
            float progress)
        {
            Vector2 position = (QuadraticBezierWeightStart(progress) * startPosition) +
                (QuadraticBezierWeightMiddle(progress) * middlePosition) +
                (QuadraticBezierWeightTarget(progress) * targetPosition);

            return position;
        }
    }
}