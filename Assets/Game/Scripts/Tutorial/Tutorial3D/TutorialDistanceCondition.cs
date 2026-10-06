using Player;
using UnityEngine;

namespace Tutorial.Tutorial3D
{
    public class TutorialDistanceCondition : ITutorialStepCondition
    {
        private readonly Transform _target;
        private readonly float _distanceSquared;
        private readonly Harvester _harvester;

        public TutorialDistanceCondition(Transform target, float distance, Harvester harvester)
        {
            _target = target;
            _distanceSquared = Mathf.Max(0f, distance) * Mathf.Max(0f, distance);
            _harvester = harvester;
        }

        public bool IsComplete
        {
            get
            {
                return _harvester != null &&
                       _target != null &&
                       (_harvester.transform.position - _target.position).sqrMagnitude <= _distanceSquared;
            }
        }

        public void Dispose()
        {
        }
    }
}
