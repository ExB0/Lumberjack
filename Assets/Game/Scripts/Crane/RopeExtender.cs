using DG.Tweening;
using Movement;
using UnityEngine;

namespace Crane
{
    public class RopeExtender : MonoBehaviour
    {
        [SerializeField] private CraneController _craneController;
        [SerializeField] private Transform _winchTarget;
        [SerializeField] private float _baseScaleY = 1f;
        [SerializeField] private float _ropeLength = 2f;

        private void OnEnable()
        {
            if (_craneController != null)
            {
                _craneController.WinchMoving += SyncRope;
            }
        }

        private void OnDisable()
        {
            if (_craneController != null)
            {
                _craneController.WinchMoving -= SyncRope;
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