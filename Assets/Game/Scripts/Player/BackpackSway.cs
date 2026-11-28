using DG.Tweening;
using Controller;
using UnityEngine;

namespace Player
{
    public class BackpackSway : MonoBehaviour
    {
        private const float MinimumSwaySpeed = 0.01f;

        [SerializeField] private float _maxAngle = 8f;

        [SerializeField] private float _swaySpeed = 8f;

        [SerializeField] private float _returnDuration = 0.35f;

        [SerializeField] private Ease _returnEase = Ease.OutBack;

        private Vector3 _startLocalPosition;
        private Quaternion _startLocalRotation;
        private Mover _mover;
        private Tween _swayTween;
        private Tween _returnTween;
        private bool _isMoving;

        private void Awake()
        {
            _startLocalPosition = transform.localPosition;
            _startLocalRotation = transform.localRotation;

            _mover = transform.root.GetComponent<Mover>();
        }

        private void OnEnable()
        {
            if (_mover == null)
            {
                return;
            }

            _mover.MovingChanged += OnMovingChanged;
            OnMovingChanged(_mover.IsMoving);
        }

        private void OnDisable()
        {
            if (_mover != null)
            {
                _mover.MovingChanged -= OnMovingChanged;
            }

            StopSway();
            _returnTween?.Kill();
            transform.SetLocalPositionAndRotation(_startLocalPosition, _startLocalRotation);
        }

        private void OnDestroy()
        {
            _swayTween?.Kill();
            _returnTween?.Kill();
        }

        private void StartSway()
        {
            if (_isMoving)
            {
                return;
            }

            _returnTween?.Kill();
            _swayTween?.Kill();
            
            Quaternion targetRotation = _startLocalRotation * Quaternion.Euler(_maxAngle, 0f, 0f);
            float duration = 1f / Mathf.Max(MinimumSwaySpeed, _swaySpeed);

            _swayTween = transform.DOLocalRotateQuaternion(targetRotation, duration)
                .SetEase(Ease.OutSine)
                .SetLink(gameObject);
        }

        private void StopSway()
        {
            _swayTween?.Kill();
            _swayTween = null;
        }

        private void ReturnToStart()
        {
            _returnTween?.Kill();
            _returnTween = DOTween.Sequence()
                .Append(transform.DOLocalMove(_startLocalPosition, _returnDuration).SetEase(_returnEase))
                .Join(transform.DOLocalRotateQuaternion(_startLocalRotation, _returnDuration).SetEase(_returnEase))
                .SetLink(gameObject);
        }

        private void OnMovingChanged(bool isMoving)
        {
            if (isMoving)
            {
                StartSway();
                _isMoving = true;
                return;
            }

            StopSway();
            _isMoving = false;

            if (_mover == null || !_mover.isActiveAndEnabled)
            {
                _returnTween?.Kill();
                _returnTween = null;
                transform.SetLocalPositionAndRotation(_startLocalPosition, _startLocalRotation);
                return;
            }

            ReturnToStart();
        }
    }
}
