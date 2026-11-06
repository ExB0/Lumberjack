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

        [Header("Tutorial Sequence")]
        [Tooltip("Объект, который нужно включить после достижения этой точки")]
        [SerializeField] private GameObject _nextMarkerToEnable;

        [Header("Collision Settings")]
        [Tooltip("Слой игрока, при касании которого сработает цель")]
        [SerializeField] private LayerMask _playerLayerMask;

        public event Action Reached;

        private Collider _trigger;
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
        }

        private void OnEnable()
        {
            if (_tracker == null) return;

            _tracker.Initialize();
            _tracker.ProgressChanged += OnProgressChanged;
        }

        private void OnDisable()
        {
            if (_tracker != null) _tracker.ProgressChanged -= OnProgressChanged;
        }

        private void OnProgressChanged(LevelObjectiveState objective)
        {
            if (objective.Definition.Id != _objectiveId) return;

            // Если цель уже выполнена, помечаем, чтобы не срабатывало дважды
            if (objective.IsComplete)
                _alreadyReported = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_alreadyReported) return;
            if (_tracker == null) return;

            // Проверка слоя Player
            if ((_playerLayerMask.value & (1 << other.gameObject.layer)) == 0)
                return;

            if (other.GetComponentInParent<Mover>() == null) return;

            _alreadyReported = true;

            // 1. Сообщаем трекеру о достижении цели
            _tracker.ReportReached(_objectiveId);
            Reached?.Invoke();

            // 2. Включаем СЛЕДУЮЩИЙ маркер, если он указан
            if (_nextMarkerToEnable != null)
                _nextMarkerToEnable.SetActive(true);

            // 3. Отключаем ТЕКУЩИЙ объект (себя), чтобы игрок больше в него не въехал
            gameObject.SetActive(false);
        }
    }
}