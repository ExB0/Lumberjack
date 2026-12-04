using System;
using System.Collections;
using UnityEngine;

namespace Animations
{
    [RequireComponent(typeof(Animator))]
    public class HammerSequence : MonoBehaviour
    {
        private const string IsHammering = nameof(IsHammering);

        private readonly WaitForSeconds _hammerReturnDelay = new(1f);

        [SerializeField] private ScaleDecreaser _scaleDecreaser;

        private Animator _animator;
        private Coroutine _returnCoroutine;

        public event Action HammeringCompleted;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
        }

        private void OnEnable()
        {
            if (_scaleDecreaser != null)
            {
                _scaleDecreaser.TargetScaleReached += OnTargetScaleReached;
            }
        }

        private void OnDisable()
        {
            if (_scaleDecreaser != null)
            {
                _scaleDecreaser.TargetScaleReached -= OnTargetScaleReached;
            }
        }

        public void StartHammering()
        {
            _animator.SetBool(IsHammering, true);

            ChangeScaleOnHit();
        }

        public void ChangeScaleOnHit()
        {
            if (_scaleDecreaser != null)
            {
                _scaleDecreaser.DecreaseScaleOnHit();
            }
        }

        private IEnumerator WaitToReturn()
        {
            yield return _hammerReturnDelay;
            HammeringCompleted?.Invoke();
        }

        private void OnTargetScaleReached()
        {
            if (_returnCoroutine != null)
            {
                StopCoroutine(_returnCoroutine);
            }

            _animator.SetBool(IsHammering, false);

            _returnCoroutine = StartCoroutine(WaitToReturn());
        }
    }
}