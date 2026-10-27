using UnityEngine;

namespace UnloadingArea
{
    public class KeeperUnloadingZones : MonoBehaviour
    {
        private UnloadZone[] _unloadZones;

        public UnloadZone[] UnloadZones => _unloadZones;

        private void Awake()
        {
            _unloadZones = GetComponentsInChildren<UnloadZone>();
        }
    }
}