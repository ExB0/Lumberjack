using UnityEngine;
using DG.Tweening;

namespace Animations
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class Placeholder : MonoBehaviour
    {
        private const float FillHueDivisor = 3f;
        private const float TintSaturation = 0.8f;
        private const float TintBrightness = 0.95f;

        [SerializeField] private float _minWidth = 0f;

        [SerializeField] private float _maxWidth = 1f;

        [SerializeField] private bool _tintZoneWithProgress;

        private float _currentValue = 0f;
        private float _originalWidth;
        private float _originalHeight;
        private float _maxBarWidth;
        private float _maxValue;
        private float _animStartFill;
        private float _animTargetFill;
        private float _animTargetValue;
        private Tween _currentTween;
        private SpriteRenderer _spriteRenderer;
        private SpriteRenderer _zoneRenderer;

        private void Awake()
        {
            EnsureInitialized();
            UpdateBar(0f);
        }

        private void OnDestroy()
        {
            KillTween();
        }

        public void SetProgress(float current, float max)
        {
            EnsureInitialized();
            KillTween();

            _maxValue = Mathf.Max(0f, max);
            _currentValue = Mathf.Clamp(current, 0f, _maxValue);
            _animTargetValue = _currentValue;

            float fill = _maxValue > 0f ? _currentValue / _maxValue : 0f;
            UpdateBar(fill);
        }

        public void AddAmountSmooth(float amount, float duration)
        {
            EnsureInitialized();

            if (_maxValue <= 0f)
            {
                return;
            }

            float baseValue = (_currentTween != null && _currentTween.IsActive())
                ? _animTargetValue
                : _currentValue;

            float targetValue = Mathf.Clamp(baseValue + amount, 0f, _maxValue);

            AnimateToValue(targetValue, duration);
        }

        private void AnimateToValue(float targetValue, float duration)
        {
            KillTween();

            _animStartFill = _maxValue > 0f ? _currentValue / _maxValue : 0f;
            _animTargetFill = _maxValue > 0f ? targetValue / _maxValue : 0f;
            _animTargetValue = targetValue;

            _currentTween = DOTween.To(() => 
            _animStartFill, fill => 
            UpdateBar(fill), _animTargetFill, duration)
                .OnComplete(OnTweenComplete);
        }

        private void UpdateBar(float fill)
        {
            fill = Mathf.Clamp01(fill);
            float newWidth = Mathf.Lerp(_minWidth, _maxBarWidth, fill);

            if (_spriteRenderer != null)
            {
                _spriteRenderer.size = new Vector2(newWidth, _originalHeight);
            }

            if (_zoneRenderer != null)
            {
                Color tint = Color.HSVToRGB(fill / FillHueDivisor, TintSaturation, TintBrightness);
                tint.a = _zoneRenderer.color.a;
                _zoneRenderer.color = tint;
                tint.a = _spriteRenderer.color.a;
                _spriteRenderer.color = tint;
            }

            _currentValue = fill * _maxValue;
        }

        private void EnsureInitialized()
        {
            if (_spriteRenderer != null)
            {
                return;
            }

            _spriteRenderer = GetComponent<SpriteRenderer>();
            _spriteRenderer.drawMode = SpriteDrawMode.Sliced;

            if (_tintZoneWithProgress && transform.parent != null)
            {
                _zoneRenderer = transform.parent.GetComponent<SpriteRenderer>();
            }

            _originalWidth = _spriteRenderer.size.x;
            _originalHeight = _spriteRenderer.size.y;
            _maxBarWidth = _originalWidth * _maxWidth;
        }

        private void KillTween()
        {
            if (_currentTween != null && _currentTween.IsActive())
            {
                _currentTween.Kill();
                _currentTween = null;
            }
        }

        private void OnTweenComplete()
        {
            _currentValue = _animTargetValue;
            UpdateBar(_animTargetFill);
            _currentTween = null;
        }
    }
}
