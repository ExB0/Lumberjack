using System;

using GameManagers;
using UI;

using UnityEngine;

namespace Levels
{
    public class LevelCompletionTracker : MonoBehaviour
    {
        [SerializeField] private LevelCatalog _catalog;

        [SerializeField, Min(1)] private int _levelIndex = 1;

        [SerializeField, Min(1)] private int _requiredCount = 1;

        private int _completedCount;
        private bool _isCompleted;

        public bool IsCompleted => _isCompleted;

        public event Action Completed;

        public void NotifyZoneCompleted()
        {
            if (_isCompleted)
                return;

            _completedCount++;

            if (_completedCount < Mathf.Max(1, _requiredCount))
                return;

            if (_catalog == null)
            {
                Debug.LogError(
                    "Не назначен Catalog в LevelCompletionTracker.",
                    this);

                return;
            }

            LevelDefinition level = _catalog.GetByIndex(_levelIndex);

            if (level == null)
            {
                Debug.LogError(
                    $"В каталоге отсутствует уровень {_levelIndex}.",
                    this);

                return;
            }

            if (!LevelProgressService.IsUnlocked(_levelIndex))
            {
                Debug.LogError(
                    $"Уровень {_levelIndex} закрыт. Проверь Level Index.",
                    this);

                return;
            }

            _isCompleted = true;

            Completed?.Invoke();

            LevelProgressService.CompleteLevel(
                _levelIndex,
                level.CompletionScore);

            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayWinSound();

            if (WinWindowController.Instance != null)
                WinWindowController.Instance.Show();
            else
                Debug.LogError(
                    "WinWindowController отсутствует в игре.",
                    this);
        }
    }
}