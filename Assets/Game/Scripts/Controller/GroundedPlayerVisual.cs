using UnityEngine;
using UnityEngine.AI;

namespace Controller
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class GroundedPlayerVisual : MonoBehaviour
    {
        private const float GroundClearance = 0.01f;
        private const float GroundSearchHeight = 2f;

        [SerializeField] private Transform _visualRoot;
        [SerializeField] private Transform _groundMarker;
        [SerializeField] private LayerMask _groundLayers;

        private NavMeshAgent _agent;
        private Vector3 _visualLocalPosition;
        private Vector3 _markerLocalPosition;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();

            if (_visualRoot != null)
            {
                _visualLocalPosition = _visualRoot.localPosition;
            }

            if (_groundMarker != null)
            {
                _markerLocalPosition = _groundMarker.localPosition;
            }
        }

        private void LateUpdate()
        {
            if (_visualRoot == null || !_agent.enabled || !_agent.isOnNavMesh)
            {
                return;
            }

            Vector3 position = transform.position;
            Vector3 probeOrigin = position + (Vector3.up * GroundSearchHeight);

            if (!Physics.Raycast(
                probeOrigin,
                Vector3.down,
                out RaycastHit hit,
                GroundSearchHeight * 2f,
                _groundLayers,
                QueryTriggerInteraction.Ignore))
            {
                Restore();
                return;
            }

            float correction = hit.point.y - position.y;

            _visualRoot.position = transform.TransformPoint(_visualLocalPosition) + (Vector3.up * correction);

            if (_groundMarker != null)
            {
                _groundMarker.position = transform.TransformPoint(_markerLocalPosition) +
                                (Vector3.up * (correction + GroundClearance));
            }
        }

        private void OnDisable() => Restore();

        private void Restore()
        {
            if (_visualRoot != null)
            {
                _visualRoot.localPosition = _visualLocalPosition;
            }

            if (_groundMarker != null)
            {
                _groundMarker.localPosition = _markerLocalPosition;
            }
        }
    }
}