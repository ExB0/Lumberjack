using System;
using System.Collections.Generic;

namespace SaveSystem
{
    [Serializable]
    public class GameSaveData
    {
        public List<LevelSaveEntry> Levels = new();

        public int CurrentLevelIndex = 1;
    }
}