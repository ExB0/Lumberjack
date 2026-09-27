using System;
using UnityEngine;
using DG.Tweening;

namespace UI
{
    public class CollectionAnimator : MonoBehaviour
    {
        private const float MinimumDuration = 0.01f;
        private const float DefaultJumpHeight = 2f;
        private const float DefaultDuration = 0.6f;
        private const float DefaultPunchScale = 1.3f;
        private const float DefaultPunchDuration = 0.25f;
        private const float MinimumPunchScale = 1f;
        private const int PunchVibrato = 1;
        private const float PunchElasticity = 0.5f;

        private Tween _movementTween;
        private Tween _scaleTween;

        private void OnDisable()
        {
            Cancel();
        }

        public void Cancel()
        {
            _movementTween?.Kill();
            _scaleTween?.Kill();

            _movementTween = null;
            _scaleTween = null;
        }
        
        public void PlayCollectionPulse()
        {
            PlayPunchScale(
                DefaultPunchScale,
                DefaultPunchDuration,
                null);
        }

        public void Move(
            Transform targetParent,
            Vector3 finalLocalPosition,
            float jumpHeight,
            float duration,
            Action<bool> onCompleted = null)
        {
            Cancel();

            if (targetParent == null || !targetParent.gameObject.activeInHierarchy)
            {
                onCompleted?.Invoke(false);
                return;
            }

            Vector3 startPosition = transform.position;
            float progress = 0f;
            float movementDuration = Mathf.Max(MinimumDuration, duration);
            bool isCompleted = false;

            Tween movementTween = null;

            movementTween = DOTween
                .To(() => progress, value => progress = value, 1f, movementDuration)
                .SetEase(Ease.InOutQuad)
                .OnUpdate(() => HandleMovementUpdate(ref movementTween, targetParent, finalLocalPosition, startPosition, progress, jumpHeight))
                .OnComplete(() => HandleMovementComplete(ref movementTween, targetParent, finalLocalPosition, ref isCompleted, onCompleted))
                .OnKill(() => HandleMovementKill(ref movementTween, isCompleted, onCompleted));

            _movementTween = movementTween;
        }

        public void CollectWithAnimation(
            Transform targetParent,
            Vector3 finalLocalPosition,
            float jumpHeight = DefaultJumpHeight,
            float duration = DefaultDuration,
            Action action = null,
            float punchScale = DefaultPunchScale,
            float punchDuration = DefaultPunchDuration)
        {
            Move(targetParent, finalLocalPosition, jumpHeight, duration, success =>
            {
                if (!success)
                {
                    return;
                }

                PlayPunchScale(punchScale, punchDuration, action);
            });
        }

        private void HandleMovementUpdate(
            ref Tween movementTween,
            Transform targetParent,
            Vector3 finalLocalPosition,
            Vector3 startPosition,
            float progress,
            float jumpHeight)
        {
            if (targetParent == null || !targetParent.gameObject.activeInHierarchy)
            {
                movementTween?.Kill();
                return;
            }

            UpdatePosition(targetParent, finalLocalPosition, startPosition, progress, jumpHeight);
        }

        private void HandleMovementComplete(ref Tween movementTween, Transform targetParent, Vector3 finalLocalPosition, ref bool isCompleted, Action<bool> onCompleted)
        {
            if (targetParent == null || !targetParent.gameObject.activeInHierarchy)
            {
                return;
            }

            isCompleted = true;

            transform.SetParent(targetParent, true);
            transform.localPosition = finalLocalPosition;

            if (_movementTween == movementTween)
            {
                _movementTween = null;
            }

            onCompleted?.Invoke(true);
        }

        private void HandleMovementKill(ref Tween movementTween, bool isCompleted, Action<bool> onCompleted)
        {
            if (_movementTween == movementTween)
            {
                _movementTween = null;
            }

            if (!isCompleted)
            {
                onCompleted?.Invoke(false);
            }
        }

        private void UpdatePosition(Transform targetParent, Vector3 finalLocalPosition, Vector3 startPosition, float progress, float jumpHeight)
        {
            Vector3 targetPosition = targetParent.TransformPoint(finalLocalPosition);

            transform.position = CalculateArcPosition(startPosition, targetPosition, progress, jumpHeight);
        }

        private Vector3 CalculateArcPosition(Vector3 startPosition, Vector3 targetPosition, float progress, float height)
        {
            Vector3 position = Vector3.Lerp(startPosition, targetPosition, progress);

            float arc = Mathf.Sin(progress * Mathf.PI) * height;

            position.y += arc;

            return position;
        }

        private void PlayPunchScale(float punchScale, float punchDuration, Action onCompleted)
        {
            _scaleTween?.Kill();

            Vector3 startScale = transform.localScale;

            float scaleMultiplier = Mathf.Max(MinimumPunchScale, punchScale) - MinimumPunchScale;

            Vector3 punchStrength = startScale * scaleMultiplier;

            float scaleDuration = Mathf.Max(MinimumDuration, punchDuration);

            bool isCompleted = false;

            Tween scaleTween = null;

            scaleTween = transform
                .DOPunchScale(punchStrength, scaleDuration, PunchVibrato, PunchElasticity)
                .OnComplete(() =>
                HandlePunchScaleComplete(ref scaleTween, startScale, ref isCompleted, onCompleted))
                .OnKill(() =>
                HandlePunchScaleKill(ref scaleTween, startScale, isCompleted));

            _scaleTween = scaleTween;
        }
        
        private void HandlePunchScaleComplete(ref Tween scaleTween, Vector3 startScale, ref bool isCompleted, Action onCompleted)
        {
            isCompleted = true;

            if (this == null)
            {
                return;
            }

            transform.localScale = startScale;

            if (_scaleTween == scaleTween)
            {
                _scaleTween = null;
            }

            onCompleted?.Invoke();
        }
        private void HandlePunchScaleKill(ref Tween scaleTween, Vector3 startScale, bool isCompleted)
        {
            if (_scaleTween == scaleTween)
            {
                _scaleTween = null;
            }

            if (isCompleted ||
                this == null)
            {
                return;
            }

            transform.localScale = startScale;
        }
    }
}