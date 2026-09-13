using System.Linq;
using SaveSystem;

namespace Levels
{
    public static class LevelProgressService
    {
        public static bool IsCompleted(int levelIndex)
        {
            return SaveManager.Instance.Data.Levels.Any(l => l.LevelIndex == levelIndex && l.Completed);
        }

        public static bool IsUnlocked(int levelIndex)
        {
            return levelIndex == 1
                   || SaveManager.Instance.Data.Levels.Any(l => l.LevelIndex == levelIndex - 1 && l.Completed);
        }
        
        public static void CompleteLevel(int levelIndex, int score)
        {
            var levels = SaveManager.Instance.Data.Levels;
            var entry = levels.FirstOrDefault(l => l.LevelIndex == levelIndex);

            if (entry == null)
            {
                entry = new LevelSaveEntry { LevelIndex = levelIndex };
                levels.Add(entry);
            }

            entry.Completed = true;
            entry.Score = score;

            SaveManager.Instance.Save();
        }

        public static int GetCurrentLevelIndex()
        {
            return SaveManager.Instance.Data.CurrentLevelIndex;
        }

        public static void SetCurrentLevelIndex(int levelIndex)
        {
            SaveManager.Instance.Data.CurrentLevelIndex = levelIndex;
            SaveManager.Instance.Save();
        }
    }
}