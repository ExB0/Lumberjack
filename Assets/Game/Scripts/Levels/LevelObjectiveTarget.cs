using System;
using Controller;
using UnityEngine;

namespace Levels
{
    [RequireComponent(typeof(Collider))]
    public sealed class LevelObjectiveTarget : MonoBehaviour
    {
        [SerializeField] private LevelObjectivesTracker _tracker;
        [SerializeField] private string _objectiveId;

        [Header("Tutorial Sequence")]
        [Tooltip("Объект, который нужно включить после достижения этой точки")]
        [SerializeField] private GameObject _nextMarkerToEnable;

        [Header("Collision Settings")]
        [Tooltip("Слой игрока, при касании которого сработает цель")]
        [SerializeField] private LayerMask _playerLayerMask;
        [SerializeField] private bool _isDisable = true;

        public event Action Reached;

        private Collider _trigger;
        private bool _alreadyReported;
        private bool _arrivalReported;

        private void Awake()
        {
            if (!TryGetComponent(out _trigger))
            {
                Debug.LogError("LevelObjectiveTarget: Collider не найден.", this);
                enabled = false;
                return;
            }

            if (!_trigger.isTrigger)
            {
                Debug.LogError("LevelObjectiveTarget requires a trigger Collider.", this);
            }

            if (_tracker == null)
            {
                Debug.LogError("LevelObjectiveTarget: Tracker is not assigned.", this);
                enabled = false;
                return;
            }
        }

        private void OnEnable()
        {
            if (_tracker == null)
            {
                return;
            }

            _tracker.Initialize();
            _tracker.ProgressChanged += OnProgressChanged;

            foreach (LevelObjectiveState objective in _tracker.Objectives)
            {
                if (objective.Definition.Id == _objectiveId)
                {
                    OnProgressChanged(objective);
                    break;
                }
            }
        }

        private void OnDisable()
        {
            if (_tracker != null)
            {
                _tracker.ProgressChanged -= OnProgressChanged;
            }
        }

        private void OnProgressChanged(LevelObjectiveState objective)
        {
            if (objective.Definition.Id != _objectiveId)
            {
                return;
            }
         
            if (objective.IsComplete)
            {
                CompleteTarget();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_alreadyReported || _arrivalReported)
            {
                return;
            }
            if (_tracker == null)
            {
                return;
            }

            if ((_playerLayerMask.value & (1 << other.gameObject.layer)) == 0)
            {
                return;
            }

            if (other.GetComponentInParent<Mover>() == null)
            {
                return;
            }

            _arrivalReported = true;
            Reached?.Invoke();

            _tracker.ReportReached(_objectiveId);

            CompleteTarget();
        }

        private void CompleteTarget()
        {
            _alreadyReported = true;

            if (_nextMarkerToEnable != null)
            {
                _nextMarkerToEnable.SetActive(true);
            }

            if (_isDisable)
            {
                gameObject.SetActive(false);
            }
        }
    }
}