using UnityEngine;
using Spawners;
using Spawners.Footprints;

namespace Player
{
    public class PlayerAnimationEvents : MonoBehaviour
    {
        [SerializeField] private Harvester _harvester;
        [SerializeField] private ParticleSpawner _footstepParticles;
        [SerializeField] private FootprintSpawner _footprints;

        public void AnimationHit()
        {
            if (_harvester != null)
                _harvester.AnimationHit();
        }

        public void AnimationFootstep()
        {
            if (_footstepParticles != null && _harvester != null)
                _footstepParticles.Play(_harvester.transform.position);
        }

        public void SpawnLeftFootprint() =>
            _footprints?.SpawnLeftFootprint();

        public void SpawnRightFootprint() =>
            _footprints?.SpawnRightFootprint();
    }
}
