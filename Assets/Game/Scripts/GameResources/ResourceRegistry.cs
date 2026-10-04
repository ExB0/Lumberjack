using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Loot;

namespace GameResources
{
    public sealed class ResourceRegistry : MonoBehaviour
    {
        private readonly List<Resource> Resources = new();

        public int Count => Resources.Count;

        private void Awake()
        {
            Resource[] resources =
                GetComponentsInChildren<Resource>(true);

            for (int i = 0; i < resources.Length; i++)
            {
                resources[i].BindRegistry(this);
            }
        }

        public void Register(Resource resource)
        {
            if (resource == null)
            {
                return;
            }

            if (!resource.IsAvailable)
            {
                return;
            }

            if (resource.gameObject.scene != gameObject.scene)
            {
                return;
            }

            if (Resources.Contains(resource))
            {
                return;
            }

            Resources.Add(resource);
        }

        public void Unregister(Resource resource)
        {
            if (resource == null)
            {
                return;
            }

            Resources.Remove(resource);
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

            for (int i = Resources.Count - 1; i >= 0; i--)
            {
                Resource candidate = Resources[i];

                if (candidate == null)
                {
                    Resources.RemoveAt(i);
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