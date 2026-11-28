using System;
using System.Collections;
using UnityEngine;
using DG.Tweening;

namespace Player.Toolkit
{
    public class FlyingAxe : MonoBehaviour
    {
        private const int DegreesPerTurn = 360;

        [Header("Настройки полета")]
        public float flyDuration = 0.8f;
        public float spinSpeed = 720f;
        public Ease flyEase = Ease.InQuad;

        [Header("Эффекты")]
        public GameObject hitParticles;

        private Transform target;
        private bool isFlying = false;
        private Action onHitCallback;

        public void Launch(Transform targetTransform, Action callbackOnHit)
        {
            if (isFlying)
            {
                return;
            }

            target = targetTransform;
            onHitCallback = callbackOnHit;
            isFlying = true;

            float timeForOneSpin = 1f / (spinSpeed / DegreesPerTurn);
            transform.DORotate(new Vector3(0, 0, DegreesPerTurn), timeForOneSpin, RotateMode.FastBeyond360)
                .SetLoops(-1, LoopType.Restart)
                .SetEase(Ease.Linear);

            StartCoroutine(FlyToTargetRoutine());
        }

        private IEnumerator FlyToTargetRoutine()
        {
            float elapsedTime = 0f;
            Vector3 startPos = transform.position;

            while (elapsedTime < flyDuration)
            {
                if (target == null)
                {
                    yield break;
                }

                elapsedTime += Time.deltaTime;
                float progress = DOVirtual.EasedValue(0f, 1f, elapsedTime / flyDuration, flyEase);

                transform.position = Vector3.Lerp(startPos, target.position, progress);
                yield return null;
            }

            OnReachTarget();
        }

        private void OnReachTarget()
        {
            isFlying = false;
            transform.DOKill();

            if (hitParticles != null)
            {
                Instantiate(hitParticles, transform.position, Quaternion.identity);
            }

            onHitCallback?.Invoke();

            Destroy(gameObject);
        }
    }
}
