using System;
using System.Collections;
using UnityEngine;

namespace Trees
{
    public class TreeVisual : MonoBehaviour, IResourceVisual
    {
        [Header("References")]
        [SerializeField] private Transform _visualRoot;

        [Header("Hit Shake")]
        [SerializeField] private float _shakeAngle = 8f;
        [SerializeField] private float _shakeDuration = 0.15f;

        [Header("Fall")]
        [SerializeField] private float _fallAngle = 85f;
        [SerializeField] private float _fallDuration = 0.6f;

        private Coroutine _shakeRoutine;
        private Coroutine _fallRoutine;
        private Quaternion _startLocalRotation;

        private void Awake()
        {
            if (_visualRoot == null)
                _visualRoot = transform;

            _startLocalRotation = _visualRoot.localRotation;
        }

        public void PlayHit()
        {
            if (_fallRoutine != null)
                return;

            if (_shakeRoutine != null)
                StopCoroutine(_shakeRoutine);

            _shakeRoutine = StartCoroutine(AnimateRoutine(_shakeDuration, onUpdate: t =>
            Veer(t), onComplete: () =>
            SetInitialRotation()));
        }

        private float GetProgress(float wave)
        {
            return (wave + 1f) * 0.5f;
        }

        private float GetWave(float t)
        {
            return Mathf.Sin(t * Mathf.PI * 2f);
        }

        private Quaternion GetQuaternionLeft()
        {
            return _startLocalRotation * Quaternion.Euler(0f, 0f, _shakeAngle);
        }

        private Quaternion GetQuaternionRight()
        {
            return _startLocalRotation * Quaternion.Euler(0f, 0f, -_shakeAngle);
        }

        private void Veer(float t)
        {
            _visualRoot.localRotation = Quaternion.Lerp(GetQuaternionLeft(), GetQuaternionRight(), GetProgress(GetWave(t)));
        }

        private void SetInitialRotation()
        {
            _visualRoot.localRotation = _startLocalRotation;
            _shakeRoutine = null;
        }

        public void PlayDestroy(Action onComplete)
        {
            if (_fallRoutine != null)
                return;

            if (_shakeRoutine != null)
                StopCoroutine(_shakeRoutine);

            Quaternion fromRotation = _visualRoot.rotation;

            Vector3 randomDir = UnityEngine.Random.insideUnitSphere;

            randomDir.y = 0f;

            if (randomDir.sqrMagnitude < 0.01f)
                randomDir = Vector3.forward;

            randomDir.Normalize();

            Quaternion toRotation = Quaternion.LookRotation(randomDir) * Quaternion.Euler(_fallAngle, 0f, 0f);

            _fallRoutine = StartCoroutine(AnimateRoutine(_fallDuration, onUpdate: t =>
            _visualRoot.rotation = Quaternion.Slerp(
                fromRotation,
                GetQuaternionToRotation(randomDir),
                Getsmooth(t)),
                onComplete: () =>
            OnComplete(onComplete)));
        }

        private Quaternion GetQuaternionToRotation(Vector3 randomDirection)
        {
            return Quaternion.LookRotation(randomDirection) * Quaternion.Euler(_fallAngle, 0f, 0f);
        }

        private float Getsmooth(float t)
        {
            return Mathf.SmoothStep(0f, 1f, t);
        }

        private void OnComplete(Action onComplete)
        {
            _fallRoutine = null;
            onComplete?.Invoke();
        }

        private IEnumerator AnimateRoutine(float duration, Action<float> onUpdate, Action onComplete)
        {
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;

                float progress = Mathf.Clamp01(timer / duration);

                onUpdate?.Invoke(progress);

                yield return null;
            }

            onComplete?.Invoke();
        }
    }
}