using DG.Tweening;
using UnityEngine;

namespace Animations
{
    public class PunchScaleOnTarget : MonoBehaviour
    {
        [Header("Pulse")]
        [Tooltip("Во сколько раз увеличить относительно базового масштаба")]
        [SerializeField] private float _scaleFactor = 1.25f;

        [Tooltip("Длительность увеличения")]
        [SerializeField, Min(0.01f)] private float _upDuration = 0.12f;

        [Tooltip("Длительность возврата")]
        [SerializeField, Min(0.01f)] private float _downDuration = 0.18f;

        [SerializeField] private Ease _upEase = Ease.OutQuad;

        [SerializeField] private Ease _downEase = Ease.InQuad;

        private Tween _pulseTween;
        private Transform _transform;
        private Vector3 _baseScale;

        private bool IsPlaying =>
            _pulseTween != null &&
            _pulseTween.IsActive() &&
            _pulseTween.IsPlaying();

        private void Awake()
        {
            _transform = transform;
            _baseScale = transform.localScale;
        }

        private void OnDisable()
        {
            Kill();
        }

        public void Play()
        {
            if (IsPlaying)
            {
                return;
            }

            _pulseTween?.Kill();

            _transform.localScale = _baseScale;

            Vector3 peakScale = _baseScale * _scaleFactor;

            _pulseTween = DOTween.Sequence()
                .Append(_transform.DOScale(peakScale, _upDuration).SetEase(_upEase))
                .Append(_transform.DOScale(_baseScale, _downDuration).SetEase(_downEase))
                .SetLink(gameObject);
        }

        public void Kill()
        {
            _pulseTween?.Kill();
            _pulseTween = null;
        }
    }
}