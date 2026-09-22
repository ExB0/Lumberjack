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
    }
}