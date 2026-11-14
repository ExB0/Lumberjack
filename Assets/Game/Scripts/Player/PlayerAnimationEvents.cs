using Spawners.Footprints;
using UnityEngine;

namespace Player
{
    public class PlayerAnimationEvents : MonoBehaviour
    {
        [SerializeField] private Harvester _harvester;
        [SerializeField] private LegSpawnersControler _legSpawnersControler;

        public void AnimationHit()
        {
            if (_harvester != null)
            {
                _harvester.HitAndCancel();
            }
        }

        public void AnimationFootstep()
        {
            if (_legSpawnersControler.FootstepDust != null && _harvester != null)
                _legSpawnersControler.FootstepDust.Play(_harvester.transform.position);
        }

        public void SpawnLeftFootprint()
        {
            if(_legSpawnersControler == null) 
                return;

            _legSpawnersControler.FootprintSpawner.SpawnLeftFootprint();
        }

        public void SpawnRightFootprint()
        {
            if (_legSpawnersControler == null)
                return;

            _legSpawnersControler.FootprintSpawner.SpawnRightFootprint();
        }
    }
}