using Controller;
using UnityEngine;
using UnityEngine.AI;

namespace Spawners.Footprints
{
    [RequireComponent(typeof(FootprintPool))]
    public sealed class FootprintSpawner : MonoBehaviour
    {
        [Header("Footprints")]
        [SerializeField] private Sprite _leftFootprint;
        [SerializeField] private Sprite _rightFootprint;
        [SerializeField] private Transform _leftFoot;
        [SerializeField] private Transform _rightFoot;
        [SerializeField, Min(0.001f)] private float _footprintScale = 0.08f;
        [SerializeField, Min(0.01f)] private float _groundOffset = 0.015f;
        [SerializeField, Min(0.01f)] private float _navMeshSampleDistance = 1.5f;
        [SerializeField] private Color _color = new(1f, 1f, 1f, 0.65f);

        private Mover _mover;
        private FootprintPool _pool;

        private void Awake()
        {
            _mover = GetComponentInParent<Mover>();
            Transform playerTransform = _mover != null ? _mover.transform : transform.root;

            if (_leftFoot == null)
                _leftFoot = FindChildRecursive(playerTransform, "Toes_L");
            if (_rightFoot == null)
                _rightFoot = FindChildRecursive(playerTransform, "Toes_R");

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
            if (!isActiveAndEnabled || _pool == null || _mover == null || !_mover.IsMoving || foot == null || sprite == null)
                return;

            Vector3 position = foot.position;
            Vector3 normal = Vector3.up;
            if (NavMesh.SamplePosition(foot.position, out NavMeshHit navMeshHit, _navMeshSampleDistance, NavMesh.AllAreas))
            {
                position = navMeshHit.position;
                if (navMeshHit.normal.sqrMagnitude > 0.001f)
                    normal = navMeshHit.normal.normalized;
            }

            Vector3 facing = Vector3.ProjectOnPlane(_mover.transform.forward, normal).normalized;
            if (facing.sqrMagnitude < 0.001f)
                facing = Vector3.ProjectOnPlane(_mover.transform.right, normal).normalized;

            position += normal * _groundOffset;
            Quaternion rotation = Quaternion.LookRotation(normal, facing);
            _pool.Spawn(sprite, position, rotation, _footprintScale, _color);
        }

        private static Transform FindChildRecursive(Transform parent, string childName)
        {
            if (parent == null)
                return null;
            if (parent.name == childName)
                return parent;

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindChildRecursive(parent.GetChild(i), childName);
                if (found != null)
                    return found;
            }

            return null;
        }
    }
}
