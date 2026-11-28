using Spawners.Footprints;
using UnityEngine;

namespace Player
{
    public class PlayerAnimationEvents : MonoBehaviour
    {
        [SerializeField] private Harvester _harvester;
        [SerializeField] private LegSpawnersControler _legSpawnersControler;
        [SerializeField] private PlayerFootsteps _footsteps;

        public void AnimationHit()
        {
            if (_harvester != null)
            {
                _harvester.HitAndCancel();
            }
        }

        public void AnimationFootstep()
        {
            if (_footsteps != null)
            {
                _footsteps.PlayStep();
            }

            if (_legSpawnersControler != null && _legSpawnersControler.FootstepDust != null)
            {
                _legSpawnersControler.FootstepDust.Play(transform.position);
            }
        }

        public void SpawnLeftFootprint()
        {
            if (_legSpawnersControler == null)
            {
                return;
            }
            
            _legSpawnersControler.FootprintSpawner.SpawnLeftFootprint();
        }

        public void SpawnRightFootprint()
        {
            if (_legSpawnersControler == null)
            {
                return;
            }

            _legSpawnersControler.FootprintSpawner.SpawnRightFootprint();
        }
    }
}