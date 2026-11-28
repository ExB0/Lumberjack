using UnityEngine;
using DG.Tweening;

namespace Animations
{
    public class LevitationAnimation : MonoBehaviour
    {
        [Header("General")]
        [SerializeField] private bool _playOnEnable = true;
        [SerializeField] private bool _useLocalPosition = true;

        [Header("Sway")]
        [Tooltip("Амплитуда покачивания по Y")]
        [SerializeField] private float _swayHeight = 0.15f;

        [Tooltip("Длительность одного полного цикла вверх-вниз")]
        [SerializeField, Min(0.01f)] private float _swayDuration = 1.6f;

        [SerializeField] private Ease _swayUpEase = Ease.InOutSine;

        [Header("Rotation")]
        [SerializeField] private bool _rotateWhileLevitating = false;

        [Tooltip("Максимальный угол наклона вокруг X и Z")]
        [SerializeField] private float _tiltAngle = 4f;

        [Tooltip("Длительность одного полного цикла наклона")]
        [SerializeField, Min(0.01f)] private float _tiltDuration = 2.2f;

        [SerializeField] private Ease _tiltEase = Ease.InOutSine;

        private Vector3 _startLocalPosition;
        private Vector3 _startWorldPosition;
        private Quaternion _startLocalRotation;
        private Quaternion _startWorldRotation;

        private Tween _swayTween;
        private Tween _tiltTween;

        private void Awake() => CacheStartTransform();

        private void OnEnable()
        {
            if (_playOnEnable)
            {
                Play();
            }
        }

        private void OnDisable() => 
            Stop();

        public void Play()
        {
            Stop();

            CacheStartTransform();
            PlaySway();

            if (_rotateWhileLevitating)
            {
                PlayTilt();
            }
        }

        public void Stop()
        {
            _swayTween?.Kill();
            _tiltTween?.Kill();

            _swayTween = null;
            _tiltTween = null;

            RestoreStartTransform();
        }

        public void ResumeLevitation()
        {
            _swayTween?.Kill();
            _tiltTween?.Kill();

            CacheStartTransform();

            PlaySway();

            if (_rotateWhileLevitating)
            {
                PlayTilt();
            }
        }

        private void PlaySway()
        {
            Vector3 peak = GetStartPosition() + Vector3.up * _swayHeight;

            _swayTween = CreatePositionTween(peak, _swayDuration * 0.5f)
                .SetEase(_swayUpEase)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject);
        }

        private void PlayTilt()
        {
            Quaternion startRotation = GetStartRotation();

            Vector3 tiltEuler = new Vector3(
                Random.Range(-_tiltAngle, _tiltAngle),
                0f,
                Random.Range(-_tiltAngle, _tiltAngle));

            Quaternion tiltRotation = startRotation * Quaternion.Euler(tiltEuler);

            _tiltTween = CreateRotationTween(tiltRotation, _tiltDuration * 0.5f)
                .SetEase(_tiltEase)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject);
        }

        private Tween CreatePositionTween(Vector3 target, float duration)
        {
            if (_useLocalPosition)
            {
                return transform.DOLocalMove(target, duration);
            }

            return transform.DOMove(target, duration);
        }

        private Tween CreateRotationTween(Quaternion target, float duration)
        {
            if (_useLocalPosition)
            {
                return transform.DOLocalRotateQuaternion(target, duration);
            }

            return transform.DORotateQuaternion(target, duration);
        }

        private Vector3 GetStartPosition() =>
            _useLocalPosition ? _startLocalPosition : _startWorldPosition;

        private Quaternion GetStartRotation() =>
            _useLocalPosition ? _startLocalRotation : _startWorldRotation;

        private void CacheStartTransform()
        {
            _startLocalPosition = transform.localPosition;
            _startWorldPosition = transform.position;

            _startLocalRotation = transform.localRotation;
            _startWorldRotation = transform.rotation;
        }

        private void RestoreStartTransform()
        {
            if (_useLocalPosition)
            {
                transform.SetLocalPositionAndRotation(_startLocalPosition, _startLocalRotation);
            }
            else
            {
                transform.SetPositionAndRotation(_startWorldPosition, _startWorldRotation);
            }
        }
    }
}