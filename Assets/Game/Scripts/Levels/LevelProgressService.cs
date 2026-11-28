using System;
using System.Linq;
using SaveSystem;
using UnityEngine;

namespace Levels
{
    public static class LevelProgressService
    {
        private static SaveManager s_storage;

        public static event Action ProgressChanged;

        public static void Initialize(SaveManager storage)
        {
            s_storage = storage;
        }

        public static bool IsCompleted(int levelIndex)
        {
            return s_storage.Data.Levels.Any(entry =>
                entry.LevelIndex == levelIndex &&
                entry.Completed);
        }

        public static bool IsUnlocked(int levelIndex)
        {
            if (levelIndex < 1)
            {
                return false;
            }

            return levelIndex == 1 ||
                   IsCompleted(levelIndex) ||
                   IsCompleted(levelIndex - 1);
        }

        public static int GetTotalScore()
        {
            long total = s_storage.Data.Levels
                .Where(entry => entry.Completed)
                .GroupBy(entry => entry.LevelIndex)
                .Sum(group => (long)group.Max(
                    entry => Mathf.Max(0, entry.Score)));

            return (int)Math.Min(total, int.MaxValue);
        }

        public static void CompleteLevel(int levelIndex, int score)
        {
            if (!IsUnlocked(levelIndex))
            {
                return;
            }

            score = Mathf.Max(0, score);
            var levels = s_storage.Data.Levels;

            if (levels.Any(entry => entry.LevelIndex == levelIndex &&
                                   entry.Completed && entry.Score >= score))
            {
                return;
            }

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

            s_storage.Save();

            ProgressChanged?.Invoke();
        }

        public static int GetCurrentLevelIndex()
        {
            return s_storage.Data.CurrentLevelIndex;
        }

        public static void SetCurrentLevelIndex(int levelIndex)
        {
            if (!IsUnlocked(levelIndex))
            {
                return;
            }

            s_storage.Data.CurrentLevelIndex = levelIndex;
            s_storage.Save();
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
            s_storage = null;
        }
    }
}
