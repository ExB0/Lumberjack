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
        private const int MaximumSpeedBonus = 100;
        private const float SpeedBonusReferenceSeconds = 300f;

        [SerializeField] private LevelCatalog _catalog;
        [SerializeField, Min(MinimumLevelIndex)] private int _levelIndex = MinimumLevelIndex;
        [SerializeField, Min(MinimumRequiredCount)] private int _requiredCount = MinimumRequiredCount;
        [SerializeField] private LevelObjectivesTracker _objectivesTracker;
        [SerializeField] private ObjectiveCompletionToast _objectiveCompletionToast;

        private int _completedCount;
        private bool _isCompleted;
        private UnloadZone[] _unloadZones;

        public event Action Completed;

        public bool IsCompleted => _isCompleted;

        private void Awake()
        {
            _unloadZones = GetComponentsInChildren<UnloadZone>(true);
            if (_objectivesTracker == null)
            {
                _objectivesTracker = GetComponent<LevelObjectivesTracker>();
            }
        }

        private void OnEnable()
        {
            if (_objectivesTracker != null)
            {
                _objectivesTracker.Initialize();
                _objectivesTracker.AllObjectivesCompleted += OnAllObjectivesCompleted;
            }

            if (_objectiveCompletionToast != null)
            {
                _objectiveCompletionToast.Finished += CompleteLevel;
            }

            foreach (UnloadZone zone in _unloadZones)
            {
                if (zone == null)
                {
                    continue;
                }
                zone.Loaded += NotifyZoneCompleted;
            }
        }

        private void OnDisable()
        {
            if (_objectivesTracker != null)
            {
                _objectivesTracker.AllObjectivesCompleted -= OnAllObjectivesCompleted;
            }

            foreach (UnloadZone zone in _unloadZones)
            {
                if (zone == null)
                {
                    continue;
                }
                zone.Loaded -= NotifyZoneCompleted;
            }

            if (_objectiveCompletionToast != null)
            {
                _objectiveCompletionToast.Finished -= CompleteLevel;
            }
        }

        public void NotifyHelperUpgraded(int skillLevel, int lowestSkillLevel)
        {
            if (_objectivesTracker != null)
            {
                _objectivesTracker.ReportHelperUpgraded(skillLevel, lowestSkillLevel);
            }
        }

        private void NotifyZoneCompleted(Trader _)
        {
            if (_objectivesTracker != null && _objectivesTracker.HasObjectives)
            {
                return;
            }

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

        private void OnAllObjectivesCompleted()
        {
            if (_catalog == null)
            {
                Debug.LogError("LevelCompletionTracker: LevelCatalog is not assigned.", this);
                return;
            }

            LevelDefinition level = _catalog.GetByIndex(_levelIndex);
            if (level == null)
            {
                Debug.LogError($"LevelCompletionTracker: level {_levelIndex} is missing in LevelCatalog.", this);
                return;
            }

            if (!LevelProgressService.IsUnlocked(_levelIndex))
            {
                Debug.LogError($"LevelCompletionTracker: level {_levelIndex} is locked. Check Level Index.", this);
                return;
            }

            CompleteLevel(level);
        }

        private void CompleteLevel(LevelDefinition level)
        {
            int speedBonus = Mathf.FloorToInt(
                MaximumSpeedBonus / (1f + Time.timeSinceLevelLoad / SpeedBonusReferenceSeconds));
            int score = (int)Math.Min((long)level.CompletionScore + speedBonus, int.MaxValue);

            _isCompleted = true;
            Completed?.Invoke();

            LevelProgressService.CompleteLevel(_levelIndex, score);
        }

        private void CompleteLevel()
        {
            if (_isCompleted == false)
            {
                return;
            }

            ShowWinWindow();
            PlayWinSound();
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