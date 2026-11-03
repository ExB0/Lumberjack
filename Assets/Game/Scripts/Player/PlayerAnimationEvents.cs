using UnityEngine;
using Spawners;
using Spawners.Footprints;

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

        public void SpawnLeftFootprint() =>
            _legSpawnersControler.FootprintSpawner?.SpawnLeftFootprint();

        public void SpawnRightFootprint() =>
            _legSpawnersControler.FootprintSpawner?.SpawnRightFootprint();
    }
}