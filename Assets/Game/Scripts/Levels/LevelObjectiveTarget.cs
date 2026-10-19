using Controller;
using UnityEngine;

namespace Levels
{
    [RequireComponent(typeof(Collider))]
    public sealed class LevelObjectiveTarget : MonoBehaviour
    {
        [SerializeField] private LevelObjectivesTracker _tracker;
        [SerializeField] private string _objectiveId;

        private Collider _trigger;

        private void Awake()
        {
            _trigger = GetComponent<Collider>();

            if (!_trigger.isTrigger)
                Debug.LogError("LevelObjectiveTarget requires a trigger Collider.", this);

            if (_tracker == null)
                Debug.LogError("LevelObjectiveTarget: Tracker is not assigned.", this);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<Mover>() == null)
                return;

            _tracker?.ReportReached(_objectiveId);
        }
    }
}
