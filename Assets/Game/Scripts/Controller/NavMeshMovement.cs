using UnityEngine;
using UnityEngine.AI;

namespace Controller
{
    public sealed class NavMeshMovement
    {
        private const float RotationSmoothTime = 0.22f;
        private const float LeanSmoothTime = 0.12f;
        private const float LeanDegreesPerTurnSpeed = 0.015f;
        private const float MaxTurnLeanDegrees = 5f;

        private readonly NavMeshAgent _agent;
        private readonly Transform _moverTransform;
        private readonly Transform _visualTransform;
        private readonly Vector3 _visualBasePosition;
        private readonly Quaternion _visualBaseRotation;
        private float _rotationVelocity;
        private float _turnLeanDegrees;
        private float _turnLeanVelocity;

        public NavMeshMovement(NavMeshAgent agent, Transform moverTransform, Transform visualTransform)
        {
            _agent = agent;
            _moverTransform = moverTransform;
            _visualTransform = visualTransform;
            _visualBasePosition = visualTransform != null ? visualTransform.localPosition : Vector3.zero;
            _visualBaseRotation = visualTransform != null ? visualTransform.localRotation : Quaternion.identity;
            _agent.updateRotation = false;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        }

        public Vector3 Move(Vector3 movement)
        {
            if (!_agent.enabled || !_agent.isOnNavMesh)
                return Vector3.zero;

            Vector3 previousPosition = _moverTransform.position;
            _agent.Move(movement);

            Vector3 actualMovement = _moverTransform.position - previousPosition;
            actualMovement.y = 0f;
            return actualMovement;
        }

        public void Face(Vector3 direction)
        {
            if (direction.sqrMagnitude > 0.001f)
            {
                float targetYaw = Quaternion.LookRotation(direction).eulerAngles.y;
                float smoothedYaw = Mathf.SmoothDampAngle(
                    _moverTransform.eulerAngles.y,
                    targetYaw,
                    ref _rotationVelocity,
                    RotationSmoothTime,
                    Mathf.Infinity,
                    Time.deltaTime);

                _moverTransform.rotation = Quaternion.Euler(0f, smoothedYaw, 0f);
            }
            else
            {
                _rotationVelocity = 0f;
            }

            UpdateTurnLean();
        }

        private void UpdateTurnLean()
        {
            if (_visualTransform == null)
                return;

            float targetLean = Mathf.Clamp(
                -_rotationVelocity * LeanDegreesPerTurnSpeed,
                -MaxTurnLeanDegrees,
                MaxTurnLeanDegrees);
            _turnLeanDegrees = Mathf.SmoothDamp(
                _turnLeanDegrees,
                targetLean,
                ref _turnLeanVelocity,
                LeanSmoothTime,
                Mathf.Infinity,
                Time.deltaTime);

            _visualTransform.localPosition = _visualBasePosition;
            _visualTransform.localRotation = _visualBaseRotation * Quaternion.Euler(0f, 0f, _turnLeanDegrees);
        }

        public void Stop()
        {
            if (_agent.enabled && _agent.isOnNavMesh)
                _agent.velocity = Vector3.zero;
        }
    }
}
