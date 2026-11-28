using Controller;
using UnityEngine;
using UnityEngine.AI;

namespace Spawners.Footprints
{
    [RequireComponent(typeof(FootprintPool))]
    public sealed class FootprintSpawner : MonoBehaviour
    {
        private const float GroundProbeStartOffset = 0.5f;
        private const float GroundProbeDistance = 2f;
        private const float AgentSpeedThresholdSquared = 0.001f;
        private const float FacingDirectionThresholdSquared = 0.001f;

        [Header("Footprints")]
        [SerializeField] private Sprite _leftFootprint;

        [SerializeField] private Sprite _rightFootprint;

        [SerializeField] private Transform _leftFoot;

        [SerializeField] private Transform _rightFoot;

        [SerializeField] private NavMeshAgent _agent;

        [SerializeField, Min(0.001f)] private float _footprintScale = 0.08f;

        [SerializeField, Min(0.01f)] private float _groundOffset = 0.015f;

        [SerializeField] private Color _color = new(1f, 1f, 1f, 0.65f);

        [Header("Movement Detection")]
        [Tooltip("Минимальная скорость агента (NavMeshAgent), при которой считаем, что он движется.")]
        [SerializeField, Min(0f)] private float _minVelocity = 0.05f;

        private Mover _mover;
        private FootprintPool _pool;

        private bool IsMoving
        {
            get
            {
                if (_mover != null && _mover.IsMoving)
                {
                    return true;
                }

                if (_agent != null && _agent.velocity.sqrMagnitude > _minVelocity * _minVelocity)
                {
                    return true;
                }

                return false;
            }
        }

        private void Awake()
        {
            _mover = GetComponentInParent<Mover>();

            if (_leftFootprint == null || _rightFootprint == null)
            {
                Debug.LogError($"{nameof(FootprintSpawner)} on {name} needs left and right footprint sprites.", this);
                enabled = false;
            }
        }

        private void Start() =>
            _pool = GetComponent<FootprintPool>();

        public void SpawnLeftFootprint() =>
            Spawn(_leftFoot, _leftFootprint);

        public void SpawnRightFootprint() =>
            Spawn(_rightFoot, _rightFootprint);

        private void Spawn(Transform foot, Sprite sprite)
        {
            if (!isActiveAndEnabled || _pool == null || !IsMoving || foot == null || sprite == null)
            {
                return;
            }

            Vector3 position = foot.position;
            Vector3 normal = Vector3.up;

            if (Physics.Raycast(foot.position + Vector3.up * GroundProbeStartOffset, Vector3.down,
                                out RaycastHit hit, GroundProbeDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                position = hit.point;
                normal = hit.normal;
            }

            Vector3 facing = Vector3.zero;

            if (_mover != null)
            {
                facing = _mover.transform.forward;
            }
            else if (_agent != null && _agent.velocity.sqrMagnitude > AgentSpeedThresholdSquared)
            {
                facing = _agent.velocity;
            }
            else
            {
                facing = transform.root.forward;
            }

            Vector3 planarFacing = Vector3.ProjectOnPlane(facing, normal).normalized;

            if (planarFacing.sqrMagnitude < FacingDirectionThresholdSquared)
            {
                planarFacing = Vector3.ProjectOnPlane(transform.root.right, normal).normalized;
            }

            position += normal * _groundOffset;

            Quaternion rotation = Quaternion.LookRotation(-normal, planarFacing);

            _pool.Spawn(sprite, position, rotation, _footprintScale, _color);
        }
    }
}