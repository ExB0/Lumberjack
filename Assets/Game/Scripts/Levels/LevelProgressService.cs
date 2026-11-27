using System;
using System.Linq;
using SaveSystem;
using UnityEngine;

namespace Levels
{
    public static class LevelProgressService
    {
#if UNITY_EDITOR || UNITY_WEBGL
        internal static readonly bool MentorModeEnabled = true;
#else
        internal static readonly bool MentorModeEnabled = false;
#endif

        public static event Action ProgressChanged;

        public static bool IsCompleted(int levelIndex)
        {
            return SaveManager.Instance.Data.Levels.Any(entry =>
                entry.LevelIndex == levelIndex &&
                entry.Completed);
        }

        public static bool IsUnlocked(int levelIndex)
        {
            if (levelIndex < 1)
                return false;

            return MentorModeEnabled ||
                   levelIndex == 1 ||
                   IsCompleted(levelIndex) ||
                   IsCompleted(levelIndex - 1);
        }

        public static int GetTotalScore()
        {
            long total = SaveManager.Instance.Data.Levels
                .Where(entry => entry.Completed)
                .GroupBy(entry => entry.LevelIndex)
                .Sum(group => (long)group.Max(
                    entry => Mathf.Max(0, entry.Score)));

            return (int)Math.Min(total, int.MaxValue);
        }

        public static void CompleteLevel(int levelIndex, int score)
        {
            if (!IsUnlocked(levelIndex))
                return;

            score = Mathf.Max(0, score);
            var levels = SaveManager.Instance.Data.Levels;

            if (levels.Any(entry => entry.LevelIndex == levelIndex &&
                                   entry.Completed && entry.Score >= score))
                return;

            LevelSaveEntry entry = levels.FirstOrDefault(
                item => item.LevelIndex == levelIndex);

            if (entry == null)
            {
                entry = new LevelSaveEntry
                {
                    LevelIndex = levelIndex
                };

                levels.Add(entry);
            }

            entry.Completed = true;
            entry.Score = score;

            SaveManager.Instance.Save();

            ProgressChanged?.Invoke();
        }

        public static int GetCurrentLevelIndex()
        {
            return SaveManager.Instance.Data.CurrentLevelIndex;
        }

        public static void SetCurrentLevelIndex(int levelIndex)
        {
            if (!IsUnlocked(levelIndex))
                return;

            SaveManager.Instance.Data.CurrentLevelIndex = levelIndex;
            SaveManager.Instance.Save();
        }

        public static void NotifyProgressChanged()
        {
            ProgressChanged?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents()
        {
            ProgressChanged = null;
        }
    }
}
