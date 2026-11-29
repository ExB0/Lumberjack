using System;
using System.Collections.Generic;

namespace SaveSystem
{
    [Serializable]
    public sealed class GameSaveData
    {
        private const int FirstLevelIndex = 1;

        public List<LevelSaveEntry> Levels = new();
        public int CurrentLevelIndex = FirstLevelIndex;

        public void MergeCompletedLevels(GameSaveData other)
        {
            Levels ??= new List<LevelSaveEntry>();

            if (other?.Levels == null || ReferenceEquals(this, other))
            {
                return;
            }

            foreach (LevelSaveEntry saved in other.Levels)
            {
                if (saved == null || !saved.Completed)
                {
                    continue;
                }

                LevelSaveEntry existing = Levels.Find(level => level.LevelIndex == saved.LevelIndex);

                if (existing == null)
                {
                    Levels.Add(new LevelSaveEntry
                    {
                        LevelIndex = saved.LevelIndex,
                        Completed = true,
                        Score = saved.Score
                    });
                }
                else
                {
                    existing.Completed = true;
                    existing.Score = Math.Max(existing.Score, saved.Score);
                }
            }
        }
    }
}