using System.Collections.Generic;
using Loot;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace GameResources
{
    [MovedFrom("Trees")]
    public sealed class ResourceRegistry : MonoBehaviour
    {
        [SerializeField]
        private Transform _resourcesRoot;

        private readonly List<Resource> _resources = new();

        public int Count => _resources.Count;

        private void Awake()
        {
            if (_resourcesRoot == null)
            {
                Debug.LogError("ResourceRegistry: assign Resources Root.", this);
                return;
            }

            Resource[] resources = _resourcesRoot.GetComponentsInChildren<Resource>(true);

            for (int i = 0; i < resources.Length; i++)
                resources[i].BindRegistry(this);
        }

        public void Register(Resource resource)
        {
            if (resource == null || !resource.IsAvailable ||
                resource.gameObject.scene != gameObject.scene || _resources.Contains(resource))
            {
                return;
            }

            _resources.Add(resource);
        }

        public void Unregister(Resource resource)
        {
            _resources.Remove(resource);
        }

        public bool TryReserveNearest(LootType lootType, Vector3 origin, MonoBehaviour owner,
                                      ISet<Resource> excluded, out Resource result)
        {
            result = null;

            if (!isActiveAndEnabled || owner == null)
                return false;

            float nearestSqrDistance = float.PositiveInfinity;

            for (int i = _resources.Count - 1; i >= 0; i--)
            {
                Resource candidate = _resources[i];

                if (candidate == null)
                {
                    _resources.RemoveAt(i);
                    continue;
                }

                if (candidate.LootType != lootType || !candidate.CanReserve(owner) ||
                    (excluded != null && excluded.Contains(candidate)))
                {
                    continue;
                }

                float sqrDistance = (candidate.InteractionPoint.position - origin).sqrMagnitude;

                if (sqrDistance >= nearestSqrDistance)
                    continue;

                nearestSqrDistance = sqrDistance;
                result = candidate;
            }

            if (result != null && result.TryReserve(owner))
                return true;

            result = null;
            return false;
        }
    }
}
