using UnityEngine;

namespace GameResources
{
    public class StumpSwitcher : MonoBehaviour
    {
        [SerializeField] private GameObject _fallenStump;

        private void OnEnable()
        {
            if (_fallenStump != null)
            {
                _fallenStump.SetActive(false);
            }
        }

        private void OnDisable()
        {
            if (_fallenStump != null)
            {
                _fallenStump.SetActive(true);
            }
        }
    }
}