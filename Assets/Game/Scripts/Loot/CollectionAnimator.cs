using DG.Tweening;
using System;
using UnityEngine;

public class CollectionAnimator : MonoBehaviour
{
    private Tween _tween;

    private void OnDestroy()
    {
        _tween?.Kill();
    }

    public void CollectWithAnimation(Transform targetParent, Vector3 finalLocalPosition, float jumpHeight = 2f, float duration = 0.6f, Action action = null)
    {
        Vector3 startPosition = transform.position;

        float progress = 0f;

        _tween?.Kill();

        _tween = DOTween.To(() => progress, value => progress = value, 1f, duration)
        .SetEase(Ease.InOutQuad)
        .OnUpdate(() =>
        {
            Vector3 targetPosition = targetParent.TransformPoint(finalLocalPosition);

            Vector3 position = Vector3.Lerp(startPosition, targetPosition, progress);

            float arc = Mathf.Sin(progress * Mathf.PI) * jumpHeight;

            position.y += arc;

            transform.position = position;
        })
        .OnComplete(() =>
        {
            transform.SetParent(targetParent, true);
            action?.Invoke();
        });
    }
}