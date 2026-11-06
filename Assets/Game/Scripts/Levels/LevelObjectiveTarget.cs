using System;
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

        public event Action Reached;

        private Collider _trigger;
        private TutorialController _tutorialController;
        private bool _alreadyReported;

        private void Awake()
        {
            if (!TryGetComponent(out _trigger))
            {
                Debug.LogError("LevelObjectiveTarget: Collider не найден.", this);
                enabled = false;
                return;
            }

            if (!_trigger.isTrigger)
                Debug.LogError("LevelObjectiveTarget requires a trigger Collider.", this);

            if (_tracker == null)
            {
                Debug.LogError("LevelObjectiveTarget: Tracker is not assigned.", this);
                enabled = false;
                return;
            }

            // необ€зательный компонент Ч без ошибки, если его нет
            //_tutorialController = GetComponent<TutorialController>();

            //if (_markerVisual != null && _tutorialController != null)
            //    _markerVisual.SetActive(_tutorialController.StartOnAwake);
        }

        private void OnEnable()
        {
            if (_tracker == null) return;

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
            if (objective.Definition.Id != _objectiveId) return;

            if (_markerVisual != null)
                _markerVisual.SetActive(!objective.IsComplete);

            if (objective.IsComplete)
                _alreadyReported = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_alreadyReported) return;
            if (_tracker == null) return;
            if (other.GetComponentInParent<Mover>() == null) return;

            _alreadyReported = true;
            _tracker.ReportReached(_objectiveId); 
            Reached?.Invoke();                    
        }
    }
}