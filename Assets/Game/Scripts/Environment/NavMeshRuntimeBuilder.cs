using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Environment
{
    /// <summary>
    /// TestTerrain's NavMeshSurface has no baked NavMeshData, so agents fail with
    /// "Failed to create agent because there is no valid NavMesh".
    /// This component builds the surface from scene colliders once on Awake.
    /// </summary>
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
