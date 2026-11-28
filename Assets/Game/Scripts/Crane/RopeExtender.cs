using DG.Tweening;
using Movement;
using UnityEngine;

namespace Crane
{
    public class RopeExtender : MonoBehaviour
    {
        [Header("Ссылки")]
        [SerializeField] private CraneController _craneController;
        [SerializeField] private Transform _winchTarget;

        [Header("Настройки веревки")]
        [Tooltip("Базовый масштаб веревки (обычно 1)")]
        [SerializeField] private float _baseScaleY = 1f;

        [Tooltip("Начальная физическая длина веревки в метрах (высота её меша)")]
        [SerializeField] private float _ropeLength = 2f;

        private void OnEnable()
        {
            if (_craneController != null)
            {
                _craneController.OnWinchMoving += SyncRope;
            }
        }

        private void OnDisable()
        {
            if (_craneController != null)
            {
                _craneController.OnWinchMoving -= SyncRope;
            }
        }

        private void SyncRope(float targetY, float duration)
        {
            if (_winchTarget == null)
            {
                return;
            }

            Vector3 targetWorldPos = _winchTarget.parent.TransformPoint(
                new Vector3(_winchTarget.localPosition.x, targetY, _winchTarget.localPosition.z));

            float targetDistance = Vector3.Distance(transform.position, targetWorldPos);

            float targetScaleY = _baseScaleY * (targetDistance / _ropeLength);

            transform.DOKill();
            transform.DOScaleY(targetScaleY, duration).SetEase(Ease.InOutQuad);
        }
    }
}
