using System.Collections;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Paths
{
    [RequireComponent(typeof(NavMeshSurface))]
    public sealed class BridgeNavigation : MonoBehaviour
    {
        private NavMeshSurface _surface;
        private NavMeshData _runtimeData;
        private Coroutine _refresh;
        private bool _needsRefresh;

        internal static void RequestRefresh(Scene scene)
        {
            foreach (NavMeshSurface surface in NavMeshSurface.activeSurfaces)
            {
                if (surface.gameObject.scene != scene)
                {
                    continue;
                }

                if (!surface.TryGetComponent(out BridgeNavigation navigation))
                {
                    navigation = surface.gameObject.AddComponent<BridgeNavigation>();
                }

                navigation._surface = surface;
                navigation._needsRefresh = true;
                if (navigation._refresh == null)
                {
                    navigation._refresh = navigation.StartCoroutine(navigation.Refresh());
                }
            }
        }

        private IEnumerator Refresh()
        {
            while (_needsRefresh)
            {
                // Let the purchase finish disabling its trigger and collect only settled bridge geometry.
                do
                {
                    yield return null;
                } while (IsBridgeBuilding());

                _needsRefresh = false;
                if (_runtimeData == null)
                {
                    _runtimeData = new NavMeshData(_surface.agentTypeID)
                    {
                        name = _surface.name + " (Runtime)",
                        position = _surface.transform.position,
                        rotation = _surface.transform.rotation
                    };
                }

                Physics.SyncTransforms();
                yield return _surface.UpdateNavMesh(_runtimeData);

                if (_surface.navMeshData != _runtimeData)
                {
                    _surface.RemoveData();
                    _surface.navMeshData = _runtimeData;
                    _surface.AddData();
                }
            }

            _refresh = null;
        }

        private bool IsBridgeBuilding()
        {
            foreach (FloorFallController bridge in FindObjectsOfType<FloorFallController>())
            {
                if (bridge.gameObject.scene == gameObject.scene && bridge.IsBuilding)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnDestroy()
        {
            if (_runtimeData == null)
            {
                return;
            }

            NavMeshBuilder.Cancel(_runtimeData);
            Destroy(_runtimeData);
        }
    }
}
