
using System.Collections.Generic;
using UnityEngine;

namespace CameraOcclusion
{
    public class Occlusioner : MonoBehaviour
    {
        private const float MinimumOcclusionRayDistance = 0.01f;

        [Header("Target")]
        [SerializeField] private Transform _target;

        [SerializeField] private Vector3 _targetOffset = new(0f, 1f, 0f);

        [Header("Detection")]
        [SerializeField, Min(0.02f)] private float _checkInterval = 0.05f;

        private readonly HashSet<OcclusionTarget> _currentTargets = new();
        private readonly HashSet<OcclusionTarget> _nextTargets = new();

        private float _timer;

        private void LateUpdate()
        {
            if (_target == null)
            {
                ClearTargets();
                return;
            }

            _timer += Time.deltaTime;

            if (_timer < _checkInterval)
            {
                return;
            }

            _timer = 0f;

            CheckObstacles();
        }

        private void OnDisable()
        {
            ClearTargets();
        }

        private void CheckObstacles()
        {
            _nextTargets.Clear();

            Vector3 origin = transform.position;
            Vector3 targetPosition = _target.position + _targetOffset;
            Vector3 direction = targetPosition - origin;

            float distance = direction.magnitude;

            if (distance <= MinimumOcclusionRayDistance)
            {
                UpdateTargets();
                return;
            }

            RaycastHit[] hits = Physics.RaycastAll(
                origin,
                direction.normalized,
                distance,
                Physics.AllLayers,
                QueryTriggerInteraction.Ignore);

            foreach (var hit in hits)
            {
                if (hit.collider == null)
                {
                    continue;
                }

                Transform hitTransform = hit.collider.transform;

                if (hitTransform == _target ||
                    hitTransform.IsChildOf(_target))
                {
                    continue;
                }

                var obstacle =
                    hit.collider.GetComponentInParent<OcclusionTarget>();

                if (obstacle == null || !obstacle.isActiveAndEnabled)
                {
                    continue;
                }

                _nextTargets.Add(obstacle);
            }

            UpdateTargets();
        }

        private void UpdateTargets()
        {
            foreach (var obstacle in _currentTargets)
            {
                if (obstacle != null && !_nextTargets.Contains(obstacle))
                {
                    obstacle.SetFaded(false);
                }
            }

            foreach (var obstacle in _nextTargets)
            {
                if (obstacle != null && !_currentTargets.Contains(obstacle))
                {
                    obstacle.SetFaded(true);
                }
            }

            _currentTargets.Clear();

            foreach (var obstacle in _nextTargets)
            {
                _currentTargets.Add(obstacle);
            }
        }

        private void ClearTargets()
        {
            foreach (var obstacle in _currentTargets)
            {
                if (obstacle != null)
                {
                    obstacle.SetFaded(false);
                }
            }

            _currentTargets.Clear();
            _nextTargets.Clear();
        }
    }
}
