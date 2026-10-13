using System;
using UnityEngine;
using GameManagers;
using UI;
using UnloadingArea;
using UnloadingArea.Trading;

namespace Levels
{
    public class LevelCompletionTracker : MonoBehaviour
    {
        private const int MinimumLevelIndex = 1;
        private const int MinimumRequiredCount = 1;

        [SerializeField] private LevelCatalog _catalog;
        [SerializeField, Min(MinimumLevelIndex)] private int _levelIndex = MinimumLevelIndex;
        [SerializeField, Min(MinimumRequiredCount)] private int _requiredCount = MinimumRequiredCount;

        private int _completedCount;
        private bool _isCompleted;
        private UnloadZone[] _unloadZones = Array.Empty<UnloadZone>();

        public event Action Completed;

        public bool IsCompleted => _isCompleted;

        private void Awake()
        {
            _unloadZones = FindObjectsOfType<UnloadZone>(true);
        }

        private void OnEnable()
        {
            foreach (UnloadZone zone in _unloadZones)
            {
                if (zone == null) continue;
                zone.Loaded += NotifyZoneCompleted;
            }
        }

        private void OnDisable()
        {
            foreach (UnloadZone zone in _unloadZones)
            {
                if (zone == null) continue;
                zone.Loaded -= NotifyZoneCompleted;
            }
        }

        private void NotifyZoneCompleted(Trader _)
        {
            if (_isCompleted)
            {
                return;
            }

            _completedCount++;

            int requiredCount = Mathf.Max(
                MinimumRequiredCount,
                _requiredCount);

            if (_completedCount < requiredCount)
            {
                return;
            }

            if (_catalog == null)
            {
                Debug.LogError(
                    "LevelCompletionTracker: LevelCatalog is not assigned.",
                    this);

                return;
            }

            LevelDefinition level =
                _catalog.GetByIndex(_levelIndex);

            if (level == null)
            {
                Debug.LogError(
                    $"LevelCompletionTracker: level {_levelIndex} is missing in LevelCatalog.",
                    this);

                return;
            }

            if (!LevelProgressService.IsUnlocked(_levelIndex))
            {
                Debug.LogError(
                    $"LevelCompletionTracker: level {_levelIndex} is locked. Check Level Index.",
                    this);

                return;
            }

            CompleteLevel(level);
        }

        private void CompleteLevel(LevelDefinition level)
        {
            _isCompleted = true;

            Completed?.Invoke();

            LevelProgressService.CompleteLevel(
                _levelIndex,
                level.CompletionScore);

            PlayWinSound();
            ShowWinWindow();
        }

        private void PlayWinSound()
        {
            if (SoundManager.Instance == null)
            {
                return;
            }

            SoundManager.Instance.PlayWinSound();
        }

        private void ShowWinWindow()
        {
            if (WinWindowController.Instance != null)
            {
                WinWindowController.Instance.Show();
                return;
            }

            Debug.LogError(
                "LevelCompletionTracker: WinWindowController is missing.",
                this);
        }
    }
}
