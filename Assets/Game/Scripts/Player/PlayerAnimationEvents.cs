using UnityEngine;
using Spawners;

namespace Player
{
    public class PlayerAnimationEvents : MonoBehaviour
    {
        [SerializeField] private Harvester _harvester;
        [SerializeField] private ParticleSpawner _footstepParticles;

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
    }
}
