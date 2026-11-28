using System;
using System.Collections;
using UnityEngine;

namespace Animations
{
    [RequireComponent(typeof(Animator))]
    public class HammerSequence : MonoBehaviour
    {
        private readonly WaitForSeconds HammerReturnDelay = new WaitForSeconds(1f);

        private const string IsHammering = nameof(IsHammering);

        [SerializeField] private ScaleDecreaser _scaleDecreaser;

        private Animator _animator;
        private Coroutine _returnCoroutine;

        public event Action StopHammered;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
        }

        private void OnEnable()
        {
            if (_scaleDecreaser != null)
            {
                _scaleDecreaser.OnTargetScaleReached += StopHammerRoutine;
            }
        }

        private void OnDisable()
        {

            if (_scaleDecreaser != null)
            {
                _scaleDecreaser.OnTargetScaleReached -= StopHammerRoutine;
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

        private void StopHammerRoutine()
        {
            if (_returnCoroutine != null)
            {
                StopCoroutine(_returnCoroutine);
            }

            _animator.SetBool(IsHammering, false);

            _returnCoroutine = StartCoroutine(WaitToReturn());
        }

        private IEnumerator WaitToReturn()
        {
            yield return HammerReturnDelay;
            StopHammered?.Invoke();
        }
    }
}