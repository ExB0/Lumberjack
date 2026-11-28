using System.Collections.Generic;
using UnityEngine;
using Loot;

namespace GameResources
{
    public sealed class ResourceRegistry : MonoBehaviour
    {
        private readonly List<Resource> _resources = new();

        public int Count => _resources.Count;

        public void Register(Resource resource)
        {
            if (resource == null)
            {
                return;
            }

            if (resource.gameObject.scene != gameObject.scene)
            {
                return;
            }

            if (!resource.IsAvailable)
            {
                return;
            }
            if (!_resources.Contains(resource))
            {
                _resources.Add(resource);
            }
        }

        public void Unregister(Resource resource)
        {
            if (resource == null)
            {
                return;
            }

            _resources.Remove(resource);
        }

        public bool TryReserveNearest(
            LootType lootType,
            Vector3 origin,
            MonoBehaviour owner,
            ISet<Resource> excludedResources,
            out Resource result)
        {
            result = null;

            if (!isActiveAndEnabled || owner == null)
            {
                return false;
            }

            float nearestSquaredDistance =
                float.PositiveInfinity;

            for (int i = _resources.Count - 1; i >= 0; i--)
            {
                Resource candidate = _resources[i];

                if (candidate == null)
                {
                    _resources.RemoveAt(i);
                    continue;
                }

                if (candidate.LootType != lootType)
                {
                    continue;
                }

                if (!candidate.CanReserve(owner))
                {
                    continue;
                }

                if (excludedResources != null &&
                    excludedResources.Contains(candidate))
                {
                    continue;
                }

                Vector3 difference =
                    candidate.transform.position - origin;

                float squaredDistance =
                    difference.sqrMagnitude;

                if (squaredDistance >= nearestSquaredDistance)
                {
                    continue;
                }

                nearestSquaredDistance = squaredDistance;
                result = candidate;
            }

            if (result == null)
            {
                return false;
            }

            if (result.TryReserve(owner))
            {
                return true;
            }

            result = null;

            return false;
        }
    }
}
