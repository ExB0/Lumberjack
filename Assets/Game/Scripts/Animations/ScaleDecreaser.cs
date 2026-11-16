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
            // Если стартовый масштаб забыли указать в инспекторе, берем текущий
            if (_startScale <= 0)
                _startScale = transform.localScale.x;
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
                Debug.Log($"Достигнут целевой масштаб: {transform.localScale.x}");
            }
        }

        public void ResetScale()
        {
            // Используем transform напрямую, чтобы избежать ошибки, если Awake еще не прошел
            transform.localScale = Vector3.one * _startScale;
            _isTargetReached = false;
            Debug.Log("[ScaleDecreaser] Камень восстановлен.");
        }
    }
}