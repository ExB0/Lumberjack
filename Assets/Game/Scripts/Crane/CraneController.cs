using DG.Tweening;
using System;
using System.Collections;
using UnityEngine;

namespace Movement
{
    public class CraneController : MonoBehaviour
    {
        [Header("Ссылки на объекты")]
        [Tooltip("Объект лебедки/крюка, который будет опускаться вниз")]
        [SerializeField] private Transform _winchTarget;

        [Header("Настройки угла разгрузки")]
        [Tooltip("Угол поворота крана для разгрузки (в градусах)")]
        [SerializeField] private float _unloadingAngle = 180f;

        [Tooltip("Смещение угла, если кран смотрит не туда (например, 90 или -90)")]
        [SerializeField] private float _rotationOffset = 0f;

        [Header("Настройки движения")]
        [SerializeField] private float _rotationDuration = 2f;
        [SerializeField] private float _winchDuration = 1.5f;

        [Header("Настройки глубины лебедки")]
        [Tooltip("Высота опускания лебедки для погрузки (локальная координата Y)")]
        [SerializeField] private float _loadingWinchY = -2f;

        [Tooltip("Высота опускания лебедки для разгрузки (локальная координата Y)")]
        [SerializeField] private float _unloadingWinchY = -2.5f;
        [SerializeField] private float _unloadingY = -2.5f;

        [Header("Тайминги процессов")]
        [SerializeField] private float _loadTime = 2f;
        [SerializeField] private float _unloadTime = 2f;

        private Vector3 _initialWinchPosition;
        private Quaternion _initialCraneRotation;
        private Sequence _craneSequence;
        private bool _isPaused = false;

        public event Action OnCraneActionCompleted;
        public event Action OnUnprocessedLoaded;
        public event Action OnUnprocessedUnloaded;
        public event Action OnProcessedLoaded;
        public event Action OnProcessedUnloaded;
        public event Action<float, float> OnWinchMoving;

        private void Awake()
        {
            if (_winchTarget != null)
                _initialWinchPosition = _winchTarget.localPosition;

            _initialCraneRotation = transform.rotation;
        }

        private void Start()
        {
            StartCoroutine(WorkCycleRoutine());
        }

        public void RemoveFinishedStone()
        {
            StartCoroutine(AlternativeWorkCycleRoutine());
        }

        public void PauseWork()
        {
            _isPaused = true;
        }

        public void ResumeWork()
        {
            if (!_isPaused) return;

            _isPaused = false;

            StopAllCoroutines();
            _craneSequence?.Kill();

            StartCoroutine(WorkCycleRoutine());
        }

        private IEnumerator WorkCycleRoutine()
        {
            yield return new WaitUntil(() => !_isPaused); // Ждем снятия паузы

            yield return LowerWinch(_loadingWinchY).WaitForCompletion();
            OnUnprocessedLoaded?.Invoke();

            yield return new WaitForSeconds(_loadTime);

            yield return RaiseWinch().WaitForCompletion();

            yield return MoveCraneToAngle(_unloadingAngle).WaitForCompletion();
            OnCraneActionCompleted?.Invoke();
            yield return new WaitForSeconds(_unloadTime);
            OnUnprocessedUnloaded?.Invoke();

            yield return RaiseWinch().WaitForCompletion();

            yield return ReturnToStart().WaitForCompletion();
        }

        private IEnumerator AlternativeWorkCycleRoutine()
        {
            yield return new WaitUntil(() => !_isPaused); // Ждем снятия паузы

            yield return MoveCraneToAngle(_unloadingAngle).WaitForCompletion();

            yield return new WaitForSeconds(_loadTime);
            OnProcessedLoaded?.Invoke();

            yield return RaiseWinch().WaitForCompletion();

            float nextAngle = _unloadingAngle * 2;

            yield return RotateToAngle(nextAngle).WaitForCompletion();

            yield return LowerWinch(_unloadingY).WaitForCompletion();

            yield return new WaitForSeconds(_unloadTime);
            OnProcessedUnloaded?.Invoke();

            yield return RaiseWinch().WaitForCompletion();

            yield return ReturnToStart().WaitForCompletion();
        }

        public Sequence ReturnToStart()
        {
            _craneSequence?.Kill();
            _craneSequence = DOTween.Sequence();
            _craneSequence.Append(transform.DORotateQuaternion(_initialCraneRotation, _rotationDuration).SetEase(Ease.InOutQuad));
            return _craneSequence;
        }

        public Sequence MoveCraneToAngle(float targetAngle)
        {
            _craneSequence?.Kill();
            _craneSequence = DOTween.Sequence();
            _craneSequence.Append(CreateRotateTweenAngle(targetAngle));
            _craneSequence.Append(CreateLowerTween(_unloadingWinchY));
            return _craneSequence;
        }

        public Sequence RotateToAngle(float targetAngle)
        {
            _craneSequence?.Kill();
            _craneSequence = DOTween.Sequence();
            _craneSequence.Append(CreateRotateTweenAngle(targetAngle));
            return _craneSequence;
        }

        public Sequence LowerWinch(float targetY)
        {
            _craneSequence?.Kill();
            _craneSequence = DOTween.Sequence();
            _craneSequence.Append(CreateLowerTween(targetY));
            return _craneSequence;
        }

        public Sequence RaiseWinch()
        {
            _craneSequence?.Kill();
            _craneSequence = DOTween.Sequence();
            _craneSequence.Append(CreateRaiseTween());

            return _craneSequence;
        }

        private Tween CreateRotateTweenAngle(float targetAngle)
        {
            float finalAngle = targetAngle + _rotationOffset;

            return transform.DORotate(new Vector3(0, finalAngle, 0), _rotationDuration).SetEase(Ease.InOutQuad);
        }

        private Tween CreateLowerTween(float targetY)
        {
            OnWinchMoving?.Invoke(targetY, _winchDuration);

            return _winchTarget.DOLocalMoveY(targetY, _winchDuration).SetEase(Ease.InOutQuad);
        }

        private Tween CreateRaiseTween()
        {
            OnWinchMoving?.Invoke(_initialWinchPosition.y, _winchDuration);

            return _winchTarget.DOLocalMoveY(_initialWinchPosition.y, _winchDuration).SetEase(Ease.InOutQuad);
        }
    }
}