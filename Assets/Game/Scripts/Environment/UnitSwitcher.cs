using UnityEngine;

namespace Environment
{
    public class UnitSwitcher : MonoBehaviour
    {
        [SerializeField]
        private GameObject _unit;

        public GameObject Create(Transform spawnPoint, Transform parent)
        {
            if (_unit == null)
            {
                return null;
            }

            return Instantiate(_unit, spawnPoint.position, spawnPoint.rotation, parent);
        }
    }
}
