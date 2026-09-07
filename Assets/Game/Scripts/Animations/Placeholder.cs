using UnityEngine;
using DG.Tweening;

namespace Animations
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class Placeholder : MonoBehaviour
    {
        [SerializeField] private float _minWidth = 0f;
        [SerializeField] private float _maxWidth = 1f;

        private float _currentValue = 0f;
        private float _originalWidth;
        private float _originalHeight;
        private float _maxValue;
        private float _animStartFill;
        private float _animTargetFill;
        private float _animTargetValue;

        private Tween _currentTween;
        private SpriteRenderer _spriteRenderer;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();

            _spriteRenderer.drawMode = SpriteDrawMode.Sliced;
            _originalWidth = _spriteRenderer.size.x;
            _originalHeight = _spriteRenderer.size.y;

            UpdateBar(0f);
        }

        public void Reset()
        {
            KillTween();

            _currentValue = 0f;

            UpdateBar(0f);
        }

        public void SetMaxValue(float max)
        {
            _maxValue = max;

            if (_currentValue > _maxValue) 
                _currentValue = _maxValue;

            UpdateBar(_currentValue / _maxValue);
        }


        public void AddAmountSmooth(float amount, float duration)
        {
            float targetValue = Mathf.Clamp(_currentValue + amount, 0f, _maxValue);

            AnimateToValue(targetValue, duration);
        }

        private void AnimateToValue(float targetValue, float duration)
        {
            KillTween();

            _animStartFill = _currentValue / _maxValue;
            _animTargetFill = targetValue / _maxValue;
            _animTargetValue = targetValue;

            _currentTween = DOTween.To(GetStartFill, UpdateTween, 1f, duration)
            .OnUpdate(OnTweenUpdate)
            .OnComplete(OnTweenComplete);
        }

        private float GetStartFill() =>
            _animStartFill;

        private void UpdateTween(float progress)
        {
            float fill = Mathf.Lerp(_animStartFill, _animTargetFill, progress);
            
            UpdateBar(fill);
        }

        private void OnTweenUpdate()
        {
            float progress = _currentTween.ElapsedPercentage();

            float currentFill = Mathf.Lerp(_animStartFill, _animTargetFill, progress);

            _currentValue = currentFill * _maxValue;
        }

        private void OnTweenComplete()
        {
            _currentValue = _animTargetValue;
            UpdateBar(_animTargetFill);
            _currentTween = null;
        }

        private void UpdateBar(float fill)
        {
            fill = Mathf.Clamp01(fill);
            float newWidth = Mathf.Lerp(_minWidth, _originalWidth * _maxWidth, fill);

            if (_spriteRenderer != null)
            {
                _spriteRenderer.size = new Vector2(newWidth, _originalHeight);
            }
        }

        private void KillTween()
        {
            if (_currentTween != null && _currentTween.IsActive())
            {
                _currentTween.Kill();
                _currentTween = null;
            }
        }

        private void OnDestroy()
        {
            KillTween();
        }
    }
}