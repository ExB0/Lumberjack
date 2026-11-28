using UnityEngine;
using UnityEngine.AI;

namespace Controller
{
    public sealed class NavMeshMovement
    {
        private const float DirectionThresholdSquared = 0.001f;

        private readonly NavMeshAgent _agent;
        private readonly Transform _moverTransform;

        public NavMeshMovement(NavMeshAgent agent, Transform moverTransform)
        {
            _agent = agent;
            _moverTransform = moverTransform;
            _agent.updateRotation = false;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        }

        public Vector3 Move(Vector3 movement)
        {
            if (!_agent.enabled || !_agent.isOnNavMesh)
            {
                return Vector3.zero;
            }

            Vector3 previousPosition = _moverTransform.position;

            _agent.nextPosition = previousPosition + movement;
            _moverTransform.position = _agent.nextPosition;

            Vector3 actualMovement = _moverTransform.position - previousPosition;
            actualMovement.y = 0f;

            return actualMovement;
        }

        public void Face(Vector3 direction)
        {
            if (direction.sqrMagnitude > DirectionThresholdSquared)
            {
                _moverTransform.rotation = Quaternion.LookRotation(direction);
            }
        }

        public void Stop()
        {
            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.velocity = Vector3.zero;
            }
        }
    }
}