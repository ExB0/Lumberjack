using System;
using UnityEngine;

namespace Animations
{
    public class ScaleDecreaser : MonoBehaviour
    {
        [SerializeField] private float _scaleStep = 0.05f;
        [SerializeField] private float _minScale = 0.1f;
        [SerializeField] private float _startScale = 2.5f;
        [SerializeField] private float _targetScale = 1.35f;

        private bool _isTargetReached = false;

        public event Action TargetScaleReached;

        public void DecreaseScaleOnHit()
        {
            Vector3 newScale = transform.localScale - (Vector3.one * _scaleStep);

            newScale.x = Mathf.Max(newScale.x, _minScale);
            newScale.y = Mathf.Max(newScale.y, _minScale);
            newScale.z = Mathf.Max(newScale.z, _minScale);

            transform.localScale = newScale;

            CheckTargetScale();
        }

        public void ResetScale()
        {
            transform.localScale = Vector3.one * _startScale;
            _isTargetReached = false;
        }

        private void Awake()
        {
            if (_startScale <= 0)
            {
                _startScale = transform.localScale.x;
            }
        }

        private void CheckTargetScale()
        {
            if (!_isTargetReached && transform.localScale.x <= _targetScale)
            {
                _isTargetReached = true;
                TargetScaleReached?.Invoke();
            }
        }
    }
}