using UnityEngine;

namespace Spawners.Footprints 
{
    public class LegSpawnersControler : MonoBehaviour
    {
        private ParticleSpawner _footstepDust;
        private FootprintSpawner _footprintSpawner;

        public ParticleSpawner FootstepDust => _footstepDust;

        public FootprintSpawner FootprintSpawner => _footprintSpawner;

        private void Awake()
        {
            _footstepDust = GetComponent<ParticleSpawner>();
            _footprintSpawner = GetComponent<FootprintSpawner>();
        }
    }
}