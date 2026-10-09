using UnityEngine;
using Water;

namespace Scripts
{
    public class OceanSwitcher : MonoBehaviour
    {
        private void Awake()
        {
            GetComponentInChildren<LowPolyOcean>(true).gameObject.SetActive(true);
        }
    }
}