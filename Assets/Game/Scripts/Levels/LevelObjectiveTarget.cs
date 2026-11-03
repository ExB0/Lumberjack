using Controller;
using Tutorial.Tutorial3D;
using UnityEngine;

namespace Levels
{
    [RequireComponent(typeof(Collider))]
    public sealed class LevelObjectiveTarget : MonoBehaviour
    {
        [SerializeField] private LevelObjectivesTracker _tracker;
        [SerializeField] private string _objectiveId;
        [SerializeField] private GameObject _markerVisual;

        private Collider _trigger;
        private TutorialController _tutorialController;

        private void Awake()
        {
            _trigger = GetComponent<Collider>();
            _tutorialController = GetComponent<TutorialController>();

            if (!_trigger.isTrigger)
                Debug.LogError("LevelObjectiveTarget requires a trigger Collider.", this);

            if (_tracker == null)
                Debug.LogError("LevelObjectiveTarget: Tracker is not assigned.", this);

            //_markerVisual.SetActive(_tutorialController.StartOnAwake);
        }

        private void OnEnable()
        {
            if (_tracker == null) 
                return;

            _tracker.Initialize();
            _tracker.ProgressChanged += OnProgressChanged;
            foreach (var objective in _tracker.Objectives)
                OnProgressChanged(objective);
        }

        private void OnDisable()
        {
            if (_tracker != null) _tracker.ProgressChanged -= OnProgressChanged;
        }

        private void OnProgressChanged(LevelObjectiveState objective)
        {
            if (objective.Definition.Id == _objectiveId && _markerVisual != null)
                _markerVisual.SetActive(!objective.IsComplete);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<Mover>() == null)
                return;

            _tracker.ReportReached(_objectiveId);
        }
    }
}
