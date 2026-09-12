using DG.Tweening;
using System;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public class CollectionAnimator : MonoBehaviour
{
    private Tween _tween;
    private Tween _scaleTween;

    private void OnDestroy()
    {
        _tween?.Kill();
        _scaleTween?.Kill();
    }

    public void CollectWithAnimation(Transform targetParent, Vector3 finalLocalPosition, float jumpHeight = 2f, float duration = 0.6f, Action action = null, float punchScale = 1.3f, float punchDuration = 0.25f)
    {
        Vector3 startPosition = transform.position;
        Vector3 startScale = transform.localScale;

        float progress = 0f;

        _tween?.Kill();
        _scaleTween?.Kill();

        _tween = DOTween.To(() => 
        progress, value => 
        progress = value, 1f, duration)
            .SetEase(Ease.InOutQuad)
            .OnUpdate(() =>
            OnUpdate(targetParent, finalLocalPosition, startPosition, progress, jumpHeight))
            .OnComplete(() =>
            FinalInstallation(targetParent, finalLocalPosition, punchScale,  duration, startScale, action));
    }

    private void OnUpdate(Transform targetParent, Vector3 finalLocalPosition, Vector3 startPosition, float progress, float jumpHeight)
    {
        Vector3 targetPosition = targetParent.TransformPoint(finalLocalPosition);
        transform.position = CalculateArcPosition(startPosition, targetPosition, progress, jumpHeight);
    }

    private Vector3 CalculateArcPosition(Vector3 startPosition, Vector3 targetPosition, float progress, float height)
    {
        Vector3 position = Vector3.Lerp(startPosition, targetPosition, progress);
        position.y += Mathf.Sin(progress * Mathf.PI) * height;
        return position;
    }

    private void FinalInstallation(Transform parent, Vector3 localPosition, float scale, float duration, Vector3 startScale, Action action)
    {
        transform.SetParent(parent, true);
        transform.localPosition = localPosition;

        TurnOnPulsation(scale, duration, startScale, action);
    }

    private void TurnOnPulsation(float scale, float duration, Vector3 startScale, Action action)
    {
        _scaleTween = transform.DOPunchScale(Vector3.one * (scale - 1f), duration, vibrato: 1, elasticity: 0.5f)
           .OnComplete(() =>
           {
               transform.localScale = startScale;
               action?.Invoke();
           });
    }
}