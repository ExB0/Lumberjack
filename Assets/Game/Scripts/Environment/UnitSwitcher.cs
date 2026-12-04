using System;
using UnityEngine;

namespace Environment
{
    public class UnitSwitcher : MonoBehaviour
    {
        [SerializeField] private GameObject _unit;

        public static T Create<T>(
            T prefab,
            Vector3 position,
            Quaternion rotation,
            Transform parent,
            Action<T> beforeActivation = null)
            where T : Component
        {
            if (beforeActivation == null)
            {
                return Instantiate(prefab, position, rotation, parent);
            }

            GameObject staging = new GameObject("Unit Spawn");
            staging.SetActive(false);
            staging.transform.SetParent(parent, false);

            try
            {
                T unit = Instantiate(prefab, position, rotation, staging.transform);
                beforeActivation(unit);
                unit.transform.SetParent(parent, true);
                return unit;
            }
            finally
            {
                Destroy(staging);
            }
        }

        public GameObject Create(Transform spawnPoint, Transform parent)
        {
            if (_unit == null)
            {
                return null;
            }

            return Create(_unit.transform, spawnPoint.position, spawnPoint.rotation, parent).gameObject;
        }
    }
}