using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Environment
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshSurface))]
    public sealed class NavMeshRuntimeBuilder : MonoBehaviour
    {
        [SerializeField] private bool _buildOnAwake = true;
        [SerializeField] private bool _logBuild = true;

        private void Awake()
        {
            if (!_buildOnAwake)
            {
                return;
            }

            NavMeshSurface surface = GetComponent<NavMeshSurface>();
            if (surface == null)
            {
                return;
            }

            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~0;
            Physics.SyncTransforms();
            surface.BuildNavMesh();

            if (_logBuild)
            {
                Debug.Log("NavMeshRuntimeBuilder: NavMesh built for TestTerrain.", this);
            }
        }
    }
}
