using System.Collections;
using UnityEngine;

namespace Player 
{
    public class BackpackHitSway : MonoBehaviour
    {
        private const float PositionTolerance = 0.001f;
        private const float RotationTolerance = 0.1f;

        [SerializeField] private Transform _transform;

        [Header("Rotation (вокруг X)")]
        [Tooltip("Максимальный угол наклона в градусах")]
        [SerializeField] private float _maxAngle = 12f;

        [Header("Position (по X)")]
        [Tooltip("Максимальное смещение по X")]
        [SerializeField] private float _maxOffset = 0.04f;

        [Header("Timing")]
        [Tooltip("Длительность наклона назад (сек)")]
        [SerializeField] private float _tiltBackDuration = 0.15f;

        [Tooltip("Длительность наклона вперёд (сек)")]
        [SerializeField] private float _tiltForwardDuration = 0.2f;

        [Tooltip("Скорость плавного возврата в стартовую позу")]
        [SerializeField] private float _returnSpeed = 8f;

        private Vector3 _startLocalPosition;
        private Quaternion _startLocalRotation;
        private Coroutine _swayCoroutine;

        private void Awake()
        {
            if (_transform == null)
            {
                _transform = transform;
            }

            _startLocalPosition = _transform.localPosition;
            _startLocalRotation = _transform.localRotation;
        }

        public void TiltBack()
        {
            PlayRoutine(TiltTo(-_maxAngle, -_maxOffset, _tiltBackDuration));
        }

        public void TiltForward()
        {
            PlayRoutine(TiltTo(_maxAngle, +_maxOffset, _tiltForwardDuration));
        }

        public void Restore()
        {
            PlayRoutine(ReturnToStart());
        }

        public void PlayHitSway()
        {
            PlayRoutine(FullSwayRoutine());
        }

        private void PlayRoutine(IEnumerator routine)
        {
            if (_transform == null)
            {
                return;
            }

            if (_swayCoroutine != null)
            {
                StopCoroutine(_swayCoroutine);
            }

            _swayCoroutine = StartCoroutine(routine);
        }

        private IEnumerator TiltTo(float angle, float xOffset, float duration)
        {
            _transform.GetLocalPositionAndRotation(out Vector3 startPosition, out Quaternion startRotation);

            Quaternion targetRotation = _startLocalRotation * Quaternion.Euler(angle, 0f, 0f);

            Vector3 targetPosition = _startLocalPosition;
            _startLocalPosition.x += xOffset;

            if (duration <= 0f)
            {
                _transform.SetLocalPositionAndRotation(_startLocalPosition, targetRotation);
                yield break;
            }

            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float progress = Mathf.Clamp01(elapsed / duration);
                float easedProgress = 1f - (1f - progress) * (1f - progress);

                _transform.SetLocalPositionAndRotation(
                    Vector3.Lerp(startPosition, _startLocalPosition, easedProgress),
                    Quaternion.Slerp(startRotation, targetRotation, easedProgress));

                yield return null;
            }

            _transform.SetLocalPositionAndRotation(_startLocalPosition, targetRotation);
        }

        private IEnumerator FullSwayRoutine()
        {
            yield return TiltTo(-_maxAngle, -_maxOffset, _tiltBackDuration);
            yield return TiltTo(_maxAngle, +_maxOffset, _tiltForwardDuration);
            yield return ReturnToStart();

            _swayCoroutine = null;
        }

        private IEnumerator ReturnToStart()
        {
            while (IsAtStartTransform() == false)
            {
                float progress = 1f - Mathf.Exp(-_returnSpeed * Time.deltaTime);

                _transform.SetLocalPositionAndRotation(
                    Vector3.Lerp(_transform.localPosition, _startLocalPosition, progress),
                    Quaternion.Slerp(_transform.localRotation, _startLocalRotation, progress));

                yield return null;
            }

            _transform.SetLocalPositionAndRotation(_startLocalPosition, _startLocalRotation);
        }

        private bool IsAtStartTransform()
        {
            bool positionOk = Vector3.Distance(_transform.localPosition, _startLocalPosition) <= PositionTolerance;
            bool rotationOk = Quaternion.Angle(_transform.localRotation, _startLocalRotation) <= RotationTolerance;

            return positionOk && rotationOk;
        }
    }
}