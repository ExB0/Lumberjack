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
            return s_storage.Data.LevelEntries.Any(entry => entry.Index == levelIndex && entry.IsCompleted);
        }

        public static bool IsUnlocked(int levelIndex)
        {
            if (levelIndex < 1)
            {
                return false;
            }

            return levelIndex == 1 || IsCompleted(levelIndex) || IsCompleted(levelIndex - 1);
        }

        public static void CompleteLevel(int levelIndex, int score)
        {
            if (!IsUnlocked(levelIndex))
            {
                return;
            }

            score = Mathf.Max(0, score);
            var levels = s_storage.Data.LevelEntries;

            if (levels.Any(entry => entry.Index == levelIndex && entry.IsCompleted && entry.BestScore >= score))
            {
                return;
            }

            LevelSaveEntry entry = levels.FirstOrDefault(item => item.Index == levelIndex);

            if (entry == null)
            {
                entry = new LevelSaveEntry
                {
                    Index = levelIndex,
                };

                levels.Add(entry);
            }

            entry.IsCompleted = true;
            entry.BestScore = score;

            s_storage.Save();

            ProgressChanged?.Invoke();
        }

        public static int GetTotalScore()
        {
            long total = s_storage.Data.LevelEntries.Where(entry => entry.IsCompleted).GroupBy(entry => entry.Index)
                .Sum(group => (long)group.Max(entry => Mathf.Max(0, entry.BestScore)));

            return (int)Math.Min(total, int.MaxValue);
        }

        public static int GetCurrentLevelIndex()
        {
            return s_storage.Data.ActiveLevelIndex;
        }

        public static void SetCurrentLevelIndex(int levelIndex)
        {
            if (!IsUnlocked(levelIndex))
            {
                return;
            }

            s_storage.Data.ActiveLevelIndex = levelIndex;
            s_storage.Save();
        }

        public static void NotifyProgressChanged()
        {
            ProgressChanged?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents()
        {
            ProgressChanged = null;
            s_storage = null;
        }
    }
}