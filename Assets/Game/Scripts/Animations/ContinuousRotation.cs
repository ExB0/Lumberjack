using DG.Tweening;
using UnityEngine;

namespace Animations
{
    public sealed class ContinuousRotation : MonoBehaviour
    {
        private const float MinimumDuration = 0.01f;

        [SerializeField] private Vector3 _rotationPerLoop =
            new(0f, 0f, 360f);

        [SerializeField, Min(MinimumDuration)]
        private float _duration = 4f;

        private Tween _rotationTween;

        private void OnEnable()
        {
            Play();
        }

        private void OnDisable()
        {
            Stop();
        }

        public void Stop()
        {
            _rotationTween?.Kill();
            _rotationTween = null;
        }

        public void Play()
        {
            Stop();

            _rotationTween = transform
                .DOLocalRotate(
                    _rotationPerLoop,
                    Mathf.Max(MinimumDuration, _duration),
                    RotateMode.LocalAxisAdd)
                .SetEase(Ease.Linear)
                .SetLoops(-1)
                .SetRecyclable(false);
        }

        public void TurnOff()
        {
            gameObject.SetActive(false);
        }

        public void TurnOn()
        {
            gameObject.SetActive(true);
        }
    }
}