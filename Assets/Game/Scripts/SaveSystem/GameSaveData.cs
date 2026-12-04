using System;
using System.Collections.Generic;
using UnityEngine;

namespace SaveSystem
{
    [Serializable]
    public sealed class GameSaveData
    {
        private const int FirstLevelIndex = 1;

#if NJSON_STORAGE_YG2
        [Newtonsoft.Json.JsonProperty]
#endif
        [SerializeField] private List<LevelSaveEntry> Levels = new();
#if NJSON_STORAGE_YG2
        [Newtonsoft.Json.JsonProperty]
#endif
        [SerializeField] private int CurrentLevelIndex = FirstLevelIndex;

        internal List<LevelSaveEntry> LevelEntries => Levels;

        internal int ActiveLevelIndex
        {
            get => CurrentLevelIndex;
            set => CurrentLevelIndex = value;
        }

        public void MergeCompletedLevels(GameSaveData other)
        {
            Levels ??= new List<LevelSaveEntry>();

            if (other?.Levels == null || ReferenceEquals(this, other))
            {
                return;
            }

            foreach (LevelSaveEntry saved in other.Levels)
            {
                if (saved == null || !saved.IsCompleted)
                {
                    continue;
                }

                LevelSaveEntry existing = Levels.Find(level => level.Index == saved.Index);

                if (existing == null)
                {
                    Levels.Add(new LevelSaveEntry
                    {
                        Index = saved.Index,
                        IsCompleted = true,
                        BestScore = saved.BestScore,
                    });
                }
                else
                {
                    existing.IsCompleted = true;
                    existing.BestScore = Math.Max(existing.BestScore, saved.BestScore);
                }
            }
        }
    }
}