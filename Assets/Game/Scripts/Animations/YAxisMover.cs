using System;
using DG.Tweening;
using UnityEngine;

namespace Movement
{
    public class YAxisMover : MonoBehaviour
    {
        [Header("Настройки перемещения")]
        [Tooltip("Целевая локальная координата Z")]
        [SerializeField] private float _targetZ = 0.218f;

        [Tooltip("Целевая локальная координата Y")]
        [SerializeField] private float _targetY = 0.136f;

        [Tooltip("Длительность перемещения по оси Z в секундах")]
        [SerializeField] private float _durationZ = 1f;

        [Tooltip("Длительность перемещения по оси Y в секундах")]
        [SerializeField] private float _durationY = 1f;

        [Tooltip("Тип интерполяции (плавность)")]
        [SerializeField] private Ease _easeType = Ease.InOutQuad;

        public event Action MovementCompleted;

        private Vector3 _initialLocalPosition;
        private Sequence _moveSequence;

        private void Awake()
        {
            _initialLocalPosition = transform.localPosition;
        }

        public void StartMovement()
        {
            _moveSequence?.Kill();

            _moveSequence = DOTween.Sequence();

            _moveSequence.Append(transform.DOLocalMoveZ(_targetZ, _durationZ).SetEase(_easeType));

            _moveSequence.Append(transform.DOLocalMoveY(_targetY, _durationY).SetEase(_easeType));

            _moveSequence.OnComplete(() =>
            {
                MovementCompleted?.Invoke();
            });
        }

        public void ResetPosition()
        {
            _moveSequence?.Kill();

            transform.localPosition = _initialLocalPosition;
        }
    }
}