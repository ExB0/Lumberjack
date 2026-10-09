using UnityEngine;
using UnityEngine.AI;

namespace Controller
{
    public sealed class MovementCollisionChecker
    {
        private readonly NavMeshAgent _agent;
        private readonly Transform _moverTransform;

        public MovementCollisionChecker(NavMeshAgent agent, Transform moverTransform)
        {
            _agent = agent;
            _moverTransform = moverTransform;
        }

        public bool IsBlocked(Vector3 movement)
        {
            Vector3 direction = movement.normalized;
            float radius = Mathf.Max(0.01f, _agent.radius);
            float halfSegment = Mathf.Max(0f, _agent.height * 0.5f - radius);
            Vector3 center = _moverTransform.position +
                Vector3.up * (_agent.baseOffset + _agent.height * 0.5f);
            Vector3 point1 = center + Vector3.up * halfSegment;
            Vector3 point2 = center - Vector3.up * halfSegment;

            RaycastHit[] hits = Physics.CapsuleCastAll(
                point1,
                point2,
                radius,
                direction,
                movement.magnitude,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            foreach (RaycastHit hit in hits)
            {
                if (hit.transform != _moverTransform && !hit.transform.IsChildOf(_moverTransform))
                    return true;
            }

            return false;
        }
    }
}
