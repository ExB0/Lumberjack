using UnityEngine;

namespace UI
{
    public class Switcher : MonoBehaviour
    {
        [SerializeField] private GameObject _houseUnloadZone;

        private void OnEnable()
        {
            _houseUnloadZone.SetActive(true);
        }

        private void OnDisable()
        {
            _houseUnloadZone.SetActive(false);
        }
    }
}