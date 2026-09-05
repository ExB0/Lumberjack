#if UNITY_EDITOR
using UnityEditor;
#endif

using Loot;
using UnityEngine;

namespace Player
{
    public class Collector : MonoBehaviour
    {
        [SerializeField] private float _distanceToCollect = 2f;
        [SerializeField] private LayerMask _layerMask;

        private readonly Collider[] _colliders = new Collider[10];

        private void FixedUpdate()
        {
            int numberOfColliders = Physics.OverlapSphereNonAlloc(
                transform.position,
                _distanceToCollect,
                _colliders,
                _layerMask,
                QueryTriggerInteraction.Ignore
            );

            for (int i = 0; i < numberOfColliders; i++)
            {
                Collider detectedCollider = _colliders[i];

                if (detectedCollider == null)
                    continue;

                if (detectedCollider.TryGetComponent(out LootItem lootItem))
                {
                    lootItem.Collect(this);
                }
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Handles.DrawWireDisc(transform.position, Vector3.up, _distanceToCollect);
        }
#endif
    }
}
