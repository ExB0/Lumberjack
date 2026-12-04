using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;

namespace Player.Toolkit
{
    public class FlyingAxe : MonoBehaviour
    {
        private const int DegreesPerTurn = 360;

        [Header("Настройки полета")]
        [SerializeField] private float _flyDuration = 0.8f;
        [SerializeField] private float _spinSpeed = 720f;
        [SerializeField] private Ease _flyEase = Ease.InQuad;
        [Header("Эффекты")]
        [SerializeField] private GameObject _hitParticles;

        private Transform _target;
        private bool _isFlying = false;
        private Action _onHitCallback;

        public void Launch(Transform targetTransform, Action callbackOnHit)
        {
            if (_isFlying)
            {
                return;
            }

            _target = targetTransform;
            _onHitCallback = callbackOnHit;
            _isFlying = true;

            float timeForOneSpin = 1f / (_spinSpeed / DegreesPerTurn);
            transform.DORotate(new Vector3(0, 0, DegreesPerTurn), timeForOneSpin, RotateMode.FastBeyond360)
                .SetLoops(-1, LoopType.Restart).SetEase(Ease.Linear);

            StartCoroutine(FlyToTargetRoutine());
        }

        private IEnumerator FlyToTargetRoutine()
        {
            float elapsedTime = 0f;
            Vector3 startPos = transform.position;

            while (elapsedTime < _flyDuration)
            {
                if (_target == null)
                {
                    yield break;
                }

                elapsedTime += Time.deltaTime;
                float progress = DOVirtual.EasedValue(0f, 1f, elapsedTime / _flyDuration, _flyEase);

                transform.position = Vector3.Lerp(startPos, _target.position, progress);
                yield return null;
            }

            OnReachTarget();
        }

        private void OnReachTarget()
        {
            _isFlying = false;
            transform.DOKill();

            if (_hitParticles != null)
            {
                Instantiate(_hitParticles, transform.position, Quaternion.identity);
            }

            _onHitCallback?.Invoke();

            Destroy(gameObject);
        }
    }
}