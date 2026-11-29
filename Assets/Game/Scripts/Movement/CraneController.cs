using Audio;
using DG.Tweening;
using System;
using System.Collections;
using UnityEngine;

namespace Movement
{
    public class CraneController : MonoBehaviour
    {
        [SerializeField] private Transform _winchTarget;
        [SerializeField] private Voiceover _voiceoverCrane;
        [SerializeField] private Voiceover _voiceoverWinch;
        [SerializeField] private Voiceover _voiceoverStone;
        [SerializeField] private float _unloadingAngle = 180f;
        [SerializeField] private float _rotationOffset = 0f;
        [SerializeField] private float _rotationDuration = 2f;
        [SerializeField] private float _winchDuration = 1.5f;
        [SerializeField] private float _loadingWinchY = -2f;
        [SerializeField] private float _unloadingWinchY = -2.5f;
        [SerializeField] private float _unloadingY = -2.5f;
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

        public event Action CraneActionCompleted;
        public event Action UnprocessedLoaded;
        public event Action UnprocessedUnloaded;
        public event Action ProcessedLoaded;
        public event Action ProcessedUnloaded;
        public event Action<float, float> WinchMoving;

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

        private void OnDestroy()
        {
            _craneSequence?.Kill();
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

        private IEnumerator WorkCycleRoutine()
        {
            yield return LowerWinchStep(_loadingWinchY);

            if (_isPaused)
            {
                yield break;
            }

            UnprocessedLoaded?.Invoke();

            yield return _loadTimeWait;

            yield return RaiseWinchStep();

            if (_isPaused)
            {
                yield break;
            }

            yield return MoveToUnloadingStep();

            PlayVoiceover(_voiceoverStone);

            if (_isPaused)
            {
                yield break;
            }

            CraneActionCompleted?.Invoke();
            UnprocessedUnloaded?.Invoke();

            yield return _unloadTimeWait;

            yield return RaiseWinchStep();
            yield return ReturnToStartStep();

            _activeCoroutine = null;

            if (_pauseRequested)
            {
                CompletePause();
            }
        }

        private IEnumerator AlternativeWorkCycleRoutine()
        {
            yield return MoveToUnloadingStep();

            if (_isPaused)
            {
                yield break;
            }

            yield return _loadTimeWait;

            if (_isPaused)
            {
                yield break;
            }

            ProcessedLoaded?.Invoke();

            yield return RaiseWinchStep();

            if (_isPaused)
            {
                yield break;
            }

            float nextAngle = _unloadingAngle * 2f;

            yield return RotateToAngleStep(nextAngle);

            if (_isPaused)
            {
                yield break;
            }

            yield return LowerWinchStep(_unloadingY);

            PlayVoiceover(_voiceoverStone);

            if (_isPaused)
            {
                yield break;
            }

            yield return _unloadTimeWait;

            ProcessedUnloaded?.Invoke();

            yield return RaiseWinchStep();
            yield return ReturnToStartStep();

            _useAlternativeCycle = false;
            _activeCoroutine = null;

            if (_pauseRequested)
            {
                CompletePause();

                yield break;
            }

            StartWorkCycle();
        }

        private IEnumerator LowerWinchStep(float targetY)
        {
            PlayVoiceover(_voiceoverWinch);

            yield return LowerWinch(targetY).WaitForCompletion();

            StopVoiceover(_voiceoverWinch);
        }

        private IEnumerator RaiseWinchStep()
        {
            PlayVoiceover(_voiceoverWinch);

            yield return RaiseWinch().WaitForCompletion();

            StopVoiceover(_voiceoverWinch);
        }

        private IEnumerator MoveToUnloadingStep()
        {
            PlayVoiceover(_voiceoverCrane);

            yield return MoveCraneToAngle(_unloadingAngle).WaitForCompletion();

            StopVoiceover(_voiceoverCrane);
        }

        private IEnumerator RotateToAngleStep(float targetAngle)
        {
            PlayVoiceover(_voiceoverCrane);

            yield return RotateToAngle(targetAngle).WaitForCompletion();

            StopVoiceover(_voiceoverCrane);
        }

        private IEnumerator ReturnToStartStep()
        {
            PlayVoiceover(_voiceoverCrane);

            yield return ReturnToStart().WaitForCompletion();

            StopVoiceover(_voiceoverCrane);
        }

        private static void PlayVoiceover(Voiceover voiceover)
        {
            if (voiceover != null)
            {
                voiceover.Play();
            }
        }

        private static void StopVoiceover(Voiceover voiceover)
        {
            if (voiceover != null)
            {
                voiceover.Stop();
            }
        }

        private Tween CreateRotateTweenAngle(float targetAngle)
        {
            float finalAngle = targetAngle + _rotationOffset;

            return transform.DORotate(new Vector3(0, finalAngle, 0), _rotationDuration)
                .SetEase(Ease.InOutQuad);
        }

        private Tween CreateLowerTween(float targetY)
        {
            WinchMoving?.Invoke(targetY, _winchDuration);

            return _winchTarget.DOLocalMoveY(targetY, _winchDuration)
                .SetEase(Ease.InOutQuad);
        }

        private Tween CreateRaiseTween()
        {
            WinchMoving?.Invoke(_initialWinchPosition.y, _winchDuration);

            return _winchTarget.DOLocalMoveY(_initialWinchPosition.y, _winchDuration)
                .SetEase(Ease.InOutQuad);
        }
    }
}