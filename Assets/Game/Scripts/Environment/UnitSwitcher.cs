using UnityEngine;

namespace Environment
{
    public class UnitSwitcher : MonoBehaviour
    {
        [SerializeField]
        private GameObject _unit;

        public GameObject Create(Vector3 position, Transform parent)
        {
            if (_unit == null)
            {
                return null;
            }

            return Instantiate(_unit, position, parent != null ? parent.rotation : Quaternion.identity, parent);
        }
    }
}