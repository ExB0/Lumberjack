using UnityEngine;

namespace GameResources
{
    public class StumpSwitcher : MonoBehaviour
    {
        [Tooltip("Перетащите сюда упавший пенек SM_Generic_Tree_01_Stump (1)")]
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
