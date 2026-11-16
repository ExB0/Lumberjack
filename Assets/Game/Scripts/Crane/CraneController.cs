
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
        [Tooltip("Угол поворота крана для разгрузки")]
        [SerializeField] private float _unloadingAngle = 180f;

        [Tooltip("Смещение угла поворота")]
        [SerializeField] private float _rotationOffset = 0f;

        [Header("Настройки движения")]
        [SerializeField] private float _rotationDuration = 2f;
        [SerializeField] private float _winchDuration = 1.5f;

        [Header("Настройки глубины лебедки")]
        [SerializeField] private float _loadingWinchY = -2f;
        [SerializeField] private float _unloadingWinchY = -2.5f;
        [SerializeField] private float _unloadingY = -2.5f;

        [Header("Тайминги процессов")]
        [SerializeField] private float _loadTime = 2f;
        [SerializeField] private float _unloadTime = 2f;

        private Vector3 _initialWinchPosition;
        private Quaternion _initialCraneRotation;

        private Sequence _craneSequence;
        private Coroutine _activeCoroutine;

        private bool _isPaused = true;
        private bool _pauseRequested;
        private bool _useAlternativeCycle;

        public event Action OnCraneActionCompleted;
        public event Action OnUnprocessedLoaded;
        public event Action OnUnprocessedUnloaded;
        public event Action OnProcessedLoaded;
        public event Action OnProcessedUnloaded;
        public event Action<float, float> OnWinchMoving;

        public bool IsPaused => _isPaused;

        private void Awake()
        {
            if (_winchTarget != null)
                _initialWinchPosition = _winchTarget.localPosition;

            _initialCraneRotation = transform.rotation;
        }

        public void PauseWork()
        {
            if (_isPaused || _pauseRequested)
                return;

            Debug.Log("[Crane] Телега заполнена. Завершаем текущий цикл перед остановкой.");

            _pauseRequested = true;

            if (_activeCoroutine == null)
                CompletePause();
        }

        public void ResumeWork()
        {
            if (_pauseRequested)
            {
                Debug.Log("[Crane] Телега вернулась до завершения цикла. Продолжаем работу.");

                _pauseRequested = false;
                return;
            }

            if (!_isPaused)
            {
                Debug.LogWarning("[Crane] Кран уже работает.");
                return;
            }

            Debug.Log("[Crane] Телега готова. Возобновляем работу.");

            _isPaused = false;

            StartWorkCycle();
        }

        private void CompletePause()
        {
            _pauseRequested = false;
            _isPaused = true;

            Debug.Log("[Crane] Кран остановлен в начальной позиции.");
        }

        private void StartWorkCycle()
        {
            if (_isPaused || _activeCoroutine != null)
                return;

            if (_useAlternativeCycle)
            {
                Debug.Log("[Crane] Запуск альтернативного цикла.");

                _activeCoroutine = StartCoroutine(
                    AlternativeWorkCycleRoutine()
                );
            }
            else
            {
                Debug.Log("[Crane] Запуск обычного цикла.");

                _activeCoroutine = StartCoroutine(
                    WorkCycleRoutine()
                );
            }
        }

        private void StopActiveRoutine()
        {
            if (_activeCoroutine == null)
                return;

            StopCoroutine(_activeCoroutine);
            _activeCoroutine = null;
        }

        public void RemoveFinishedStone()
        {
            if (_isPaused || _pauseRequested)
            {
                Debug.LogWarning("[Crane] Нельзя запустить альтернативный цикл: кран останавливается.");
                return;
            }

            if (_useAlternativeCycle && _activeCoroutine != null)
            {
                Debug.LogWarning("[Crane] Альтернативный цикл уже выполняется.");
                return;
            }

            StopActiveRoutine();

            _craneSequence?.Kill();
            _craneSequence = null;

            _useAlternativeCycle = true;

            Debug.Log("[Crane] Запуск цикла загрузки обработанного камня.");

            _activeCoroutine = StartCoroutine(
                AlternativeWorkCycleRoutine()
            );
        }

        private IEnumerator WorkCycleRoutine()
        {
            Debug.Log("[Crane] Обычный цикл: получение необработанного камня.");

            yield return LowerWinch(_loadingWinchY).WaitForCompletion();

            if (_isPaused)
                yield break;

            OnUnprocessedLoaded?.Invoke();

            yield return new WaitForSeconds(_loadTime);

            yield return RaiseWinch().WaitForCompletion();

            if (_isPaused)
                yield break;

            yield return MoveCraneToAngle(_unloadingAngle).WaitForCompletion();

            if (_isPaused)
                yield break;

            OnCraneActionCompleted?.Invoke();

            yield return new WaitForSeconds(_unloadTime);

            OnUnprocessedUnloaded?.Invoke();

            yield return RaiseWinch().WaitForCompletion();

            yield return ReturnToStart().WaitForCompletion();

            Debug.Log("[Crane] Обычный цикл завершен. Ожидаем обработку камня.");

            _activeCoroutine = null;

            if (_pauseRequested)
                CompletePause();
        }

        private IEnumerator AlternativeWorkCycleRoutine()
        {
            Debug.Log("[Crane] Альтернативный цикл: загрузка обработанного камня.");

            yield return MoveCraneToAngle(_unloadingAngle).WaitForCompletion();

            if (_isPaused)
                yield break;

            yield return new WaitForSeconds(_loadTime);

            if (_isPaused)
                yield break;

            OnProcessedLoaded?.Invoke();

            yield return RaiseWinch().WaitForCompletion();

            if (_isPaused)
                yield break;

            float nextAngle = _unloadingAngle * 2f;

            yield return RotateToAngle(nextAngle).WaitForCompletion();

            if (_isPaused)
                yield break;

            yield return LowerWinch(_unloadingY).WaitForCompletion();

            if (_isPaused)
                yield break;

            yield return new WaitForSeconds(_unloadTime);

            OnProcessedUnloaded?.Invoke();

            yield return RaiseWinch().WaitForCompletion();

            yield return ReturnToStart().WaitForCompletion();

            Debug.Log("[Crane] Альтернативный цикл завершен. Возвращаемся к обычному циклу.");

            _useAlternativeCycle = false;
            _activeCoroutine = null;

            if (_pauseRequested)
            {
                CompletePause();
                yield break;
            }

            StartWorkCycle();
        }

        public Sequence ReturnToStart()
        {
            _craneSequence?.Kill();

            _craneSequence = DOTween.Sequence();

            _craneSequence.Append(
                transform.DORotateQuaternion(
                    _initialCraneRotation,
                    _rotationDuration
                ).SetEase(Ease.InOutQuad)
            );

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

            return transform.DORotate(
                new Vector3(0, finalAngle, 0),
                _rotationDuration
            ).SetEase(Ease.InOutQuad);
        }

        private Tween CreateLowerTween(float targetY)
        {
            OnWinchMoving?.Invoke(targetY, _winchDuration);

            return _winchTarget.DOLocalMoveY(
                targetY,
                _winchDuration
            ).SetEase(Ease.InOutQuad);
        }

        private Tween CreateRaiseTween()
        {
            OnWinchMoving?.Invoke(
                _initialWinchPosition.y,
                _winchDuration
            );

            return _winchTarget.DOLocalMoveY(
                _initialWinchPosition.y,
                _winchDuration
            ).SetEase(Ease.InOutQuad);
        }

        private void OnDestroy()
        {
            _craneSequence?.Kill();
        }
    }
}
