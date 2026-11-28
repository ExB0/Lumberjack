
using UnityEngine;
using UnityEngine.AI;

namespace Controller
{
    public sealed class MovementCollisionChecker
    {
        private const int HitBufferCapacity = 16;
        private const float MinimumCapsuleRadius = 0.01f;
        private const float GroundNormalMinimumUp = 0.5f;
        private const float OpposingNormalTolerance = -0.001f;

        private const float Clearance = 0.025f;
        private const float MinMovement = 0.001f;

        private readonly NavMeshAgent _agent;
        private readonly Transform _moverTransform;
        private readonly int _obstacleMask;
        private readonly RaycastHit[] _hits = new RaycastHit[HitBufferCapacity];

        public MovementCollisionChecker(NavMeshAgent agent, Transform moverTransform)
        {
            _agent = agent;
            _moverTransform = moverTransform;

            _obstacleMask = Physics.DefaultRaycastLayers &
                ~LayerMask.GetMask("Ground");
        }

        public Vector3 ClipMovement(Vector3 movement, out Vector3 obstacleNormal)
        {
            obstacleNormal = Vector3.zero;

            movement.y = 0f;

            float distance = movement.magnitude;

            if (distance <= MinMovement)
            {
                return Vector3.zero;
            }

            Vector3 direction = movement / distance;

            float radius = Mathf.Max(MinimumCapsuleRadius, _agent.radius - Clearance);

            float halfSegment = Mathf.Max(
                0f,
                _agent.height * 0.5f - radius);

            Vector3 center = _moverTransform.position +
                Vector3.up * (_agent.baseOffset + _agent.height * 0.5f);

            Vector3 point1 = center + Vector3.up * halfSegment;
            Vector3 point2 = center - Vector3.up * halfSegment;

            int hitCount = Physics.CapsuleCastNonAlloc(
                point1,
                point2,
                radius,
                direction,
                _hits,
                distance + Clearance,
                _obstacleMask,
                QueryTriggerInteraction.Ignore);

            float nearestDistance = distance + Clearance;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _hits[i];

                if (hit.collider == null)
                {
                    continue;
                }

                Transform obstacle = hit.collider.transform;

                if (obstacle == _moverTransform ||
                    obstacle.IsChildOf(_moverTransform))
                {
                    continue;
                }

                if (Physics.GetIgnoreLayerCollision(
                    _moverTransform.gameObject.layer,
                    obstacle.gameObject.layer))
                {
                    continue;
                }

                if (hit.normal.y > GroundNormalMinimumUp)
                {
                    continue;
                }

                if (Vector3.Dot(direction, hit.normal) >= OpposingNormalTolerance)
                {
                    continue;
                }

                if (hit.distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = hit.distance;
                obstacleNormal = hit.normal;
            }

            if (obstacleNormal == Vector3.zero)
            {
                return movement;
            }

            float safeDistance = Mathf.Max(
                0f,
                nearestDistance - Clearance);

            return direction * Mathf.Min(distance, safeDistance);
        }
    }
}
