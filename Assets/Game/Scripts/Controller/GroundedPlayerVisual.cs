using UnityEngine;
using UnityEngine.AI;

namespace Controller
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class GroundedPlayerVisual : MonoBehaviour
    {
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private Transform _groundMarker;
        [SerializeField] private LayerMask _groundLayers;

        private NavMeshAgent _agent;
        private Vector3 _visualLocalPosition;
        private Vector3 _markerLocalPosition;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            if (_visualRoot != null) _visualLocalPosition = _visualRoot.localPosition;
            if (_groundMarker != null) _markerLocalPosition = _groundMarker.localPosition;
        }

        private void LateUpdate()
        {
            if (_visualRoot == null || !_agent.enabled || !_agent.isOnNavMesh)
                return;

            if (!Physics.Raycast(transform.position + Vector3.up, Vector3.down, out var hit,
                    3f, _groundLayers, QueryTriggerInteraction.Ignore))
            {
                Restore();
                return;
            }

            // Correct only the presentation; the agent keeps ownership of movement.
            float correction = hit.point.y - transform.position.y;
            _visualRoot.position = transform.TransformPoint(_visualLocalPosition) + Vector3.up * correction;
            if (_groundMarker != null)
                _groundMarker.position = transform.TransformPoint(_markerLocalPosition) +
                    Vector3.up * (correction + 0.01f);
        }

        private void OnDisable() => Restore();

        private void Restore()
        {
            if (_visualRoot != null) _visualRoot.localPosition = _visualLocalPosition;
            if (_groundMarker != null) _groundMarker.localPosition = _markerLocalPosition;
        }
    }
}
