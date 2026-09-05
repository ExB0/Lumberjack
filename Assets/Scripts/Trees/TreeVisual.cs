using System;
using System.Collections;
using UnityEngine;

namespace Trees
{
    public class TreeVisual : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _visualRoot;

        [Header("Hit Shake")]
        [SerializeField] private float _shakeAngle = 8f;
        [SerializeField] private float _shakeDuration = 0.15f;

        [Header("Fall")]
        [SerializeField] private float _fallAngle = 85f;
        [SerializeField] private float _fallDuration = 0.6f;

        private Coroutine _shakeCoroutine;
        private Coroutine _fallCoroutine;

        private Quaternion _startLocalRotation;

        private void Awake()
        {
            if (_visualRoot == null)
                _visualRoot = transform;

            _startLocalRotation = _visualRoot.localRotation;
        }

        public void PlayHitShake()
        {
            if (_fallCoroutine != null)
                return;

            if (_shakeCoroutine != null)
                StopCoroutine(_shakeCoroutine);

            _shakeCoroutine = StartCoroutine(ShakeRoutine());
        }

        public void PlayFall(Action onComplete)
        {
            if (_fallCoroutine != null)
                return;

            if (_shakeCoroutine != null)
                StopCoroutine(_shakeCoroutine);

            _fallCoroutine = StartCoroutine(FallRoutine(onComplete));
        }

        private IEnumerator ShakeRoutine()
        {
            float timer = 0f;

            Quaternion left = _startLocalRotation * Quaternion.Euler(0f, 0f, _shakeAngle);
            Quaternion right = _startLocalRotation * Quaternion.Euler(0f, 0f, -_shakeAngle);

            while (timer < _shakeDuration)
            {
                timer += Time.deltaTime;

                float t = timer / _shakeDuration;
                float wave = Mathf.Sin(t * Mathf.PI * 2f);

                _visualRoot.localRotation = Quaternion.Lerp(
                    left,
                    right,
                    (wave + 1f) * 0.5f
                );

                yield return null;
            }

            _visualRoot.localRotation = _startLocalRotation;
            _shakeCoroutine = null;
        }

        private IEnumerator FallRoutine(Action onComplete)
        {
            float timer = 0f;

            Quaternion from = _visualRoot.rotation;

            Vector3 randomDirection = UnityEngine.Random.insideUnitSphere;
            randomDirection.y = 0f;

            if (randomDirection.sqrMagnitude < 0.01f)
                randomDirection = Vector3.forward;

            randomDirection.Normalize();

            Quaternion to =
                Quaternion.LookRotation(randomDirection) *
                Quaternion.Euler(_fallAngle, 0f, 0f);

            while (timer < _fallDuration)
            {
                timer += Time.deltaTime;

                float t = timer / _fallDuration;
                t = Mathf.SmoothStep(0f, 1f, t);

                _visualRoot.rotation = Quaternion.Slerp(from, to, t);

                yield return null;
            }

            onComplete?.Invoke();
        }
    }
}
