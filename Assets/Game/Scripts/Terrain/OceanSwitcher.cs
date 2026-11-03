using UnityEngine;
using Water;

namespace Terrain
{
    public class OceanSwitcher : MonoBehaviour
    {
        private void Awake()
        {
            GetComponentInChildren<LowPolyOcean>(true).gameObject.SetActive(true);
        }
    }
}