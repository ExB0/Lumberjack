using System.Collections;
using UnityEngine;

public class BackpackHitSway : MonoBehaviour
{
    [SerializeField] private Transform _transform;

    [Header("Rotation")]
    [SerializeField] private float _maxAngle = 12f;

    [Header("Position")]
    [SerializeField] private float _maxOffset = 0.04f;

    [Header("Animation")]
    [SerializeField] private float _duration = 0.3f;
    [SerializeField] private float _returnSpeed = 8f;

    private Vector3 _startLocalPosition;
    private Quaternion _startLocalRotation;

    private Coroutine _swayCoroutine;

    private void Awake()
    {
        if (_transform == null)
            return;
        
        SaveStartTransform();
    }

    private void SaveStartTransform()
    {
        _startLocalPosition = _transform.localPosition;
        _startLocalRotation = _transform.localRotation;
    }

    public void PlayHitSway()
    {
        if (_transform == null)
            return;

        if (_swayCoroutine != null)
            StopCoroutine(_swayCoroutine);

        _swayCoroutine = StartCoroutine(HitSwayRoutine());
    }

    private IEnumerator HitSwayRoutine()
    {
        float elapsed = 0f;

        while (elapsed < _duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / _duration);

            ApplySway(CalculateSway(progress));

            yield return null;
        }

        yield return ReturnToStart();

        _swayCoroutine = null;
    }

    private float CalculateSway(float progress)
    {
        return Mathf.Sin(progress * Mathf.PI);
    }

    private void ApplySway(float sway)
    {
        Vector3 position = _startLocalPosition;

        position.x += sway * _maxOffset;

        Quaternion rotation = _startLocalRotation * Quaternion.Euler(0f, 0f, sway * _maxAngle);

        transform.SetLocalPositionAndRotation(position, rotation);
    }

    private IEnumerator ReturnToStart()
    {
        while (Vector3.Distance(transform.localPosition, _startLocalPosition) > 0.001f || Quaternion.Angle(transform.localRotation, _startLocalRotation) > 0.1f)
        {
            float t = 1f - Mathf.Exp(-_returnSpeed * Time.deltaTime);

            transform.SetLocalPositionAndRotation(Vector3.Lerp(transform.localPosition, _startLocalPosition, t), Quaternion.Slerp(transform.localRotation, _startLocalRotation, t));

            yield return null;
        }

        transform.SetLocalPositionAndRotation(_startLocalPosition, _startLocalRotation);
    }
}