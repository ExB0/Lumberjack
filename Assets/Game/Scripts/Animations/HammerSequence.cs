using Movement;
using System;
using System.Collections;
using UnityEngine;

namespace Animations
{
    [RequireComponent(typeof(Animator))]
    public class HammerSequence : MonoBehaviour
    {
        private const string IsHammering = nameof(IsHammering);

        [SerializeField] private ScaleDecreaser _scaleDecreaser;

        [Header("Тайминги")]
        [Tooltip("Сколько секунд ждать перед началом ударов")]
        [SerializeField] private float _startDelay = 5f;
        [Tooltip("Сколько секунд персонаж будет бить молотком")]
        [SerializeField] private float _hammerDuration = 30f;

        [Header("Настройки IK")]
        [Tooltip("Скорость изменения веса руки (шаг за FixedUpdate)")]
        [SerializeField] private float _weightStep = 0.05f;

        private Animator _animator;
        private WaitForSeconds _waitStartWork;
        private WaitForSeconds _waitEndOfWork;
        private ProceduralIK _proceduralIK;
        private YAxisMover _yAxisMover;
        private Coroutine _waitCoroutine;
        private Coroutine _mainHammerCoroutine;

        private float _rightHandWeight = 0f;
        private bool _isAttacking = false;
        private bool _isHammeringStarted = false;

        public event Action StopHammered;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _proceduralIK = GetComponent<ProceduralIK>();
            _waitStartWork = new WaitForSeconds(_startDelay);
            _waitEndOfWork = new WaitForSeconds(_hammerDuration);

            if (_proceduralIK.RightHandTarget.TryGetComponent(out YAxisMover yAxisMover))
            {
                _yAxisMover = yAxisMover;
            }
            else
            {
                Debug.LogError("На RightHandTarget не найден компонент YAxisMover!", this);
            }
        }

        private void OnEnable()
        {
            if (_yAxisMover != null)
                _yAxisMover.MovementCompleted += OnMovementCompleted;

            if (_scaleDecreaser != null)
                _scaleDecreaser.OnTargetScaleReached += StopHammerRoutine;
        }

        private void OnDisable()
        {
            if (_yAxisMover != null)
                _yAxisMover.MovementCompleted -= OnMovementCompleted;

            if (_scaleDecreaser != null)
                _scaleDecreaser.OnTargetScaleReached -= StopHammerRoutine;
        }

        public void StartHammering()
        {
            if (_isHammeringStarted) return;

            _isHammeringStarted = true;
            _mainHammerCoroutine = StartCoroutine(HammerRoutine());
            Debug.Log("Персонаж начал стучать!");
        }

        public void ChangeScaleOnHit()
        {
            if (_isAttacking || !_isHammeringStarted)
                return;

            _isAttacking = true;

            StartCoroutine(LerpWeightRoutine(1f, () =>
            {
                _yAxisMover.StartMovement();

                if (_scaleDecreaser != null)
                {
                    _scaleDecreaser.DecreaseScaleOnHit();
                }
            }));
        }

        private void OnMovementCompleted()
        {
            StartCoroutine(LerpWeightRoutine(0f, () =>
            {
                _yAxisMover.ResetPosition();
                _isAttacking = false;

                if (_isHammeringStarted)
                {
                    _waitCoroutine = StartCoroutine(WaitBetweenStrokes());
                }
            }));
        }

        private IEnumerator LerpWeightRoutine(float targetWeight, System.Action onComplete)
        {
            while (!Mathf.Approximately(_rightHandWeight, targetWeight))
            {
                yield return new WaitForFixedUpdate();

                _rightHandWeight = Mathf.MoveTowards(_rightHandWeight, targetWeight, _weightStep);
                _proceduralIK.SetRightHandPositionWeight(_rightHandWeight);
            }

            _rightHandWeight = targetWeight;
            _proceduralIK.SetRightHandPositionWeight(_rightHandWeight);

            onComplete?.Invoke();
        }

        private IEnumerator HammerRoutine()
        {
            yield return _waitStartWork;
            _animator.SetBool(IsHammering, true);
        }

        private IEnumerator WaitBetweenStrokes()
        {
            yield return new WaitForSeconds(0.3f);
            ChangeScaleOnHit();
        }

        private void StopHammerRoutine()
        {
            _isHammeringStarted = false;
            _isAttacking = false;

            if (_mainHammerCoroutine != null) StopCoroutine(_mainHammerCoroutine);
            if (_waitCoroutine != null) StopCoroutine(_waitCoroutine);
            StopAllCoroutines();

            if (_yAxisMover != null)
            {
                _yAxisMover.ResetPosition();
            }

            _rightHandWeight = 0f;

            if (_proceduralIK != null)
            {
                _proceduralIK.SetRightHandPositionWeight(_rightHandWeight);
            }

            _animator.SetBool(IsHammering, false);

            StartCoroutine(WaitToReturn());
            Debug.Log("Удары остановлены. Молоток сброшен.");
        }

        private IEnumerator WaitToReturn()
        {
            yield return new WaitForSeconds(1f);
            StopHammered?.Invoke();
            _isHammeringStarted = false;
        }
    }
}