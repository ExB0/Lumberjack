
using System.Collections;
using DG.Tweening;
using UnityEngine;

namespace NPC
{
    public class NPCIceSkater : MonoBehaviour
    {
        private const int MinimumPathPointCount = 2;
        private const float TurnDurationSpeedFactor = 2f;
        private const float FacingDirectionThresholdSquared = 0.001f;

        [Header("General")]
        [SerializeField] private Animator _animator;
        [SerializeField] private IceSkatingPoint[] _pathPoints;

        [Header("Movement Settings")]
        [Tooltip("Максимальная скорость движения")]
        [SerializeField, Min(0.1f)] private float _maxSpeed = 8f;

        [Tooltip("Время поворота в сторону цели")]
        [SerializeField, Min(0.1f)] private float _turnDuration = 0.8f;

        [Tooltip("Минимальное расстояние до точки прибытия")]
        [SerializeField, Min(0.01f)] private float _arrivalThreshold = 0.2f;

        [Tooltip("Задержка при отсутствии свободных точек")]
        [SerializeField, Min(0.1f)] private float _retryDelay = 0.5f;

        [Header("Spin Settings")]
        [Tooltip("Скорость вращения в градусах в секунду")]
        [SerializeField, Min(1f)] private float _spinSpeed = 360f;

        [Tooltip("Время подготовки к пируэту")]
        [SerializeField, Min(0f)] private float _spinBeginTime = 0.7f;

        [Tooltip("Продолжительность пируэта")]
        [SerializeField, Min(0.1f)] private float _spinDuration = 3f;

        [Tooltip("Пауза после пируэта")]
        [SerializeField, Min(0f)] private float _spinStopTime = 0.5f;

        [Tooltip("Вероятность выполнения пируэта")]
        [SerializeField, Range(0f, 1f)] private float _spinChance = 0.7f;

        [Header("Ease Settings")]
        [SerializeField] private Ease _moveEase = Ease.InOutQuad;
        [SerializeField] private Ease _turnEase = Ease.OutQuad;

        private const string Spin01 = "Spin01";
        private const string Spin02 = "Spin02";

        private int _currentPointIndex;
        private IceSkatingPoint _targetPoint;

        private bool _isSpinTarget;
        private bool _hasReservation;

        private string _activeSpinParameter;

        private Coroutine _skateRoutine;

        private Tween _moveTween;
        private Tween _turnTween;
        private Tween _spinTween;

        private WaitForSeconds _retryDelayWait;
        private WaitForSeconds _spinBeginTimeWait;
        private WaitForSeconds _spinStopTimeWait;

        private void Awake()
        {
            _retryDelayWait = new WaitForSeconds(_retryDelay);
            _spinBeginTimeWait = new WaitForSeconds(_spinBeginTime);
            _spinStopTimeWait = new WaitForSeconds(_spinStopTime);

            if (_animator == null)
            {
                _animator = GetComponent<Animator>();
            }
        }

        private void OnEnable()
        {
            if (_pathPoints == null || _pathPoints.Length < MinimumPathPointCount)
            {
                Debug.LogError(
                    $"[{name}] Для катания необходимо минимум две точки пути.",
                    this);

                return;
            }

            for (int i = 0; i < _pathPoints.Length; i++)
            {
                if (_pathPoints[i] == null)
                {
                    Debug.LogError(
                        $"[{name}] Точка пути с индексом {i} не назначена.",
                        this);

                    return;
                }
            }

            _currentPointIndex = 0;

            transform.position = _pathPoints[0].transform.position;

            ResetAnimation();

            _skateRoutine = StartCoroutine(SkateRoutine());
        }

        private void OnDisable()
        {
            if (_skateRoutine != null)
            {
                StopCoroutine(_skateRoutine);
                _skateRoutine = null;
            }

            KillTweens();
            ResetAnimation();
            ReleaseTarget();

            _targetPoint = null;
            _isSpinTarget = false;
        }

        private IEnumerator SkateRoutine()
        {
            while (isActiveAndEnabled)
            {
                if (!SelectNextTarget())
                {
                    yield return _retryDelayWait;
                    continue;
                }

                Vector3 targetPosition = _targetPoint.transform.position;

                yield return MoveToTarget(targetPosition);

                _currentPointIndex = System.Array.IndexOf(
                    _pathPoints,
                    _targetPoint);

                if (_isSpinTarget)
                {
                    yield return PerformSpin();
                }

                ReleaseTarget();

                _targetPoint = null;
                _isSpinTarget = false;
            }
        }

        private bool SelectNextTarget()
        {
            bool wantToSpin = Random.value < _spinChance;

            if (wantToSpin)
            {
                if (TryFindFreePoint(true))
                {
                    return true;
                }
            }

            return TryFindFreePoint(false);
        }

        private bool TryFindFreePoint(bool spinTarget)
        {
            for (int i = 1; i < _pathPoints.Length; i++)
            {
                int checkIndex =
                    (_currentPointIndex + i) % _pathPoints.Length;

                IceSkatingPoint point = _pathPoints[checkIndex];

                if (point == null || !point.TryReserve())
                {
                    continue;
                }

                _targetPoint = point;
                _isSpinTarget = spinTarget;
                _hasReservation = true;

                return true;
            }

            return false;
        }

        private IEnumerator MoveToTarget(Vector3 targetPosition)
        {
            KillMovementTweens();

            Vector3 direction = targetPosition - transform.position;
            direction.y = 0f;

            float distance = Vector3.Distance(
                transform.position,
                targetPosition);

            if (distance <= _arrivalThreshold)
            {
                yield break;
            }

            float duration = distance * TurnDurationSpeedFactor / _maxSpeed;

            if (direction.sqrMagnitude > FacingDirectionThresholdSquared)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);

                _turnTween = transform
                    .DORotateQuaternion(targetRotation, _turnDuration)
                    .SetEase(_turnEase)
                    .SetLink(gameObject);
            }

            _moveTween = transform
                .DOMove(targetPosition, duration)
                .SetEase(_moveEase)
                .SetLink(gameObject);

            yield return _moveTween.WaitForCompletion();

            _moveTween = null;
            _turnTween = null;
        }

        private IEnumerator PerformSpin()
        {
            _activeSpinParameter =
                Random.value > 0.5f ? Spin01 : Spin02;

            if (_animator != null)
            {
                _animator.SetBool(_activeSpinParameter, true);
            }

            if (_spinBeginTime > 0f)
            {
                yield return _spinBeginTimeWait;
            }

            float totalAngle = -_spinSpeed * _spinDuration;

            _spinTween = transform
                .DORotate(
                    new Vector3(0f, totalAngle, 0f),
                    _spinDuration,
                    RotateMode.FastBeyond360)
                .SetRelative(true)
                .SetEase(Ease.Linear)
                .SetLink(gameObject);

            yield return _spinTween.WaitForCompletion();

            _spinTween = null;

            if (_animator != null)
            {
                _animator.SetBool(_activeSpinParameter, false);
            }

            _activeSpinParameter = null;

            if (_spinStopTime > 0f)
            {
                yield return _spinStopTimeWait;
            }
        }

        private void ReleaseTarget()
        {
            if (!_hasReservation || _targetPoint == null)
            {
                return;
            }

            _targetPoint.Release();

            _hasReservation = false;
        }

        private void ResetAnimation()
        {
            if (_animator == null)
            {
                return;
            }

            _animator.SetBool(Spin01, false);
            _animator.SetBool(Spin02, false);

            _activeSpinParameter = null;
        }

        private void KillMovementTweens()
        {
            _moveTween?.Kill();
            _turnTween?.Kill();

            _moveTween = null;
            _turnTween = null;
        }

        private void KillTweens()
        {
            KillMovementTweens();

            _spinTween?.Kill();
            _spinTween = null;
        }
    }
}
