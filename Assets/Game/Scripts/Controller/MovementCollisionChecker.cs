using UnityEngine;
using UnityEngine.AI;

namespace Controller
{
    public sealed class MovementCollisionChecker
    {
        private const float Clearance = 0.025f;

        private readonly NavMeshAgent _agent;
        private readonly Transform _moverTransform;
        private readonly int _obstacleMask;
        private readonly RaycastHit[] _hits = new RaycastHit[12];

        public MovementCollisionChecker(NavMeshAgent agent, Transform moverTransform)
        {
            _agent = agent;
            _moverTransform = moverTransform;
            // The NavMesh constrains the floor; casts should only block obstacles.
            _obstacleMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Ground");
        }

        public Vector3 ClipMovement(Vector3 movement, out Vector3 obstacleNormal)
        {
            obstacleNormal = Vector3.zero;
            float distance = movement.magnitude;
            if (distance <= Mathf.Epsilon)
                return Vector3.zero;

            Vector3 direction = movement / distance;
            float radius = Mathf.Max(0.01f, _agent.radius);
            float halfSegment = Mathf.Max(0f, _agent.height * 0.5f - radius);
            Vector3 center = _moverTransform.position +
                Vector3.up * (_agent.baseOffset + _agent.height * 0.5f + Clearance);
            Vector3 point1 = center + Vector3.up * halfSegment;
            Vector3 point2 = center - Vector3.up * halfSegment;

            RaycastHit[] hits = _hits;
            int hitCount = Physics.CapsuleCastNonAlloc(point1, point2, radius, direction,
                hits, distance + Clearance, _obstacleMask, QueryTriggerInteraction.Ignore);
            if (hitCount == hits.Length)
            {
                hits = Physics.CapsuleCastAll(point1, point2, radius, direction,
                    distance + Clearance, _obstacleMask, QueryTriggerInteraction.Ignore);
                hitCount = hits.Length;
            }

            float nearest = distance + Clearance;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = hits[i];
                var obstacle = hit.collider.transform;
                if (hit.distance >= nearest || obstacle == _moverTransform ||
                    obstacle.IsChildOf(_moverTransform) ||
                    Physics.GetIgnoreLayerCollision(_moverTransform.gameObject.layer, obstacle.gameObject.layer))
                    continue;

                nearest = hit.distance;
                obstacleNormal = hit.normal;
            }

            return direction * Mathf.Max(0f, nearest - Clearance);
        }
    }
}
