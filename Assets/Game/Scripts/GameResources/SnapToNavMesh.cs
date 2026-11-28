using UnityEngine;
using UnityEngine.AI;

namespace GameResources
{
    [DisallowMultipleComponent]
    public class SnapToNavMesh : MonoBehaviour
    {
        [Tooltip("Радиус поиска ближайшей точки NavMesh. Должен покрывать ошибку расстановки руками.")]
        [SerializeField] private float _maxSampleDistance = 5f;

        [SerializeField] private bool _snapOnStart = true;

        private void Start()
        {
            if (_snapOnStart)
            {
                Snap();
            }
        }

        [ContextMenu("Snap Now")]
        public void Snap()
        {
            if (!NavMesh.SamplePosition(
                    transform.position,
                    out NavMeshHit hit,
                    _maxSampleDistance,
                    NavMesh.AllAreas))
            {
                Debug.LogWarning(
                    $"{name}: NavMesh не найден в радиусе {_maxSampleDistance}м от {transform.position}",
                    this);
                return;
            }

            transform.position = hit.position;
        }
    }
}
