
using Audio;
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
        [SerializeField] private Voiceover _voiceoverCrane;
        [SerializeField] private Voiceover _voiceoverWinch;
        [SerializeField] private Voiceover _voiceoverStone;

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

        private WaitForSeconds _loadTimeWait;
        private WaitForSeconds _unloadTimeWait;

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
            _loadTimeWait = new WaitForSeconds(_loadTime);
            _unloadTimeWait = new WaitForSeconds(_unloadTime);

            if (_winchTarget != null)
            {
                _initialWinchPosition = _winchTarget.localPosition;
            }

            _initialCraneRotation = transform.rotation;
        }

        public void PauseWork()
        {
            if (_isPaused || _pauseRequested)
            {
                return;
            }

            _pauseRequested = true;

            if (_activeCoroutine == null)
            {
                CompletePause();
            }
        }

        public void ResumeWork()
        {
            if (_pauseRequested)
            {
                _pauseRequested = false;
                return;
            }

            if (!_isPaused)
            {
                return;
            }

            _isPaused = false;

            StartWorkCycle();
        }

        private void CompletePause()
        {
            _pauseRequested = false;
            _isPaused = true;
        }

        private void StartWorkCycle()
        {
            if (_isPaused || _activeCoroutine != null)
            {
                return;
            }

            if (_useAlternativeCycle)
            {
                _activeCoroutine = StartCoroutine(AlternativeWorkCycleRoutine());
            }
            else
            {
                _activeCoroutine = StartCoroutine(WorkCycleRoutine());
            }
        }

        private void StopActiveRoutine()
        {
            if (_activeCoroutine == null)
            {
                return;
            }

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

            _activeCoroutine = StartCoroutine(AlternativeWorkCycleRoutine());
        }

        private IEnumerator WorkCycleRoutine()
        {
            if (_voiceoverWinch != null)
            {
                _voiceoverWinch.Play();
            }

            yield return LowerWinch(_loadingWinchY).WaitForCompletion();

            if (_voiceoverWinch != null)
            {
                _voiceoverWinch.Stop();
            }

            if (_isPaused)
            {
                yield break;
            }
            
            OnUnprocessedLoaded?.Invoke();
            
            yield return _loadTimeWait;

            if (_voiceoverWinch != null)
            {
                _voiceoverWinch.Play();
            }

            yield return RaiseWinch().WaitForCompletion();

            if (_voiceoverWinch != null)
            {
                _voiceoverWinch.Stop();
            }

            if (_isPaused)
            {
                yield break;
            }

            if (_voiceoverCrane != null)
            {
                _voiceoverCrane.Play();
            }

            yield return MoveCraneToAngle(_unloadingAngle).WaitForCompletion();

            if (_voiceoverCrane != null)
            {
                _voiceoverCrane.Stop();
            }

            if (_voiceoverStone != null)
            {
                _voiceoverStone.Play();
            }

            if (_isPaused)
            {
                yield break;
            }

            OnCraneActionCompleted?.Invoke();
            OnUnprocessedUnloaded?.Invoke();

            yield return _unloadTimeWait;

            if (_voiceoverWinch != null)
            {
                _voiceoverWinch.Play();
            }

            yield return RaiseWinch().WaitForCompletion();

            if (_voiceoverWinch != null)
            {
                _voiceoverWinch.Stop();
            }

            if (_voiceoverCrane != null)
            {
                _voiceoverCrane.Play();
            }

            yield return ReturnToStart().WaitForCompletion();

            if (_voiceoverCrane != null)
            {
                _voiceoverCrane.Stop();
            }

            _activeCoroutine = null;
            
            if (_pauseRequested)
            {
                CompletePause();
            }
        }

        private IEnumerator AlternativeWorkCycleRoutine()
        {
            if (_voiceoverCrane != null)
            {
                _voiceoverCrane.Play();
            }

            yield return MoveCraneToAngle(_unloadingAngle).WaitForCompletion();

            if (_voiceoverCrane != null)
            {
                _voiceoverCrane.Stop();
            }

            if (_isPaused)
            {
                yield break;
            }

            yield return _loadTimeWait;

            if (_isPaused)
            {
                yield break;
            }

            OnProcessedLoaded?.Invoke();

            if (_voiceoverWinch != null)
            {
                _voiceoverWinch.Play();
            }

            yield return RaiseWinch().WaitForCompletion();

            if (_voiceoverWinch != null)
            {
                _voiceoverWinch.Stop();
            }

            if (_isPaused)
            {
                yield break;
            }

            float nextAngle = _unloadingAngle * 2f;

            if (_voiceoverCrane != null)
            {
                _voiceoverCrane.Play();
            }

            yield return RotateToAngle(nextAngle).WaitForCompletion();

            if (_voiceoverCrane != null)
            {
                _voiceoverCrane.Stop();
            }

            if (_isPaused)
            {
                yield break;
            }

            if (_voiceoverWinch != null)
            {
                _voiceoverWinch.Play();
            }

            yield return LowerWinch(_unloadingY).WaitForCompletion();

            if (_voiceoverWinch != null)
            {
                _voiceoverWinch.Stop();
            }

            if (_voiceoverStone != null)
            {
                _voiceoverStone.Play();
            }

            if (_isPaused)
            {
                yield break;
            }

            yield return _unloadTimeWait;

            OnProcessedUnloaded?.Invoke();

            if (_voiceoverWinch != null)
            {
                _voiceoverWinch.Play();
            }

            yield return RaiseWinch().WaitForCompletion();

            if (_voiceoverWinch != null)
            {
                _voiceoverWinch.Stop();
            }

            if (_voiceoverCrane != null)
            {
                _voiceoverCrane.Play();
            }

            yield return ReturnToStart().WaitForCompletion();

            if (_voiceoverCrane != null)
            {
                _voiceoverCrane.Stop();
            }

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

            _craneSequence.Append(transform.DORotateQuaternion(_initialCraneRotation, _rotationDuration)
                .SetEase(Ease.InOutQuad));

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

            return transform.DORotate(new Vector3(0, finalAngle, 0), _rotationDuration)
                .SetEase(Ease.InOutQuad);
        }

        private Tween CreateLowerTween(float targetY)
        {
            OnWinchMoving?.Invoke(targetY, _winchDuration);

            return _winchTarget.DOLocalMoveY(targetY, _winchDuration)
                .SetEase(Ease.InOutQuad);
        }

        private Tween CreateRaiseTween()
        {
            OnWinchMoving?.Invoke(_initialWinchPosition.y, _winchDuration);

            return _winchTarget.DOLocalMoveY(_initialWinchPosition.y, _winchDuration)
                .SetEase(Ease.InOutQuad);
        }

        private void OnDestroy()
        {
            _craneSequence?.Kill();
        }
    }
}