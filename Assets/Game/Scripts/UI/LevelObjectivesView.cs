using System.Collections.Generic;
using Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class LevelObjectivesView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private LevelObjectivesTracker _tracker;
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private GameObject _window;
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private Transform _content;
        [SerializeField] private LevelObjectiveRowView _rowPrefab;
        [SerializeField] private TMP_Text _completionText;

        private readonly List<LevelObjectiveRowView> _rows = new();
        private bool _hasBuiltRows;

        private void Awake()
        {
            if (_tracker == null)
            {
                Debug.LogError("LevelObjectivesView: Tracker is not assigned.", this);
                enabled = false;
                return;
            }

            _tracker.Initialize();

            if (_window != null)
                _window.SetActive(false);

            if (_scrollRect != null)
            {
                _scrollRect.horizontal = false;
                _scrollRect.vertical = true;
                _scrollRect.movementType = ScrollRect.MovementType.Clamped;
            }
        }

        private void OnEnable()
        {
            if (_openButton != null)
                _openButton.onClick.AddListener(Open);

            if (_closeButton != null)
                _closeButton.onClick.AddListener(Close);

            if (_tracker != null)
            {
                _tracker.ProgressChanged += OnProgressChanged;
                _tracker.Initialize();
            }
        }

        private void Start()
        {
            BuildRows();
            Refresh();
        }

        private void OnDisable()
        {
            if (_openButton != null)
                _openButton.onClick.RemoveListener(Open);

            if (_closeButton != null)
                _closeButton.onClick.RemoveListener(Close);

            if (_tracker != null)
                _tracker.ProgressChanged -= OnProgressChanged;
        }

        public void Toggle()
        {
            if (_window == null)
                return;

            if (_window.activeSelf)
                Close();
            else
                Open();
        }

        public void Open()
        {
            if (_window == null)
                return;

            BuildRows();
            Refresh();
            _window.SetActive(true);
        }

        public void Close()
        {
            if (_window != null)
                _window.SetActive(false);
        }

        private void OnProgressChanged(LevelObjectiveState _)
        {
            Refresh();
        }

        private void BuildRows()
        {
            if (_hasBuiltRows || _tracker == null || _content == null || _rowPrefab == null)
                return;

            IReadOnlyList<LevelObjectiveState> objectives = _tracker.Objectives;
            foreach (LevelObjectiveState objective in objectives)
            {
                LevelObjectiveRowView row = Instantiate(_rowPrefab, _content);
                row.Bind(objective);
                _rows.Add(row);
            }

            _hasBuiltRows = true;
        }

        private void Refresh()
        {
            if (_tracker == null)
                return;

            BuildRows();

            IReadOnlyList<LevelObjectiveState> objectives = _tracker.Objectives;
            int completedCount = 0;

            for (int i = 0; i < objectives.Count; i++)
            {
                LevelObjectiveState objective = objectives[i];
                if (objective.IsComplete)
                    completedCount++;

                if (i < _rows.Count)
                    _rows[i].Bind(objective);
            }

            if (_completionText != null)
                _completionText.text = $"{completedCount} / {objectives.Count}";
        }
    }
}
