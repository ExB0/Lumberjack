using System;
using UnityEngine;

namespace Animations
{
    public class ScaleDecreaser : MonoBehaviour
    {
        [Header("Настройки уменьшения")]
        [Tooltip("Шаг, на который будет уменьшаться масштаб по всем осям при каждом вызове")]
        [SerializeField] private float _scaleStep = 0.05f;

        [Tooltip("Минимально допустимый масштаб (защита от нулевого или отрицательного значения)")]
        [SerializeField] private float _minScale = 0.1f;

        [Header("Целевой масштаб")]
        [Tooltip("Стартовый масштаб камня")]
        [SerializeField] private float _startScale = 2.5f;

        [Tooltip("Масштаб, при достижении которого сработает событие")]
        [SerializeField] private float _targetScale = 1.35f;

        public event Action OnTargetScaleReached;

        private bool _isTargetReached = false;

        private void Awake()
        {
            if (_startScale <= 0)
            {
                _startScale = transform.localScale.x;
            }
        }

        public void DecreaseScaleOnHit()
        {
            Vector3 newScale = transform.localScale - Vector3.one * _scaleStep;

            newScale.x = Mathf.Max(newScale.x, _minScale);
            newScale.y = Mathf.Max(newScale.y, _minScale);
            newScale.z = Mathf.Max(newScale.z, _minScale);

            transform.localScale = newScale;

            CheckTargetScale();
        }

        public void ChangeScaleOnHit()
        {
            transform.localScale -= Vector3.one * _scaleStep;
            CheckTargetScale();
        }

        private void CheckTargetScale()
        {
            if (!_isTargetReached && transform.localScale.x <= _targetScale)
            {
                _isTargetReached = true;
                OnTargetScaleReached?.Invoke();
            }
        }

        public void ResetScale()
        {
            transform.localScale = Vector3.one * _startScale;
            _isTargetReached = false;
        }
    }
}