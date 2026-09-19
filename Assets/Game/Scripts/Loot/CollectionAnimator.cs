using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class CollectionAnimator : MonoBehaviour
{
    private int _version;
    public void Cancel() => _version++;
    private void OnDisable() => Cancel();

    public async UniTask<bool> MoveAsync(Transform parent, Vector3 localPosition, float height,
                                         float duration, CancellationToken token)
    {
        int version = ++_version;
        Vector3 start = transform.position;
        float elapsed = 0f;
        duration = Mathf.Max(0.01f, duration);
        while (elapsed < duration)
        {
            token.ThrowIfCancellationRequested();
            if (this == null || !isActiveAndEnabled || parent == null ||
                !parent.gameObject.activeInHierarchy || version != _version)
                return false;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            Vector3 position = Vector3.Lerp(start, parent.TransformPoint(localPosition), eased);
            position.y += Mathf.Sin(t * Mathf.PI) * height;
            transform.position = position;
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
        token.ThrowIfCancellationRequested();
        if (this == null || parent == null || version != _version || !isActiveAndEnabled)
            return false;
        transform.SetParent(parent, true);
        transform.localPosition = localPosition;
        return true;
    }

    public void CollectWithAnimation(Transform targetParent, Vector3 finalLocalPosition,
                                     float jumpHeight = 2f, float duration = 0.6f,
                                     Action action = null, float punchScale = 1.3f,
                                     float punchDuration = 0.25f)
    {
        PlayLegacyAsync(targetParent, finalLocalPosition, jumpHeight, duration, action).Forget();
    }
    private async UniTask PlayLegacyAsync(Transform parent, Vector3 position, float height,
                                          float duration, Action completed)
    {
        try
        {
            if (await MoveAsync(parent, position, height, duration,
                                this.GetCancellationTokenOnDestroy()))
                completed?.Invoke();
        }
        catch (OperationCanceledException)
        {
        }
    }
}
