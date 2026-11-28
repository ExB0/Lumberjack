using System.Collections.Generic;
using Levels;
using TMPro;
using UnityEngine;
using YG;

namespace UI
{
    public sealed class LevelObjectivesView : MonoBehaviour
    {
        private readonly List<LevelObjectiveRowView> _rows = new();

        [Header("References")]
        [SerializeField] private LevelObjectivesTracker _tracker;

        [SerializeField] private Transform _content;

        [SerializeField] private LevelObjectiveRowView _rowPrefab;

        [SerializeField] private TMP_Text _completionText;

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
        }

        private void Start()
        {
            Refresh();
        }

        private void OnEnable()
        {
            if (_tracker != null)
            {
                _tracker.ProgressChanged += OnProgressChanged;
                YG2.onSwitchLang += OnLanguageChanged;
                _tracker.Initialize();
            }
        }

        private void OnDisable()
        {
            YG2.onSwitchLang -= OnLanguageChanged;

            if (_tracker != null)
            {
                _tracker.ProgressChanged -= OnProgressChanged;
            }
        }

        public void Open()
        {
            Refresh();
        }

        private void BuildRows()
        {
            if (_hasBuiltRows || _tracker == null || _content == null || _rowPrefab == null)
            {
                return;
            }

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
            {
                return;
            }

            BuildRows();

            IReadOnlyList<LevelObjectiveState> objectives = _tracker.Objectives;
            int completedCount = 0;

            for (int i = 0; i < objectives.Count; i++)
            {
                LevelObjectiveState objective = objectives[i];
                if (objective.IsComplete)
                {
                    completedCount++;
                }

                if (i < _rows.Count)
                {
                    _rows[i].Bind(objective);
                }
            }

            if (_completionText != null)
            {
                _completionText.text = $"{completedCount} / {objectives.Count}";
            }
        }

        private void OnLanguageChanged(string language)
        {
            Refresh();
        }

        private void OnProgressChanged(LevelObjectiveState _)
        {
            Refresh();
        }
    }
}