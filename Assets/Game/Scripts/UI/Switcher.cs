using UnityEngine;

namespace UI
{
    public class Switcher : MonoBehaviour
    {
        [SerializeField] private GameObject _houseUnloadZone;

        private void OnEnable()
        {
            if (_houseUnloadZone != null)
            {
                _houseUnloadZone.SetActive(true);
            }
        }

        private void OnDisable()
        {
            if (_houseUnloadZone != null)
            {
                _houseUnloadZone.SetActive(false);
            }
        }
    }
}